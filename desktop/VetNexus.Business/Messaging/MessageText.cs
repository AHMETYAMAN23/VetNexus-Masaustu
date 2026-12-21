using System.Text.RegularExpressions;

namespace VetNexus.Business.Messaging;

/// <summary>Şablon değişkenleri ve metin kuralları. Değeri bilinmeyen değişken metinde kalır; eksik bilgi önizlemede görünür.</summary>
public static partial class MessageText
{
    public const string ClinicName = "VetNexus Veteriner Kliniği";
    public const string Customer = "MusteriAdi", Animal = "HayvanAdi", Procedure = "IslemAdi", Date = "Tarih", Time = "Saat", Amount = "Tutar", Product = "Urun", Clinic = "KlinikAdi";
    private const int ShownAnimals = 3;

    /// <summary>GSM 7 bit alfabesi; bunun dışında bir harf (ı, ğ, ş…) varsa SMS 70 karaktere iner.</summary>
    private const string Gsm = "@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿abcdefghijklmnopqrstuvwxyzäöñüà";

    public static IReadOnlyList<string> Variables(MessageTemplateType type) => type switch
    {
        MessageTemplateType.VaccineReminder => [Customer, Animal, Procedure, Date, Clinic],
        MessageTemplateType.AppointmentConfirmation => [Customer, Animal, Date, Time, Clinic],
        MessageTemplateType.DebtReminder => [Customer, Amount, Clinic],
        MessageTemplateType.WithdrawalEnded => [Customer, Animal, Product, Date, Clinic],
        MessageTemplateType.DischargeInstruction => [Customer, Animal, Date, Clinic],
        _ => [Customer, Animal, Clinic]
    };

    [GeneratedRegex(@"\{([A-Za-z]+)\}")]
    private static partial Regex VariablePattern();

    public static IReadOnlyList<string> UsedVariables(string text) => VariablePattern().Matches(text).Select(m => m.Groups[1].Value).Distinct().ToList();

    public static string Fill(string template, IReadOnlyDictionary<string, string> values) => VariablePattern().Replace(template, m =>
        m.Groups[1].Value is var name && values.TryGetValue(name, out var value) && value.Length > 0 ? value : name == Clinic ? ClinicName : m.Value);

    /// <summary>Değişkenleri ekranda yazıldığı gibi listeler: {MusteriAdi}, {Tarih}.</summary>
    public static string Describe(IEnumerable<string> variables) => string.Join(", ", variables.Select(v => $"{{{v}}}"));

    /// <summary>Metnin kaç SMS'e bölüneceği.</summary>
    public static int SmsParts(string text)
    {
        var (single, multiple) = text.All(Gsm.Contains) ? (160, 153) : (70, 67);
        return text.Length == 0 ? 0 : text.Length <= single ? 1 : (int)Math.Ceiling(text.Length / (double)multiple);
    }

    /// <summary>Tek hayvanda adı, çoğunda "4 hayvanınız (Karabaş, Pamuk, Boncuk…)".</summary>
    public static string AnimalSummary(IEnumerable<string> names)
    {
        var list = names.Distinct().Order(StringComparer.Create(Formatting.Turkish, true)).ToList();
        return list.Count switch
        {
            0 => "hayvanınız",
            1 => list[0],
            _ => $"{list.Count} hayvanınız ({string.Join(", ", list.Take(ShownAnimals))}{(list.Count > ShownAnimals ? "…" : "")})"
        };
    }

    /// <summary>Kedi, köpek ve atta ad; diğerlerinde küpe ya da parti numarası.</summary>
    public static string NameOf(RegisteredAnimal animal) => !animal.Kind.HasEarTag() && animal is Animal { Name: { Length: > 0 } name } ? name : animal.Identity;

    public static string DateText(DateOnly date) => date.ToString("d MMMM yyyy", Formatting.Turkish);
}
