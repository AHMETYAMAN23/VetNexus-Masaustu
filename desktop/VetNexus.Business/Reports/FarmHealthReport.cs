using VetNexus.Business.Clinic;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Reports;

/// <summary>Bir işletmenin dönem içindeki klinik kayıtlarından çıkan sayılar.</summary>
/// <param name="Deaths">Ölüm nedeniyle çıkan hayvanlar ve kanatlı ölüm adetleri.</param>
/// <param name="Diagnoses">Muayene ve tedavilerde yazılan tanılar, kaç hayvanda görüldükleriyle; çoktan aza.</param>
internal sealed record FarmHealth(
    Farm Farm, int HeadCount, int Examinations, int Treatments, int Surgeries, int Applications, int PositiveTests, int Deaths, IReadOnlyList<(string Diagnosis, int Animals)> Diagnoses);

/// <summary>İşletme sahibine verilen sağlık özeti. Yorum içermez; yalnız kayıtlardaki sayılar ve bekleyen işler yazılır.</summary>
internal sealed class FarmHealthReport(FarmHealth health, IReadOnlyList<PreventiveRow> overdue, IReadOnlyList<WithdrawalRow> withdrawals, FarmScoreRow? score, DateOnly from, DateOnly to)
    : ClinicReport("İşletme sağlık raporu", $"{health.Farm.Name} · {from.ToText()} – {to.ToText()}")
{
    private const int MaxDiagnoses = 10;

    protected override string Footer => "Bu rapor klinik kayıtlarına dayanır; veteriner hekim değerlendirmesi yerine geçmez.";

    protected override void Write()
    {
        var farm = health.Farm;
        Fields(2, ("Sahibi", farm.Customer.DisplayName), ("İlçe / köy", $"{farm.District} / {farm.Village}"), ("İşletme türü", farm.Type.Text()), ("Sorumlu veteriner", farm.ResponsibleVeterinarian?.FullName),
            ("Kayıtlı hayvan", health.HeadCount.ToString()), ("Akılcı antibiyotik skoru", score is null ? None : $"{score.Grade} ({score.Score.Points} puan, son 6 ay)"));
        Heading("Dönem içindeki işlemler");
        Fields(2, ("Muayene", health.Examinations.ToString()), ("Tedavi", health.Treatments.ToString()), ("Operasyon", health.Surgeries.ToString()), ("Koruyucu uygulama", health.Applications.ToString()),
            ("Pozitif tahlil", health.PositiveTests.ToString()), ("Ölüm", health.Deaths.ToString()));
        Heading("En sık tanılar");
        Table(health.Diagnoses.Take(MaxDiagnoses).ToList(), "Bu dönemde tanı yazılmamış.", [new("Tanı", 4), new("Hayvan", 1, true)], d => [d.Diagnosis, d.Animals.ToString()]);
        Heading("Geciken koruyucu işlemler");
        Table(overdue.GroupBy(r => r.Procedure).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToList(), "Geciken işlem yok.",
            [new("İşlem", 3), new("Hayvan", 1, true), new("En uzun gecikme", 1.4, true)], g => [g.Key, g.Count().ToString(), $"{-g.Min(r => r.DaysLeft)} gün"]);
        Heading("Süren arınma süreleri");
        Table(withdrawals, "Arınmada hayvan yok.", [new("Hayvan", 1.5), new("İlaç", 2.5), new("Süt", 1.4), new("Et", 1.4)], r => [r.Animal, r.Medicines, r.Milk, Date(r.MeatEnd)]);
    }
}
