using VetNexus.Business.Finance;

namespace VetNexus.Business.Reports;

/// <summary>Bir müşterinin seçilen dönemdeki hesap hareketleri; önceki hareketler devreden bakiye olur.</summary>
internal sealed class StatementReport(CustomerAccount account, DateOnly from, DateOnly to)
    : ClinicReport("Cari hesap ekstresi", $"{account.Customer} · {from.ToText()} – {to.ToText()}")
{
    protected override void Write()
    {
        var before = account.Statement.LastOrDefault(l => DateOnly.FromDateTime(l.Date) < from)?.Balance ?? 0;
        var lines = account.Statement.Where(l => DateOnly.FromDateTime(l.Date) is var day && day >= from && day <= to).ToList();
        Fields(2, ("Müşteri", account.Customer), ("Devreden bakiye", before.ToMoney()));
        Table(lines, "Bu dönemde hareket yok.",
            [new("Tarih", 1.1), new("Açıklama", 4), new("Borç", 1.2, true), new("Ödeme", 1.2, true), new("Bakiye", 1.3, true)],
            l => [DateOnly.FromDateTime(l.Date).ToText(), l.Description, l.Debt?.ToMoney() ?? "", l.Payment?.ToMoney() ?? "", l.Balance.ToMoney()],
            ["", "Dönem toplamı", lines.Sum(l => l.Debt ?? 0).ToMoney(), lines.Sum(l => l.Payment ?? 0).ToMoney(), (lines.LastOrDefault()?.Balance ?? before).ToMoney()]);
        Note("Artı bakiye müşterinin borcunu, eksi bakiye alacağını gösterir. Bilgi amaçlıdır; resmî belge değildir.");
    }
}

/// <summary>Bütün müşterilerin açık borçları, vadesinin üzerinden geçen güne göre.</summary>
internal sealed class AgingReport(IReadOnlyList<(string Customer, IReadOnlyList<AgingBucket> Buckets)> customers, DateOnly today)
    : ClinicReport("Alacak yaşlandırma raporu", today.ToText())
{
    protected override ReportPaper Paper => ReportPaper.A4Landscape;

    protected override void Write()
    {
        var labels = customers.FirstOrDefault().Buckets?.Select(b => b.Label).ToList() ?? [];
        Table(customers, "Açık borcu olan müşteri yok.", [new("Müşteri", 2.4), .. labels.Select(l => new ReportColumn(l, 1.1, true)), new("Toplam", 1.2, true)],
            c => [c.Customer, .. c.Buckets.Select(b => b.Amount.ToMoney()), c.Buckets.Sum(b => b.Amount).ToMoney()],
            ["Toplam", .. labels.Select((_, i) => customers.Sum(c => c.Buckets[i].Amount).ToMoney()), customers.Sum(c => c.Buckets.Sum(b => b.Amount)).ToMoney()]);
        Note("Ödemeler vadesi en eski borçtan başlayarak düşülmüştür.");
    }
}

internal sealed class ReceiptReport(Receipt receipt) : ClinicReport("Tahsilat makbuzu", receipt.Customer)
{
    protected override ReportPaper Paper => ReportPaper.A5Landscape;
    protected override string Badge => $"No {receipt.No:D6}{(receipt.IsCancelled ? "\nİPTAL EDİLDİ" : "")}";
    protected override string Footer => Receipt.Disclaimer;

    protected override void Write()
    {
        Fields(2, ("Sayın", receipt.Customer), ("Tarih", receipt.Date.ToText()), ("Tutar", receipt.Amount.ToMoney()), ("Ödeme türü", receipt.Method.Text()),
            ("Yazıyla", receipt.AmountInWords), ("Açıklama", receipt.Description));
        if (receipt.Cheque is { } cheque) Fields(1, ("Çek / senet", cheque));
        Heading("Kapatılan borçlar");
        Table(receipt.PaidDebts, "Açık borç kapatılmadı; tutar hesaba avans olarak işlendi.", [new("Tarih", 1), new("Borç", 3.4), new("Borç tutarı", 1.2, true), new("Kapanan", 1.2, true)],
            d => [d.Date.ToText(), d.Description, d.DebtAmount.ToMoney(), d.PaidAmount.ToMoney()]);
        Fields(1, ("Güncel bakiye", receipt.CurrentBalance.ToMoney()));
        Signatures(new SignatureSlot("Tahsil eden", receipt.CollectedBy));
    }
}

internal sealed class DayEndReport(CashReport report) : ClinicReport("Gün sonu kasa raporu", report.Day.ToText())
{
    protected override void Write()
    {
        Heading("Nakit kasa");
        Fields(2, ("Açılış", report.Opening.ToMoney()), ("Nakit tahsilat", report.CashIn.ToMoney()), ("Nakit gider ve iptal", report.CashOut.ToMoney()), ("Kapanış", report.Closing.ToMoney()));
        if (report.CancelledCash > 0) Note($"Çıkışa nakit tahsilat iptali dahildir: {report.CancelledCash.ToMoney()}");
        Heading("Ödeme türüne göre tahsilatlar");
        Table(report.Payments, "Tahsilat yok.", [new("Tür", 3), new("Adet", 1, true), new("Tutar", 1.6, true)], p => [p.Method.Text(), p.Count.ToString(), p.Amount.ToMoney()],
            ["Toplam", report.Payments.Sum(p => p.Count).ToString(), report.Payments.Sum(p => p.Amount).ToMoney()]);
        Heading("Giderler");
        Table(report.Expenses, "Gider yok.", [new("Kategori", 1.4), new("Açıklama", 3), new("Belge", 1), new("Ödeme", 1), new("Tutar", 1.3, true)],
            e => [e.Category.Text(), e.Description, e.DocumentNo ?? None, e.Method.Text(), e.Amount.ToMoney()], ["Toplam", "", "", "", report.Expenses.Sum(e => e.Amount).ToMoney()]);
        Heading("Veteriner bazında ciro");
        Table(report.Revenues, "Bu gün borç yazılan işlem yok.", [new("Veteriner", 3), new("İşlem", 1, true), new("Ciro", 1.6, true)], r => [r.Veterinarian, r.Count.ToString(), r.Amount.ToMoney()]);
        Heading("Günün işlemleri");
        Table(report.Entries.OrderBy(e => e.Date).ToList(), "İşlem yok.", [new("Saat", 0.7), new("Müşteri", 1.8), new("Tür", 1.1), new("Açıklama", 2.6), new("Borç", 1.2, true), new("Tahsilat", 1.2, true)],
            e => [e.Date.ToString("HH:mm"), e.Customer, e.Kind.Text(), (e.IsCancelled ? "(iptal) " : "") + e.Description, e.Debt?.ToMoney() ?? "", e.Payment?.ToMoney() ?? ""]);
    }
}
