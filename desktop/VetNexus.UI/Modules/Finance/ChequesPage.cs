using DevExpress.XtraEditors;
using VetNexus.Business.Finance;

namespace VetNexus.UI.Modules.Finance;

public sealed class ChequesPage : ModulePage
{
    private readonly IChequeService _service;
    private readonly DataGrid _grid = new();
    private readonly Choice<ChequeStatus?> _status;
    private readonly SimpleButton _collected, _bounced;

    public ChequesPage(IChequeService service, ICurrentUser user) : base("Çek ve senetler")
    {
        _service = service;
        var canEdit = user.Can(Permission.EditRecords);
        _collected = Command("Tahsil edildi", () => WithSelected<ChequeRow>(_grid, c =>
            Execute(() => _service.MarkCollected(c.Id), $"{c.SerialNo} seri numaralı {c.Type.Text().ToLower(Formatting.Turkish)} tahsil edildi olarak işaretlensin mi?")), ButtonKind.Primary, canEdit);
        _bounced = Command("Karşılıksız", () => WithSelected<ChequeRow>(_grid, c =>
            Execute(() => _service.MarkBounced(c.Id), $"{c.SerialNo} karşılıksız işaretlenecek ve {c.Amount.ToMoney()} tahsilat geri alınacak. Emin misiniz?")), ButtonKind.Danger, canEdit);
        ExcelCommand(_grid);
        var filters = Bar();
        _status = Filter(Choices.OfEnum<ChequeStatus>("Tümü"), 140, "Durum", filters);

        _grid.Date("Vade", nameof(ChequeRow.DueDate)).Column("Kalan", nameof(ChequeRow.Remaining), 70).Column("Tür", nameof(ChequeRow.Type), 50)
            .Column("Müşteri", nameof(ChequeRow.Customer), 140).Column("Banka / borçlu", nameof(ChequeRow.BankOrDebtor), 150)
            .Column("Seri no", nameof(ChequeRow.SerialNo), 80).Money("Tutar", nameof(ChequeRow.Amount)).Column("Durum", nameof(ChequeRow.Status), 75)
            .Date("Durum tarihi", nameof(ChequeRow.StatusDate)).Column("Makbuz", nameof(ChequeRow.Receipt), 60).Total(nameof(ChequeRow.Amount));
        _grid.RowColor = row => row switch
        {
            ChequeRow { Status: ChequeStatus.Bounced } => Theme.ErrorBack,
            ChequeRow { Status: ChequeStatus.InPortfolio, DaysLeft: <= 7 } => Theme.WarningBack,
            _ => null
        };
        _grid.SelectionChanged += (_, _) => UpdateCommands();
        Body.Controls.Add(_grid);
        Body.Controls.Add(filters);
        UpdateCommands();
    }

    private void UpdateCommands() => _collected.Enabled = _bounced.Enabled = _grid.Selected<ChequeRow>() is { Status: ChequeStatus.InPortfolio };

    public override void Reload()
    {
        var status = _status.Value;
        Fetch(() => _service.List(status), rows =>
        {
            _grid.SetRows(rows);
            UpdateCommands();
            Idle($"{rows.Count} çek/senet, portföyde {rows.Where(r => r.Status == ChequeStatus.InPortfolio).Sum(r => r.Amount).ToMoney()}");
        });
    }
}
