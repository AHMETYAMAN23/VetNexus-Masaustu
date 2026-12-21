using VetNexus.Business.Animals;

namespace VetNexus.Business.Ai;

/// <summary>Klinik asistanı: serbest yazılan soruyu bir konuya bağlar, yanıtı uygulamanın kendi kayıtlarından verir.</summary>
public interface IAssistantService
{
    /// <summary>Kullanılan model ya da kapalı olduğu bilgisi.</summary>
    string ModelName { get; }
    IReadOnlyList<string> Examples { get; }
    Task<Result<AssistantAnswer>> AskAsync(string? question);
}

internal sealed class AssistantService(ServiceContext context, AiReader ai, IEnumerable<AssistantQuery> queries) : ServiceBase(context), IAssistantService
{
    private const int MaxQuestionLength = 300;

    private sealed record Choice(string? Topic);

    private readonly IReadOnlyList<AssistantQuery> _queries = queries.OrderBy(q => q.Topic).ToList();

    public string ModelName => ai.IsEnabled ? ai.Name : "Kural tabanlı";
    public IReadOnlyList<string> Examples => _queries.Select(q => q.Example).ToList();

    private string Instructions => $$"""
        Bir veteriner kliniği uygulamasında kullanıcının sorusunu aşağıdaki konulardan birine bağla.
        {{string.Join("\n", _queries.Select(q => $"{q.Topic}: {q.Description}. Örnek: {q.Example}"))}}
        {{AssistantTopic.Help}}: selamlaşma, yardım isteği ya da bu konuların dışındaki her soru
        Bir ürünün elde ne kadar olduğu Stock, hayvanlara yapılacak aşılar Preventive konusudur.
        Yanıtın yalnız {"topic": "<konu adı>"} biçiminde JSON olsun.
        """;

    public async Task<Result<AssistantAnswer>> AskAsync(string? question)
    {
        if (User.CurrentUser is null) return Result<AssistantAnswer>.Fail("Önce oturum açın.");
        var text = Clean(question);
        if (!new Validator().Required(text, "Question", "Soru", MaxQuestionLength).IsValid) return Result<AssistantAnswer>.Fail("Sorunuzu yazın (en çok 300 harf).");
        var (query, source) = await ChooseAsync(text!);
        return query is null ? new AssistantAnswer(AssistantTopic.Help, "Klinik kayıtlarından şu tür soruları yanıtlayabilirim.",
            _queries.Select(q => new DetailLine(q.Example, Capitalize(q.Description))).ToList(), source) : query.Run(text!, Today) with { Source = source };
    }

    private async Task<(AssistantQuery? Query, string Source)> ChooseAsync(string question)
    {
        if (ai.IsEnabled)
        {
            var answer = await ai.AskAsync<Choice>(Instructions, question);
            if (answer.IsSuccess && Enum.TryParse<AssistantTopic>(answer.Value.Topic, true, out var topic) && Enum.IsDefined(topic))
                return (_queries.FirstOrDefault(q => q.Topic == topic), ai.Name);
        }

        return (ChooseByKeywords(question), ai.IsEnabled ? "Kural tabanlı (modele ulaşılamadı)" : "Kural tabanlı");
    }

    internal AssistantQuery? ChooseByKeywords(string question)
    {
        var key = question.ToSearchKey();
        return _queries.Select(q => (Query: q, Score: q.Score(key))).Where(q => q.Score > 0).OrderByDescending(q => q.Score).Select(q => q.Query).FirstOrDefault();
    }

    private static string Capitalize(string text) => char.ToUpper(text[0], Formatting.Turkish) + text[1..];
}
