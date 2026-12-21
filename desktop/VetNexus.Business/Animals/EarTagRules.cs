using System.Text.RegularExpressions;

namespace VetNexus.Business.Animals;

/// <summary>Küpe numarası biçimi (XX99-99999), hızlı arama ve seri aralığı.</summary>
public static partial class EarTagRules
{
    public const int MaxSeries = 500;

    /// <summary>Son hanelerle aramada en az bu kadar rakam gerekir.</summary>
    public const int MinSearchDigits = 4;

    public const string FormatHint = "Beklenen biçim: XX99-99999";

    public static bool IsValid(string? tag) => tag is not null && TagPattern().IsMatch(tag);

    /// <summary>Boşluk ve tire olmadan yazılan numarayı ("tr230001234") kayıt biçimine çevirir; tanınmazsa büyük harfe çevirip bırakır.</summary>
    public static string? Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var upper = text.Trim().ToUpperInvariant();
        if (IsValid(upper)) return upper;
        var match = CompactPattern().Match(new string(upper.Where(c => c is not (' ' or '-' or '.')).ToArray()));
        return match.Success ? $"{match.Groups[1].Value}-{match.Groups[2].Value}" : upper;
    }

    public static string Digits(string? text) => new((text ?? "").Where(char.IsAsciiDigit).ToArray());

    /// <summary>"TR23-0001" ile "TR23-0020" arasındaki bütün numaralar.</summary>
    public static Result<List<string>> Range(string? first, string? last)
    {
        if (Normalize(first) is not { } start || Normalize(last) is not { } end || !IsValid(start) || !IsValid(end))
            return Result<List<string>>.Fail("Başlangıç ve bitiş küpe numarası XX99-99999 biçiminde olmalıdır.");
        var (prefix, startNo) = (start[..5], start[5..]);
        var endNo = end[5..];
        if (prefix != end[..5] || startNo.Length != endNo.Length)
            return Result<List<string>>.Fail("Başlangıç ve bitiş küpe numaralarının ön eki ve hane sayısı aynı olmalıdır.");
        var from = int.Parse(startNo);
        var count = int.Parse(endNo) - from + 1;
        if (count < 1) return Result<List<string>>.Fail("Bitiş küpe numarası başlangıçtan küçük olamaz.");
        if (count > MaxSeries) return Result<List<string>>.Fail($"Tek seferde en fazla {MaxSeries} hayvan eklenebilir.");
        return Enumerable.Range(from, count).Select(n => prefix + n.ToString().PadLeft(startNo.Length, '0')).ToList();
    }

    [GeneratedRegex(@"^[A-Z]{2}[0-9]{2}-[0-9]{4,9}$")] private static partial Regex TagPattern();
    [GeneratedRegex(@"^([A-Z]{2}[0-9]{2})([0-9]{4,9})$")] private static partial Regex CompactPattern();
}
