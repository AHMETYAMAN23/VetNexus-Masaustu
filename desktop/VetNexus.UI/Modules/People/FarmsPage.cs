using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

public sealed class FarmsPage : ModulePage
{
    private readonly IFarmService _service;
    private readonly ICustomerService _customers;
    private readonly IVeterinarianService _veterinarians;
    private readonly DataGrid _grid = new();
    private readonly SearchControl _search;
    private readonly Choice<FarmType?> _type;
    private readonly CheckEdit _includeInactive;
    private readonly SimpleButton _edit, _toggle;

    public FarmsPage(IFarmService service, ICustomerService customers, IVeterinarianService veterinarians, ICurrentUser user) : base("İşletmeler")
    {
        _service = service;
        _customers = customers;
        _veterinarians = veterinarians;
        var canEdit = user.Can(Permission.EditRecords);

        Command("Yeni işletme", () => Open(new FarmDialog(_service, _customers, _veterinarians, new FarmForm())), ButtonKind.Primary, canEdit);
        _edit = Command("Düzenle", Edit, visible: canEdit);
        _toggle = Command("Pasifleştir", ToggleActive, visible: canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("İşletme, müşteri, işletme no, ilçe ya da köy ara", 320, filters);
        _type = Filter(Choices.OfEnum<FarmType>("Tümü"), 140, "Tür", filters);
        _includeInactive = Filter(new CheckEdit { Text = "Pasifleri göster" }, bar: filters);

        _grid.Column("İşletme", nameof(FarmRow.Name), 140)
            .Column("Müşteri", nameof(FarmRow.CustomerName), 130)
            .Column("Tür", nameof(FarmRow.Type), 70)
            .Column("İşletme no", nameof(FarmRow.FarmNo), 90)
            .Column("İl", nameof(FarmRow.Province), 65)
            .Column("İlçe", nameof(FarmRow.District), 75)
            .Column("Köy / mahalle", nameof(FarmRow.Village), 100)
            .Column("Konum", nameof(FarmRow.Location), 110)
            .Column("Sorumlu veteriner", nameof(FarmRow.ResponsibleVeterinarian), 110)
            .Column("Hayvan / parti", nameof(FarmRow.AnimalCount), 70, "N0")
            .Column("Durum", nameof(FarmRow.Status), 55);
        _grid.RowColor = row => row is FarmRow { IsActive: false } ? Theme.Line : null;
        _grid.SelectionChanged += (_, _) => UpdateCommands();
        if (canEdit) _grid.RowActivated += (_, _) => Edit();
        Body.Controls.Add(_grid);
        Body.Controls.Add(filters);
    }

    public override void Reload()
    {
        var (search, type, includeInactive) = (_search.Text, _type.Value, _includeInactive.Checked);
        Fetch(() => _service.List(search, null, type, includeInactive), rows =>
        {
            _grid.SetRows(rows);
            UpdateCommands();
            Idle($"{rows.Count} işletme");
        });
    }

    private void UpdateCommands()
    {
        var row = _grid.Selected<FarmRow>();
        _edit.Enabled = row is { IsActive: true };
        _toggle.Enabled = row is not null;
        _toggle.Text = row is { IsActive: false } ? "Aktifleştir" : "Pasifleştir";
    }

    private void Edit() => WithSelected<FarmRow>(_grid, row =>
    {
        if (!row.IsActive) return;
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new FarmDialog(_service, _customers, _veterinarians, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void ToggleActive() => WithSelected<FarmRow>(_grid, row =>
    {
        if (!row.IsActive)
        {
            Execute(() => _service.Activate(row.Id));
            return;
        }

        var animals = row.AnimalCount > 0 ? $" İşletmede kayıtlı {row.AnimalCount} hayvan/parti var; kayıtları olduğu gibi kalır." : "";
        Execute(() => _service.Deactivate(row.Id), $"{row.Name} pasifleştirilecek.{animals} Emin misiniz?");
    });
}
