using System.Net;
using System.Text;
using VetNexus.Business.Ai;
using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class AiTests(TestDatabase database) : ServiceTest(database)
{
    /// <summary>Verilen yanıtları sırayla dönen ve kendisine gönderileni saklayan sahte model.</summary>
    private sealed class FakeClient(params string[] answers) : IAiClient
    {
        public List<string> Inputs { get; } = [];
        public string Name => "Sahte";
        public bool IsEnabled => true;

        public Task<Result<string>> AskJsonAsync(string instructions, string input, CancellationToken cancellation = default)
        {
            Inputs.Add(input);
            return Task.FromResult(answers.Length == 0 ? Result<string>.Fail("Bağlantı yok.") : Result<string>.Ok(answers[Math.Min(Inputs.Count, answers.Length) - 1]));
        }
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? Url { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private AiReader Reader(IAiClient client) => new(client, Get<IUnitOfWorkFactory>());

    [Theory]
    [InlineData("Ayşe Kaya'nın ineği", "Kaya")]
    [InlineData("Telefon 0532 111 22 33", "111")]
    [InlineData("TC 12345678901", "12345678901")]
    [InlineData("Küpe TR62-100111 topallıyor", "100111")]
    [InlineData("Yeni Mah. No: 5 adresinde", "Mah")]
    [InlineData("Konum 38.67512, 39.22301", "38.67512")]
    [InlineData("eposta a.b@ornek.com", "ornek")]
    [InlineData("Karadağ çiftliğinde öksürük", "Karadağ")]
    public void Personal_data_is_masked_and_restored(string text, string secret)
    {
        var masked = new Anonymizer(["Ayşe Kaya", "Karadağ Çiftliği"], ["Duman"]).Mask(text);
        Assert.DoesNotContain(secret, masked.Text);
        Assert.Equal(text, masked.Restore(masked.Text));
    }

    [Fact]
    public void Ordinary_words_are_not_masked()
    {
        const string text = "Kayalık yerde düşmüş, duman solumuş, karaciğer büyük, ateş 39,8, 5 ml verildi";
        Assert.Equal(text.Replace("Kayalık", "[AD_1]"), new Anonymizer(["Ayşe Kaya"], ["Duman"]).Mask(text).Text);
    }

    [Fact]
    public async Task Examination_note_is_drafted_without_inventing()
    {
        var customer = Db(uow => uow.Query<Customer>().First(c => c is PersonCustomer).DisplayName);
        var client = new FakeClient("anlamsız", """{"complaint":"[AD_1] iki gündür yemediğini söyledi","findings":"Ateş 39,8; nabız 120","diagnosis":"Enterit şüphesi","plan":"Serum","temperature":39.8}""");
        var draft = await new ExaminationDrafter(Reader(client)).DraftAsync($"{customer} iki gündür yemediğini söyledi, ateş 39,8, enterit şüphesi, serum verildi, burada atlanan bilgi", "3 gün önce Hemogram: WBC yüksek");
        Assert.Equal(2, client.Inputs.Count);
        Assert.DoesNotContain(customer, client.Inputs[0]);
        Assert.DoesNotContain("[AD", draft.Complaint);
        Assert.Equal(39.8m, draft.Temperature);
        Assert.Contains("120", draft.Warning);
        Assert.Contains("atlanan bilgi", draft.Warning);
        Assert.EndsWith("WBC yüksek", draft.Findings);
        Assert.Equal("Sahte", draft.Source);
    }

    [Fact]
    public async Task Without_model_the_note_is_split_by_keywords()
    {
        const string note = "İki gündür iştahsız. Ateş 39,6. Rumen hareketi azalmış, ketoz şüphesi, glikoz serumu verildi, 3 gün sonra kontrol";
        var draft = await new ExaminationDrafter(Reader(new FakeClient())).DraftAsync(note, "");
        Assert.Equal("İki gündür iştahsız", draft.Complaint);
        Assert.Equal("Ateş 39,6, Rumen hareketi azalmış", draft.Findings);
        Assert.Equal("ketoz şüphesi", draft.Diagnosis);
        Assert.Equal("glikoz serumu verildi, 3 gün sonra kontrol", draft.Plan);
        Assert.Equal(39.6m, draft.Temperature);
        Assert.Contains("Bağlantı yok", draft.Warning);
        Assert.Equal("", (await new ExaminationDrafter(Reader(new DisabledAiClient())).DraftAsync(note, "")).Warning);
    }

    [Fact]
    public async Task Discharge_advice_never_touches_medicines_and_dates()
    {
        var facts = new DischargeFacts("Köpek", "3 yıl", false, Today, "Kısırlaştırma", ["İyi"], [new("Amoksisilin", "2 ml", "Ağızdan", 2, Today.AddDays(5))], [], Today.AddDays(12));
        var client = new FakeClient("""{"feeding":"İlk gün az ve yumuşak mama verin, suyu açık bırakın.","symptoms":"Günde 5 ml antibiyotik verin.","care":"Merdiven çıkmasına izin vermeyin."}""");
        var advice = Ok(await new DischargeAdviser(Reader(client)).AdviseAsync(facts));
        var text = DischargeWriter.Write(facts, advice);
        Assert.Contains("yumuşak mama", text);
        Assert.Contains("Merdiven", text);
        Assert.DoesNotContain("5 ml", text);
        Assert.Contains("Amoksisilin: 2 ml", text);
        Assert.Contains("beklemeden kliniği arayın", text);
        Assert.DoesNotContain("Amoksisilin", client.Inputs[0]);
    }

    [Fact]
    public async Task Clients_read_answers_and_explain_errors()
    {
        var ok = new FakeHandler(HttpStatusCode.OK, """{"message":{"content":"{}"}}""");
        Assert.Equal("{}", Ok(await new OllamaClient(new HttpClient(ok), new AiOptions()).AskJsonAsync("a", "b")));
        Assert.Equal("http://localhost:11434/api/chat", ok.Url);
        var gemini = new FakeHandler(HttpStatusCode.OK, """{"candidates":[{"content":{"parts":[{"text":"{}"}]}}]}""");
        var options = new AiOptions { GeminiModel = "model", GeminiApiKey = "gizli-anahtar" };
        Assert.Equal("{}", Ok(await new GeminiClient(new HttpClient(gemini), options).AskJsonAsync("a", "b")));
        Assert.DoesNotContain("gizli", gemini.Url);
        Fails(await new OllamaClient(new HttpClient(new FakeHandler(HttpStatusCode.NotFound, "")), new AiOptions()).AskJsonAsync("a", "b"), "404");
        Fails(await new OllamaClient(new HttpClient(new FakeHandler(HttpStatusCode.OK, "{}")), new AiOptions()).AskJsonAsync("a", "b"), "okunamadı");
        Assert.False(new GeminiClient(new HttpClient(gemini), new AiOptions()).IsEnabled);
    }

    [Fact]
    public async Task Every_example_question_finds_its_own_topic()
    {
        var service = Get<IAssistantService>();
        var topics = new List<AssistantTopic>();
        foreach (var example in service.Examples) topics.Add(Ok(await service.AskAsync(example)).Topic);
        Assert.Equal(Enum.GetValues<AssistantTopic>().Where(t => t != AssistantTopic.Help), topics);
        Assert.Equal(AssistantTopic.Help, Ok(await service.AskAsync("merhaba")).Topic);
        Fails(await service.AskAsync("  "), "Sorunuzu yazın");
    }

    [Fact]
    public async Task Assistant_answers_from_records()
    {
        var service = Get<IAssistantService>();
        var animal = Db(uow => uow.Query<RegisteredAnimal>().OfType<Cattle>().First(a => a.EarTag != null));
        var answer = Ok(await service.AskAsync($"{animal.EarTag} küpeli hayvanın geçmişi"));
        Assert.Contains(animal.Identity, answer.Text);
        var item = Db(uow => uow.Query<StockItem>().First().Name);
        Assert.Contains(Ok(await service.AskAsync($"{item} stokta kaç tane kaldı")).Lines, l => l.Label == item);

        var chosen = new AssistantService(Get<ServiceContext>(), Reader(new FakeClient("""{"topic":"Stock"}""")), Get<IEnumerable<AssistantQuery>>());
        Assert.Equal((AssistantTopic.Stock, "Sahte"), Ok(await chosen.AskAsync("Elimizde ne az?")) is var a ? (a.Topic, a.Source) : default);
    }

    [Theory]
    [InlineData("Köpek fare zehiri yuttu", Urgency.Emergency)]
    [InlineData("Sabahtan beri kusuyor", Urgency.Today)]
    [InlineData("Yıllık karma aşı", Urgency.Normal)]
    public async Task Triage_works_without_a_model(string complaint, Urgency expected)
    {
        var advice = await new TriageAdviser(Reader(new DisabledAiClient())).AdviseAsync(complaint, "Köpek");
        Assert.Equal(expected, advice.Urgency);
        Assert.Equal("Kural tabanlı", advice.Source);
    }

    [Fact]
    public async Task Triage_uses_the_model_but_never_lowers_a_life_threatening_complaint()
    {
        const string normal = """{"urgency":"normal","category":"Kontrol","minutes":20,"reason":"Rutin."}""";
        var advice = await new TriageAdviser(Reader(new FakeClient(normal))).AdviseAsync("Tırnak kesimi", "Kedi");
        Assert.Equal((Urgency.Normal, "Kontrol", 30, "Sahte"), (advice.Urgency, advice.Category, advice.Minutes, advice.Source));
        Assert.Equal(Urgency.Emergency, (await new TriageAdviser(Reader(new FakeClient(normal))).AdviseAsync("Nefes alamıyor", "Kedi")).Urgency);
        Assert.Equal(Urgency.Emergency, (await new TriageAdviser(Reader(new FakeClient())).AdviseAsync("Nefes alamıyor", "Kedi")).Urgency);
    }

    [Fact]
    public async Task Triage_needs_a_complaint_and_permission()
    {
        LoginAs(Role.Secretary);
        Assert.False((await Get<IAppointmentService>().AdviseAsync(" ", null)).IsSuccess);
        Get<Session>().End();
        Assert.False((await Get<IAppointmentService>().AdviseAsync("Öksürük", null)).IsSuccess);
    }
}
