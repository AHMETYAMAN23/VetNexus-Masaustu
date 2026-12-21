using System.Text;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.Business.Laboratory;
using Microsoft.EntityFrameworkCore;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class LaboratoryRuleTests
{
    private static IEnumerable<Isolate> Isolates(string pathogen, string antibiotic, string results) => results.Select(r => new Isolate(pathogen, antibiotic,
        r switch { 'R' => SusceptibilityResult.Resistant, 'I' => SusceptibilityResult.Intermediate, _ => SusceptibilityResult.Susceptible }));

    [Fact]
    public void Resistance_counts_only_resistant_isolates()
    {
        var cells = ResistanceRules.Cells([.. Isolates("X", "A", "RRRSI"), .. Isolates("X", "B", "RRSS"), .. Isolates("X", "C", "SS"), .. Isolates("X", "D", "SSSR")]);
        var a = cells.Single(c => c.Antibiotic == "A");
        Assert.Equal((60, 1, true), (a.Percent, a.Susceptible, ResistanceRules.NeedsWarning(a)));
        Assert.False(ResistanceRules.NeedsWarning(cells.Single(c => c.Antibiotic == "B")));
        Assert.Equal(["D", "B", "A"], ResistanceRules.MostEffective(cells).Select(c => c.Antibiotic));
    }

    [Fact]
    public void Score_has_three_criteria()
    {
        Assert.Equal("A", ResistanceRules.Score(10, 0, 0, 0).Grade);
        var good = ResistanceRules.Score(100, 12, 1, 3);
        Assert.Equal(("A", 0, 2m), (good.Grade, good.Points, good.MonthlyPer100));
        Assert.Equal(("E", 12), (ResistanceRules.Score(5, 10, 6, 10) is var bad ? bad.Grade : "", bad.Points));
    }

    [Theory]
    [InlineData("Benzilpenisilin + Dihidrostreptomisin", "Penisilin", true)]
    [InlineData("Amoksisilin", "Amoksisilin-Klavulanat", true)]
    [InlineData("Enrofloksasin", "Oksitetrasiklin", false)]
    [InlineData(null, "Penisilin", false)]
    public void Active_ingredient_matches_antibiotic(string? ingredient, string antibiotic, bool expected) => Assert.Equal(expected, AntibioticCatalog.IsSame(ingredient, antibiotic));

    [Fact]
    public void Diagnosis_gives_pathogens()
    {
        Assert.Contains("Pasteurella spp.", AntibioticCatalog.LikelyPathogens("Akut PNÖMONİ")!);
        Assert.Null(AntibioticCatalog.LikelyPathogens("Topallık"));
    }

    [Fact]
    public void Flags_and_scale()
    {
        var range = new LabReferenceRange { Low = 3.5m, High = 5.8m, CriticalLow = 2.5m, CriticalHigh = 7 };
        Assert.Equal([LabFlag.CriticalLow, LabFlag.Low, LabFlag.Normal, LabFlag.Normal, LabFlag.High, LabFlag.CriticalHigh],
            new[] { 2.5m, 3.4m, 3.5m, 5.8m, 6.9m, 7m }.Select(v => LabRules.Flag(v, range)));
        Assert.Equal(LabFlag.NoReference, LabRules.Flag(1, null));
        Assert.True(LabRules.IsScaleSuspicious(512, 3.5m, 5.8m));
        Assert.False(LabRules.IsScaleSuspicious(0, 3.5m, 5.8m));
        Assert.Equal(17, LabRules.AnionGap(140, 103, 20));
        Assert.Null(LabRules.AnionGap(140, null, 20));
    }

    [Theory]
    [InlineData("12,5", true, 12.5)]
    [InlineData("1.234,5", true, 1234.5)]
    [InlineData("12.5", true, 12.5)]
    [InlineData("1,234.5", false, 1234.5)]
    [InlineData("<0,1", true, 0.1)]
    public void Numbers_are_read(string raw, bool comma, double expected) => Assert.Equal((decimal)expected, CsvLabParser.ParseNumber(raw, comma));

    [Fact]
    public void Csv_keeps_quoted_separators_and_reports_unreadable_cells()
    {
        const string text = "\uFEFFSample;Patient;Date;WBC;HGB\r\n\r\nN-1;\"Boncuk; \"\"Can\"\"\";05.12.2026;12,5;----\r\n";
        Assert.Equal(';', CsvLabParser.GuessSeparator(text));
        var profile = new DeviceProfile
        {
            Separator = ";", UsesDecimalComma = true, SampleNoColumn = "sample", PatientColumn = "Patient", DateColumn = "Date",
            Mappings = [new DeviceColumnMapping { Column = "WBC", ParameterCode = "WBC" }, new DeviceColumnMapping { Column = "HGB", ParameterCode = "HGB" }]
        };
        var row = Assert.Single(CsvLabParser.Parse(text, profile));
        Assert.Equal(("N-1", "Boncuk; \"Can\"", new DateOnly(2026, 12, 5)), (row.SampleNo, row.Patient, row.Date));
        Assert.Equal(new LabInput("WBC", 12.5m), Assert.Single(row.Values));
        Assert.Equal("HGB=----", Assert.Single(row.Unreadable));
    }
}

