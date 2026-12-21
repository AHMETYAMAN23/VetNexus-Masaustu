using System.Text.Encodings.Web;
using System.Text.Json;
using VetNexus.Business.Clinic;

namespace VetNexus.Business.Ai;

/// <summary>Taburcu talimatının modelin yazabildiği bölümleri; boş olanı şablon yazar.</summary>
public sealed record DischargeAdvice(string? Feeding, string? Symptoms, string? Care);

/// <summary>
/// Beslenme, belirti ve bakım bölümlerinin hazır metnini hastaya uyarlatır. İlaç, kontrol günü ve arınma bölümleri modele yazdırılmaz; onlar
/// her zaman kayıttan gelir.
/// </summary>
internal sealed class DischargeAdviser(AiReader ai)
{
    private const int MinLength = 20, MaxLength = 900;

    private const string Instructions = """
        Sen bir veteriner hekimin yardımcısısın. Taburcu edilen hayvanın sahibine verilecek hazır metni bu hastaya göre uyarla.
        "feeding": beslenme ve su önerisi. "symptoms": görülürse hemen kliniğin aranacağı belirtiler. "care": evde bakım.
        Kurallar: Hazır metindeki bilgilerin hepsini koru. Yalnız hayvanın türüne, yaşına, operasyonuna ve klinik notlarına uyan bir iki kısa cümle ekle
        ya da cümleleri bunlara göre düzelt. Sahibine "siz" diye seslen; kısa, doğru ve sade Türkçe yaz. İlaç, doz ya da tarih yazma.
        Notlarda olmayan hastalık ya da işlem uydurma. Yanıtın yalnız bu üç anahtarı olan bir JSON nesnesi olsun.
        """;

    private static readonly JsonSerializerOptions Readable = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Bu sözcükler geçiyorsa model ilaç bölümüne karışmıştır; o bölüm şablondan yazılır.
    private static readonly string[] MedicineWords = [" mg", " ml", " doz", "tablet", "enjeksiyon", "antibiyotik", "agri kesici"];

    public bool IsEnabled => ai.IsEnabled;

    public async Task<Result<DischargeAdvice>> AdviseAsync(DischargeFacts facts)
    {
        var input = $"Tür: {facts.Kind}\nYaş: {facts.Age}\nGeçirdiği operasyon: {facts.Surgery ?? "yok"}\nKlinik notları:\n{string.Join('\n', facts.Notes.DefaultIfEmpty("yok"))}\n"
            + $"Hazır metin:\n{JsonSerializer.Serialize(DischargeWriter.StandardAdvice(facts), Readable)}";
        var answer = await ai.AskAsync<DischargeAdvice>(Instructions, input);
        if (!answer.IsSuccess) return answer;
        var advice = new DischargeAdvice(Accept(answer.Value.Feeding), Accept(answer.Value.Symptoms), Accept(answer.Value.Care));
        return advice is { Feeding: null, Symptoms: null, Care: null } ? Result<DischargeAdvice>.Fail("Yapay zeka kullanılabilir bir metin yazamadı.") : advice;
    }

    internal static string? Accept(string? text)
    {
        var clean = text?.Trim() ?? "";
        var key = clean.ToSearchKey();
        return clean.Length is < MinLength or > MaxLength || MedicineWords.Any(key.Contains) ? null : clean;
    }
}
