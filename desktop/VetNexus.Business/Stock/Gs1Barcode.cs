using System.Text.RegularExpressions;

namespace VetNexus.Business.Stock;

/// <summary>
/// İlaç kutusundaki GS1 karekodun alanları. Üç yazım okunur: tarayıcının ham metni (değişken alanlar GS ile biter),
/// "(01)...(17)...(10)..." biçimi ve yalnız ürün numarasından oluşan 8/12/13/14 haneli barkod.
/// </summary>
/// <param name="Gtin">Ürün numarası (01), 14 hane.</param>
/// <param name="ExpiresOn">Son kullanma tarihi (17).</param>
/// <param name="LotNo">Parti numarası (10).</param>
public sealed partial record Gs1Barcode(string Gtin, DateOnly? ExpiresOn, string? LotNo)
{
    private const char Separator = '\u001d';

    /// <summary>Alan tanımlayıcısı → veri uzunluğu; değişken uzunlukluda en fazla.</summary>
    private static readonly Dictionary<string, (int Length, bool IsFixed)> Fields = CreateFields();

    private static Dictionary<string, (int, bool)> CreateFields()
    {
        var fields = new Dictionary<string, (int, bool)> { ["00"] = (18, true), ["01"] = (14, true), ["02"] = (14, true), ["20"] = (2, true) };
        foreach (var date in new[] { "11", "12", "13", "15", "16", "17" }) fields[date] = (6, true);
        foreach (var code in new[] { "10", "21", "22", "710", "711", "712", "713", "714" }) fields[code] = (20, false);
        foreach (var count in new[] { "30", "37" }) fields[count] = (8, false);
        foreach (var code in new[] { "240", "241", "90" }) fields[code] = (30, false);
        for (var code = 91; code <= 99; code++) fields[code.ToString()] = (90, false);
        return fields;
    }

    public static Result<Gs1Barcode> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Fail("Karekod boş.");
        // Bazı el tarayıcıları ayırıcıyı yazıyla verir ve başa "]d2" gibi sembol öneki ekler.
        var text = raw.Trim().Replace("<GS>", Separator.ToString()).Replace("{GS}", Separator.ToString());
        text = SymbologyPrefix().Replace(text, "").TrimStart(Separator);

        if (text.Length is 8 or 12 or 13 or 14 && text.All(char.IsAsciiDigit))
            return IsValidGtin(text) ? new Gs1Barcode(text.PadLeft(14, '0'), null, null) : Fail($"Barkodun kontrol hanesi hatalı: {text}");

        var parsed = text.StartsWith('(') ? ParseReadable(text) : ParseRaw(text);
        if (!parsed.IsSuccess) return Fail(parsed.Message);
        var values = parsed.Value;
        if (!values.TryGetValue("01", out var gtin)) return Fail("Karekodda ürün numarası (GTIN, 01) yok.");
        if (!IsValidGtin(gtin)) return Fail($"Ürün numarasının (GTIN) kontrol hanesi hatalı: {gtin}");
        DateOnly? expiresOn = null;
        if (values.TryGetValue("17", out var date) && (expiresOn = ParseDate(date)) is null) return Fail($"Son kullanma tarihi okunamadı: {date}");
        return new Gs1Barcode(gtin, expiresOn, string.IsNullOrWhiteSpace(values.GetValueOrDefault("10")) ? null : values["10"].Trim());
    }

    /// <summary>GTIN kontrol hanesi: sağdan başlayarak 3 ve 1 ağırlıklı toplamı 10'a tamamlar.</summary>
    public static bool IsValidGtin(string? gtin)
    {
        if (gtin is not { Length: 8 or 12 or 13 or 14 } || !gtin.All(char.IsAsciiDigit)) return false;
        var sum = gtin.Reverse().Skip(1).Select((c, i) => (c - '0') * (i % 2 == 0 ? 3 : 1)).Sum();
        return (10 - sum % 10) % 10 == gtin[^1] - '0';
    }

    /// <summary>YYAAGG; gün 00 ise ayın son günüdür.</summary>
    private static DateOnly? ParseDate(string text)
    {
        if (!text.All(char.IsAsciiDigit)) return null;
        var (year, month, day) = (2000 + int.Parse(text[..2]), int.Parse(text[2..4]), int.Parse(text[4..]));
        if (month is < 1 or > 12) return null;
        var lastDay = DateTime.DaysInMonth(year, month);
        return day > lastDay ? null : new DateOnly(year, month, day == 0 ? lastDay : day);
    }

    private static Result<Dictionary<string, string>> ParseRaw(string text)
    {
        var values = new Dictionary<string, string>();
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == Separator)
            {
                i++;
                continue;
            }

            var code = new[] { 2, 3 }.Where(n => i + n <= text.Length).Select(n => text.Substring(i, n)).FirstOrDefault(Fields.ContainsKey);
            if (code is null) return Result<Dictionary<string, string>>.Fail($"Karekodda tanınmayan alan: {text[i..Math.Min(text.Length, i + 4)]}");
            var (length, isFixed) = Fields[code];
            i += code.Length;
            var separator = text.IndexOf(Separator, i);
            var end = isFixed ? i + length : separator < 0 ? text.Length : separator;
            if (end > text.Length || (isFixed && separator >= 0 && separator < end)) return Result<Dictionary<string, string>>.Fail($"Karekodun ({code}) alanı eksik.");
            if (end - i > length) return Result<Dictionary<string, string>>.Fail($"Karekodun ({code}) alanı çok uzun; tarayıcı ayırıcı karakteri göndermiyor olabilir.");
            values.TryAdd(code, text[i..end]);
            i = end;
        }

        return values;
    }

    private static Result<Dictionary<string, string>> ParseReadable(string text)
    {
        var values = new Dictionary<string, string>();
        foreach (Match match in ReadableField().Matches(text))
        {
            var (code, value) = (match.Groups[1].Value, match.Groups[2].Value.Trim());
            if (!Fields.TryGetValue(code, out var field)) return Result<Dictionary<string, string>>.Fail($"Karekodda tanınmayan alan: ({code})");
            if (field.IsFixed ? value.Length != field.Length : value.Length > field.Length)
                return Result<Dictionary<string, string>>.Fail($"Karekodun ({code}) alanının uzunluğu hatalı.");
            values.TryAdd(code, value);
        }

        return values.Count > 0 ? values : Result<Dictionary<string, string>>.Fail("Karekod okunamadı.");
    }

    private static Result<Gs1Barcode> Fail(string message) => Result<Gs1Barcode>.Fail(message);

    [GeneratedRegex("^][A-Za-z][0-9A-Za-z]")] private static partial Regex SymbologyPrefix();
    [GeneratedRegex(@"\((\d{2,4})\)([^()]*)")] private static partial Regex ReadableField();
}
