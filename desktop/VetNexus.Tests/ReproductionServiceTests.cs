using VetNexus.Business.Animals;
using VetNexus.Business.Common;
using VetNexus.Business.Finance;
using VetNexus.Business.Reproduction;
using VetNexus.Business.Stock;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class InseminationRuleTests
{
    private static readonly DateOnly Day = new(2026, 1, 1);
    private static ReproductionRecord At(int day, ReproductionEventType type, PregnancyResult? result = null) => new() { Date = Day.AddDays(day), Event = type, Result = result };
    private static ReproductionRecord Inseminated(int day) => At(day, ReproductionEventType.Insemination);

    [Fact]
    public void First_decisive_event_gives_the_outcome()
    {
        ReproductionRecord[] records =
        [
            Inseminated(0), At(20, ReproductionEventType.PregnancyCheck, PregnancyResult.Suspicious), At(35, ReproductionEventType.PregnancyCheck, PregnancyResult.Open),
            Inseminated(36), Inseminated(57), At(95, ReproductionEventType.PregnancyCheck, PregnancyResult.Pregnant), At(340, ReproductionEventType.Birth), Inseminated(400)
        ];
        var outcomes = InseminationRules.Outcomes(records);
        Assert.Equal([InseminationOutcome.Failed, InseminationOutcome.Failed, InseminationOutcome.Pregnant, InseminationOutcome.Unknown],
            records.Where(r => r.Event == ReproductionEventType.Insemination).Select(r => outcomes[r.Id]));
        Assert.Equal((0, 2), (InseminationRules.ConsecutiveFailures(records), InseminationRules.ConsecutiveFailures(records.Take(5))));
        Assert.Equal((4, 1, 2), (InseminationRules.OrderOn(records, Day.AddDays(100)), InseminationRules.OrderOn(records, Day.AddDays(350)), InseminationRules.OrderOn(records, Day.AddDays(420))));
        Assert.Equal(records[7], InseminationRules.Current(records));
        Assert.Null(InseminationRules.Current(records.Take(3)));
    }

    [Fact]
    public void Timing_and_kinship_are_warned()
    {
        var (settings, at) = (new InseminationSettings(), new DateTime(2026, 1, 2, 12, 0, 0));
        Assert.Null(InseminationRules.TimingWarning(at.AddHours(-12), at, settings));
        Assert.Contains("(erken)", InseminationRules.TimingWarning(at.AddHours(-2), at, settings));
        Assert.Contains("(geç)", InseminationRules.TimingWarning(at.AddHours(-30), at, settings));
        var bull = new Bull { Name = "Atlas" };
        Assert.Contains("babası", InseminationRules.KinshipWarning(bull, bull.Id, null));
        Assert.Contains("dedesi", InseminationRules.KinshipWarning(bull, null, bull.Id));
        Assert.Null(InseminationRules.KinshipWarning(bull, null, null));
    }

    [Fact]
    public void Milk_drop_needs_enough_days()
    {
        var days = Enumerable.Range(0, 14).Select(i => new DailyMilk(Day.AddDays(i), i < 7 ? 30 : 21)).ToList();
        var drop = MilkRules.Drop(days, Day.AddDays(13));
        Assert.Equal((21m, 30m, 0.3m, true), (drop!.LastAverage, drop.PreviousAverage, drop.Rate, drop.IsAlert));
        Assert.Null(MilkRules.Drop(days.Take(9), Day.AddDays(13)));
    }
}

public class ReproductionServiceTests(TestDatabase database) : ServiceTest(database)
{
    private const string FarmName = "Yılmaz Büyükbaş-1";
    private static int _tag = 650000;
    private IReproductionService Service => Get<IReproductionService>();
    private IInseminationService Inseminations => Get<IInseminationService>();
    private ISyncProtocolService Protocols => Get<ISyncProtocolService>();
    private ISemenService Semen => Get<ISemenService>();

    private Farm Farm => Db(uow => uow.Query<Farm>().First(f => f.Name == FarmName));
    private Guid Vet => Db(uow => uow.Query<Veterinarian>().First().Id);
    private decimal Balance => Ok(Get<IAccountService>().GetAccount(Farm.CustomerId)).Balance;
    private Animal Animal(Guid id) => Db(uow => (Animal)uow.Find<RegisteredAnimal>(id)!);
    private int Straws(string bull) => Semen.Overview().Bulls.Single(b => b.Name == bull).Straws;

