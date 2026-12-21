using System.Net.Http.Json;
using System.Text.Json;

namespace VetNexus.Business.Ai;

public enum AiProvider
{
    /// <summary>Model kullanılmaz; kural tabanlı üreticiler çalışır.</summary>
    None,
    Ollama,
    Gemini
}

/// <summary>Yerel ayar dosyasındaki "Ai" bölümü. Anahtar repoya girmez.</summary>
public sealed record AiOptions
{
    public AiProvider Provider { get; init; }
    public string OllamaUrl { get; init; } = "http://localhost:11434";
    public string OllamaModel { get; init; } = "qwen3.5:9b";
    public string GeminiModel { get; init; } = "";
    public string GeminiApiKey { get; init; } = "";
}

/// <summary>Dil modeli bağlantısı.</summary>
public interface IAiClient
{
    /// <summary>Ekranda gösterilen ad, örneğin "Ollama · qwen3.5:9b".</summary>
    string Name { get; }
    bool IsEnabled { get; }

    /// <summary>Yanıtı JSON olarak ister; dönen metin henüz ayrıştırılmamıştır.</summary>
    Task<Result<string>> AskJsonAsync(string instructions, string input, CancellationToken cancellation = default);
}

/// <summary>Sağlayıcıların ortak bölümü: istek gönderme, zaman aşımı ve hata mesajları.</summary>
public abstract class AiClientBase(HttpClient http) : IAiClient
{
    // İlk istekte modelin belleğe yüklenmesi de bu süreye girer.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);

    public abstract string Name { get; }
    public virtual bool IsEnabled => true;

    protected abstract HttpRequestMessage CreateRequest(string instructions, string input);
    protected abstract string? ReadAnswer(JsonElement response);

    public async Task<Result<string>> AskJsonAsync(string instructions, string input, CancellationToken cancellation = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(Timeout);
        try
        {
            using var request = CreateRequest(instructions, input);
            using var response = await http.SendAsync(request, limit.Token);
            if (!response.IsSuccessStatusCode) return Result<string>.Fail($"Yapay zeka isteği kabul edilmedi ({(int)response.StatusCode}). Model adını ve anahtarı denetleyin.");
            var answer = ReadAnswer(await response.Content.ReadFromJsonAsync<JsonElement>(limit.Token));
            return string.IsNullOrWhiteSpace(answer) ? Result<string>.Fail("Yapay zeka boş yanıt verdi.") : Result<string>.Ok(answer);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return Result<string>.Fail("Yapay zeka zamanında yanıt vermedi.");
        }
        catch (HttpRequestException)
        {
            return Result<string>.Fail($"Yapay zekaya bağlanılamadı ({Name}).");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or UriFormatException)
        {
            return Result<string>.Fail("Yapay zekanın yanıtı okunamadı.");
        }
    }
}

/// <summary>Bu bilgisayarda çalışan model; metin dışarı çıkmaz.</summary>
public sealed class OllamaClient(HttpClient http, AiOptions options) : AiClientBase(http)
{
    public override string Name => $"Ollama · {options.OllamaModel}";

    protected override HttpRequestMessage CreateRequest(string instructions, string input) => new(HttpMethod.Post, new Uri(new Uri(options.OllamaUrl), "/api/chat"))
    {
        Content = JsonContent.Create(new
        {
            model = options.OllamaModel, stream = false, format = "json", think = false, keep_alive = "10m", options = new { temperature = 0, num_predict = 1024 },
            messages = new[] { new { role = "system", content = instructions }, new { role = "user", content = input } }
        })
    };

    protected override string? ReadAnswer(JsonElement response) => response.GetProperty("message").GetProperty("content").GetString();
}

/// <summary>Google Gemini. Anahtar adreste değil başlıkta gönderilir.</summary>
public sealed class GeminiClient(HttpClient http, AiOptions options) : AiClientBase(http)
{
    public override string Name => $"Gemini · {options.GeminiModel}";
    public override bool IsEnabled => options.GeminiApiKey.Length > 0 && options.GeminiModel.Length > 0;

    protected override HttpRequestMessage CreateRequest(string instructions, string input)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(options.GeminiModel)}:generateContent")
        {
            Content = JsonContent.Create(new
            {
                systemInstruction = new { parts = new[] { new { text = instructions } } }, contents = new[] { new { role = "user", parts = new[] { new { text = input } } } },
                generationConfig = new { temperature = 0, responseMimeType = "application/json" }
            })
        };
        request.Headers.Add("x-goog-api-key", options.GeminiApiKey);
        return request;
    }

    protected override string? ReadAnswer(JsonElement response) =>
        response.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
}

/// <summary>Model ayarlanmamışken kullanılır; özellikler kural tabanlı çalışır.</summary>
public sealed class DisabledAiClient : IAiClient
{
    public string Name => "Kapalı";
    public bool IsEnabled => false;
    public Task<Result<string>> AskJsonAsync(string instructions, string input, CancellationToken cancellation = default) =>
        Task.FromResult(Result<string>.Fail("Yapay zeka ayarlı değil."));
}
