namespace VetNexus.Business.Reproduction;

public enum InseminationOutcome
{
    [System.ComponentModel.Description("Sonuç bekleniyor")] Unknown,
    [System.ComponentModel.Description("Gebe kaldı")] Pregnant,
    [System.ComponentModel.Description("Tutmadı")] Failed
}

/// <summary>Tohumlamanın sırası, sonucu ve uyarıları. Veritabanından bağımsızdır; kayıtlar bir hayvana aittir.</summary>
public static class InseminationRules
{
    /// <summary>Son gebelikten bu yana bu kadar başarısız tohumlama hayvanı "tekrarlayan" yapar.</summary>
    public const int RepeatBreederThreshold = 3;

    /// <summary>
    /// Her tohumlamanın sonucu, ardından gelen ilk belirleyici olaydır: gebe muayenesi, doğum, düşük ya da kuruya ayırma → gebe;
    /// boş muayenesi ya da yeni tohumlama → tutmadı.
    /// </summary>
    public static Dictionary<Guid, InseminationOutcome> Outcomes(IEnumerable<ReproductionRecord> records)
    {
        var ordered = Ordered(records);
        var outcomes = new Dictionary<Guid, InseminationOutcome>();
        for (var i = 0; i < ordered.Count; i++)
            if (ordered[i].Event == ReproductionEventType.Insemination)
                outcomes[ordered[i].Id] = ordered.Skip(i + 1).Select(DecidedBy).FirstOrDefault(o => o != InseminationOutcome.Unknown);
        return outcomes;
    }

    private static InseminationOutcome DecidedBy(ReproductionRecord next) => next switch
    {
        { Event: ReproductionEventType.PregnancyCheck, Result: PregnancyResult.Pregnant } => InseminationOutcome.Pregnant,
        { Event: ReproductionEventType.PregnancyCheck, Result: PregnancyResult.Open } => InseminationOutcome.Failed,
        { Event: ReproductionEventType.Birth or ReproductionEventType.Abortion or ReproductionEventType.DryOff } => InseminationOutcome.Pregnant,
        { Event: ReproductionEventType.Insemination } => InseminationOutcome.Failed,
        _ => InseminationOutcome.Unknown
    };

    /// <summary>Tarih sırası; aynı günde muayene ve doğum tohumlamadan önce sayılır.</summary>
    public static List<ReproductionRecord> Ordered(IEnumerable<ReproductionRecord> records) =>
        records.OrderBy(r => r.Date).ThenBy(r => r.Event == ReproductionEventType.Insemination).ThenBy(r => r.CreatedAt).ToList();

    /// <summary>Verilen gündeki tohumlama, son doğumdan bu yana kaçıncıdır?</summary>
    public static int OrderOn(IEnumerable<ReproductionRecord> records, DateOnly date) => 1 + SinceLastBirth(records.Where(r => r.Date <= date)).Count;

    private static List<ReproductionRecord> SinceLastBirth(IEnumerable<ReproductionRecord> records)
    {
        var ordered = Ordered(records);
        var lastBirth = ordered.FindLastIndex(r => r.Event == ReproductionEventType.Birth);
        return ordered.Skip(lastBirth + 1).Where(r => r.Event == ReproductionEventType.Insemination).ToList();
    }

    /// <summary>Son gebelikten ya da doğumdan sonraki başarısız tohumlama sayısı.</summary>
    public static int ConsecutiveFailures(IEnumerable<ReproductionRecord> records)
    {
        var all = records.ToList();
        var outcomes = Outcomes(all);
        return SinceLastBirth(all).Aggregate(0, (count, r) => outcomes[r.Id] switch
        {
            InseminationOutcome.Pregnant => 0,
            InseminationOutcome.Failed => count + 1,
            _ => count
        });
    }

    /// <summary>Süren üreme döngüsünün tohumlaması: son doğum ya da düşükten sonraki, boş çıkmamış son tohumlama.</summary>
    public static ReproductionRecord? Current(IEnumerable<ReproductionRecord> records)
    {
        var ordered = Ordered(records);
        var lastEnd = ordered.FindLastIndex(r => r.Event is ReproductionEventType.Birth or ReproductionEventType.Abortion || r.Result == PregnancyResult.Open);
        return ordered.Skip(lastEnd + 1).LastOrDefault(r => r.Event == ReproductionEventType.Insemination);
    }

    /// <summary>Kızgınlık ile tohumlama arasındaki süre önerilen aralıkta değilse uyarı.</summary>
    public static string? TimingWarning(DateTime? estrusAt, DateTime inseminatedAt, InseminationSettings settings)
    {
        if (estrusAt is not { } estrus) return null;
        var hours = (inseminatedAt - estrus).TotalHours;
        if (hours >= settings.WindowMinHours && hours <= settings.WindowMaxHours) return null;
        return $"Tohumlama kızgınlıktan {hours:0.#} saat sonra ({(hours < settings.WindowMinHours ? "erken" : "geç")}); önerilen aralık "
            + $"{settings.WindowMinHours}–{settings.WindowMaxHours} saat.";
    }

    /// <summary>Boğa hayvanın babası ya da anne tarafından dedesiyse uyarı.</summary>
    public static string? KinshipWarning(Bull? bull, Guid? sireId, Guid? maternalGrandsireId) =>
        bull is null ? null
        : bull.Id == sireId ? $"Akrabalık: {bull.Name} bu hayvanın babası. Başka boğa seçmeniz önerilir."
        : bull.Id == maternalGrandsireId ? $"Akrabalık: {bull.Name} bu hayvanın anne tarafından dedesi. Başka boğa seçmeniz önerilir."
        : null;
}
