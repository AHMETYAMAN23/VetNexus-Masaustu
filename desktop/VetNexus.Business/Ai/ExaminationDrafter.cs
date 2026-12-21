using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VetNexus.Business.Ai;

/// <summary>Serbest muayene notundan alanlara dağıtılmış taslak. Kayda yazılmaz; veteriner düzenleyip kaydeder.</summary>
/// <param name="Complaint">Öznel: sahibin anlattığı.</param>
/// <param name="Findings">Nesnel: muayene bulguları ve ölçümler.</param>
/// <param name="Diagnosis">Değerlendirme.</param>
/// <param name="Plan">Tedavi ve kontrol planı.</param>
/// <param name="Temperature">Notta geçen ateş.</param>
/// <param name="Source">Taslağı yazan model ya da "Kural tabanlı".</param>
/// <param name="Warning">Taslakta notta bulunmayan sayı varsa, notun bir bölümü atlandıysa ya da modele ulaşılamadıysa uyarı.</param>
public sealed record ExaminationDraft(string Complaint, string Findings, string Diagnosis, string Plan, decimal? Temperature, string Source, string Warning = "");

/// <summary>SOAP (öznel, nesnel, değerlendirme, plan) taslağı: model varsa modelle, yoksa anahtar sözcüklerle.</summary>
internal sealed partial class ExaminationDrafter(AiReader ai)
{
    private const string RuleBased = "Kural tabanlı";

    private const string Instructions = """
        Sen bir veteriner kliniğinde muayene notunu düzenleyen yazmansın. Notun her cümle parçasını şu alanlardan yalnız birine aktar:
        "complaint": sahibinin anlattığı şikayet ve öykü (yemiyor, öksürüyor, iki gündür halsiz).
        "findings": hekimin gördüğü ve ölçtüğü bulgular (ateş, nabız, solunum, mukoza, ağrı, şişlik).
        "diagnosis": notta yazan tanı ya da şüphe; yoksa boş metin.
        "plan": verilen ya da önerilen ilaç, işlem ve kontrol; yoksa boş metin.
        "temperature": notta geçen vücut sıcaklığı, sayı olarak; yoksa null.
        Kurallar: Parçaları nottaki sözcüklerle yaz; yorumlama, özetleme, çevirme. Aynı bilgiyi iki alana yazma. Notta olmayan hiçbir şey ekleme.
        Köşeli ayraçlı yer tutucuları ([AD_1] gibi) olduğu gibi bırak. Yanıtın yalnız bu beş anahtarı olan bir JSON nesnesi olsun.

        Örnek not: Sahibi [AD_1] sabahtan beri kustuğunu söyledi. Ateş 38,9, karın hassas. Gastrit düşünüldü. Mide koruyucu verildi, yarın kontrol.
        Örnek yanıt: {"complaint":"Sahibi [AD_1] sabahtan beri kustuğunu söyledi.","findings":"Ateş 38,9, karın hassas.","diagnosis":"Gastrit düşünüldü.","plan":"Mide koruyucu verildi, yarın kontrol.","temperature":38.9}
        """;

    private sealed record Answer(string? Complaint, string? Findings, string? Diagnosis, string? Plan, JsonElement? Temperature);

    [GeneratedRegex(@"\d+(?:[.,]\d+)?")]
    private static partial Regex Number();

    [GeneratedRegex(@"(?:ates\w*|derece|isi\w*)\s*:?\s*(\d{2}(?:[.,]\d{1,2})?)|(\d{2}(?:[.,]\d{1,2})?)\s*(?:°|derece)")]
    private static partial Regex TemperatureText();

    [GeneratedRegex(@"(?<!\d)[,.;](?!\d)|[,.;]\s+|\r?\n")]
    private static partial Regex Separator();

    /// <param name="note">Hekimin serbest notu.</param>
    /// <param name="laboratory">Son laboratuvar özetleri; bulgulara eklenir.</param>
    public async Task<ExaminationDraft> DraftAsync(string note, string laboratory)
    {
        var draft = FromRules(note);
        if (ai.IsEnabled)
        {
            var answer = await ai.AskAsync<Answer>(Instructions, note);
            draft = answer.IsSuccess && FromModel(answer.Value, note) is { } written ? written
                : draft with { Warning = $"{(answer.IsSuccess ? "Yapay zeka boş taslak verdi." : answer.Message)} Not anahtar sözcüklerle ayrıldı." };
        }

        return laboratory.Length == 0 ? draft : draft with { Findings = string.Join(Environment.NewLine, new[] { draft.Findings, laboratory }.Where(t => t.Length > 0)) };
    }

