using VetNexus.Business.Animals;
using VetNexus.Business.Common;
using VetNexus.Business.Finance;
using VetNexus.Business.People;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class PreventiveServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static int _tag = 700000;
    private IPreventiveService Service => Get<IPreventiveService>();

    private Guid Vet(string firstName) => Db(uow => uow.Query<Veterinarian>().First(v => v.FirstName == firstName).Id);
    private PreventiveProcedure Procedure(string name) => Db(uow => uow.Query<PreventiveProcedure>().First(p => p.Name == name));
    private Farm FarmOf(string name) => Db(uow => uow.Query<Farm>().First(f => f.Name == name));

    private Guid NewCattle(string farm = "Öztürk Aile İşletmesi", int ageDays = 900) => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Cattle, FarmId = FarmOf(farm).Id, EarTag = $"TR23-{++_tag}", Sex = Sex.Female, BirthDate = Today.AddDays(-ageDays)
    }));

    private PreventiveForm Form(Guid animal, string procedure, string vet = "Ayşe")
    {
        var p = Procedure(procedure);
        return new PreventiveForm { AnimalId = animal, ProcedureId = p.Id, VeterinarianId = Vet(vet), Date = DateTime.Now.AddMinutes(-1), ProductId = p.DefaultProductId };
    }

    private decimal Stock(Guid? product) => Get<IStockService>().List().Where(i => Db(uow => uow.Find<StockItem>(i.Id))!.ProductId == product).Sum(i => i.Available);
    private PreventiveRow? Row(Guid animal, string procedure) => Service.AnimalSchedule(animal).SingleOrDefault(r => r.Procedure == procedure);

    [Fact]
    public void Apply_moves_the_schedule_deducts_stock_and_bills_then_cancel_restores()
    {
        const string name = "Şap Aşısı (Büyükbaş)";
        var animal = NewCattle();
        var customer = FarmOf("Öztürk Aile İşletmesi").CustomerId;
        var form = Form(animal, name);
        var balance = Ok(Get<IAccountService>().GetAccount(customer)).Balance;
        var stock = Stock(form.ProductId);
        Assert.Equal((Today, "Bugün"), (Row(animal, name)!.NextDate, Row(animal, name)!.Remaining));

        var id = Ok(Service.Apply(form));
        Assert.Equal((Today, Today.AddDays(180)), (Row(animal, name)!.LastDate, Row(animal, name)!.NextDate));
        Assert.Equal(stock - 1, Stock(form.ProductId));
        Assert.Equal(balance + 200, Ok(Get<IAccountService>().GetAccount(customer)).Balance);
        var saved = Service.Applications(Today, Today).Single(a => a.Id == id);
        Assert.False(string.IsNullOrEmpty(saved.LotNo));
        Fails(Service.Apply(form), "aynı gün zaten");

        Ok(Service.Cancel(id));
        Assert.Null(Row(animal, name)!.LastDate);
        Assert.Equal(stock, Stock(form.ProductId));
        Assert.Equal(balance, Ok(Get<IAccountService>().GetAccount(customer)).Balance);
        Assert.DoesNotContain(Service.Applications(Today, Today), a => a.Id == id);
        Fails(Service.Cancel(id), "bulunamadı");
    }

    [Fact]
    public void Invalid_applications_are_rejected()
    {
        var animal = NewCattle();
        var form = Form(animal, "Şap Aşısı (Büyükbaş)");
        Fails(Service.Apply(form with { VeterinarianId = Vet("Mehmet") }), "gerekli uzmanlığa sahip değil");
        Fails(Service.Apply(form with { VeterinarianId = null }), "Veteriner seçilmelidir");
        Fails(Service.Apply(form with { ProcedureId = null }), "işlem seçilmelidir");
        Fails(Service.Apply(form with { Date = DateTime.Now.AddDays(1) }), "ileri bir tarih");
        Fails(Service.Apply(form with { Date = DateTime.Now.AddDays(-1000) }), "doğumundan önce");
        Fails(Service.Apply(form with { Amount = 1_000_000 }), "stokta yetersiz");
        Fails(Service.Apply(form with { Amount = 0 }), "sıfırdan büyük");
        Fails(Service.Apply(form with { ProcedureId = Procedure("Şap Aşısı (Koyun)").Id }), "uygun değil");
        Fails(Service.Apply(form with { ProcedureId = Procedure("Brusella Aşısı (Büyükbaş)").Id }), "uygun değil");
        Fails(Service.Apply(form with { AnimalId = Guid.NewGuid() }), "Hayvan bulunamadı");
        Assert.Null(Row(animal, "Şap Aşısı (Büyükbaş)")!.LastDate);

        Get<Session>().Start(new SessionUser(Guid.NewGuid(), "ciftci", Role.Farmer, null, "Çiftçi"));
        Fails(Service.Apply(form), "yetkiniz yok");
    }

    [Fact]
    public void Forbidden_product_in_pregnancy_needs_explicit_consent()
    {
        var animal = NewCattle();
        var form = Form(animal, "Şap Aşısı (Büyükbaş)");
        var product = Db(uow =>
        {
            uow.Find<Animal>(animal)!.ReproductiveStatus = ReproductiveStatus.Pregnant;
            var p = new Product { Name = "Deneme canlı aşı", Type = ProductType.Vaccine, ForbiddenInPregnancy = true };
            uow.Add(p);
            uow.SaveChanges();
            return p.Id;
        });
        Assert.True(Ok(Service.GetApplyOptions(animal)).Products.Single(p => p.Id == product).IsRiskyInPregnancy);
        Fails(Service.Apply(form with { ProductId = product }), "gebelikte yasak");
        Ok(Service.Apply(form with { ProductId = product, AcceptsPregnancyRisk = true }));
    }

    [Fact]
    public void Skipped_procedure_leaves_the_list_until_undone_or_applied()
    {
        const string name = "Tüberküloz Testi";
        var animal = NewCattle();
        var procedure = Procedure(name);
        var filter = new PreventiveFilter { FarmId = FarmOf("Öztürk Aile İşletmesi").Id, Type = ProcedureType.Screening };
        var before = Service.List(filter);
        Assert.Contains(before.Rows, r => r.AnimalId == animal && r.Procedure == name);

        Fails(Service.Skip(animal, procedure.Id, null, null), "Veteriner seçilmelidir");
        Ok(Service.Skip(animal, procedure.Id, Vet("Ayşe"), "Satılacak"));
        Fails(Service.Skip(animal, procedure.Id, Vet("Ayşe"), null), "zaten uygulanmayacak");
        var after = Service.List(filter);
        Assert.DoesNotContain(after.Rows, r => r.AnimalId == animal && r.Procedure == name);
        Assert.Equal((before.ThisWeek - 1, before.Skipped + 1), (after.ThisWeek, after.Skipped));
        var skip = Service.List(filter with { Status = PreventiveStatus.Skipped }).Rows.Single(r => r.AnimalId == animal).SkipId!.Value;

        Ok(Service.UndoSkip(skip));
        Assert.False(Row(animal, name)!.IsSkipped);
        Ok(Service.Skip(animal, procedure.Id, Vet("Ayşe"), null));
        Ok(Service.Apply(Form(animal, name) with { Date = DateTime.Now.AddDays(-3), Result = "Negatif" }));
        Assert.Equal(Today.AddDays(362), Row(animal, name)!.NextDate);
    }

    [Fact]
    public void List_counts_and_filters_agree()
    {
        var all = Service.List(new PreventiveFilter());
        Assert.Equal(all.Rows.Count, all.Overdue + all.ThisMonth);
        Assert.Equal(all.Overdue, Service.List(new PreventiveFilter { Status = PreventiveStatus.Overdue }).Rows.Count);
        Assert.Equal(all.ThisWeek, Service.List(new PreventiveFilter { Status = PreventiveStatus.ThisWeek }).Rows.Count);
        Assert.All(all.Rows, r => Assert.True(r.DaysLeft <= 30 && !r.IsSkipped));
        Assert.True(all.Overdue > 0);
        Assert.Contains(all.Rows, r => r.Animal == "Karabaş" && r.Procedure == "Kuduz Aşısı Yıllık (Köpek)" && r.DaysLeft == 7);

        // Veteriner süzgeci: sorumlu olduğu işletmeler ve uzmanlığına giren sahipli hayvanlar.
        var mehmet = Service.List(new PreventiveFilter { VeterinarianId = Vet("Mehmet") }).Rows;
        Assert.Contains(mehmet, r => r.Kind == AnimalKind.Dog);
        Assert.DoesNotContain(mehmet, r => r.Kind == AnimalKind.Cattle);
        Assert.DoesNotContain(Service.List(new PreventiveFilter { VeterinarianId = Vet("Ayşe") }).Rows, r => r.Kind == AnimalKind.Dog);
    }

    [Fact]
    public void Poultry_is_billed_and_deducted_per_head()
    {
        var (flock, count) = Db(uow => uow.Query<PoultryFlock>().Where(f => f.BatchNo == "ET-2612").Select(f => new ValueTuple<Guid, int>(f.Id, f.CurrentCount)).First());
        var form = Form(flock, "Gumboro Aşısı");
        var available = Stock(form.ProductId);
        var id = Service.Apply(form);
        if (available < count) Fails(id, "stokta yetersiz");
        else
        {
            Ok(id);
            Assert.Equal(available - count, Stock(form.ProductId));
            Assert.Equal(Math.Round(count * 0.40m, 2), Db(uow => uow.Query<AccountEntry>().Single(e => e.SourceId == id.Value).Amount));
        }
    }

    [Fact]
    public void Campaign_coverage_follows_applications_and_months()
    {
        const string name = "LSD Aşısı - Yıllık Kampanya (Büyükbaş)";
        CampaignRow Campaign() => Service.Campaigns().Single(c => c.Name == name);
        var months = (Campaign().StartMonth, Campaign().EndMonth);
        var procedure = Procedure(name);
        try
        {
            Ok(Service.SaveCampaignMonths(procedure.Id, Today.Month, Today.Month));
            var animal = NewCattle();
            var before = Campaign();
            Assert.True(before.IsOpen);
            Assert.Equal(before.Target, before.Covered + before.Missing.Sum(f => f.Missing));
            Ok(Service.Apply(Form(animal, name) with { ProductId = null }));
            Assert.Equal((before.Target, before.Covered + 1), (Campaign().Target, Campaign().Covered));
            Assert.True(Row(animal, name)!.NextDate > Today.AddDays(300));

            Fails(Service.SaveCampaignMonths(procedure.Id, 0, 5), "1 ile 12");
            Fails(Service.SaveCampaignMonths(Procedure("Şap Aşısı (Büyükbaş)").Id, 1, 2), "Yalnız kampanya");
            LoginAs(Role.Veterinarian);
            Fails(Service.SaveCampaignMonths(procedure.Id, 1, 2), "yetkiniz yok");
        }
        finally
        {
            LoginAs(Role.Administrator);
            Ok(Service.SaveCampaignMonths(procedure.Id, months.StartMonth, months.EndMonth));
        }
    }
}
