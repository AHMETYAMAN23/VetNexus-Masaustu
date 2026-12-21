namespace VetNexus.Business.Field;

[Flags]
public enum Symptoms
{
    None = 0, Fever = 1, Salivation = 2, Lameness = 4, Diarrhea = 8, Cough = 16, Weakness = 32, Death = 64, MilkDrop = 128, Vomiting = 256
}

/// <summary>Şikâyet, bulgu ve tanı metninden belirtileri çıkarır.</summary>
public static class SymptomReader
{
    public const decimal FeverThreshold = 39.5m;

    /// <summary>Şap hastalığı şüphesi: ateş, salya ve topallık birlikte.</summary>
    public const Symptoms FootAndMouth = Symptoms.Fever | Symptoms.Salivation | Symptoms.Lameness;

    private static readonly (string Root, Symptoms Symptom)[] Roots =
    [
        ("ates", Symptoms.Fever), ("hararet", Symptoms.Fever), ("yuksek isi", Symptoms.Fever), ("salya", Symptoms.Salivation), ("salivasyon", Symptoms.Salivation),
        ("agiz kopug", Symptoms.Salivation), ("topal", Symptoms.Lameness), ("aksama", Symptoms.Lameness), ("ayak arasi lezyon", Symptoms.Lameness), ("ishal", Symptoms.Diarrhea),
        ("diyare", Symptoms.Diarrhea), ("oksur", Symptoms.Cough), ("solunum", Symptoms.Cough), ("istahsiz", Symptoms.Weakness), ("halsiz", Symptoms.Weakness),
        ("uyusuk", Symptoms.Weakness), ("telef", Symptoms.Death), ("sut verim", Symptoms.MilkDrop), ("sut dus", Symptoms.MilkDrop), ("kusma", Symptoms.Vomiting)
    ];

    // "oldu" ve "olumlu" gibi sözcükler ölüm sayılmasın diye bu kökler Türkçe harfleriyle aranır.
    private static readonly string[] DeathRoots = ["ölüm", "öldü"];

    private static readonly (Symptoms Symptom, string Name)[] Names =
    [
        (Symptoms.Fever, "ateş"), (Symptoms.Salivation, "salya"), (Symptoms.Lameness, "topallık"), (Symptoms.Diarrhea, "ishal"), (Symptoms.Cough, "öksürük"),
        (Symptoms.Weakness, "halsizlik"), (Symptoms.Death, "ölüm"), (Symptoms.MilkDrop, "süt düşüşü"), (Symptoms.Vomiting, "kusma")
    ];

    public static Symptoms Read(decimal? temperature, params string?[] texts)
    {
        var result = temperature >= FeverThreshold ? Symptoms.Fever : Symptoms.None;
        var text = string.Join(' ', texts);
        var (key, lower) = (text.ToSearchKey(), text.ToLower(Formatting.Turkish));
        foreach (var (root, symptom) in Roots)
            if (key.Contains(root, StringComparison.Ordinal)) result |= symptom;
        return DeathRoots.Any(r => lower.Contains(r, StringComparison.Ordinal)) ? result | Symptoms.Death : result;
    }

    public static string Describe(this Symptoms symptoms) => string.Join(", ", Names.Where(n => symptoms.HasFlag(n.Symptom)).Select(n => n.Name));

    /// <summary>Şap deseni 1; diğer belirtiler 0,25'er, en çok 0,75; yalnız halsizlik 0,1.</summary>
    public static double Severity(this Symptoms symptoms)
    {
        if (symptoms.HasFlag(FootAndMouth)) return 1;
        var count = System.Numerics.BitOperations.PopCount((uint)(symptoms & ~Symptoms.Weakness));
        return count > 0 ? Math.Min(0.75, 0.25 * count) : symptoms == Symptoms.None ? 0 : 0.1;
    }
}
