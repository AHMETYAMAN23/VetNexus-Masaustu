using VetNexus.Business.Animals;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class BulkApplicationServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static int _tag = 820000;
    private IBulkApplicationService Service => Get<IBulkApplicationService>();
    private Farm Farm => Db(uow => uow.Query<Farm>().First(f => f.Name == "Öztürk Aile İşletmesi"));
    private Guid Vet(string name) => Db(uow => uow.Query<Veterinarian>().First(v => v.FirstName == name).Id);
    private PreventiveProcedure Fmd => Db(uow => uow.Query<PreventiveProcedure>().First(p => p.Name == "Şap Aşısı (Büyükbaş)"));
    private decimal Balance => Ok(Get<IAccountService>().GetAccount(Farm.CustomerId)).Balance;

    private Guid NewCattle(Sex sex = Sex.Female) => AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Cattle, FarmId = Farm.Id, EarTag = $"TR23-{++_tag}", Sex = sex, BirthDate = Today.AddDays(-900)
    })));

    private decimal Stock(Guid? product) => Db(uow => uow.Query<StockBatch>().Where(b => b.StockItem.ProductId == product && b.ExpiresOn >= Today).Sum(b => b.Amount));

    private BulkForm Form(params Guid[] animals) => new()
    {
        ProcedureId = Fmd.Id, FarmId = Farm.Id, VeterinarianId = Vet("Ayşe"), ProductId = Fmd.DefaultProductId, Date = DateTime.Now.AddMinutes(-1), UnitPrice = 90, AnimalIds = animals
    };

    [Fact]
    public void Targets_are_the_suitable_animals_of_the_farm_with_list_price()
    {
        var (cow, bull) = (NewCattle(), NewCattle(Sex.Male));
        var targets = Service.Targets(new BulkFilter(Fmd.Id, Farm.Id));
        Assert.Contains(targets.Targets, t => t.Id == cow && t.IsSuggested);
        Assert.Contains(targets.Targets, t => t.Id == bull);
        Assert.Equal((200m, Fmd.DefaultProductId), (targets.UnitPrice, targets.ProductId));
        Assert.DoesNotContain(targets.Veterinarians, v => v.Text == "Mehmet Demir");
        Assert.DoesNotContain(Service.Targets(new BulkFilter(Fmd.Id, Farm.Id, Sex.Female)).Targets, t => t.Id == bull);
        var farmWithoutCattle = Db(uow => uow.Query<Farm>().First(f => !uow.Query<RegisteredAnimal>().Any(a => a.FarmId == f.Id && a.Kind == AnimalKind.Cattle)).Id);
        Assert.Contains("yalnız sığır içindir", Service.Targets(new BulkFilter(Fmd.Id, farmWithoutCattle)).Note);
    }

    [Fact]
    public void Apply_deducts_stock_once_bills_the_owner_and_undo_reverts_everything()
    {
        var animals = new[] { NewCattle(), NewCattle(), NewCattle() };
        var (stock, balance) = (Stock(Fmd.DefaultProductId), Balance);
        var preview = Service.Preview(Form(animals));
        Assert.Equal((3, 270m, null), (preview.AnimalCount, preview.Total, preview.Obstacle));
        var id = Ok(Service.Apply(Form(animals)));
        Assert.Equal((stock - 3, balance + 270), (Stock(Fmd.DefaultProductId), Balance));
        var applications = Db(uow => uow.Query<PreventiveApplication>().Where(a => a.BulkApplicationId == id).ToList());
        Assert.Equal(3, applications.Count);
        Assert.All(applications, a => Assert.False(string.IsNullOrEmpty(a.LotNo)));
        Fails(Service.Apply(Form(animals[0])), "aynı gün zaten kaydedilmiş");
        Fails(Get<IPreventiveService>().Cancel(applications[0].Id), "tek başına iptal edilemez");
        Assert.False(Service.Targets(new BulkFilter(Fmd.Id, Farm.Id)).Targets.Single(t => t.Id == animals[0]).IsSuggested);
        Assert.True(Service.List(Today, Today).Single(b => b.Id == id) is { CanUndo: true, Total: 270 });

        Ok(Service.Undo(id));
        Assert.Equal((stock, balance), (Stock(Fmd.DefaultProductId), Balance));
        Assert.Empty(Db(uow => uow.Query<PreventiveApplication>().Where(a => a.BulkApplicationId == id).ToList()));
        Fails(Service.Undo(id), "zaten geri alınmış");
    }

    [Fact]
    public void Undo_is_limited_to_the_day_of_entry()
    {
        var id = Ok(Service.Apply(Form(NewCattle())));
        Db(uow =>
        {
            uow.Find<BulkApplication>(id)!.CreatedAt = DateTime.Now.AddDays(-1);
            uow.SaveChanges();
            return 0;
        });
        Fails(Service.Undo(id), "kaydedildiği gün");
    }

    [Fact]
    public void Invalid_requests_change_nothing()
    {
        var animal = NewCattle();
        var stock = Stock(Fmd.DefaultProductId);
        Fails(Service.Apply(Form()), "En az bir hayvan");
        Fails(Service.Apply(Form(animal) with { VeterinarianId = Vet("Mehmet") }), "gerekli uzmanlığa sahip değil");
        Fails(Service.Apply(Form(animal) with { Date = DateTime.Now.AddDays(1) }), "ileri bir tarih");
        Fails(Service.Apply(Form(animal, Guid.NewGuid())), "artık bu işletmede değil");
        Assert.Equal(["AnimalIds", "FarmId", "ProcedureId", "VeterinarianId"], Service.Apply(new BulkForm { Date = DateTime.Now }).FieldErrors.Keys.Order());
        Assert.Equal(stock, Stock(Fmd.DefaultProductId));
    }
}
