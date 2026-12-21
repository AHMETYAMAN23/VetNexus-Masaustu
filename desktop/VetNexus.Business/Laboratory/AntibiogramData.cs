namespace VetNexus.Business.Laboratory;

internal sealed record LocatedAntibiogram(TestResult Test, string? District)
{
    public IEnumerable<Isolate> Isolates => Test.Susceptibilities.Select(s => new Isolate(Test.Pathogen!, s.Antibiotic, s.Result));
}

/// <summary>Direnç tablosu ile tedavi uyarısının ortak veri kaynağı. Kayıttan çıkmış hayvanların sonuçları da sayılır.</summary>
internal static class AntibiogramData
{
    /// <summary>İşletmenin ilçesi; işletmesi olmayan hayvanda sahibinin adresindeki "… İlçe/İl" bölümü.</summary>
    public static string? District(RegisteredAnimal animal)
    {
        if (animal.Farm is { } farm) return farm.District;
        var address = animal.OwnerCustomer?.Address ?? "";
        var slash = address.LastIndexOf('/');
        return slash < 1 ? null : address[..slash].Split(',', ' ').Last().Trim() is { Length: > 0 } district ? district : null;
    }

    public static List<LocatedAntibiogram> Load(IUnitOfWork uow, DateOnly from, DateOnly to)
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return uow.Query<TestResult>().AsNoTracking().Include(t => t.Susceptibilities).Include(t => t.Animal.Farm).Include(t => t.Animal.OwnerCustomer).Include(t => t.Veterinarian)
            .Where(t => t.Type == TestType.Antibiogram && t.Pathogen != null && t.Date >= start && t.Date < end).ToList()
            .Select(t => new LocatedAntibiogram(t, District(t.Animal))).ToList();
    }

    /// <summary>Hayvanın ilçesinde, tanının olası etkenleri bu antibiyotiğe dirençliyse engellemeyen uyarılar.</summary>
    public static IEnumerable<string> Warnings(IUnitOfWork uow, RegisteredAnimal animal, StockItem item, string? diagnosis, DateOnly today)
    {
        if (!item.IsAntibiotic || string.IsNullOrWhiteSpace(item.ActiveIngredient) || District(animal) is not { } district) return [];
        var pathogens = AntibioticCatalog.LikelyPathogens(diagnosis);
        var isolates = Load(uow, today.AddMonths(-ResistanceRules.WarningMonths), today).Where(a => string.Equals(a.District, district, StringComparison.OrdinalIgnoreCase))
            .Where(a => pathogens is null || pathogens.Contains(a.Test.Pathogen!)).SelectMany(a => a.Isolates).Where(i => AntibioticCatalog.IsSame(item.ActiveIngredient, i.Antibiotic));
        return ResistanceRules.Cells(isolates).Where(ResistanceRules.NeedsWarning).OrderByDescending(c => c.Percent)
            .Select(c => $"{district} ilçesinde {c.Pathogen} izolatlarında {c.Antibiotic} direnci %{c.Percent} (son {ResistanceRules.WarningMonths} ayda {c.Total} izolat). Antibiyogram önerilir.");
    }
}
