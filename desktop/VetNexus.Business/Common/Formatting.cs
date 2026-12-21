using System.Globalization;

namespace VetNexus.Business.Common;

/// <summary>Mesaj ve raporlarda kullanılan Türkçe biçimler.</summary>
public static class Formatting
{
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string ToMoney(this decimal amount) => amount.ToString("N2", Turkish) + " TL";
    public static string ToAmount(this decimal amount) => amount.ToString("0.####", Turkish);
    public static string ToAmount(this decimal amount, StockUnit unit) => $"{amount.ToAmount()} {unit.Text().ToLower(Turkish)}";
    public static string ToText(this DateOnly date) => date.ToString("dd.MM.yyyy", Turkish);
    public static string ToText(this DateTime date) => date.ToString("dd.MM.yyyy HH:mm", Turkish);

    /// <summary>Yaşın okunur yazımı: "12 gün", "5 ay", "3 yıl 2 ay".</summary>
    public static string ToAgeText(this int days)
    {
        if (days < 60) return $"{Math.Max(days, 0)} gün";
        var months = (int)(days / 30.44);
        if (months < 24) return $"{months} ay";
        return months % 12 == 0 ? $"{months / 12} yıl" : $"{months / 12} yıl {months % 12} ay";
    }

    public static string ToText(this DayOfWeek day) => Turkish.TextInfo.ToTitleCase(Turkish.DateTimeFormat.GetDayName(day));

    /// <summary>Türkçe harfleri sadeleştirilmiş küçük harfli metin; "Pnömoni" ile "PNOMONI" aynı sayılsın diye.</summary>
    public static string ToSearchKey(this string? text)
    {
        var decomposed = (text ?? "").Trim().ToLower(Turkish).Replace('ı', 'i').Normalize(System.Text.NormalizationForm.FormD);
        return new string(decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    /// <summary>Türkçe büyük/küçük harf kurallarıyla arama; boş arama her metinle eşleşir.</summary>
    public static bool Matches(this string? text, string? search) =>
        string.IsNullOrWhiteSpace(search) || Turkish.CompareInfo.IndexOf(text ?? "", search.Trim(), CompareOptions.IgnoreCase) >= 0;
}
