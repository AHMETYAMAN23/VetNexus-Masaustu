using System.Text;
using VetNexus.Business.Ai;

namespace VetNexus.Business.Clinic;

public sealed record HomeMedicine(string Name, string Dose, string Route, int TimesPerDay, DateOnly LastDay);

/// <summary>Taburcu talimatının dayandığı kayıtlar; kişi adı, telefon ve kimlik numarası içermez.</summary>
public sealed record DischargeFacts(
    string Kind, string Age, bool IsFarmAnimal, DateOnly DischargedOn, string? Surgery, IReadOnlyList<string> Notes, IReadOnlyList<HomeMedicine> Medicines,
    IReadOnlyList<(string Medicine, Withdrawal Ends)> Withdrawals, DateOnly CheckupDate);

/// <summary>
/// Taburcu talimatını kayıtlardan şablonla yazar. İlaç saati, kontrol günü ve arınma tarihleri yalnız kayıttaki değerlerdir.
/// </summary>
public static class DischargeWriter
{
    private const int SurgeryCheckupDays = 10, GeneralCheckupDays = 7;

    /// <summary>Operasyondan sonra 10, diğer yatışlarda 7. gün; evde süren ilaç daha geç bitiyorsa bitişin ertesi günü.</summary>
    public static DateOnly CheckupDate(DateOnly dischargedOn, IEnumerable<DateOnly> medicineEnds, bool hadSurgery)
    {
        var usual = dischargedOn.AddDays(hadSurgery ? SurgeryCheckupDays : GeneralCheckupDays);
        var last = medicineEnds.DefaultIfEmpty(DateOnly.MinValue).Max();
        return last >= usual ? last.AddDays(1) : usual;
    }

    public static string DoseTimes(int timesPerDay) => timesPerDay switch
    {
        <= 1 => "her gün 08:00",
        2 => "08:00 ve 20:00",
        3 => "08:00, 16:00 ve 24:00",
        4 => "06:00, 12:00, 18:00 ve 24:00",
        _ => $"günde {timesPerDay} kez, eşit aralıklarla"
    };

    /// <summary>Beslenme, belirti ve bakım bölümlerinin hazır metni.</summary>
    public static DischargeAdvice StandardAdvice(DischargeFacts facts)
    {
        var hadSurgery = facts.Surgery is not null;
        return new DischargeAdvice(
            facts.IsFarmAnimal
                ? "Yemini ve suyunu her zamanki gibi verin; ilk 2–3 gün yem yiyip yemediğini ve geviş getirmesini izleyin. Temiz su her zaman bulunsun."
                : hadSurgery
                    ? "Eve döndüğü gün az miktarda, kolay sindirilen mama verin; ertesi günden itibaren normal mamasına geçebilirsiniz. Temiz su her zaman açık olsun."
                    : "Normal mamasını az az ve sık aralıklarla verin. Temiz su her zaman açık olsun.",
            "Şunlardan birini görürseniz beklemeden kliniği arayın: 24 saatten uzun süren iştahsızlık, kusma veya ishal, belirgin halsizlik, nefes almada zorluk, ateş"
                + (hadSurgery ? ", dikiş yerinde kızarıklık, şişlik, akıntı veya açılma." : "."),
            hadSurgery
                ? $"{facts.Surgery} sonrası ilk 10 gün koşmasına, zıplamasına ve dikişlerini yalamasına izin vermeyin (gerekirse koruyucu yaka kullanın)."
                : "Birkaç gün sakin ve sıcak bir yerde dinlenmesini sağlayın.");
    }

    /// <param name="facts">Kayıtlar.</param>
    /// <param name="advice">Yapay zekanın hastaya uyarladığı öneriler; yoksa ya da bölümü boşsa hazır metin kullanılır.</param>
    public static string Write(DischargeFacts facts, DischargeAdvice? advice = null)
    {
        var text = new StringBuilder();
        void Section(string title, string content)
        {
            if (content.Length == 0) return;
            if (text.Length > 0) text.AppendLine().AppendLine();
            text.AppendLine(title).Append(content);
        }

        var standard = StandardAdvice(facts);
        Section("İLAÇLAR VE SAATLERİ", Medicines(facts));
        Section("BESLENME", advice?.Feeding ?? standard.Feeding!);
        Section("DİKKAT EDİLECEK BELİRTİLER", advice?.Symptoms ?? standard.Symptoms!);
        Section("GENEL BAKIM", advice?.Care ?? standard.Care + (facts.Notes.Count > 0 ? $" Klinikteki son durum: {facts.Notes[^1]}" : ""));
        Section("KONTROL", $"Kontrol muayenesi: {facts.CheckupDate.ToString("d MMMM yyyy dddd", Formatting.Turkish)}. Randevu için kliniği arayın.");
        Section("ARINMA UYARISI", WithdrawalText(facts));
        return text.ToString();
    }

    private static string Day(DateOnly date) => date.ToString("d MMMM yyyy", Formatting.Turkish);

    private static string Medicines(DischargeFacts facts)
    {
        if (facts.Medicines.Count == 0) return "Evde verilecek ilaç yok.";
        var lines = facts.Medicines.Select(m => $"• {m.Name}: {m.Dose}, {m.Route.ToLower(Formatting.Turkish)}, {DoseTimes(m.TimesPerDay)}; {Day(m.LastDay)} tarihine kadar "
            + $"({m.LastDay.DayNumber - facts.DischargedOn.DayNumber + 1} gün).");
        return string.Join(Environment.NewLine, lines) + Environment.NewLine
            + "Dozu atlamayın, ilacı kendiliğinden kesmeyin; unutursanız bir sonraki saati bekleyin, çift doz vermeyin.";
    }

    private static string WithdrawalText(DischargeFacts facts)
    {
        var lines = facts.Withdrawals.Select(w =>
        {
            var parts = new[] { ("sütü", w.Ends.Milk), ("eti", w.Ends.Meat), ("yumurtası", w.Ends.Egg) }.Where(p => p.Item2 is not null).Select(p => $"{p.Item1} {Day(p.Item2!.Value)}");
            return $"• {w.Medicine}: {string.Join(", ", parts)} tarihine kadar insan tüketimine verilmemeli, satılmamalı.";
        }).ToList();
        return lines.Count == 0 ? "" : string.Join(Environment.NewLine, lines) + Environment.NewLine
            + "Bu süre içinde sağılan süt dökülmeli; hayvan kesime gönderilmemelidir.";
    }
}