    private ExaminationDraft? FromModel(Answer answer, string note)
    {
        var texts = new[] { answer.Complaint, answer.Findings, answer.Diagnosis, answer.Plan }.Select(t => t?.Trim() ?? "").ToArray();
        if (texts.All(t => t.Length == 0)) return null;
        var known = Numbers(note);
        var unknown = texts.SelectMany(Numbers).Except(known).ToList();
        var temperature = TemperatureIn(note) ?? (answer.Temperature is { ValueKind: JsonValueKind.Number } t && t.TryGetDecimal(out var value) && known.Contains(value) ? value : null);
        var omitted = OmittedParts(note, texts);
        var warnings = new List<string>();
        if (unknown.Count > 0) warnings.Add($"Taslakta notunuzda geçmeyen sayı var: {string.Join(", ", unknown.Select(n => n.ToAmount()))}.");
        if (omitted.Count > 0) warnings.Add($"Taslağa girmeyen bölüm: {string.Join("; ", omitted)}.");
        return new ExaminationDraft(texts[0], texts[1], texts[2], texts[3], temperature, ai.Name, string.Join(" ", warnings));
    }

    /// <summary>Notun, sözcüklerinin yarısından çoğu taslakta bulunmayan parçaları; modelin atladığı bilgi görünsün diye.</summary>
    private static List<string> OmittedParts(string note, IEnumerable<string> texts)
    {
        static IEnumerable<string> Keys(string text) => NameMatcher.Words(text).Select(w => w.Value.ToSearchKey());
        var drafted = texts.SelectMany(Keys).ToHashSet();
        return Parts(note).Where(p => Keys(p).ToList() is { Count: > 0 } words && words.Count(drafted.Contains) * 2 < words.Count).ToList();
    }

    private static IEnumerable<string> Parts(string note) => Separator().Split(note).Select(p => p.Trim(' ', '.')).Where(p => p.Length > 0);

    private static HashSet<decimal> Numbers(string text) => Number().Matches(text).Select(m => Parse(m.Value)).ToHashSet();
    private static decimal Parse(string number) => decimal.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture);

    private static decimal? TemperatureIn(string note) =>
        TemperatureText().Match(note.ToSearchKey()) is { Success: true } m ? Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value) : null;

    // --- Kural tabanlı ayırma ---

    private static readonly string[] PlanWords =
        ["verildi", "basland", "uyguland", "oneril", "kontrol", "tedavi", "takip", "recete", "serum", "gun sonra", "yazildi", "planland", "verilecek", "yapilacak"];
    private static readonly string[] DiagnosisWords =
        ["suphe", "tani", "dusunul", "olasi", "muhtemel", "mastit", "pnomoni", "enterit", "gastrit", "ketoz", "metrit", "zehirlen"];
    private static readonly string[] FindingWords =
        ["ates", "derece", "nabiz", "solunum say", "mukoza", "hassas", "sislik", "lenf", "dinleme", "palpasyon", "dehidrat", "kapiller", "kizarik", "agrili", "bulgu", "azalm", "artm",
            "rumen", "bagirsak ses", "hirilti", "odem"];

    /// <summary>Notun parçalarını anahtar sözcüklere göre alanlara dağıtır; tanınmayan parça şikayettir.</summary>
    internal static ExaminationDraft FromRules(string note)
    {
        var parts = Parts(note).ToLookup(part =>
        {
            var key = part.ToSearchKey();
            if (PlanWords.Any(key.Contains)) return 'P';
            if (DiagnosisWords.Any(key.Contains)) return 'A';
            return FindingWords.Any(key.Contains) || key.Any(char.IsDigit) ? 'O' : 'S';
        });
        string Text(char field) => string.Join(", ", parts[field]);
        return new ExaminationDraft(Text('S'), Text('O'), Text('A'), Text('P'), TemperatureIn(note), RuleBased);
    }
}
