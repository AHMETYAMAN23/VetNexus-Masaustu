using VetNexus.Business.Clinic;
using VetNexus.Business.Field;
using VetNexus.Business.Laboratory;

namespace VetNexus.Business.Reports;

/// <summary>Sütü tanka giremeyecek hayvanların işletmeye verilen listesi.</summary>
internal sealed class MilkBanReport(string farm, IReadOnlyList<WithdrawalRow> rows, DateOnly today) : ClinicReport("Süt kullanım yasağı listesi", $"{farm} · {today.ToText()}")
{
    protected override string Footer => IWithdrawalService.Footnote;

    protected override void Write()
    {
        Text("Aşağıdaki hayvanların sütü belirtilen tarihe kadar sağılıp ayrı toplanmalı; tanka, satışa ve buzağı/kuzu beslemesine verilmemelidir. Belirtilen gün süt yeniden kullanılabilir.");
        Table(rows, "Bugün süt arınmasında hayvan yok.", [new("Hayvan", 1.5), new("İşletme / sahip", 1.8), new("İlaç", 2.2), new("Tanı", 1.8), new("Süt kullanılabilir", 1.8)],
            r => [r.Animal, r.Owner, r.Medicines, r.Diagnoses, r.Milk]);
        Signatures(new SignatureSlot("Veteriner hekim"), new SignatureSlot("Teslim alan (işletme)"));
    }
}

internal sealed class SlaughterReport(string farm, IReadOnlyList<WithdrawalRow> rows, DateOnly day) : ClinicReport("Kurban kontrolü: et arınması süren hayvanlar", $"{farm} · kesim {day.ToText()}")
{
    protected override string Footer => IWithdrawalService.Footnote;

    protected override void Write()
    {
        Text($"Bu hayvanlar {day.ToText()} tarihinde et arınma süresi dolmadığı için kurban/kesim için uygun değildir.");
        Table(rows, "Seçilen tarihte et arınması sürecek hayvan yok.", [new("Hayvan", 1.5), new("İşletme / sahip", 1.8), new("İlaç", 2.2), new("Tanı", 1.8), new("Kesime uygun", 1.2)],
            r => [r.Animal, r.Owner, r.Medicines, r.Diagnoses, Date(r.MeatEnd)]);
    }
}

/// <summary>Yola çıkan veterinerin çıktısı: duraklar, işler, varış saatleri ve şüpheli işletmeler için kontrol listesi.</summary>
internal sealed class FieldListReport(FieldPlan plan, IReadOnlyList<(string Title, FieldTour Tour)> tours)
    : ClinicReport("Saha listesi", $"{plan.Veterinarian.FullName} · {plan.Date.ToText()}")
{
    protected override ReportPaper Paper => ReportPaper.A4Landscape;
    protected override string Footer => "Biyogüvenlik sırası: önce temiz, sonra izlemede, en son şüpheli işletmeler.";

    protected override void Write()
    {
        foreach (var (title, tour) in tours)
        {
            Heading(title);
            Text(tour.Summary);
            Table(tour.Stops, "", [new("Sıra", 0.4, true), new("İşletme", 1.8), new("İlçe / köy", 1.6), new("İşler", 4), new("Varış", 0.6), new("Km", 0.5, true), new("Biyogüvenlik", 1)],
                s => [s.Order.ToString(), s.Farm, s.Place, s.Work, s.Arrival.ToString("HH\\:mm"), s.Km.ToString("0.0", Formatting.Turkish), s.Biosecurity.Text()],
                isBold: s => s.Biosecurity == BiosecurityClass.Suspicious);
        }

        var suspicious = tours.SelectMany(t => t.Tour.Stops).Where(s => s.Biosecurity == BiosecurityClass.Suspicious).ToList();
        if (suspicious.Count == 0) return;
        Heading("Şüpheli işletme ziyaret kontrol listesi");
        foreach (var stop in suspicious)
            Text($"{stop.Farm} ({stop.Place}):  [  ] El, çizme ve ekipman dezenfeksiyonu (giriş ve çıkış)   [  ] Tek kullanımlık tulum ve galoş   [  ] Araç tekerlek dezenfeksiyonu (çıkış)");
    }
}

internal sealed class StewardshipReport(IReadOnlyList<FarmScoreRow> scores, DateOnly today) : ClinicReport("Akılcı antibiyotik kullanım skorları", $"Son 6 ay · {today.ToText()}")
{
    protected override string Footer => "Kritik antibiyotik listesi klinik ayarlarından gelir. Skor klinik kayıtlarına dayanır; resmî denetim belgesi değildir.";

    protected override void Write()
    {
        static bool IsPoor(FarmScoreRow s) => s.Grade is "D" or "E";
        Text("Her ölçüt 0–4 ceza puanı alır: 100 hayvan başına aylık antibiyotik tedavisi, kritik önemdeki antibiyotik oranı ve antibiyogram yapılmadan başlanan tedavi oranı.");
        Table(scores, "Skorlanacak işletme yok.",
            [new("Skor", 0.6), new("İşletme", 2.4), new("İlçe", 1.2), new("Hayvan", 0.8, true), new("Tedavi", 0.8, true), new("Aylık / 100", 1, true), new("Kritik", 0.9, true), new("Antibiyogramsız", 1.4, true)],
            s => [s.Grade, s.Farm, s.District, s.Animals.ToString(), s.Treatments.ToString(), s.MonthlyPer100.ToString("0.#", Formatting.Turkish), $"%{s.CriticalPercent:0}", $"%{s.UntestedPercent:0}"], isBold: IsPoor);
        foreach (var score in scores.Where(IsPoor))
        {
            Heading($"{score.Farm}: {score.Grade} ({score.Score.Points} puan)");
            foreach (var reason in score.Score.Reasons) Text("• " + reason);
        }
    }
}

/// <param name="Applications">Koruyucu hekimlik uygulamaları.</param>
/// <param name="FieldTasks">Saha planlarında tamamlanan işler.</param>
/// <param name="Revenue">Veteriner adına borç yazılan, iptal edilmemiş işlem tutarı.</param>
public sealed record PerformanceRow(string Veterinarian, int Examinations, int Treatments, int Surgeries, int Applications, int FieldTasks, decimal Revenue);

internal sealed class PerformanceReport(IReadOnlyList<PerformanceRow> rows, DateOnly from, DateOnly to) : ClinicReport("Veteriner performans raporu", $"{from.ToText()} – {to.ToText()}")
{
    protected override void Write() =>
        Table(rows, "Bu dönemde kayıt yok.",
            [new("Veteriner", 2.2), new("Muayene", 1, true), new("Tedavi", 0.9, true), new("Operasyon", 1.1, true), new("Koruyucu", 1, true), new("Saha işi", 0.9, true), new("Ciro", 1.5, true)],
            r => [r.Veterinarian, r.Examinations.ToString(), r.Treatments.ToString(), r.Surgeries.ToString(), r.Applications.ToString(), r.FieldTasks.ToString(), r.Revenue.ToMoney()],
            ["Toplam", rows.Sum(r => r.Examinations).ToString(), rows.Sum(r => r.Treatments).ToString(), rows.Sum(r => r.Surgeries).ToString(), rows.Sum(r => r.Applications).ToString(),
                rows.Sum(r => r.FieldTasks).ToString(), rows.Sum(r => r.Revenue).ToMoney()]);
}
