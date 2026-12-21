namespace VetNexus.Business.Ai;

/// <summary>Randevu yazılırken şikayetten çıkarılan öneri; alanları kullanıcı değiştirebilir.</summary>
/// <param name="Source">Öneriyi yazan model ya da "Kural tabanlı".</param>
public sealed record TriageAdvice(Urgency Urgency, string Category, int Minutes, string Reason, string Source);

/// <summary>
/// Şikayetten aciliyet ve süre önerir. Model, hayati tehlike sözcüklerinin gerektirdiğinden daha düşük bir aciliyet veremez.
/// </summary>
internal sealed class TriageAdviser(AiReader ai)
{
    private const string RuleBased = "Kural tabanlı", GeneralCategory = "Genel muayene";
    private const int DefaultMinutes = 30, EmergencyMinutes = 60, Step = 15, MaxMinutes = 90;

    private const string Instructions = """
        Sen bir veteriner kliniğinde randevu yazan sekretere yardım eden triyaj asistanısın. Hayvan türü ve şikayete bakıp şu anahtarları doldur:
        "urgency": "acil" (hayati tehlike, zehirlenme, ciddi travma, solunum güçlüğü, şiddetli kanama), "bugun" (doğum belirtisi, şiddetli kusma
        ya da ishal, 40 derecenin üstünde ateş) ya da "normal" (rutin muayene, koruyucu işlem, kontrol).
        "category": en çok üç sözcüklük Türkçe konu adı.
        "minutes": tahmini muayene süresi, dakika.
        "reason": aciliyetin gerekçesi, Türkçe tek kısa cümle. Tanı koyma, ilaç önerme.
        Yanıtın yalnız bu dört anahtarı olan bir JSON nesnesi olsun.
        """;

    private static readonly string[] EmergencyWords =
        ["zehir", "nefes al", "solunum guclugu", "kanama", "kaniyor", "trafik", "araba carp", "yuksekten dus", "bilinc", "nobet", "havale", "bayildi", "siskinlik", "idrar yapam",
            "guc dogum", "dogum yapam", "yutt", "kirik"];
    private static readonly string[] TodayWords = ["dogum", "kusma", "kusuyor", "ishal", "ates", "yemiyor", "yem yemeyi kes", "topall", "yara", "mastit"];

    private sealed record Answer(string? Urgency, string? Category, decimal? Minutes, string? Reason);

    public async Task<TriageAdvice> AdviseAsync(string complaint, string kind)
    {
        var rules = FromRules(complaint);
        if (!ai.IsEnabled) return rules;
        var answer = await ai.AskAsync<Answer>(Instructions, $"Tür: {kind}\nŞikayet: {complaint}");
        if (!answer.IsSuccess) return rules with { Reason = $"{rules.Reason} ({answer.Message})" };

        var model = answer.Value;
        Urgency? urgency = model.Urgency?.ToSearchKey() switch { "acil" => Urgency.Emergency, "bugun" => Urgency.Today, "normal" => Urgency.Normal, _ => null };
        if (urgency is null) return rules;
        // Enum sırası en acilden başlar.
        if (rules.Urgency < urgency) return rules with { Category = Text(model.Category, rules.Category) };
        var minutes = model.Minutes is > 0 and <= MaxMinutes ? (int)Math.Ceiling(model.Minutes.Value / Step) * Step : rules.Minutes;
        return new TriageAdvice(urgency.Value, Text(model.Category, rules.Category), minutes, Text(model.Reason, rules.Reason), ai.Name);
    }

    private static string Text(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    internal static TriageAdvice FromRules(string complaint)
    {
        var key = complaint.ToSearchKey();
        if (EmergencyWords.FirstOrDefault(key.Contains) is not null)
            return new TriageAdvice(Urgency.Emergency, "Acil", EmergencyMinutes, "Şikayette hayati tehlike belirtisi geçiyor.", RuleBased);
        return TodayWords.FirstOrDefault(key.Contains) is not null
            ? new TriageAdvice(Urgency.Today, GeneralCategory, DefaultMinutes, "Şikayet beklemeye uygun görünmüyor.", RuleBased)
            : new TriageAdvice(Urgency.Normal, GeneralCategory, DefaultMinutes, "Şikayette acil bir belirti geçmiyor.", RuleBased);
    }
}
