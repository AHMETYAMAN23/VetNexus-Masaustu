namespace VetNexus.Business.Finance;

public sealed record ChequeRow(
    Guid Id, string Customer, PaymentMethod Type, decimal Amount, DateOnly DueDate, int DaysLeft, string BankOrDebtor, string SerialNo,
    ChequeStatus Status, DateOnly? StatusDate, int? ReceiptNo)
{
    public string Remaining => Status != ChequeStatus.InPortfolio ? "" : DaysLeft < 0 ? $"{-DaysLeft} gün geçti" : DaysLeft == 0 ? "Bugün" : $"{DaysLeft} gün";
    public string Receipt => ReceiptNo?.ToString("D6") ?? "";
}

public interface IChequeService
{
    IReadOnlyList<ChequeRow> List(ChequeStatus? status = null);
    Result MarkCollected(Guid id);

    /// <summary>Tahsilat ters kayıtla geri alınır; kapattığı borçlar yeniden açılır.</summary>
    Result MarkBounced(Guid id);
}

internal sealed class ChequeService(ServiceContext context) : ServiceBase(context), IChequeService
{
    public IReadOnlyList<ChequeRow> List(ChequeStatus? status) => Read(uow =>
        uow.Query<ChequeNote>().AsNoTracking().Include(c => c.Customer).Include(c => c.PaymentEntry).Where(c => status == null || c.Status == status)
            .OrderBy(c => c.Status).ThenBy(c => c.DueDate).ToList()
            .Select(c => new ChequeRow(c.Id, c.Customer.DisplayName, c.Type, c.Amount, c.DueDate, c.DueDate.DayNumber - Today.DayNumber,
                c.BankOrDebtor, c.SerialNo, c.Status, c.StatusDate, c.PaymentEntry.ReceiptNo)).ToList());

    public Result MarkCollected(Guid id) => ChangeStatus(id, ChequeStatus.Collected);
    public Result MarkBounced(Guid id) => ChangeStatus(id, ChequeStatus.Bounced);

    private Result ChangeStatus(Guid id, ChequeStatus status) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<ChequeNote>(id) is not { } cheque) return Result.Fail(NotFound);
        if (cheque.Status != ChequeStatus.InPortfolio) return Result.Fail("Yalnız portföydeki çek ya da senedin durumu değiştirilebilir.");
        cheque.Status = status;
        cheque.StatusDate = Today;
        if (status == ChequeStatus.Collected) return Result.Ok($"{cheque.SerialNo} tahsil edildi olarak işaretlendi.");
        var payment = uow.Find<AccountEntry>(cheque.PaymentEntryId)!;
        uow.Add(payment.Reverse(Now, cheque.Type == PaymentMethod.Cheque ? "karşılıksız çek" : "protestolu senet"));
        return Result.Ok($"{cheque.SerialNo} karşılıksız işaretlendi, {cheque.Amount.ToMoney()} yeniden borç oldu.");
    });
}
