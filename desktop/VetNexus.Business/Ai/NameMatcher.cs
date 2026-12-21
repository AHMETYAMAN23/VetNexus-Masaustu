using System.Text.RegularExpressions;

namespace VetNexus.Business.Ai;

/// <summary>Metindeki sözcükleri kayıtlı adlarla karşılaştırır; Türkçe harf farkını ve ekleri ("Karadağ'ın") hoş görür.</summary>
internal static partial class NameMatcher
{
    private const int MaxSuffix = 5, MinNameLength = 3, MinStemLength = 5;

    // Adın içinde geçse de kişiyi ya da işletmeyi belirtmeyen sözcükler
    private static readonly HashSet<string> General =
    [
        "ciftligi", "ciftlik", "kooperatifi", "kooperatif", "tesisi", "tesis", "isletme", "isletmesi", "koyun", "keci", "sigir", "besi", "sut", "tarim", "hayvancilik",
        "tavukculuk", "kumes", "kumesi", "ahir", "ahiri", "ltd", "sti", "san", "tic", "ve", "at", "buyukbas", "kucukbas", "asi", "asisi", "ilac", "ilaci"
    ];

    [GeneratedRegex(@"[\p{L}\d]+")]
    private static partial Regex WordPattern();

    public static IEnumerable<Match> Words(string text) => WordPattern().Matches(text);

    public static IEnumerable<string> Keys(string name) => Words(name).Select(w => w.Value.ToSearchKey()).Where(k => k.Length >= MinNameLength && !General.Contains(k));

    /// <summary>Kısa adın eki ("Kaya" → "Kayanın") yalnız büyük harfle yazılmışsa aranır; yoksa sıradan sözcükler de eşleşirdi.</summary>
    public static bool IsMatch(string word, string nameKey)
    {
        var key = word.ToSearchKey();
        return key == nameKey || (key.StartsWith(nameKey, StringComparison.Ordinal) && key.Length - nameKey.Length <= MaxSuffix && (nameKey.Length >= MinStemLength || char.IsUpper(word[0])));
    }

    /// <summary>Metinde adı en çok sözcükle geçen kayıtlar; hiçbiri geçmiyorsa boş.</summary>
    public static IReadOnlyList<T> Find<T>(string text, IEnumerable<T> items, Func<T, string> name)
    {
        var words = Words(text).Select(w => w.Value).ToList();
        var scored = items.Select(i => (Item: i, Score: Keys(name(i)).Distinct().Count(k => words.Any(w => IsMatch(w, k))))).Where(s => s.Score > 0).ToList();
        var best = scored.Select(s => s.Score).DefaultIfEmpty().Max();
        return scored.Where(s => s.Score == best).Select(s => s.Item).ToList();
    }
}
