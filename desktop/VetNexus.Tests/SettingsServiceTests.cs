using VetNexus.Business.Settings;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class SettingsServiceTests(TestDatabase database) : ServiceTest(database)
{
    private SettingsForm Group(string name) => Get<ISettingsService>().Groups().Single(g => g.Group == name);

    [Fact]
    public void Every_setting_is_within_its_own_range()
    {
        var groups = Get<ISettingsService>().Groups();
        Assert.Equal(10, groups.Count);
        Assert.All(groups.SelectMany(g => g.Fields), f => Assert.InRange(f.Value, f.Min, f.Max));
        Assert.All(groups, g => Assert.Equal(g.Fields.Count, g.Fields.Select(f => f.Key).Distinct().Count()));
        Assert.Equal("08:30", Group("Saha planı").Fields.Single(f => f.IsTime).ValueText);
    }

    [Fact]
    public void Settings_are_saved_with_rules()
    {
        var service = Get<ISettingsService>();
        var form = Group("Tohumlama ve azot tankı");
        Fails(service.Save(form.Group, new Dictionary<string, decimal> { ["Recheck"] = 99 }, form.RowVersion), "arasında olmalıdır");
        Fails(service.Save(form.Group, new Dictionary<string, decimal> { ["WindowMin"] = 30, ["WindowMax"] = 20 }, form.RowVersion), "başlangıcından");
        Assert.Equal(form.Fields, Group(form.Group).Fields);
        Ok(service.Save(form.Group, new Dictionary<string, decimal> { ["Recheck"] = 20 }, form.RowVersion));
        var saved = Group(form.Group);
        Assert.Equal(20, saved.Fields.Single(f => f.Key == "Recheck").Value);
        Fails(service.Save(form.Group, new Dictionary<string, decimal> { ["Recheck"] = 21 }, form.RowVersion), "değiştir");
        Ok(service.Save(form.Group, new Dictionary<string, decimal> { ["Recheck"] = 21 }, saved.RowVersion));

        LoginAs(Role.Veterinarian);
        Fails(service.Save(form.Group, new Dictionary<string, decimal>(), null), "yetki");
    }

    [Fact]
    public void Breeds_in_use_are_protected()
    {
        var service = Get<IDefinitionService>();
        var used = service.Breeds().First(b => b.AnimalCount > 0);
        Fails(service.DeleteBreed(used.Id!.Value), "kullanılıyor");
        Fails(service.SaveBreed(new BreedForm { Kind = used.Kind, Name = used.Name }), "zaten kayıtlı");
        Ok(service.SaveBreed(new BreedForm { Kind = AnimalKind.Goat, Name = "Deneme Keçisi", IsLocal = true }));
        var added = service.Breeds().Single(b => b.Name == "Deneme Keçisi");
        Ok(service.SaveBreed(added with { CautionNote = "Not" }));
        Assert.Equal("Not", service.Breeds().Single(b => b.Id == added.Id).CautionNote);
        Ok(service.DeleteBreed(added.Id!.Value));
    }

    [Fact]
    public void Deleted_species_can_be_reopened()
    {
        var service = Get<IDefinitionService>();
        var form = new SpeciesForm { Name = "Deneme Gekosu", Class = ExoticClass.Reptile, Tracking = ExoticTracking.Molting | ExoticTracking.DentalCheck };
        Ok(service.SaveSpecies(form));
        var added = service.Species().Single(s => s.Name == form.Name);
        Assert.Equal("Deri değiştirme, Diş kontrolü", added.TrackingText);
        Fails(service.SaveSpecies(form), "zaten kayıtlı");
        Ok(service.DeleteSpecies(added.Id!.Value));
        Assert.DoesNotContain(service.Species(), s => s.Id == added.Id);
        Ok(service.SaveSpecies(form with { IsCitesListed = true }));
        Assert.True(service.Species().Single(s => s.Id == added.Id).IsCitesListed);
        Ok(service.DeleteSpecies(added.Id!.Value));
        var used = Db(uow => uow.Query<ExoticAnimal>().First().SpeciesId);
        Fails(service.DeleteSpecies(used), "kayıtlı hayvan");
    }

    [Fact]
    public void Feasts_antibiotics_and_consents_are_edited()
    {
        var service = Get<IDefinitionService>();
        Ok(service.SaveFeast(new DateOnly(2090, 1, 5)));
        Ok(service.SaveFeast(new DateOnly(2090, 1, 6)));
        var feast = service.Feasts().Single(f => f.Year == 2090);
        Assert.Equal(new DateOnly(2090, 1, 6), feast.FirstDay);
        Ok(service.DeleteFeast(feast.Id));
        Fails(service.SaveFeast(new DateOnly(1990, 1, 1)), "arasında");

        Ok(service.AddCriticalAntibiotic("Denemisin"));
        Fails(service.AddCriticalAntibiotic("DENEMİSİN"), "zaten var");
        Ok(service.DeleteCriticalAntibiotic(service.CriticalAntibiotics().Single(a => a.Text == "Denemisin").Id));

        var consent = service.ConsentTemplates()[0];
        Fails(service.SaveConsentTemplate(consent.Id, " ", consent.RowVersion), "zorunludur");
        Ok(service.SaveConsentTemplate(consent.Id, consent.Text, consent.RowVersion));
    }

    [Fact]
    public void Lab_parameters_and_ranges_are_edited()
    {
        var service = Get<ILabDefinitionService>();
        Ok(service.AddPanel("Deneme Paneli"));
        Fails(service.AddPanel("Deneme Paneli"), "zaten var");
        var panel = service.Panels().Single(p => p.Text == "Deneme Paneli").Id;
        var form = new LabParameterForm { PanelId = panel, Code = "dnm", Name = "Deneme", Unit = "g/L" };
        Ok(service.SaveParameter(form));
        Fails(service.SaveParameter(form), "zaten var");
        var parameter = Assert.Single(service.Parameters(panel));
        Assert.Equal("DNM", parameter.Code);
        var range = new LabRangeForm { ParameterId = parameter.Id!.Value, Kind = AnimalKind.Dog, Low = 5, High = 10, CriticalHigh = 15 };
        Fails(service.SaveRange(range with { High = 4, CriticalHigh = null }), "küçük olamaz");
        Fails(service.SaveRange(range with { CriticalHigh = 9 }), "Kritik üst");
        Ok(service.SaveRange(range));
        Fails(service.SaveRange(range), "zaten var");
        var saved = Assert.Single(service.Parameters(panel)[0].Ranges);
        Ok(service.SaveRange(saved with { High = 11 }));
        Ok(service.DeleteRange(saved.Id!.Value));
        Ok(service.DeleteParameter(parameter.Id.Value));
        Assert.Empty(service.Parameters(panel));
    }
}
