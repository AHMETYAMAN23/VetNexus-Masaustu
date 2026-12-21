namespace VetNexus.Business.Laboratory;

/// <summary>Bir etkende bir antibiyotiğin test sonucu.</summary>
public sealed record Isolate(string Pathogen, string Antibiotic, SusceptibilityResult Result);

/// <summary>Etken–antibiyotik çiftinin direnç oranı. "Orta" sonuç dirençli sayılmaz.</summary>
public sealed record ResistanceCell(string Pathogen, string Antibiotic, int Total, int Resistant, int Intermediate)
{
    public int Susceptible => Total - Resistant - Intermediate;
    public int Percent => ResistanceRules.Percent(Resistant, Total);

    /// <summary>Az izolatla oran gösterilmez.</summary>
    public bool IsReliable => Total >= ResistanceRules.MinIsolatesForTable;
}

/// <summary>İşletmenin akılcı antibiyotik skoru: A en iyi, E en kötü.</summary>
/// <param name="Reasons">Her ölçütün değeri, hedefi ve aldığı ceza puanı.</param>
public sealed record StewardshipScore(string Grade, int Points, decimal MonthlyPer100, decimal CriticalPercent, decimal UntestedPercent, IReadOnlyList<string> Reasons);

/// <summary>Direnç oranı, tedavi uyarısı ve akılcı antibiyotik skoru; veritabanından bağımsızdır.</summary>
public static class ResistanceRules
{
    public const int WarningPercent = 50, MinIsolatesForWarning = 5, WarningMonths = 12;
    public const int MinIsolatesForTable = 3, TableMonths = 6, ScoreMonths = 6;

    /// <summary>Tedaviden en çok bu kadar gün önce yapılan antibiyogram "teste dayalı tedavi" sayılır.</summary>
    public const int AntibiogramValidDays = 30;

    private static readonly decimal[] UsageLimits = [2, 5, 10, 20], CriticalLimits = [10, 20, 35, 50], UntestedLimits = [25, 50, 75, 90];

    public static int Percent(int part, int total) => total == 0 ? 0 : (int)Math.Round(100m * part / total, MidpointRounding.AwayFromZero);

    public static List<ResistanceCell> Cells(IEnumerable<Isolate> isolates) => isolates.GroupBy(i => (i.Pathogen, i.Antibiotic))
        .Select(g => new ResistanceCell(g.Key.Pathogen, g.Key.Antibiotic, g.Count(), g.Count(i => i.Result == SusceptibilityResult.Resistant),
            g.Count(i => i.Result == SusceptibilityResult.Intermediate))).ToList();

    public static bool NeedsWarning(ResistanceCell cell) => cell.Total >= MinIsolatesForWarning && 100m * cell.Resistant / cell.Total > WarningPercent;

    /// <summary>Duyarlılığı en yüksek antibiyotikler; yalnız yeterli izolatı olanlar.</summary>
    public static IEnumerable<ResistanceCell> MostEffective(IEnumerable<ResistanceCell> cells, int count = 3) => cells.Where(c => c.IsReliable && c.Susceptible > 0)
        .OrderByDescending(c => 1m * c.Susceptible / c.Total).ThenBy(c => c.Percent).ThenByDescending(c => c.Total).ThenBy(c => c.Antibiotic).Take(count);

    /// <summary>Üç ölçütün her biri 0–4 ceza puanı alır: kullanım sıklığı, kritik antibiyotik oranı, antibiyogramsız tedavi oranı.</summary>
    public static StewardshipScore Score(int animals, int treatments, int critical, int untested)
    {
        if (treatments == 0) return new StewardshipScore("A", 0, 0, 0, 0, [$"Son {ScoreMonths} ayda antibiyotik tedavisi yok."]);
        var monthly = Math.Round(100m * treatments / Math.Max(1, animals) / ScoreMonths, 1, MidpointRounding.AwayFromZero);
        var (criticalPercent, untestedPercent) = (Percent(critical, treatments), Percent(untested, treatments));
        static int Penalty(decimal value, decimal[] limits) => limits.Count(l => value > l);
        static string Text(int points) => points == 0 ? "iyi" : $"+{points} puan";
        var (p1, p2, p3) = (Penalty(monthly, UsageLimits), Penalty(criticalPercent, CriticalLimits), Penalty(untestedPercent, UntestedLimits));
        var grade = (p1 + p2 + p3) switch { <= 2 => "A", <= 4 => "B", <= 6 => "C", <= 9 => "D", _ => "E" };
        return new StewardshipScore(grade, p1 + p2 + p3, monthly, criticalPercent, untestedPercent,
        [
            $"Kullanım: 100 hayvan başına ayda {monthly.ToAmount()} antibiyotik tedavisi ({treatments} tedavi, {animals} hayvan; hedef en çok {UsageLimits[0]}) — {Text(p1)}",
            $"Kritik antibiyotik oranı %{criticalPercent} ({critical}/{treatments}; hedef en çok %{CriticalLimits[0]}) — {Text(p2)}",
            $"Antibiyogram yapılmadan başlanan tedavi oranı %{untestedPercent} ({untested}/{treatments}; hedef en çok %{UntestedLimits[0]}) — {Text(p3)}"
        ]);
    }
}
