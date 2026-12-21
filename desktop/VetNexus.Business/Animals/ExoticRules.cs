namespace VetNexus.Business.Animals;

/// <param name="NeedsDilution">Hacim enjektörle ölçülemeyecek kadar küçük.</param>
public sealed record DoseResult(decimal Grams, decimal Milligrams, decimal Millilitres, bool NeedsDilution);

/// <summary>Egzotik hayvan kuralları; veritabanından bağımsızdır.</summary>
public static class ExoticRules
{
    private static readonly string[] CommonItems =
        ["Barınak boyutu yeterli", "Sıcaklık farkı uygun", "Nem uygun", "Beslenme türe uygun", "Zemin / altlık uygun", "Hijyen yeterli"];

    /// <summary>Bakım değerlendirmesinin kontrol listesi: ortak maddeler ve sınıfa özel maddeler.</summary>
    public static IReadOnlyList<string> CheckList(ExoticClass kind) => kind switch
    {
        ExoticClass.Reptile => [.. CommonItems, "UVB lamba var ve güncel", "Saklanma alanı var"],
        ExoticClass.Bird => [.. CommonItems, "Tünek çeşitliliği yeterli", "Oyuncak / uğraş var"],
        _ => [.. CommonItems, "Kemirme materyali var", "Hareket alanı yeterli"]
    };

    /// <summary>Miktar (mg) = mg/kg × kg; hacim (ml) = miktar ÷ derişim. Seyreltme sınırına yuvarlanmamış hacimle bakılır.</summary>
    public static DoseResult Dose(decimal milligramsPerKg, decimal grams, decimal milligramsPerMl, decimal smallVolumeMl)
    {
        var milligrams = milligramsPerKg * grams / 1000;
        var millilitres = milligrams / milligramsPerMl;
        return new DoseResult(grams, Math.Round(milligrams, 3), Math.Round(millilitres, 3), millilitres < smallVolumeMl);
    }

    /// <summary>Son iki ölçüm arasındaki kayıp eşiğe ulaştıysa yüzdesi.</summary>
    public static decimal? WeightLoss(decimal previous, decimal last, decimal thresholdPercent)
    {
        var loss = previous <= 0 ? 0 : (previous - last) / previous * 100;
        return loss > 0 && loss >= thresholdPercent ? Math.Round(loss, 1) : null;
    }

    /// <param name="animal">Türü yüklenmiş hayvan.</param>
    /// <param name="care">Son bakım kaydı.</param>
    /// <param name="weights">Tarih sırasıyla kilolar (gram).</param>
    /// <param name="settings">Eşikler.</param>
    /// <param name="today">Bugün.</param>
    public static List<string> Warnings(ExoticAnimal animal, CareCondition? care, IReadOnlyList<decimal> weights, ExoticSettings settings, DateOnly today)
    {
        var warnings = new List<string>();
        if (animal.Species.IsCitesListed && string.IsNullOrWhiteSpace(animal.CitesDocumentNo)) warnings.Add("CITES belgesi kayıtlı değil");
        if (AnimalService.NeedsPetvetRegistration(animal, today)) warnings.Add("PETVET kaydı yok");
        if (animal.Species.RequiresPetvet && animal.MicrochipNo is null) warnings.Add("Mikroçip yok");
        if (care is { HasUvbLamp: true, UvbChangedOn: { } changed } && changed.AddDays(settings.UvbChangeIntervalDays) < today)
            warnings.Add($"UVB lamba değişimi gecikti (son {changed.ToText()})");
        if (weights.Count >= 2 && WeightLoss(weights[^2], weights[^1], settings.WeightLossThresholdPercent) is { } loss)
            warnings.Add($"Son ölçümde %{loss.ToAmount()} kilo kaybı ({weights[^2]:0} g → {weights[^1]:0} g)");
        return warnings;
    }
}
