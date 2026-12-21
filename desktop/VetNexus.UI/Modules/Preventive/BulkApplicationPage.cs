using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Preventive;

namespace VetNexus.UI.Modules.Preventive;

/// <summary>Bir işletmedeki hayvanlara aynı koruyucu işlemi tek seferde uygulama ve geri alma.</summary>
public sealed class BulkApplicationPage : ModulePage
{
    private readonly IBulkApplicationService _service;
    private readonly DataGrid _targets = new(), _done = new();
    private readonly Choice<Guid?> _procedure, _farm, _veterinarian, _product, _doneFarm;
    private readonly Choice<Sex?> _sex;
    private readonly DateTimeInput _date = new(DateTime.Now);
    private readonly NumberInput _price = new(0, 0, 1_000_000, 2);
    private readonly CheckEdit _acceptsRisk = new() { Text = "Gebelik riskini onaylıyorum" };
    private readonly LabelControl _note = Theme.Label("", Theme.SmallFont, Theme.MutedText), _summary = Theme.Label("", Theme.BoldFont);
    private readonly SimpleButton _apply, _undo;
    private readonly DateInput _from, _to;
    private readonly System.Windows.Forms.Timer _previewTimer = new() { Interval = 250 };
    private readonly Guid? _currentVeterinarianId;
    private int _previewVersion;