public class LaboratoryServiceTests(TestDatabase database) : ServiceTest(database)
{
    private Guid Vet => Db(uow => uow.Query<Veterinarian>().First().Id);
    private RegisteredAnimal Dog => Db(uow => uow.Query<RegisteredAnimal>().First(a => a.Kind == AnimalKind.Dog && a.ExitedOn == null));
    private Guid Panel(string code) => Db(uow => uow.Query<LabParameter>().First(p => p.Code == code).PanelId);

    private LabResultForm Form(Guid animal, string panelCode, params (string Code, decimal Value)[] values) => new()
    {
        AnimalId = animal, VeterinarianId = Vet, PanelId = Panel(panelCode), SampleType = SampleType.Serum, CollectedAt = Today.ToDateTime(TimeOnly.MinValue),
        Values = values.Select(v => new LabInput(v.Code, v.Value)).ToList()
    };

    [Fact]
    public void Antibiogram_is_saved_and_listed()
    {
        var service = Get<IAntibiogramService>();
        Fails(service.Save(new AntibiogramForm { Date = Today.AddDays(1) }), "ileri bir tarih");
        var form = new AntibiogramForm
        {
            AnimalId = Dog.Id, VeterinarianId = Vet, Date = Today, SampleType = SampleType.Other, Pathogen = "Deneme etkeni",
            Results = [("Penisilin", SusceptibilityResult.Resistant), ("Gentamisin", SusceptibilityResult.Susceptible)]
        };
        Fails(service.Save(form with { Results = [.. form.Results, ("penisilin", SusceptibilityResult.Susceptible)] }), "iki kez");
        var id = Ok(service.Save(form));
        var table = service.Table(new AntibiogramFilter(Today, Today, Kind: AnimalKind.Dog));
        Assert.Equal(("Penisilin", "Gentamisin"), table.Tests.Where(t => t.Id == id).Select(t => (t.Resistant, t.Susceptible)).Single());
        Assert.False(table.Cells.First(c => c.Pathogen == "Deneme etkeni").IsReliable);
        Ok(service.Delete(id));
        Assert.DoesNotContain(service.Table(new AntibiogramFilter(Today, Today)).Tests, t => t.Id == id);
    }

    [Fact]
    public void Resistant_district_warns_on_treatment_and_scores_are_listed()
    {
        var table = Get<IAntibiogramService>().Table(new AntibiogramFilter(Today.AddYears(-1), Today));
        var cell = table.Cells.First(ResistanceRules.NeedsWarning);
        var district = table.Tests.First(t => t.Pathogen == cell.Pathogen).District;
        var (animal, item) = Db(uow => (uow.Query<RegisteredAnimal>().First(a => a.Farm!.District == district && a.Kind == AnimalKind.Cattle && a.ExitedOn == null),
            uow.Query<StockItem>().ToList().First(i => i.IsAntibiotic && AntibioticCatalog.IsSame(i.ActiveIngredient, cell.Antibiotic))));
        List<string> Warnings(string diagnosis) => Db(uow => AntibiogramData.Warnings(uow, uow.Query<RegisteredAnimal>().Include(a => a.Farm).First(a => a.Id == animal.Id), item, diagnosis, Today).ToList());
        Assert.Contains(Warnings("Topallık"), w => w.Contains(cell.Pathogen) && w.Contains("Antibiyogram önerilir"));
        Assert.DoesNotContain(Warnings("Pnömoni"), w => w.Contains(cell.Pathogen));

        var scores = Get<IAntibiogramService>().Scores();
        Assert.NotEmpty(scores);
        Assert.All(scores, s => Assert.InRange(s.Score.Points, 0, 12));
    }

    [Fact]
    public void Result_is_flagged_and_critical_is_acknowledged()
    {
        var service = Get<ILaboratoryService>();
        var animal = Dog.Id;
        Fails(service.Save(Form(animal, "K")), "En az bir parametre");
        Fails(service.Save(Form(animal, "K", ("K", 4), ("k", 5))), "iki kez");
        Fails(service.Save(Form(animal, "K", ("YOK", 4))), "tanımlı bir parametre değil");

        var form = Form(animal, "K", ("K", 7.5m), ("NA", 150), ("CL", 110), ("HCO3", 20));
        var preview = Ok(service.Preview(animal, form.PanelId!.Value, form.Values));
        Assert.Contains(preview.Warnings, w => w.StartsWith("Kritik değer"));
        Assert.Contains(preview.Values, v => v is { Code: "AG", IsCalculated: true });

        var id = Ok(service.Save(form));
        Assert.Contains(service.List(Today, Today, onlyUnseenCritical: true), r => r.Id == id);
        Ok(service.AcknowledgeCritical(id));
        Assert.DoesNotContain(service.List(Today, Today, onlyUnseenCritical: true), r => r.Id == id);
        Assert.Equal(7.5m, service.Trend(animal, "K").Points[^1].Value);
        Ok(service.Delete(id));
    }

