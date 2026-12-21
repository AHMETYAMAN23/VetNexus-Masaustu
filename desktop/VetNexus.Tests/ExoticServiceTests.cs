using VetNexus.Business.Animals;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class ExoticServiceTests(TestDatabase database) : ServiceTest(database)
{
    private Guid Vet => Db(uow => uow.Query<Veterinarian>().First().Id);
    private ExoticRow Row(ExoticClass kind) => Get<IExoticService>().List().First(r => r.Class == kind);

    [Fact]
    public void Dose_uses_grams_and_warns_for_small_volume()
    {
        Assert.Equal(new DoseResult(400, 0.4m, 0.08m, true), ExoticRules.Dose(1, 400, 5, 0.1m));
        Assert.Equal(new DoseResult(2350, 23.5m, 0.235m, false), ExoticRules.Dose(10, 2350, 100, 0.1m));
        Fails(Get<IExoticService>().Dose(0, 1, 1), "Kilo");
        Assert.Equal(12.4m, ExoticRules.WeightLoss(452, 396, 10));
        Assert.Null(ExoticRules.WeightLoss(452, 430, 10));
        Assert.Null(ExoticRules.WeightLoss(396, 452, 0));
    }

    [Fact]
    public void Warnings_cover_cites_uvb_petvet_and_weight()
    {
        var today = new DateOnly(2026, 12, 21);
        var animal = new ExoticAnimal { Species = new ExoticSpecies { IsCitesListed = true, RequiresPetvet = true }, BirthDate = today.AddYears(-2) };
        var care = new CareCondition { HasUvbLamp = true, UvbChangedOn = today.AddDays(-181) };
        Assert.Equal(5, ExoticRules.Warnings(animal, care, [100, 80], new ExoticSettings(), today).Count);
        (animal.CitesDocumentNo, animal.IsPetvetRegistered, animal.MicrochipNo, care.UvbChangedOn) = ("A-1", true, "900000000000001", today.AddDays(-180));
        Assert.Empty(ExoticRules.Warnings(animal, care, [80, 100], new ExoticSettings(), today));
    }

    [Fact]
    public void Records_are_kept_by_class()
    {
        var service = Get<IExoticService>();
        var (reptile, bird) = (Row(ExoticClass.Reptile), Row(ExoticClass.Bird));
        Fails(service.SaveCare(new CareForm { AnimalId = reptile.Id, Date = Today }), "En az bir bakım bilgisi");
        Fails(service.SaveCare(new CareForm { AnimalId = reptile.Id, Date = Today, HotZone = 20, CoolZone = 30 }), "serin bölgeden");
        Ok(service.SaveCare(new CareForm { AnimalId = reptile.Id, Date = Today, HotZone = 36, CoolZone = 26, HasUvbLamp = true, UvbChangedOn = Today }));
        var care = service.Card(reptile.Id).Care[0];
        Assert.Equal((Today, "sıcak 36 °C · serin 26 °C"), (care.Date, care.Temperature));
        Assert.DoesNotContain("UVB", Row(ExoticClass.Reptile).Warning);
        Ok(service.DeleteRecord(ExoticRecordKind.Care, care.Id));
        Assert.Contains("UVB", Row(ExoticClass.Reptile).Warning);

        Fails(service.AddMolt(new MoltForm(bird.Id, Today, MoltResult.Complete, null)), "yalnız sürüngenlerde");
        Ok(service.AddMolt(new MoltForm(reptile.Id, Today, MoltResult.Complete, "Tam")));
        Assert.Equal("Tam", service.Card(reptile.Id).Molts[0].Note);

        var item = ExoticRules.CheckList(ExoticClass.Bird)[0];
        var form = new AssessmentForm { AnimalId = bird.Id, VeterinarianId = Vet, Date = Today, Passed = [item], Feather = "Düzgün", Dental = "yazılmaz" };
        Fails(service.SaveAssessment(form with { Failed = [item] }), "hem uygun");
        Fails(service.SaveAssessment(form with { Passed = ["Olmayan"] }), "olmayan madde");
        Ok(service.SaveAssessment(form));
        var saved = service.Card(bird.Id).Assessments[0];
        Assert.Equal((item, "Tüy: Düzgün"), (saved.Passed, saved.Conditions));
        Ok(service.DeleteRecord(ExoticRecordKind.Assessment, saved.Id));
    }

    [Fact]
    public void Gram_weight_reports_loss()
    {
        var service = Get<IExoticService>();
        var rabbit = Row(ExoticClass.SmallMammal);
        Ok(service.AddWeight(rabbit.Id, Today.AddDays(-1), 2300.5m, Vet));
        Assert.Equal(2300.5m, service.LastGrams(rabbit.Id));
        Assert.Contains("kayıp var", service.AddWeight(rabbit.Id, Today, 1900, Vet).Message);
        Assert.Contains("kilo kaybı", Row(ExoticClass.SmallMammal).Warning);
    }
}
