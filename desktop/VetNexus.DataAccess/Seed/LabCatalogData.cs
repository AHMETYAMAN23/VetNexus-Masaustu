namespace VetNexus.DataAccess.Seed;

/// <summary>Laboratuvar panelleri ve türe göre referans aralıkları (web uygulamasındaki örnek değerler).</summary>
internal static class LabCatalogData
{
    private const string Source = "Demo: literatür örnek değeri (Merck Veterinary Manual, Kaneko)";

    private const AnimalKind Kd = AnimalKind.Cat, Kp = AnimalKind.Dog, Sg = AnimalKind.Cattle, Ky = AnimalKind.Sheep,
        Kc = AnimalKind.Goat, At = AnimalKind.Horse;

    private sealed record R(AnimalKind Kind, decimal Low, decimal High, decimal? CriticalLow = null,
        decimal? CriticalHigh = null, LabAgeGroup? Age = null);

    private sealed record P(string Code, string Name, string Unit, int Decimals, string? Synonyms, R[] Ranges);

    private static readonly (string Name, PanelType Type, P[] Parameters)[] Definitions =
    [
        ("Hemogram", PanelType.Hemogram,
        [
            new("WBC", "Lökosit (WBC)", "10^9/L", 1, "Lökosit, Beyaz kan hücresi, WBC",
                [new(Kd, 5.5m, 19.5m, 2m, 50m), new(Kp, 6m, 17m, 2m, 50m), new(Sg, 4m, 12m, 1.5m, 30m), new(Ky, 4m, 12m), new(Kc, 4m, 13m), new(At, 5.5m, 12.5m)]),
            new("RBC", "Eritrosit (RBC)", "10^12/L", 2, "Eritrosit, Alyuvar, RBC",
                [new(Kd, 5m, 10m), new(Kp, 5.5m, 8.5m), new(Sg, 5m, 10m), new(Ky, 9m, 15m), new(Kc, 8m, 18m), new(At, 6.8m, 12.9m)]),
            new("HGB", "Hemoglobin", "g/dL", 1, "Hb, HGB",
                [new(Kd, 8m, 15m, 5m), new(Kp, 12m, 18m, 7m), new(Sg, 8m, 15m, 5m), new(Ky, 9m, 15m), new(Kc, 8m, 12m), new(At, 11m, 19m)]),
            new("HCT", "Hematokrit", "%", 1, "Hct, PCV, Htc",
                [new(Kd, 24m, 45m, 15m, 60m), new(Kp, 37m, 55m, 20m, 65m), new(Sg, 24m, 46m, 15m), new(Ky, 27m, 45m), new(Kc, 22m, 38m), new(At, 32m, 53m)]),
            new("MCV", "Ortalama eritrosit hacmi (MCV)", "fL", 1, "MCV",
                [new(Kd, 39m, 55m), new(Kp, 60m, 77m), new(Sg, 40m, 60m), new(Ky, 28m, 40m), new(Kc, 16m, 25m), new(At, 37m, 58m)]),
            new("PLT", "Trombosit", "10^9/L", 0, "Platelet, PLT, Trombosit sayısı",
                [new(Kd, 300m, 800m, 50m), new(Kp, 200m, 500m, 50m), new(Sg, 100m, 800m), new(Ky, 250m, 750m), new(Kc, 300m, 600m), new(At, 100m, 350m)]),
        ]),
        ("Biyokimya", PanelType.Biochemistry,
        [
            new("BUN", "Üre azotu (BUN)", "mg/dL", 1, "Kan üre azotu, Üre azotu, BUN",
                [new(Kd, 16m, 36m, null, 100m), new(Kp, 7m, 27m, null, 100m), new(Sg, 6m, 27m), new(Ky, 8m, 20m), new(Kc, 10m, 28m), new(At, 10m, 24m)]),
            new("CREA", "Kreatinin", "mg/dL", 2, "Krea, Creatinine, CREA",
                [new(Kd, 0.8m, 1.8m, null, 5m), new(Kp, 0.5m, 1.5m, null, 5m), new(Sg, 1.0m, 2.0m), new(Ky, 1.2m, 1.9m), new(Kc, 1.0m, 1.8m), new(At, 1.2m, 1.9m)]),
            new("ALT", "ALT (SGPT)", "U/L", 0, "SGPT, Alanin aminotransferaz, GPT",
                [new(Kd, 12m, 130m), new(Kp, 10m, 125m), new(Sg, 11m, 40m), new(Ky, 15m, 44m), new(Kc, 6m, 19m), new(At, 3m, 23m)]),
            new("AST", "AST (SGOT)", "U/L", 0, "SGOT, Aspartat aminotransferaz, GOT",
                [new(Kd, 0m, 48m), new(Kp, 0m, 50m), new(Sg, 78m, 132m), new(Ky, 60m, 280m), new(Kc, 167m, 513m), new(At, 226m, 366m)]),
            new("GLU", "Glukoz", "mg/dL", 0, "Glikoz, Kan şekeri, GLU",
                [new(Kd, 74m, 159m, 40m, 500m), new(Kp, 70m, 143m, 40m, 500m), new(Sg, 45m, 75m, 20m), new(Ky, 50m, 80m), new(Kc, 50m, 75m), new(At, 75m, 115m)]),
            new("TP", "Total protein", "g/dL", 1, "Toplam protein, Protein, TP",
                [new(Kd, 5.7m, 8.9m), new(Kp, 5.2m, 8.2m), new(Sg, 6.7m, 7.5m), new(Ky, 6.0m, 7.9m), new(Kc, 6.4m, 7.0m), new(At, 5.2m, 7.9m)]),
            new("ALB", "Albümin", "g/dL", 1, "ALB, Albumin",
                [new(Kd, 2.2m, 4.0m), new(Kp, 2.3m, 4.0m), new(Sg, 3.0m, 3.6m), new(Ky, 2.4m, 3.0m), new(Kc, 2.7m, 3.9m), new(At, 2.6m, 3.7m)]),
            new("CA", "Kalsiyum", "mmol/L", 2, "Ca, Total kalsiyum, Kalsiyum (total)",
                [new(Kd, 1.95m, 2.83m, 1.5m, 3.5m), new(Kp, 1.98m, 3.0m, 1.5m, 3.5m), new(Sg, 2.0m, 2.6m, 1.4m), new(Ky, 2.1m, 2.8m, 1.4m), new(Kc, 2.2m, 2.9m, 1.4m), new(At, 2.8m, 3.4m)]),
            new("PHOS", "Fosfor", "mg/dL", 1, "İnorganik fosfor, Fosfat, PHOS",
                [new(Kd, 3.1m, 7.5m), new(Kd, 4.5m, 8.1m, Age: LabAgeGroup.Young), new(Kp, 2.5m, 6.8m), new(Kp, 4.5m, 9.0m, Age: LabAgeGroup.Young),
                    new(Sg, 5.6m, 6.5m), new(Ky, 5.0m, 7.3m), new(Kc, 4.2m, 9.1m), new(At, 3.1m, 5.6m)]),
            new("BHB", "Beta-hidroksibutirat (BHB)", "mmol/L", 2, "BHBA, β-hidroksibutirat, Beta hidroksi butirat, BHB",
                [new(Sg, 0m, 1.0m, null, 3.0m), new(Ky, 0m, 0.8m, null, 3.0m), new(Kc, 0m, 0.8m, null, 3.0m)]),
        ]),
        ("Kan gazı ve elektrolitler", PanelType.BloodGasElectrolyte,
        [
            new("PH", "pH", "", 2, "pH",
                [new(Kd, 7.24m, 7.40m, 7.10m, 7.60m), new(Kp, 7.32m, 7.44m, 7.10m, 7.60m), new(Sg, 7.35m, 7.50m, 7.10m, 7.65m), new(Ky, 7.32m, 7.54m), new(Kc, 7.30m, 7.48m), new(At, 7.32m, 7.44m)]),
            new("PCO2", "pCO2", "mmHg", 1, "pCO2, Karbondioksit basıncı, PvCO2",
                [new(Kd, 33m, 51m), new(Kp, 33m, 50m), new(Sg, 35m, 44m), new(Ky, 37m, 46m), new(Kc, 37m, 46m), new(At, 38m, 46m)]),
            new("HCO3", "Bikarbonat (HCO3)", "mmol/L", 1, "HCO3-, Bikarbonat, HCO3",
                [new(Kd, 16m, 24m, 10m), new(Kp, 18m, 26m, 10m), new(Sg, 20m, 30m, 10m), new(Ky, 20m, 25m), new(Kc, 20m, 28m), new(At, 24m, 30m)]),
            new("BE", "Baz fazlası (BE)", "mmol/L", 1, "Base excess, BE",
                [new(Kd, -5m, 2m), new(Kp, -4m, 4m), new(Sg, -2m, 4m), new(Ky, -3m, 3m), new(Kc, -3m, 3m), new(At, -3m, 3m)]),
            new("NA", "Sodyum", "mmol/L", 0, "Na, Na+",
                [new(Kd, 145m, 158m, 130m, 170m), new(Kp, 140m, 155m, 125m, 165m), new(Sg, 132m, 152m), new(Ky, 139m, 152m), new(Kc, 142m, 155m), new(At, 132m, 146m)]),
            new("K", "Potasyum", "mmol/L", 1, "K, K+",
                [new(Kd, 3.4m, 5.6m, 2.5m, 7.0m), new(Kp, 3.5m, 5.8m, 2.5m, 7.0m), new(Sg, 3.9m, 5.8m, 2.5m, 7.5m), new(Ky, 3.9m, 5.4m), new(Kc, 3.5m, 6.7m), new(At, 2.4m, 4.7m)]),
            new("CL", "Klorür", "mmol/L", 0, "Cl, Cl-, Klor",
                [new(Kd, 107m, 129m), new(Kp, 102m, 120m), new(Sg, 97m, 111m), new(Ky, 95m, 103m), new(Kc, 99m, 110m), new(At, 99m, 109m)]),
            new("AG", "Anyon açığı", "mmol/L", 1, "Anion gap, AG, Anyon açığı",
                [new(Kd, 13m, 27m), new(Kp, 12m, 24m), new(Sg, 14m, 20m), new(Ky, 12m, 24m), new(Kc, 12m, 24m), new(At, 6m, 15m)]),
            new("LAC", "Laktat", "mmol/L", 1, "Laktik asit, Lactate, LAC",
                [new(Kd, 0.5m, 2.5m, null, 6m), new(Kp, 0.5m, 2.5m, null, 7m), new(Sg, 0.5m, 2.2m), new(At, 0.5m, 2.0m)]),
        ]),
        ("Serbest panel", PanelType.Custom, []),
    ];

    public static List<LabPanel> Panels() => Definitions.Select((d, i) => new LabPanel
    {
        Name = d.Name, Type = d.Type, SortOrder = i + 1,
        Parameters = d.Parameters.Select((p, j) => new LabParameter
        {
            Code = p.Code, Name = p.Name, Unit = p.Unit, Decimals = p.Decimals, Synonyms = p.Synonyms, SortOrder = j + 1,
            ReferenceRanges = p.Ranges.Select(r => new LabReferenceRange
            {
                Kind = r.Kind, AgeGroup = r.Age, Low = r.Low, High = r.High,
                CriticalLow = r.CriticalLow, CriticalHigh = r.CriticalHigh, Source = Source
            }).ToList()
        }).ToList()
    }).ToList();
}
