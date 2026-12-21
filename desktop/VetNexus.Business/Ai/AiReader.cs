using System.Text.Json;

namespace VetNexus.Business.Ai;

/// <summary>
/// Modelle konuşmanın tek yolu: metin önce kişisel bilgiden arındırılır, yanıt şemaya uymazsa bir kez daha istenir, sonra asıl adlar
/// geri yazılır.
/// </summary>
internal sealed class AiReader(IAiClient client, IUnitOfWorkFactory units)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string Name => client.Name;
    public bool IsEnabled => client.IsEnabled;

    public async Task<Result<T>> AskAsync<T>(string instructions, string input, CancellationToken cancellation = default) where T : class
    {
        var masked = CreateAnonymizer().Mask(input);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var answer = await client.AskJsonAsync(attempt == 0 ? instructions : instructions + "\nYalnız geçerli JSON döndür; başka metin ekleme.", masked.Text, cancellation);
            if (!answer.IsSuccess) return Result<T>.Fail(answer.Message);
            if (Parse<T>(masked.Restore(answer.Value, v => JsonSerializer.Serialize(v)[1..^1])) is { } value) return Result<T>.Ok(value);
        }

        return Result<T>.Fail("Yapay zekanın yanıtı beklenen biçimde değil.");
    }

    private Anonymizer CreateAnonymizer()
    {
        using var uow = units.Create();
        var people = uow.QueryAll<Customer>().Select(c => c.DisplayName).ToList().Concat(uow.QueryAll<Farm>().Select(f => f.Name))
            .Concat(uow.QueryAll<Veterinarian>().Select(v => v.FirstName + " " + v.LastName));
        return new Anonymizer(people.ToList(), uow.QueryAll<RegisteredAnimal>().OfType<Animal>().Where(a => a.Name != null).Select(a => a.Name!).Distinct().ToList());
    }

    /// <summary>Model açıklama ya da kod bloğu eklese de ilk ve son süslü ayraç arasını okur.</summary>
    private static T? Parse<T>(string text) where T : class
    {
        var (start, end) = (text.IndexOf('{'), text.LastIndexOf('}'));
        if (start < 0 || end <= start) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(text[start..(end + 1)], Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