    [Fact]
    public void Device_file_waits_for_approval()
    {
        var (service, import) = (Get<ILaboratoryService>(), Get<IDeviceImportService>());
        var animal = Dog;
        var sampleNo = Ok(service.CreateSample(new SampleForm(animal.Id, Vet, SampleType.Blood, null)));
        var content = Encoding.UTF8.GetBytes($"No;Hasta;Deneme WBC;Deneme HGB\n{sampleNo};;12,5;14,1\nN-YOK;;10,0;x\n");
        Fails(import.Import("a.csv", content), "uyan cihaz profili yok");

        var columns = Ok(import.ReadColumns(content));
        Assert.Equal((';', 4), (columns.Separator, columns.Columns.Count));
        var profile = new DeviceProfileForm { Name = "Deneme cihazı", SampleNoColumn = "No", PatientColumn = "Hasta", Mappings = [("Deneme WBC", "WBC"), ("Deneme HGB", "HGB")] };
        Fails(import.SaveProfile(profile with { Mappings = [("Deneme WBC", "YOK")] }), "Tanımsız parametre");
        var profileId = Ok(import.SaveProfile(profile));
        Ok(import.SaveProfile(profile with { Id = profileId, DeviceName = "Cihaz" }));
        Ok(import.Import(@"klasor\a.csv", content));
        Fails(import.Import("b.csv", content), "daha önce aktarıldı");

        var rows = import.Incoming().Where(r => r.Profile == "Deneme cihazı").ToList();
        var (matched, unmatched) = (rows.Single(r => r.SampleNo == sampleNo), rows.Single(r => r.SampleNo == "N-YOK"));
        Assert.Equal((animal.Id, MatchConfidence.Exact), (matched.AnimalId, matched.Confidence));
        Assert.Equal((null, MatchConfidence.None, "Deneme HGB=x"), (unmatched.AnimalId, unmatched.Confidence, unmatched.Unreadable));

        Assert.Equal(Panel("WBC"), import.SuggestPanel(matched.Id));
        var form = Form(animal.Id, "WBC") with { SampleNo = sampleNo, Values = matched.Parsed.Values };
        Ok(import.Approve(matched.Id, form));
        Fails(import.Approve(matched.Id, form), "zaten işlenmiş");
        Ok(import.Reject(unmatched.Id));
        var result = service.List(Today, Today, sampleNo).Single();
        Assert.Equal((LabSource.InHouseDevice, 2), (result.Source, result.Values.Count));
        Fails(service.Delete(result.Id), "silinemez");
        Assert.True(service.Samples().Single(s => s.SampleNo == sampleNo).HasResult);
        Ok(import.DeleteProfile(profileId));
    }

    [Fact]
    public void Watched_folder_is_scanned_once()
    {
        var import = Get<IDeviceImportService>();
        var folder = Directory.CreateTempSubdirectory("vetnexus-lab").FullName;
        try
        {
            Fails(import.SaveFolder(Path.Combine(folder, "yok"), null), "Klasör bulunamadı");
            var profileId = Ok(import.SaveProfile(new DeviceProfileForm { Name = "Klasör cihazı", Mappings = [("Klasor GLU", "GLU")] }));
            var folderId = Ok(import.SaveFolder(folder, profileId));
            Fails(import.DeleteProfile(profileId), "izlenen bir klasörde");
            var file = Path.Combine(folder, "sonuc.csv");
            File.WriteAllText(file, "Klasor GLU;Hasta\n95;Kimse\n");
            Ok(import.ScanFolders());
            Assert.False(File.Exists(file));
            Assert.True(File.Exists(Path.Combine(folder, "islenen", "sonuc.csv")));
            Assert.Single(import.Incoming(), r => r.Profile == "Klasör cihazı");
            Assert.Equal("Yeni dosya yok.", import.ScanFolders().Message);
            Ok(import.DeleteFolder(folderId));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Farmer_cannot_edit()
    {
        Get<Session>().Start(new SessionUser(Guid.NewGuid(), "ciftci", Role.Farmer, null, "Çiftçi"));
        Assert.False(Get<ILaboratoryService>().Save(new LabResultForm()).IsSuccess);
        Assert.False(Get<IDeviceImportService>().Import("a.csv", [1]).IsSuccess);
    }
}
