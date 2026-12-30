using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Stock;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class TreatmentServiceTests(TestDatabase database) : ServiceTest(database)
{
    private const string FarmName = "Öztürk Aile İşletmesi";
    private static int _tag = 800000;
    private ITreatmentService Service => Get<ITreatmentService>();
    private IWithdrawalService Withdrawals => Get<IWithdrawalService>();

    private Guid Farm => Db(uow => uow.Query<Farm>().First(f => f.Name == FarmName).Id);
    private Guid Item(string start) => Db(uow => uow.Query<StockItem>().First(i => i.Name.StartsWith(start)).Id);
    private decimal Stock(Guid item) => Get<IStockService>().List().Single(i => i.Id == item).Available;
    private decimal Balance => Ok(Get<IAccountService>().GetAccount(Db(uow => uow.Query<Farm>().First(f => f.Name == FarmName).CustomerId))).Balance;

    private Guid NewCattle(int ageDays = 300, Sex sex = Sex.Female) => AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Cattle, FarmId = Farm, EarTag = $"TR23-{++_tag}", Sex = sex, BirthDate = Today.AddDays(-ageDays)
    })));

    private TreatmentForm Form(Guid animal, string medicine = "Oksitetrasiklin", decimal dose = 10) => new()
    {
        AnimalId = animal, StockItemId = Item(medicine), Diagnosis = " Pnömoni ", Dose = dose, VeterinarianId = Db(uow => uow.Query<Veterinarian>().First().Id), StartsOn = Today
    };

    [Fact]
    public void Save_deducts_stock_bills_and_starts_withdrawal_then_delete_restores()
    {
        var animal = NewCattle();
        var form = Form(animal) with { Days = 3, TimesPerDay = 2 };
        var (stock, balance) = (Stock(form.StockItemId!.Value), Balance);
        var preview = Ok(Service.Preview(form));
        Assert.Empty(preview.Errors);
        Assert.Contains("Antibiyotik (Tetrasiklin)", preview.Warnings.Single());
        Assert.Equal((60m, 270m, Today.AddDays(2)), (preview.TotalAmount, preview.Charge, preview.LastDay));
        Assert.Equal(stock, Stock(form.StockItemId.Value)); // önizleme stoğa dokunmaz

        var id = Ok(Service.Save(form));
        Assert.Equal(stock - 60, Stock(form.StockItemId.Value));
        Assert.Equal(balance + 270, Balance);
        var row = Service.List(Today, Today).Single(t => t.Id == id);
        Assert.Equal(("Pnömoni", "OXY-2701", "Günde 2 kez, 3 gün", true), (row.Diagnosis, row.LotNo, row.Plan, row.IsInWithdrawal));
        Assert.Equal(new Withdrawal(Today.AddDays(9), Today.AddDays(30), null), row.Ends);
        Assert.Equal("Arınmada: süt 9 gün, et 30 gün", Get<IAnimalService>().List(new AnimalFilter { FarmId = Farm }).Single(a => a.Id == animal).Withdrawal);
        Assert.Contains(Ok(Service.Preview(form)).Warnings, w => w.Contains("zaten arınmada"));

        Ok(Service.Delete(id));
        Assert.Equal((stock, balance), (Stock(form.StockItemId.Value), Balance));
        Assert.DoesNotContain(Withdrawals.Calendar(Farm).Active, r => r.AnimalId == animal);
        Fails(Service.Delete(id), "bulunamadı");
    }

    [Fact]
    public void Unsafe_treatments_are_blocked()
    {
        var cow = NewCattle(1200);
        var form = Form(cow, "Enrofloksasin");
        Assert.Contains("süt veren hayvanda kullanılmaz", Ok(Service.Preview(form)).Errors.Single());
        Fails(Service.Save(form), "laktasyonda");
        Assert.Empty(Ok(Service.Preview(form with { AnimalId = NewCattle(1200, Sex.Male) })).Errors);

        Fails(Service.Save(Form(cow, "Doksisiklin")), "bu hayvan türünde kullanılmaz");
        Fails(Service.Save(Form(cow, "Şap aşısı")), "yalnız ilaç");
        Fails(Service.Save(Form(cow, dose: 100000)), "stokta yetersiz");
        var item = Ok(Get<IStockService>().Save(new StockItemForm { Name = "Süresiz deneme ilacı", Type = StockType.Medicine, Unit = StockUnit.Ml }));
        Fails(Service.Save(Form(cow) with { StockItemId = item }), "arınma süresi tanımlı değil");

        var result = Service.Save(new TreatmentForm { StartsOn = Today, Days = 61, TimesPerDay = 7 });
        Assert.Equal(["AnimalId", "Days", "Diagnosis", "Dose", "StockItemId", "TimesPerDay", "VeterinarianId"], result.FieldErrors.Keys.Order());
        Fails(Service.Save(Form(cow) with { StartsOn = Today.AddDays(-1500) }), "doğumundan önce");
    }

    [Fact]
    public void Male_and_pet_have_no_milk_withdrawal_and_medicines_suit_the_kind()
    {
        var bull = Ok(Service.Preview(Form(NewCattle(sex: Sex.Male)))).Withdrawal;
        Assert.Equal(new Withdrawal(null, Today.AddDays(28), null), bull);
        var dog = Db(uow => uow.Query<Pet>().First(p => p.Kind == AnimalKind.Dog).Id);
        var medicines = Service.Medicines(dog).Select(m => m.Name).ToList();
        Assert.Contains("Amoksisilin-klavulanat 250 mg tablet", medicines);
        Assert.DoesNotContain(medicines, m => m.StartsWith("Oksitetrasiklin"));
        Assert.Equal(Withdrawal.None, Ok(Service.Preview(Form(dog, "Amoksisilin", 1))).Withdrawal);
    }

    [Fact]
    public void Layer_flock_gets_egg_withdrawal()
    {
        var flock = AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
        {
            Kind = AnimalKind.Chicken, FarmId = Db(uow => uow.Query<Farm>().First(f => f.Type == FarmType.Poultry).Id), BatchNo = $"YUM-{++_tag}",
            Purpose = PoultryPurpose.Egg, EnteredOn = Today.AddDays(-30), InitialCount = 500, EntryAgeDays = 100, House = "K-1"
        })));
        var preview = Ok(Service.Preview(Form(flock, "Doksisiklin", 100) with { Route = AdministrationRoute.DrinkingWater, Days = 5 }));
        Assert.Equal(new Withdrawal(null, Today.AddDays(11), Today.AddDays(11)), preview.Withdrawal);
        Assert.Contains(preview.Warnings, w => w.StartsWith("Yumurtacı parti"));
    }

    [Fact]
    public void Scanned_box_is_used_first_and_wrong_boxes_are_rejected()
    {
        var animal = NewCattle();
        var form = Form(animal, "Meloksikam", 5);
        Ok(Get<IStockService>().Receive(new ReceiveForm { StockItemId = form.StockItemId, LotNo = "MLX-YENI", ExpiresOn = Today.AddDays(900), Amount = 50 }));
        static string Code(string gtin, DateOnly expires, string lot) => $"(01){gtin}(17){expires:yyMMdd}(10){lot}";
        const string gtin = "08699000000060";

        var scanned = form with { Barcode = Code(Db(uow => uow.Find<StockItem>(form.StockItemId))!.Gtin!, Today.AddDays(900), "MLX-YENI") };
        Assert.Equal(["MLX-2706"], Ok(Service.Preview(form)).Lots);
        Assert.Equal(["MLX-YENI"], Ok(Service.Preview(scanned)).Lots);
        var id = Ok(Service.Save(scanned));
        Assert.Equal("MLX-YENI", Service.List(Today, Today).Single(t => t.Id == id).LotNo);

        var own = Db(uow => uow.Find<StockItem>(form.StockItemId))!.Gtin!;
        Fails(Service.Save(form with { Barcode = Code(own, Today.AddDays(-1), "MLX-YENI") }), "Son kullanma tarihi geçmiş");
        Fails(Service.Save(form with { Barcode = Code(own, Today.AddDays(90), "YOK-1") }), "depoda kayıtlı değil");
        Fails(Service.Save(form with { Barcode = Code(Db(uow => uow.Find<StockItem>(Item("Oksitetrasiklin")))!.Gtin!, Today.AddDays(90), "OXY-2701") }), "ilacına ait değil");
        Fails(Service.Save(form with { Barcode = gtin[..5] }), "Karekod okunamadı");
    }

    [Fact]
    public void Calendar_and_slaughter_check_list_animals_in_withdrawal()
    {
        var animal = NewCattle();
        // Et arınması 28, süt 7 gün: sütü bugün biten tedavi.
        Ok(Service.Save(Form(animal) with { StartsOn = Today.AddDays(-7) }));
        var calendar = Withdrawals.Calendar(Farm);
        var active = calendar.Active.Single(r => r.AnimalId == animal);
        Assert.Equal((null, Today.AddDays(21)), (active.Ends.Milk, active.MeatEnd));
        Assert.Equal("süt", calendar.EndingToday.Single(r => r.AnimalId == animal).EndedProducts);

        Ok(Service.Save(Form(animal, "Meloksikam", 5))); // et 15 gün: en geç olan 21 gün kalır
        active = Withdrawals.Calendar(Farm).Active.Single(r => r.AnimalId == animal);
        Assert.Equal((Today.AddDays(5), Today.AddDays(21)), (active.Ends.Milk, active.Ends.Meat));
        Assert.Contains("Meloksikam", active.Medicines);

        Assert.Contains(Withdrawals.SlaughterCheck(Today.AddDays(20), Farm), r => r.AnimalId == animal);
        Assert.DoesNotContain(Withdrawals.SlaughterCheck(Today.AddDays(21), Farm), r => r.AnimalId == animal);
        Assert.DoesNotContain(Withdrawals.Calendar(Db(uow => uow.Query<Farm>().First(f => f.Name != FarmName).Id)).Active, r => r.AnimalId == animal);
        Assert.True(Withdrawals.NextFeast().DaysLeft >= 0);
    }
}