    public BulkApplicationPage(IBulkApplicationService service, IFarmService farms, ICurrentUser user) : base("Toplu işlem")
    {
        _service = service;
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        var canEdit = user.Can(Permission.EditRecords);

        var target = Bar();
        _procedure = Filter(Choices.OfLookup(service.Procedures(), "Seçin"), 330, "Koruyucu işlem", target, LoadTargets);
        _farm = Filter(Choices.OfLookup(farms.Lookup(), "Seçin"), 220, "İşletme", target, LoadTargets);
        _sex = Filter(Choices.OfEnum<Sex>("Hepsi"), 110, "Cinsiyet", target, LoadTargets);
        var how = Bar();
        _veterinarian = Filter(Choices.OfLookup([], "Seçin"), 170, "Veteriner", how, () => { });
        _product = Filter(Choices.OfLookup(service.Products(), "Ürün yok"), 230, "Ürün", how, SchedulePreview);
        Filter(_date, 160, "Tarih", how, () => { });
        Filter(_price, 110, "Hayvan başı fiyat (TL)", how, SchedulePreview);
        Filter(_acceptsRisk, bar: how, onChange: SchedulePreview);

        _targets.EnableChecks().Column("Hayvan", nameof(BulkTarget.Animal), 110).Column("Cinsiyet", nameof(BulkTarget.Sex), 60).Column("Yaş", nameof(BulkTarget.Age), 80)
            .Column("Baş sayısı", nameof(BulkTarget.HeadCount), 60, "N0").Date("Son uygulama", nameof(BulkTarget.LastApplied)).Column("Uyarı", nameof(BulkTarget.Warning), 170);
        _targets.RowColor = row => row is BulkTarget { Warning.Length: > 0 } ? Theme.WarningBack : null;
        _targets.CheckedChanged += (_, _) => SchedulePreview();

        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 8, 0, 2) };
        _apply = Command("Seçilenlere uygula", Apply, ButtonKind.Primary, canEdit, footer);
        _summary.Margin = new Padding(8, 8, 0, 0);
        footer.Controls.Add(_summary);
        _note.Margin = new Padding(2, 2, 0, 6);
        target.SetFlowBreak(target.Controls[^1], true);
        target.Controls.Add(_note);

        _done.Time("Tarih", nameof(BulkRow.Date)).Column("İşletme", nameof(BulkRow.Farm), 130).Column("İşlem", nameof(BulkRow.Procedure), 170).Column("Ürün", nameof(BulkRow.Product), 110)
            .Column("Veteriner", nameof(BulkRow.Veterinarian), 95).Column("Hayvan", nameof(BulkRow.AnimalCount), 55, "N0").Money("Hayvan başı", nameof(BulkRow.UnitPrice))
            .Money("Toplam borç", nameof(BulkRow.Total)).Column("Durum", nameof(BulkRow.Status), 80);
        var history = Bar();
        _undo = Command("Geri al", () => WithSelected<BulkRow>(_done, r => Execute(() => _service.Undo(r.Id),
            $"{r.Farm}: {r.AnimalCount} hayvana yapılan {r.Procedure} geri alınacak. Uygulama kayıtları silinir, stok iade edilir, borç ters kayıtla kapanır. Emin misiniz?")),
            ButtonKind.Danger, canEdit, history);
        _done.SelectionChanged += (_, _) => _undo.Enabled = _done.Selected<BulkRow>() is { CanUndo: true };
        ExcelCommand(_done, history);
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-90))), 115, "Tarih aralığı", history);
        _to = Filter(new DateInput(), 115, bar: history);
        _doneFarm = Filter(Choices.OfLookup(farms.Lookup(), "Tümü"), 200, "İşletme", history);

        var tabs = Tabs();
        Tab(tabs, "Yeni toplu işlem", _targets, footer, how, target);
        Tab(tabs, "Yapılan işlemler", _done, history);
        Body.Controls.Add(tabs);
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();
            ShowPreview();
        };
        Disposed += (_, _) => _previewTimer.Dispose();
    }

    public override void Reload()
    {
        var (from, to, farm) = (_from.Required, _to.Required, _doneFarm.Value);
        Fetch(() => _service.List(from, to, farm), rows =>
        {
            _done.SetRows(rows);
            _undo.Enabled = _done.Selected<BulkRow>() is { CanUndo: true };
            Idle($"{rows.Count(r => !r.IsUndone):N0} toplu işlem. Geri alma yalnız kaydedildiği gün yapılabilir.");
        });
        LoadTargets();
    }

    private void LoadTargets()
    {
        if (_procedure.Value is not { } procedure || _farm.Value is not { } farm)
        {
            _targets.SetRows(Array.Empty<BulkTarget>());
            _note.Text = "Önce işlemi ve işletmeyi seçin.";
            SchedulePreview();
            return;
        }

        var result = _service.Targets(new BulkFilter(procedure, farm, _sex.Value));
        _note.Text = result.Note;
        _veterinarian.Refill(result.Veterinarians, "Seçin");
        if (_veterinarian.Value is null) _veterinarian.Value = _currentVeterinarianId;
        _product.Value = result.ProductId;
        _price.Value = result.UnitPrice;
        _date.Value = DateTime.Now;
        _targets.SetRows(result.Targets);
        _targets.SetChecked<BulkTarget>(t => t.IsSuggested);
        SchedulePreview();
    }

    private void SchedulePreview()
    {
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private async void ShowPreview()
    {
        var form = ReadForm();
        var version = ++_previewVersion;
        if (form.AnimalIds.Count == 0)
        {
            (_summary.Text, _apply.Enabled) = ("Hayvan seçilmedi.", false);
            return;
        }

        var preview = await Task.Run(() => _service.Preview(form));
        if (version != _previewVersion || IsDisposed) return;
        _apply.Enabled = preview.Obstacle is null;
        _summary.Appearance.ForeColor = preview.Obstacle is null ? Theme.Text : Theme.Error;
        var heads = preview.HeadCount == preview.AnimalCount ? "" : $" ({preview.HeadCount:N0} baş)";
        _summary.Text = preview.Obstacle ?? $"{preview.AnimalCount:N0} hayvan{heads} · toplam {preview.Total.ToMoney()} · {preview.Stock}";
    }

    private BulkForm ReadForm() => new()
    {
        ProcedureId = _procedure.Value, FarmId = _farm.Value, VeterinarianId = _veterinarian.Value, ProductId = _product.Value, Date = _date.Value, UnitPrice = _price.Value,
        AnimalIds = _targets.Checked<BulkTarget>().Select(t => t.Id).ToList(), AcceptsPregnancyRisk = _acceptsRisk.Checked
    };

    private void Apply()
    {
        var form = ReadForm();
        Execute(() => _service.Apply(form), $"{form.AnimalIds.Count} hayvana {_procedure.Text} uygulanacak. Devam edilsin mi?");
    }
}
