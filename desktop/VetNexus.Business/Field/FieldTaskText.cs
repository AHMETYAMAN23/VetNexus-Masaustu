namespace VetNexus.Business.Field;

/// <summary>Kayıtlı saha işinin metni. Kayıt "iş — hayvan" biçimindedir; basılı listede aynı iş bir kez yazılır.</summary>
internal static class FieldTaskText
{
    private const string Separator = " — ";

    public static string Describe(string label, string? animal) => animal is null ? label : label + Separator + animal;

    /// <returns>Ör. "Şap Aşısı (3): TR23-1, TR23-2, TR23-3".</returns>
    public static string Summarize(IEnumerable<string> descriptions) =>
        string.Join("\n", Group(descriptions).Select(g => g.Animals.Count == 0 ? g.Label : $"{g.Label} ({g.Animals.Count}): {string.Join(", ", g.Animals)}"));

    /// <returns>Ör. "Şap Aşısı (3), Kontrol ziyareti".</returns>
    public static string Counts(IEnumerable<string> descriptions) =>
        string.Join(", ", Group(descriptions).Select(g => g.Animals.Count == 0 ? g.Label : $"{g.Label} ({g.Animals.Count})"));

    private static IEnumerable<(string Label, List<string> Animals)> Group(IEnumerable<string> descriptions) =>
        descriptions.Select(d => d.LastIndexOf(Separator, StringComparison.Ordinal) is var at and > 0 ? (Label: d[..at], Animal: d[(at + Separator.Length)..]) : (Label: d, Animal: ""))
            .GroupBy(t => t.Label).OrderBy(g => g.Key).Select(g => (g.Key, g.Select(t => t.Animal).Where(a => a.Length > 0).Order().ToList()));
}
