using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

/// <summary>Veterinerin izinleri: listeleme, ekleme ve silme.</summary>
public sealed class VeterinarianLeavesDialog : EditDialog
{
    private readonly IVeterinarianService _service;
    private readonly Guid _veterinarianId;
    private readonly DataGrid _grid = new();
    private readonly DateTimeInput _start, _end;
    private readonly TextEdit _reason;

    public VeterinarianLeavesDialog(IVeterinarianService service, VeterinarianRow veterinarian)
        : base($"İzinler: {veterinarian.FullName}", saveText: "İzin ekle")
    {
        _service = service;
        _veterinarianId = veterinarian.Id;
        Section("Kayıtlı izinler");
        Host(_grid, 180).Time("Başlangıç", nameof(LeaveRow.StartsAt)).Time("Bitiş", nameof(LeaveRow.EndsAt)).Column("Neden", nameof(LeaveRow.Reason), 160);
        ButtonRow(Theme.Button("Seçili izni sil", ButtonKind.Danger, (_, _) => Delete()));
        Section("Yeni izin");
        _start = Add("StartsAt", "Başlangıç", new DateTimeInput(DateTime.Today.AddDays(1)), true);
        _end = Add("EndsAt", "Bitiş", new DateTimeInput(DateTime.Today.AddDays(2).AddMinutes(-1)), true);
        _reason = TextField("Reason", "Neden (yıllık izin, hastalık ...)", required: true, wide: true);
        ReloadLeaves();
    }

    private void ReloadLeaves() => _grid.SetRows(_service.ListLeaves(_veterinarianId));

    private void Delete()
    {
        if (_grid.Selected<LeaveRow>() is not { } leave)
        {
            Dialogs.Info(this, "Önce listeden bir izin seçin.");
            return;
        }

        if (!Dialogs.Confirm(this, $"{leave.StartsAt.ToText()} tarihinde başlayan izin silinsin mi?")) return;
        var result = _service.RemoveLeave(leave.Id);
        if (!result.IsSuccess) Dialogs.Error(this, result.Message);
        ReloadLeaves();
    }

    protected override Result Save() => _service.AddLeave(_veterinarianId, _start.Value, _end.Value, _reason.Text);
}