    private Guid NewCow(int ageDays = 1200, Sex sex = Sex.Female) => AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Cattle, FarmId = Farm.Id, EarTag = $"TR23-{++_tag}", Sex = sex, BirthDate = Today.AddDays(-ageDays)
    })));

    private InseminationForm Form(Guid animal, int daysAgo = 0, string bull = "Çınar") => new()
    {
        AnimalId = animal, VeterinarianId = Vet, BullId = Db(uow => uow.Query<Bull>().First(b => b.Name == bull).Id), InseminatedAt = DateTime.Now.AddMinutes(-5).AddDays(-daysAgo)
    };

    private ReproductionEventForm Event(Guid animal, ReproductionEventType type, int daysAgo = 0, PregnancyResult? result = null) =>
        new() { AnimalId = animal, VeterinarianId = Vet, Event = type, Date = Today.AddDays(-daysAgo), Result = result };

    [Fact]
    public void Insemination_deducts_straw_bills_twice_and_can_be_deleted()
    {
        var cow = NewCow();
        var (straws, balance) = (Straws("Çınar"), Balance);
        var preview = Ok(Inseminations.Preview(Form(cow) with { EstrusAt = DateTime.Now.AddHours(-40) }));
        Assert.Empty(preview.Errors);
        Assert.Contains("(geç)", preview.Warnings.Single());
        Assert.Equal((1, Today.AddDays(35), Today.AddDays(283)), (preview.Order, preview.CheckFrom, preview.ExpectedBirth));
        Assert.True(preview.ServicePrice > 0);

        var id = Ok(Inseminations.Save(Form(cow)));
        Assert.Equal(straws - 1, Straws("Çınar"));
        Assert.Equal(balance + preview.ServicePrice + preview.SemenPrice, Balance);
        Assert.Equal(ReproductiveStatus.Inseminated, Animal(cow).ReproductiveStatus);
        Assert.Contains(Service.Timeline(cow), r => r is { IsPlanned: true, Event: "Gebelik muayenesi" });
        Assert.Contains("tutmadı", Ok(Inseminations.Preview(Form(cow))).Warnings.Single());

        Ok(Service.Delete(id));
        Assert.Equal((straws, balance, ReproductiveStatus.Open), (Straws("Çınar"), Balance, Animal(cow).ReproductiveStatus));
    }

    [Fact]
    public void Unsuitable_inseminations_are_rejected()
    {
        Fails(Inseminations.Save(Form(NewCow(sex: Sex.Male))), "dişi");
        var cow = NewCow();
        Fails(Inseminations.Save(Form(cow) with { BullId = null }), "boğa seçilmelidir");
        Fails(Inseminations.Save(Form(cow) with { InseminatedAt = DateTime.Now.AddHours(3) }), "ileri bir zaman");
        Fails(Inseminations.Save(Form(cow) with { EstrusAt = DateTime.Now.AddDays(1) }), "tohumlamadan sonra olamaz");
        var ram = Ok(Semen.SaveBull(new BullForm { Name = "Koçbey", RegistryNo = "koc-1", Kind = AnimalKind.Sheep, StrawPrice = 100 }));
        Fails(Inseminations.Save(Form(cow) with { BullId = ram }), "türe ait değil");
        var empty = Ok(Semen.SaveBull(new BullForm { Name = "Stoksuz", RegistryNo = "bos-1", StrawPrice = 100 }));
        Fails(Inseminations.Save(Form(cow) with { BullId = empty }), "yetersiz");

        // Doğal aşımda payet ve borç yoktur.
        var balance = Balance;
        Ok(Inseminations.Save(Form(cow) with { Method = InseminationMethod.Natural, BullId = null }));
        Assert.Equal(balance, Balance);
    }

    [Fact]
    public void Pregnancy_dry_off_and_birth_follow_each_other()
    {
        var cow = NewCow();
        var insemination = Ok(Inseminations.Save(Form(cow, daysAgo: 230)));
        Fails(Service.Save(Event(cow, ReproductionEventType.PregnancyCheck, 300, PregnancyResult.Pregnant)), "daha eski olay eklenemez");
        Ok(Service.Save(Event(cow, ReproductionEventType.PregnancyCheck, 190, PregnancyResult.Pregnant)));
        Assert.Equal((ReproductiveStatus.Pregnant, Today.AddDays(53)), (Animal(cow).ReproductiveStatus, Animal(cow).ExpectedBirthDate));
        Assert.Contains(Service.Board().Tasks, t => t.AnimalId == cow && t.Type == ReproductionTaskType.DryOff && t.DaysLeft == -7);
        Fails(Inseminations.Save(Form(cow)), "gebe görünüyor");
        Fails(Service.Delete(insemination), "en son üreme kaydı");

        var tube = Service.DryOffMedicines()[0];
        Assert.Contains("Kuru dönem", tube.Name);
        var stock = tube.Available;
        Ok(Service.DryOff(new DryOffForm { AnimalId = cow, VeterinarianId = Vet, Date = Today.AddDays(-1), StockItemId = tube.Id }));
        Assert.Equal(stock - 4, Get<IStockService>().List().Single(i => i.Id == tube.Id).Available);
        Assert.Equal(1, Db(uow => uow.Query<Treatment>().Count(t => t.AnimalId == cow && t.Diagnosis == "Kuru dönem tedavisi")));
        Assert.Equal(ReproductiveStatus.Dry, Animal(cow).ReproductiveStatus);
        Fails(Service.DryOff(new DryOffForm { AnimalId = cow, VeterinarianId = Vet, Date = Today }), "zaten kuruda");

        Fails(Service.Save(Event(cow, ReproductionEventType.Birth)), "Yavru sayısı");
        var birth = Ok(Service.Save(Event(cow, ReproductionEventType.Birth) with { OffspringCount = 2, BirthEase = BirthEase.Easy }));
        var after = (Cattle)Animal(cow);
        Assert.Equal((ReproductiveStatus.Postpartum, 1, (DateOnly?)null), (after.ReproductiveStatus, after.LactationNo, after.ExpectedBirthDate));
        Assert.Contains("beklenmesi önerilen", Ok(Inseminations.Preview(Form(cow))).Warnings.Single());

        Ok(Service.Delete(birth));
        var restored = (Cattle)Animal(cow);
        Assert.Equal((ReproductiveStatus.Dry, 0, Today.AddDays(53)), (restored.ReproductiveStatus, restored.LactationNo, restored.ExpectedBirthDate));
    }

    [Fact]
    public void Board_and_statistics_use_the_records()
    {
        var board = Service.Board();
        Assert.Contains(board.RepeatBreeders, r => r.Failures >= 3);
        Assert.Contains(board.Tasks, t => t.Type == ReproductionTaskType.Birth);
        var statistics = Service.Statistics(Today.AddYears(-1), Today);
        Assert.True(statistics.Overall.Total >= 6 && statistics.Overall.Pregnant >= 2);
        Assert.Equal(statistics.Overall.Total, statistics.Rows.Where(r => r.Group == "Boğa").Sum(r => r.Total));
        Assert.Contains(Service.List(Today.AddYears(-1), Today, "bozkır"), r => r.Outcome == "Tutmadı");

        // Tohumlaması kayıtlı olmayan gebelikte doğum tarihi elle girilir.
        var cow = NewCow();
        Fails(Service.Save(Event(cow, ReproductionEventType.PregnancyCheck, 0, PregnancyResult.Pregnant)), "beklenen doğum tarihini yazın");
        Ok(Service.Save(Event(cow, ReproductionEventType.PregnancyCheck, 0, PregnancyResult.Pregnant) with { ExpectedBirthDate = Today.AddDays(100) }));
        Fails(Service.Save(Event(NewCow(), ReproductionEventType.Birth) with { OffspringCount = 1, BirthEase = BirthEase.Easy }), "gebe ya da tohumlanmış görünmüyor");
    }

    [Fact]
    public void Protocol_steps_create_treatment_and_insemination_completes_the_last()
    {
        var cow = NewCow();
        var protocol = Protocols.Templates().Single(p => p.Name.StartsWith("Ovsynch")).Id;
        var run = Ok(Protocols.Start(protocol, cow, Vet, Today.AddDays(-10)));
        Fails(Protocols.Start(protocol, cow, Vet, Today), "süren bir protokol");
        List<ReproductionTask> Steps() => Service.Board().Tasks.Where(t => t.AnimalId == cow && t.Type == ReproductionTaskType.Protocol).ToList();
        Assert.Equal(4, Steps().Count);
        foreach (var step in Steps().Where(s => !s.IsInsemination)) Ok(Protocols.CompleteStep(step.ProtocolTaskId!.Value, Vet, step.Date));
        Assert.Equal(3, Db(uow => uow.Query<Treatment>().Count(t => t.AnimalId == cow && t.Diagnosis.StartsWith("Senkronizasyon"))));
        var last = Steps().Single();
        Fails(Protocols.CompleteStep(last.ProtocolTaskId!.Value, Vet, Today), "tohumlama kaydıyla");

        var insemination = Ok(Inseminations.Save(Form(cow)));
        Assert.Empty(Steps());
        Assert.Equal("Tamamlandı", Protocols.Runs().Single(r => r.Id == run).Status);
        Ok(Service.Delete(insemination));
        Assert.Single(Steps());
        Ok(Protocols.Stop(run));
        Assert.Empty(Steps());
    }

    [Fact]
    public void Protocol_templates_are_validated_and_replaced()
    {
        Fails(Protocols.SaveTemplate(new ProtocolForm { Name = "Boş" }), "En az bir adım");
        Fails(Protocols.SaveTemplate(new ProtocolForm { Name = "Dozsuz", Steps = [new() { StockItemId = Protocols.Medicines()[0].Id }] }), "ilaç ve doz");
        var form = new ProtocolForm { Name = "Deneme protokolü", Steps = [new() { Day = 9, IsInsemination = true }, new() { StockItemId = Protocols.Medicines()[0].Id, Dose = 2 }] };
        var id = Ok(Protocols.SaveTemplate(form));
        Assert.Equal([0, 9], Protocols.Templates().Single(p => p.Id == id).Form.Steps.Select(s => s.Day));
        Ok(Protocols.SaveTemplate(form with { Id = id, Steps = [new() { Day = 3, IsInsemination = true }] }));
        Assert.Equal("3. gün Sabit zamanlı tohumlama", Protocols.Templates().Single(p => p.Id == id).Steps);
        Ok(Protocols.DeleteTemplate(id));
        LoginAs(Role.Veterinarian);
        Fails(Protocols.SaveTemplate(form), "yetkiniz yok");
    }

    [Fact]
    public void Bulls_and_tanks_are_managed()
    {
        var id = Ok(Semen.SaveBull(new BullForm { Name = "Yıldırım", RegistryNo = " yld-9 ", StrawPrice = 400 }));
        Fails(Semen.SaveBull(new BullForm { Name = "Başka", RegistryNo = "YLD-9" }), "başka bir boğada");
        Assert.Equal((400m, 0), Semen.Overview().Bulls.Where(b => b.Id == id).Select(b => (b.StrawPrice, b.Straws)).Single());
        Assert.Contains(Get<IStockService>().List(), i => i.Name == "Sperma – Yıldırım (YLD-9)");
        Ok(Semen.DeleteBull(id));
        Fails(Semen.DeleteBull(Semen.Overview().Bulls.Single(b => b.Name == "Bozkır").Id), "sperma girişi var");

        var tank = Ok(Semen.SaveTank(new TankForm(null, "Deneme tankı", null, 4, Today.AddDays(-100))));
        Assert.Equal("Dolum gecikti", Semen.Overview().Tanks.Single(t => t.Id == tank).Status);
        Fails(Semen.RecordFill(tank, Today.AddDays(-120)), "daha eski");
        Ok(Semen.RecordFill(tank, Today));
        Assert.Equal(("Yeterli", 90), Semen.Overview().Tanks.Where(t => t.Id == tank).Select(t => (t.Status, t.DaysLeft)).Single());
        Ok(Semen.DeleteTank(tank));
        Fails(Semen.DeleteTank(Semen.Overview().Tanks.Single(t => t.Name == "Azot tankı 1").Id), "payet partisi");
        var inseminator = Ok(Semen.SaveInseminator(new InseminatorForm(null, "Deneme Tohumlayıcı", null, "05321112233")));
        Ok(Semen.DeleteInseminator(inseminator));
    }

    [Fact]
    public void Milk_is_entered_per_farm_and_drop_is_reported()
    {
        var milk = Get<IMilkService>();
        var cow = NewCow();
        MilkEntryRow Row(DateOnly date, MilkingSession? session, decimal? litres)
        {
            var row = milk.EntryList(Farm.Id, date, session).Single(r => r.AnimalId == cow);
            row.Litres = litres;
            return row;
        }

        Result Enter(int daysAgo, decimal? litres, MilkingSession? session = null) =>
            milk.Save(new MilkEntryForm(Farm.Id, Today.AddDays(-daysAgo), session, [Row(Today.AddDays(-daysAgo), session, litres)]));

        for (var day = 13; day >= 1; day--) Ok(Enter(day, day >= 7 ? 30.04m : 20));
        Fails(Enter(1, 10, MilkingSession.Morning), "günlük toplamı girilmiş");
        Ok(Enter(0, 12, MilkingSession.Morning));
        Ok(Enter(0, 9, MilkingSession.Evening));
        Fails(Enter(0, 20), "sabah/akşam ölçümü girilmiş");
        Fails(Enter(2, 81), "80 arasında");
        Fails(Enter(2, null), "En az bir ineğin");
        Fails(milk.Save(new MilkEntryForm(Farm.Id, Today.AddDays(1), null, [])), "İleri tarihli");

        var drop = milk.Drops().Single(d => d.AnimalId == cow);
        Assert.Equal((30m, 20.1m, 33m), (drop.PreviousAverage, drop.LastAverage, drop.DropPercent));
        var curve = milk.LactationCurve(cow).Days;
        Assert.Equal((14, 30m, 21m), (curve.Count, curve[0].Litres, curve[^1].Litres));
        Ok(Enter(1, 25));
        Assert.Equal(25, milk.LactationCurve(cow).Days[^2].Litres);
        Assert.Contains(milk.Farms(), f => f.Id == Farm.Id);
    }
}
