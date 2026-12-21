namespace VetNexus.Business.Laboratory;

/// <summary>Etken ve antibiyotik adları ile bunların ilaç kartındaki etken maddeyle eşleştirilmesi.</summary>
public static class AntibioticCatalog
{
    private static readonly char[] Separators = ['+', '/', ',', ';', '-'];

    public static readonly IReadOnlyList<string> Pathogens =
    [
        "Escherichia coli", "Staphylococcus aureus", "Streptococcus spp.", "Salmonella spp.", "Pasteurella spp.", "Mannheimia haemolytica", "Trueperella pyogenes", "Klebsiella spp."
    ];

    /// <summary>Standart antibiyogram paneli.</summary>
    public static readonly IReadOnlyList<string> Panel =
    [
        "Penisilin", "Amoksisilin-Klavulanat", "Sefaleksin", "Seftiofur", "Enrofloksasin", "Oksitetrasiklin", "Gentamisin", "Trimetoprim-Sülfametoksazol", "Florfenikol", "Kolistin"
    ];

    private static readonly (string[] Keywords, string[] Pathogens)[] ByDiagnosis =
    [
        (["mastit"], ["Staphylococcus aureus", "Streptococcus spp.", "Escherichia coli", "Klebsiella spp."]),
        (["ishal", "enterit", "dizanteri", "salmonel"], ["Escherichia coli", "Salmonella spp."]),
        (["pnomoni", "pnemoni", "pastorel"], ["Pasteurella spp.", "Mannheimia haemolytica"]),
        (["solunum", "crd", "kolibasil"], ["Escherichia coli", "Pasteurella spp."]),
        (["metrit", "piyometra", "apse"], ["Escherichia coli", "Trueperella pyogenes"]),
    ];

    /// <summary>Tanının olası etkenleri; tanı tanınmazsa boş döner ve bütün etkenlere bakılır.</summary>
    public static HashSet<string>? LikelyPathogens(string? diagnosis)
    {
        var key = diagnosis.ToSearchKey();
        var pathogens = ByDiagnosis.Where(d => d.Keywords.Any(key.Contains)).SelectMany(d => d.Pathogens).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return pathogens.Count == 0 ? null : pathogens;
    }

    private static List<string> Parts(string? text) =>
        (text ?? "").Split(Separators, StringSplitOptions.RemoveEmptyEntries).Select(p => p.ToSearchKey().Replace(" ", "")).Where(p => p.Length >= 4).ToList();

    /// <summary>"Benzilpenisilin + Dihidrostreptomisin" ile "Penisilin" gibi birbirini içeren adlar eşleşir.</summary>
    public static bool IsSame(string? activeIngredient, string antibiotic)
    {
        var names = Parts(antibiotic);
        return Parts(activeIngredient).Any(s => names.Any(n => s.Contains(n) || n.Contains(s)));
    }

    public static bool IsCritical(StockItem item, IEnumerable<string> criticalNames) =>
        criticalNames.Any(n => IsSame(item.ActiveIngredient, n) || IsSame(item.AntibioticClass, n));
}
