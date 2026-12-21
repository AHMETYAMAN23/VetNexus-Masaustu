using System.ComponentModel;

namespace VetNexus.Business.Finance;

/// <summary>Hareketin ekranda görünen işlem türü.</summary>
public enum AccountEntryKind
{
    [Description("Muayene")] Examination,
    [Description("Koruyucu işlem")] Preventive,
    [Description("Operasyon")] Surgery,
    [Description("Yatış")] Hospitalization,
    [Description("Tedavi")] Treatment,
    [Description("Ürün satışı")] ProductSale,
    [Description("Diğer")] Other,
    [Description("Tahsilat")] Payment,
    [Description("İptal")] Cancellation
}

public enum Period
{
    [Description("Bugün")] Today,
    [Description("Bu hafta")] ThisWeek,
    [Description("Bu ay")] ThisMonth,
    [Description("Tarih aralığı")] Custom
}

public enum AccountListFilter
{
    [Description("Bakiyesi olan")] WithBalance,
    [Description("Vadesi geçen")] Overdue,
    [Description("Tümü")] All
}

/// <summary>İptal edilmemiş borç ve ödemelerin adedi ile tutarı.</summary>
public sealed record PeriodTotals(int DebtCount, decimal Debt, int PaymentCount, decimal Payment);

public sealed record AccountSummary(
    PeriodTotals Today, PeriodTotals Week, PeriodTotals Month, decimal OpenReceivables, decimal Overdue, decimal MonthExpenses, int ChequesDueSoon)
{
    public decimal MonthNet => Month.Payment - MonthExpenses;
}

public sealed record EntryFilter(
    Period Period = Period.ThisMonth, DateOnly? From = null, DateOnly? To = null, Guid? CustomerId = null, Guid? VeterinarianId = null, AccountEntryKind? Kind = null);

public sealed record EntryRow(
    Guid Id, DateTime Date, string Customer, string? Veterinarian, AccountEntryKind Kind, string Description, decimal? Debt, decimal? Payment,
    DateOnly? DueDate, PaymentMethod? PaymentMethod, int? ReceiptNo, string? Animal, bool IsCancelled)
{
    public string Status => IsCancelled ? "İptal edildi" : "";
    public string Receipt => ReceiptNo is { } no ? no.ToString("D6") : "";
    public bool CanCancel => !IsCancelled && Kind != AccountEntryKind.Cancellation;
}

public sealed record EntryList(DateOnly From, DateOnly To, IReadOnlyList<EntryRow> Rows, PeriodTotals Totals);

public sealed record CustomerAccountRow(
    Guid CustomerId, string Customer, string Farms, string? District, decimal TotalDebt, decimal TotalPayment, decimal Balance,
    decimal Overdue, int? OldestDebtDays, DateOnly? LastPaymentOn);

/// <summary>Ters kayıt asıl hareketin tersine işlenir: borç iptali ödeme, ödeme iptali borç sütununda görünür.</summary>
public sealed record StatementLine(DateTime Date, string Description, decimal? Debt, decimal? Payment, decimal Balance);

/// <summary>Açık bakiyenin vadeye göre dağılımı; kovaların toplamı bakiyeye eşittir.</summary>
public sealed record AgingBucket(string Label, decimal Amount);

public sealed record CustomerAccount(
    Guid CustomerId, string Customer, decimal Balance, int DefaultDueDays, IReadOnlyList<EntryRow> Entries,
    IReadOnlyList<StatementLine> Statement, IReadOnlyList<AgingBucket> Aging);

/// <param name="SourceType">Tedavi için <see cref="SourceTypes.Treatment"/>, diğerinde boş.</param>
public sealed record DebtForm(Guid CustomerId, decimal Amount, string Description, DateOnly DueDate, string? SourceType = null);

/// <summary>Çek ve senette vade, banka/borçlu ve seri no zorunludur.</summary>
public sealed record PaymentForm(
    Guid CustomerId, decimal Amount, PaymentMethod Method, string? Description = null, DateOnly? ChequeDueDate = null, string? BankOrDebtor = null, string? SerialNo = null);

public sealed record ReceiptLine(DateOnly Date, string Description, decimal DebtAmount, decimal PaidAmount);

/// <summary>Tahsilat makbuzu; resmî e-fatura ya da e-SMM yerine geçmez.</summary>
public sealed record Receipt(
    int No, DateTime Date, string Customer, decimal Amount, string AmountInWords, PaymentMethod Method, string? Cheque,
    IReadOnlyList<ReceiptLine> PaidDebts, decimal CurrentBalance, string CollectedBy, string Description, bool IsCancelled)
{
    public const string Disclaimer = "Bu belge resmî e-fatura / e-SMM değildir; yalnızca tahsilatın alındığını gösterir.";
}
