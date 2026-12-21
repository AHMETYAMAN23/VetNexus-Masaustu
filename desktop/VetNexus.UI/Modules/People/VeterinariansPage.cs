using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

/// <summary>Veteriner listesi. Ekleme, düzenleme, çalışma saati ve izin işlemleri yalnız yöneticiye açıktır.</summary>
public sealed class VeterinariansPage : ModulePage
{
    private readonly IVeterinarianService _service;
    private readonly bool _canEdit;
    private readonly DataGrid _grid = new();
    private readonly SearchControl _search;
    private readonly Choice<AnimalGroup?> _specialty;
    private readonly CheckEdit _includeInactive;
    private readonly SimpleButton _edit, _schedule, _leaves, _toggle;

    public VeterinariansPage(IVeterinarianService service, ICurrentUser user) : base("Veterinerler")
    {
        _service = service;
        _canEdit = user.Can(Permission.EditVeterinarians);

        Command("Yeni veteriner", () => Open(new VeterinarianDialog(_service, new VeterinarianForm())), ButtonKind.Primary, _canEdit);
        _edit = Command("Düzenle", Edit, visible: _canEdit);
        _schedule = Command("Çalışma saatleri", () => WithSelected<VeterinarianRow>(_grid, OpenSchedule), visible: _canEdit);
        _leaves = Command("İzinler", () => WithSelected<VeterinarianRow>(_grid, v => Open(new VeterinarianLeavesDialog(_service, v))), visible: _canEdit);
        _toggle = Command("Pasifleştir", ToggleActive, visible: _canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Ad, diploma no ya da telefon ara", 280, filters);
        _specialty = Filter(Choices.OfEnum<AnimalGroup>("Tümü"), 160, "Uzmanlık", filters);
        _includeInactive = Filter(new CheckEdit { Text = "Pasifleri göster", Visible = _canEdit }, bar: filters);

        _grid.Swatch("Renk", nameof(VeterinarianRow.CalendarColor), 30)
            .Column("Ad soyad", nameof(VeterinarianRow.FullName), 130)
            .Column("Diploma no", nameof(VeterinarianRow.DiplomaNo), 90)
            .Column("Telefon", nameof(VeterinarianRow.Phone), 90)
            .Column("E-posta", nameof(VeterinarianRow.Email), 140)
            .Column("Uzmanlık alanları", nameof(VeterinarianRow.Specialties), 200)
            .Column("Sahaya çıkar", nameof(VeterinarianRow.WorksInField), 70)
            .Column("Günlük süre (saat)", nameof(VeterinarianRow.DailyWorkHours), 85, "0.##", right: true)
            .Column("Durum", nameof(VeterinarianRow.Status), 60);
        _grid.RowColor = row => row is VeterinarianRow { IsActive: false } ? Theme.Line : null;
        _grid.SelectionChanged += (_, _) => UpdateCommands();
        if (_canEdit) _grid.RowActivated += (_, _) => Edit();
        Body.Controls.Add(_grid);
        Body.Controls.Add(filters);
    }

    public override void Reload()
    {
        var (search, specialty, includeInactive) = (_search.Text, _specialty.Value, _includeInactive.Checked);
        Fetch(() => _service.List(search, specialty, includeInactive), rows =>
        {
            _grid.SetRows(rows);
            UpdateCommands();
            Idle($"{rows.Count} veteriner");
        });
    }

    private void UpdateCommands()
    {
        var row = _grid.Selected<VeterinarianRow>();
        _edit.Enabled = _schedule.Enabled = _leaves.Enabled = row is { IsActive: true };
        _toggle.Enabled = row is not null;
        _toggle.Text = row is { IsActive: false } ? "Aktifleştir" : "Pasifleştir";
    }

    private void Edit() => WithSelected<VeterinarianRow>(_grid, row =>
    {
        if (!row.IsActive) return;
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new VeterinarianDialog(_service, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void OpenSchedule(VeterinarianRow row)
    {
        var schedule = _service.GetSchedule(row.Id);
        if (schedule.IsSuccess) Open(new WorkScheduleDialog(_service, row, schedule.Value));
        else Dialogs.Error(FindForm(), schedule.Message);
    }

    private void ToggleActive() => WithSelected<VeterinarianRow>(_grid, row =>
    {
        if (row.IsActive)
            Execute(() => _service.Deactivate(row.Id), $"Dr. {row.FullName} pasifleştirilecek; randevu ve saha önerilerinde görünmez. Emin misiniz?");
        else
            Execute(() => _service.Activate(row.Id));
    });
}
