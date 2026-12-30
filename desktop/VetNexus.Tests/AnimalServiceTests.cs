using VetNexus.Business.Animals;
using VetNexus.Business.People;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class AnimalServiceTests : ServiceTest
{
    /// <summary>Hayvan kaydını yalnız veteriner açıp değiştirebildiği için senaryolar veteriner oturumuyla başlar.</summary>
    public AnimalServiceTests(TestDatabase database) : base(database) => LoginAs(Role.Veterinarian);

    private static int _number = 500000;
    private IAnimalService Service => Get<IAnimalService>();
    private IAnimalExitService Exits => Get<IAnimalExitService>();
    private IAnimalMeasurementService Measurements => Get<IAnimalMeasurementService>();
    private Guid Farm(int index = 0) => Get<IFarmService>().Lookup()[index].Id;
    private Guid Customer => Get<ICustomerService>().Lookup()[0].Id;
    private Guid Vet => Get<IVeterinarianService>().Lookup()[0].Id;
    private static string NewTag() => $"TR99-{++_number}";

    private AnimalForm Cow() => new() { FarmId = Farm(), EarTag = NewTag(), BirthDate = Today.AddYears(-3) };
    private AnimalForm Cat() => new() { Kind = AnimalKind.Cat, OwnerCustomerId = Customer, Name = "Pamuk", BirthDate = Today.AddYears(-1), MicrochipNo = $"900000000{++_number}" };
    private AnimalForm Flock() => new() { Kind = AnimalKind.Chicken, FarmId = Farm(), BatchNo = $"P-{++_number}", EnteredOn = Today.AddDays(-10), InitialCount = 1000, House = "1" };
    private AnimalRow Row(Guid id) => Service.List(new AnimalFilter { IncludeInactive = true }).Single(a => a.Id == id);

    [Fact]
    public void Every_kind_can_be_added_listed_and_reopened()
    {
        var species = Service.ExoticSpecies()[0].Id;
        AnimalForm[] forms =
        [
            Cow(), Cow() with { Kind = AnimalKind.Sheep }, Cow() with { Kind = AnimalKind.Goat },
            Cat(), Cat() with { Kind = AnimalKind.Dog, MicrochipNo = null }, Flock(),
            Cat() with { Kind = AnimalKind.Horse, FarmId = Farm(), Name = "Rüzgar" },
            Cat() with { Kind = AnimalKind.Exotic, SpeciesId = species, Sex = Sex.Unknown, IsBirthDateEstimated = true, EstimatedYears = 2, EstimatedMonths = 3 }
        ];
        foreach (var form in forms)
        {
            var id = Ok(Service.Save(form));
            Assert.Equal(form.Kind, Row(id).Kind);
            var reopened = Ok(Service.GetForm(id));
            Ok(Service.Save(reopened));
            var again = Ok(Service.GetForm(id));
            Assert.Equal(reopened with { RowVersion = null }, again with { RowVersion = null });
            Assert.NotEmpty(Ok(Service.GetDetails(id)).Info);
        }
    }

    [Fact]
    public void Invalid_form_reports_only_fields_of_its_kind()
    {
        Assert.Equal(["BirthDate", "EarTag", "FarmId"], Service.Save(new AnimalForm()).FieldErrors.Keys.Order());
        Assert.Equal(["BatchNo", "EnteredOn", "FarmId", "House", "InitialCount"],
            Service.Save(new AnimalForm { Kind = AnimalKind.Chicken, InitialCount = 0 }).FieldErrors.Keys.Order());
        Assert.Equal(["BirthDate", "MicrochipNo", "Name", "OwnerCustomerId", "PetvetRegisteredOn"],
            Service.Save(new AnimalForm { Kind = AnimalKind.Dog, MicrochipNo = "12", IsPetvetRegistered = true }).FieldErrors.Keys.Order());
        Fails(Service.Save(Cow() with { BirthDate = Today.AddDays(1) }), "bugünden sonra olamaz");
        Fails(Service.Save(Cow() with { Sex = Sex.Unknown }), "yalnız egzotik");
    }

    [Fact]
    public void Ear_tag_and_microchip_are_unique_even_after_exit()
    {
        var cow = Cow();
        var id = Ok(Service.Save(cow));
        Ok(Exits.Exit(new AnimalExitForm(id, ExitReason.Sale, Today)));
        Fails(Service.Save(Cow() with { EarTag = cow.EarTag!.Replace("-", "").ToLowerInvariant() }), "küpe numarası başka bir hayvanda kayıtlı");
        var cat = Cat();
        Ok(Service.Save(cat));
        Fails(Service.Save(Cat() with { MicrochipNo = cat.MicrochipNo }), "mikroçip numarası başka bir hayvanda kayıtlı");
        var flock = Flock();
        Ok(Service.Save(flock));
        Fails(Service.Save(flock), "parti numarası zaten kayıtlı");
    }

    [Fact]
    public void Mother_must_be_an_older_female_of_the_same_kind()
    {
        var mother = Cow();
        var motherId = Ok(Service.Save(mother));
        var bull = Cow() with { Sex = Sex.Male };
        Ok(Service.Save(bull));
        var calf = Cow() with { BirthDate = Today.AddMonths(-2) };
        Fails(Service.Save(calf with { MotherEarTag = bull.EarTag }), "erkek bir hayvana ait");
        Fails(Service.Save(calf with { Kind = AnimalKind.Sheep, MotherEarTag = mother.EarTag }), "farklı türde");
        Fails(Service.Save(calf with { BirthDate = Today.AddYears(-5), MotherEarTag = mother.EarTag }), "önce doğmuş olmalıdır");
        var id = Ok(Service.Save(calf with { MotherEarTag = mother.EarTag }));
        Assert.Equal(motherId, Db(uow => uow.Find<Animal>(id)!.MotherId));
        LoginAs(Role.Administrator);
        Fails(Exits.Delete(motherId), "yavru kaydı");
    }

    [Fact]
    public void Kind_can_change_only_inside_its_group()
    {
        var id = Ok(Service.Save(Cow() with { Kind = AnimalKind.Sheep }));
        Ok(Service.Save(Ok(Service.GetForm(id)) with { Kind = AnimalKind.Goat }));
        Assert.Equal(AnimalKind.Goat, Row(id).Kind);
        Fails(Service.Save(Ok(Service.GetForm(id)) with { Kind = AnimalKind.Cattle }), "Kayıt türü değiştirilemez");
        var wrongBreed = Service.Breeds(AnimalKind.Cattle)[0].Id;
        Fails(Service.Save(Ok(Service.GetForm(id)) with { BreedId = wrongBreed }), "ırk bu türe ait değil");
    }

    [Fact]
    public void Stale_edit_is_rejected()
    {
        var id = Ok(Service.Save(Cow()));
        var stale = Ok(Service.GetForm(id));
        Ok(Service.Save(stale with { Color = "Siyah" }));
        Fails(Service.Save(stale with { Color = "Beyaz" }), "başka bir kullanıcı tarafından değiştirildi");
    }

    [Fact]
    public void Search_finds_compact_tags_and_last_digits()
    {
        var cow = Cow();
        var id = Ok(Service.Save(cow));
        bool Found(string text) => Service.List(new AnimalFilter { Search = text }).Any(a => a.Id == id);
        Assert.True(Found(cow.EarTag!.ToLowerInvariant()));
        Assert.True(Found(cow.EarTag.Replace("-", "")));
        Assert.True(Found(cow.EarTag[^4..]));
        Assert.False(Found("0000001"));
        Assert.All(Service.List(new AnimalFilter { Kind = AnimalKind.Cattle, FarmId = Farm() }), a => Assert.Equal((AnimalKind.Cattle, (Guid?)Farm()), (a.Kind, a.FarmId)));
    }

    [Fact]
    public void Petvet_warning_starts_after_six_months()
    {
        Assert.True(Row(Ok(Service.Save(Cat()))).NeedsPetvet);
        Assert.False(Row(Ok(Service.Save(Cat() with { BirthDate = Today.AddMonths(-5) }))).NeedsPetvet);
        Assert.False(Row(Ok(Service.Save(Cat() with { IsPetvetRegistered = true, PetvetRegisteredOn = Today }))).NeedsPetvet);
    }

    [Fact]
    public void Flock_deaths_reduce_the_count_and_survive_corrections()
    {
        var id = Ok(Service.Save(Flock()));
        Ok(Measurements.RecordDeaths(id, Today, 40));
        Assert.Equal(960, Row(id).HeadCount);
        Fails(Measurements.RecordDeaths(id, Today, 961), "mevcut adetten (960) fazla olamaz");
        Fails(Measurements.RecordDeaths(id, Today.AddDays(-11), 1), "giriş tarihinden önce");
        Ok(Service.Save(Ok(Service.GetForm(id)) with { InitialCount = 500 }));
        Assert.Equal(460, Row(id).HeadCount);
        Fails(Service.Save(Ok(Service.GetForm(id)) with { InitialCount = 39 }), "ölüm sayısından (40) az olamaz");
        Assert.Contains(Ok(Service.GetDetails(id)).History, e => e is { Type: "Ölüm", Description: "40 adet" });
    }

    [Fact]
    public void Weights_appear_in_history_and_block_permanent_delete()
    {
        var id = Ok(Service.Save(Cat()));
        Fails(Measurements.AddWeight(id, Today, 0, Vet), "0'dan büyük");
        Fails(Measurements.AddWeight(id, Today, 4, null), "Veteriner seçilmelidir");
        Ok(Measurements.AddWeight(id, Today, 4.25m, Vet));
        Assert.Contains(Ok(Service.GetDetails(id)).History, e => e is { Type: "Kilo", Description: "4,25 kg" });
        LoginAs(Role.Administrator);
        Fails(Exits.Delete(id), "kilo ölçümü");
    }

    [Fact]
    public void Exit_checks_reason_date_and_keeps_history()
    {
        var cat = Ok(Service.Save(Cat()));
        Fails(Exits.Exit(new AnimalExitForm(cat, ExitReason.Slaughter, Today)), "bu tür için seçilemez");
        Fails(Exits.Exit(new AnimalExitForm(cat, ExitReason.Lost, Today.AddDays(1))), "bugünden sonra");
        Fails(Exits.Exit(new AnimalExitForm(cat, ExitReason.Lost, Today.AddYears(-2))), "doğum/giriş tarihinden önce");
        Ok(Exits.Exit(new AnimalExitForm(cat, ExitReason.Death, Today, DeathCause: "Trafik kazası")));
        Assert.DoesNotContain(Service.List(new AnimalFilter()), a => a.Id == cat);
        Assert.StartsWith("Ölüm", Row(cat).Status);
        Fails(Service.GetForm(cat), "kayıttan çıkarılmış");
        Fails(Exits.Exit(new AnimalExitForm(cat, ExitReason.Sale, Today)), "zaten kayıttan çıkarılmış");
    }

    [Fact]
    public void Transfer_moves_identity_preventive_history_and_active_cycle()
    {
        var cow = Cow();
        var id = Ok(Service.Save(cow));
        var vet = Vet;
        using (var uow = Get<IUnitOfWorkFactory>().Create())
        {
            uow.Find<Animal>(id)!.ReproductiveStatus = ReproductiveStatus.Pregnant;
            uow.Add(new PreventiveApplication { AnimalId = id, ProcedureId = uow.Query<PreventiveProcedure>().First().Id, VeterinarianId = vet, Date = DateTime.Now, Dose = "2 ml" });
            uow.Add(new ReproductionRecord { AnimalId = id, VeterinarianId = vet, Event = ReproductionEventType.Birth, Date = Today.AddDays(-200) });
            uow.Add(new ReproductionRecord { AnimalId = id, VeterinarianId = vet, Event = ReproductionEventType.Insemination, Date = Today.AddDays(-60) });
            uow.Add(new ReproductionRecord { AnimalId = id, VeterinarianId = vet, Event = ReproductionEventType.PregnancyCheck, Date = Today.AddDays(-20), Result = PregnancyResult.Pregnant });
            uow.SaveChanges();
        }

        Fails(Exits.Exit(new AnimalExitForm(id, ExitReason.Transfer, Today)), "hedef işletme seçilmelidir");
        Fails(Exits.Exit(new AnimalExitForm(id, ExitReason.Transfer, Today, Farm())), "aynı olamaz");
        Ok(Exits.Exit(new AnimalExitForm(id, ExitReason.Transfer, Today, Farm(1))));

        var copy = Assert.Single(Service.List(new AnimalFilter { FarmId = Farm(1), Search = cow.EarTag }));
        Assert.Equal(ReproductiveStatus.Pregnant, copy.ReproductiveStatus);
        var history = Ok(Service.GetDetails(copy.Id)).History;
        Assert.Equal(["Koruyucu", "Üreme", "Üreme"], history.Select(e => e.Type).Order());
        Ok(Service.Save(Ok(Service.GetForm(copy.Id)) with { Color = "Alaca" }));
    }

    [Fact]
    public void Series_adds_all_or_nothing()
    {
        var series = Get<IAnimalSeriesService>();
        var prefix = $"TR98-{++_number}";
        var form = new AnimalSeriesForm(Farm(), AnimalKind.Cattle, prefix + "01", prefix + "12", Today.Year - 1, 5, Sex.Female, null, CattleUse.Dairy);
        Assert.Equal(12, Ok(series.Preview(form)).Count);
        Assert.Equal(12, Ok(series.Save(form)));
        Fails(series.Save(form with { FirstEarTag = prefix + "10", LastEarTag = prefix + "20" }), "3 küpe numarası zaten kayıtlı");
        Assert.Equal(12, Service.List(new AnimalFilter { Search = prefix }).Count);
        Fails(series.Save(form with { LastEarTag = prefix + "00" }), "başlangıçtan küçük olamaz");
        Fails(series.Save(form with { Kind = AnimalKind.Cat }), "yalnız büyükbaş ve küçükbaş");
        Assert.False(EarTagRules.Range("TR23-0001", "TR23-0502").IsSuccess);
        Assert.Equal(["TR23-0009", "TR23-0010"], EarTagRules.Range("tr230009", "TR23-0010").Value);
    }

    [Fact]
    public void Roles_limit_exit_and_delete()
    {
        var id = Ok(Service.Save(Cow()));
        LoginAs(Role.Secretary);
        Fails(Service.Save(Cow()), "yetkiniz yok");
        Fails(Service.Save(Ok(Service.GetForm(id)) with { Color = "Kara" }), "yetkiniz yok");
        Fails(Get<IAnimalSeriesService>().Save(new AnimalSeriesForm(Farm(), AnimalKind.Cattle, "TR98-0001", "TR98-0002", Today.Year - 2, 1,
            Sex.Female, null, CattleUse.Dairy)), "yetkiniz yok");
        Fails(Exits.Exit(new AnimalExitForm(id, ExitReason.Sale, Today)), "yetkiniz yok");
        LoginAs(Role.Veterinarian);
        Fails(Exits.Delete(id), "yetkiniz yok");
        LoginAs(Role.Administrator);
        Fails(Service.Save(Cow()), "yetkiniz yok");
        Ok(Exits.Delete(id));
        Fails(Service.GetDetails(id), "bulunamadı");
    }
}
