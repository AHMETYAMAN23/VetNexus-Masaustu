using System.Text.RegularExpressions;

namespace VetNexus.Business.Ai;

/// <summary>Kişisel bilgileri çıkarılmış metin ve yer tutucuların asılları.</summary>
public sealed record MaskedText(string Text, IReadOnlyDictionary<string, string> Originals)
{
    /// <param name="text">Modelin yanıtı.</param>
    /// <param name="escape">Asıl değer yazılmadan önce uygulanır; JSON içine yazarken kaçış için.</param>
    public string Restore(string text, Func<string, string>? escape = null) =>
        Originals.Aggregate(text, (all, p) => all.Replace(p.Key, escape is null ? p.Value : escape(p.Value), StringComparison.Ordinal));
}

/// <summary>
/// Modele giden metinden ad, telefon, kimlik/vergi no, küpe no, e-posta, açık adres ve koordinatı çıkarır; yanıta geri yazar.
/// </summary>
public sealed partial class Anonymizer
{
    [GeneratedRegex(@"[\w.+-]+@[\w-]+\.[\w.]+")]
    private static partial Regex Email();

    [GeneratedRegex(@"-?\b\d{1,3}[.,]\d{3,}\s*[,;/ ]\s*-?\d{1,3}[.,]\d{3,}\b")]
    private static partial Regex Coordinate();

    [GeneratedRegex(@"(?<![\p{L}\d])[A-Z]{2}\s?\d{2}[-\s]?\d{4,10}(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex EarTag();

    [GeneratedRegex(@"(?<!\d)(?:\+?90[\s-]?)?0?[\s(]*[2-5]\d{2}[\s)-]*\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)")]
    private static partial Regex Phone();

    [GeneratedRegex(@"(?<!\d)\d{9,}(?!\d)")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"(?:\p{Lu}[\p{L}\d]*\s+){1,3}(?:Mahallesi|Mah|Sokağı|Sokak|Sok|Caddesi|Cad|Bulvarı)\b\.?(?:\s*No\s*[:.]?\s*\d+\S*)?")]
    private static partial Regex Address();

    private readonly List<string> _names, _animalNames;

    /// <param name="names">Kişi ve işletme adları.</param>
    /// <param name="animalNames">"Duman" gibi sıradan sözcük de olabilen hayvan adları; yalnız büyük harfle ve tam geçerse çıkarılır.</param>
    public Anonymizer(IEnumerable<string> names, IEnumerable<string> animalNames)
    {
        _names = names.SelectMany(NameMatcher.Keys).Distinct().ToList();
        _animalNames = animalNames.SelectMany(NameMatcher.Keys).Distinct().ToList();
    }

    public MaskedText Mask(string text)
    {
        var tokens = new Dictionary<string, string>();
        var originals = new Dictionary<string, string>();
        string Token(string kind, string value)
        {
            if (tokens.TryGetValue(value, out var known)) return known;
            var token = $"[{kind}_{tokens.Count + 1}]";
            (tokens[value], originals[token]) = (token, value);
            return token;
        }

        string Replace(string input, Regex pattern, string kind) => pattern.Replace(input, m => Token(kind, m.Value));

        var masked = Replace(text, Email(), "EPOSTA");
        masked = Replace(masked, Address(), "ADRES");
        masked = Replace(masked, Coordinate(), "KONUM");
        masked = Replace(masked, EarTag(), "KUPE");
        masked = Replace(masked, Phone(), "TEL");
        masked = Replace(masked, LongNumber(), "NO");

        // Adlar sondan başa değiştirilir; böylece önceki eşleşmelerin yeri kaymaz.
        foreach (var word in NameMatcher.Words(masked).Reverse())
        {
            var insideToken = word.Index > 0 && masked[word.Index - 1] is '[' or '_';
            if (insideToken || !IsName(word.Value)) continue;
            masked = masked[..word.Index] + Token("AD", word.Value) + masked[(word.Index + word.Length)..];
        }

        return new MaskedText(masked, originals);
    }

    private bool IsName(string word) => _names.Exists(n => NameMatcher.IsMatch(word, n)) || (char.IsUpper(word[0]) && _animalNames.Contains(word.ToSearchKey()));
}
