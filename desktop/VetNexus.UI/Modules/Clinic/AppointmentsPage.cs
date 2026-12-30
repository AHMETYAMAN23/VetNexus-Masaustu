using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Haftalık randevu takvimi ve listesi; sağda seçili randevunun bilgileri.</summary>
public sealed class AppointmentsPage : ModulePage
{
    private readonly IAppointmentService _service;
    private readonly ICustomerService _customers;
    private readonly IAnimalService _animals;
    private readonly IVeterinarianService _veterinarians;
    private readonly IExaminationService _examinations;
    private readonly bool _canEdit;
    private readonly WeekCalendar _calendar = new();
    private readonly DataGrid _grid = new(), _info = new();
    private readonly XtraTabControl _tabs = Tabs();
    private readonly Choice<Guid?> _veterinarian;
    private readonly LabelControl _range = Theme.Label("", Theme.BoldFont, Theme.Primary);
    private readonly SimpleButton _confirm, _examine, _edit, _postpone, _cancel;
    private DateOnly _day = DateOnly.FromDateTime(DateTime.Today);

    public AppointmentsPage(IAppointmentService service, ICustomerService customers, IAnimalService animals, IVeterinarianService veterinarians,
        IExaminationService examinations, ICurrentUser user)
        : base("Randevular")
    {
        (_service, _customers, _animals, _veterinarians, _examinations) = (service, customers, animals, veterinarians, examinations);
        _canEdit = user.Can(Permission.EditRecords);
        Command("Yeni randevu", () => OpenNew(NextQuarter()), ButtonKind.Primary, _canEdit);
        _confirm = Command("Talebi onayla", Confirm, ButtonKind.Primary, _canEdit);
        _examine = Command("Muayene et", Examine, visible: _canEdit);
        _edit = Command("Düzenle", () => Edit(0, "Randevuyu düzenle"), visible: _canEdit);
        _postpone = Command("Ertele", () => Edit(1, "Randevuyu ertele"), visible: _canEdit);
        _cancel = Command("İptal et", () =>
        {
            if (Selected is { IsOpen: true } row) Open(new AppointmentCancelDialog(_service, row));
        }, ButtonKind.Danger, _canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        Command("‹ Önceki", () => Go(_day.AddDays(-7)), bar: filters);
        Command("Bugün", () => Go(DateOnly.FromDateTime(DateTime.Today)), bar: filters);
        Command("Sonraki ›", () => Go(_day.AddDays(7)), bar: filters);
        _range.Margin = new Padding(8, 9, 16, 0);
        filters.Controls.Add(_range);
        _veterinarian = Filter(Choices.OfLookup(veterinarians.Lookup(), "Bütün veterinerler"), 190, "Veteriner", filters);
        _veterinarian.Value = user.CurrentUser?.VeterinarianId;

        _grid.Date("Tarih", nameof(AppointmentRow.StartsAt)).Column("Saat", nameof(AppointmentRow.Time), 80).Swatch("", nameof(AppointmentRow.Color))
            .Column("Veteriner", nameof(AppointmentRow.Veterinarian), 100).Column("Müşteri", nameof(AppointmentRow.Customer), 130)
            .Column("Hayvan", nameof(AppointmentRow.Animal), 80).Column("Şikayet", nameof(AppointmentRow.Complaint), 200)
            .Column("Aciliyet", nameof(AppointmentRow.Urgency), 60).Column("Yer", nameof(AppointmentRow.Place), 50).Column("Durum", nameof(AppointmentRow.Status), 75);
        _grid.RowColor = row => row switch
        {
            AppointmentRow { Status: AppointmentStatus.Cancelled or AppointmentStatus.Completed } => Theme.Line,
            AppointmentRow { IsRequested: true } => Theme.WarningBack,
            AppointmentRow { Urgency: Urgency.Emergency } => Theme.ErrorBack,
            AppointmentRow { Urgency: Urgency.Today } => Theme.WarningBack,
            _ => null
        };
        _info.Column("Bilgi", nameof(DetailLine.Label), 80).Column("Değer", nameof(DetailLine.Value), 170);

        Tab(_tabs, "Takvim", _calendar);
        Tab(_tabs, "Liste", _grid);
        _calendar.Dock = DockStyle.Fill;
        _tabs.SelectedPageChanged += (_, _) => ShowSelected();
        _calendar.SelectedRowChanged += (_, _) => ShowSelected();
        _calendar.WeekChanged += (_, _) => Go(_calendar.Monday);
        _calendar.DoubleClick += (_, _) => ActivateCalendar();
        _grid.SelectionChanged += (_, _) => ShowSelected();
        if (_canEdit) _grid.RowActivated += (_, _) => Edit(0, "Randevuyu düzenle");
        Body.Controls.Add(Split(_tabs, _info, 330));
        Body.Controls.Add(filters);
        ShowSelected();
    }

    /// <summary>Etkin sekmede seçili randevu.</summary>
    private AppointmentRow? Selected => _tabs.SelectedTabPageIndex == 0 ? _calendar.SelectedRow as AppointmentRow : _grid.Selected<AppointmentRow>();

    private void Go(DateOnly day)
    {
        _day = day;
        Reload();
    }

    public override void Reload()
    {
        var (day, veterinarian) = (_day, _veterinarian.Value);
        Fetch(() => _service.Week(day, veterinarian), week =>
        {
            _range.Text = $"{week.Monday.ToString("d MMMM", Formatting.Turkish)} – {week.Monday.AddDays(6).ToString("d MMMM yyyy", Formatting.Turkish)}";
            _calendar.ShowWeek(week.Monday, week.Appointments.Where(a => a.Status != AppointmentStatus.Cancelled).Select(a => ToEntry(a, veterinarian is null))
                .Concat(week.Tasks.Select(ToEntry)));
            _grid.SetRows(week.Appointments);
            ShowSelected();
            var cancelled = week.Appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
            var requested = week.Appointments.Count(a => a.IsRequested);
            Idle($"{week.Appointments.Count - cancelled} randevu, {cancelled} iptal, {week.Tasks.Count} protokol işi"
                + (requested > 0 ? $" · {requested} talep onay bekliyor" : ""));
        });
    }

    private static CalendarEntry ToEntry(AppointmentRow a, bool withVeterinarian)
    {
        string?[] title = [a.IsRequested ? "TALEP" : "", a.Badge, a.Customer, a.Animal, withVeterinarian ? $"Dr. {a.Veterinarian}" : ""];
        var color = a.IsPlanned ? ColorTranslator.FromHtml(a.Color) : a.IsRequested ? Theme.WarningBack : Theme.Line;
        return new CalendarEntry(a, a.StartsAt, a.EndsAt, false, string.Join(" · ", title.Where(t => !string.IsNullOrEmpty(t))), a.Complaint, color);
    }

    private static CalendarEntry ToEntry(ProtocolTaskRow t)
    {
        var start = t.Date.ToDateTime(TimeOnly.MinValue);
        return new CalendarEntry(t, start, start.AddDays(1), true, $"{t.Protocol}: {t.Description} · {t.Animal}{(t.IsOverdue ? " (gecikti)" : "")}", t.Veterinarian,
            t.IsOverdue ? Theme.ErrorBack : Theme.WarningBack);
    }

    private void ShowSelected()
    {
        var row = Selected;
        _examine.Enabled = row is { IsPlanned: true };
        _edit.Enabled = _postpone.Enabled = _cancel.Enabled = row is { IsOpen: true };
        _confirm.Enabled = row is { IsRequested: true };
        if (_tabs.SelectedTabPageIndex == 0 && _calendar.SelectedRow is ProtocolTaskRow task)
        {
            _info.SetRows<DetailLine>([new("Protokol", task.Protocol), new("İş", task.Description), new("Hayvan", task.Animal), new("Tarih", task.Date.ToText()),
                new("Veteriner", task.Veterinarian)]);
            return;
        }

        _info.SetRows(row is null ? [] : new DetailLine[]
        {
            new("Müşteri", row.Customer), new("Telefon", row.Phone), new("Hayvan", row.Animal ?? ""), new("Tarih", row.StartsAt.ToText()), new("Bitiş", $"{row.EndsAt:HH:mm}"),
            new("Veteriner", row.Veterinarian), new("Yer", row.Place), new("Aciliyet", row.Urgency.Text()), new("Şikayet", row.Complaint),
            new("Durum", row.Status.Text()), new("İptal nedeni", row.CancelReason ?? "")
        }.Where(l => l.Value.Length > 0));
    }

    /// <summary>Kutuya çift tıklanınca randevuyu, boş saate çift tıklanınca o saate yeni randevuyu açar.</summary>
    private void ActivateCalendar()
    {
        if (!_canEdit) return;
        if (_calendar.SelectedRow is not null) Edit(0, "Randevuyu düzenle");
        else OpenNew(_calendar.SelectedInterval.Start is var start && start > DateTime.Now && !_calendar.SelectedInterval.AllDay ? start : NextQuarter());
    }

    private static DateTime NextQuarter()
    {
        var now = DateTime.Now;
        return now.Date.AddMinutes(((int)now.TimeOfDay.TotalMinutes / 15 + 1) * 15);
    }

    private void OpenNew(DateTime startsAt) =>
        OpenForm(new AppointmentForm { StartsAt = startsAt, VeterinarianId = _veterinarian.Value }, "Yeni randevu");

    private void Edit(int postponeDays, string title)
    {
        if (Selected is not { IsOpen: true } row) return;
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) OpenForm(form.Value, title, postponeDays);
        else Dialogs.Error(FindForm(), form.Message);
    }

    /// <summary>Üreticinin talebini onaylar; saat uygun değilse önce düzenlenip başka saate alınabilir.</summary>
    private void Confirm()
    {
        if (Selected is { IsRequested: true } row)
            Execute(() => _service.Confirm(row.Id), $"{row.Customer} için {row.StartsAt.ToText()}, Dr. {row.Veterinarian} randevu talebi onaylanacak.");
    }

    /// <summary>Muayeneyi randevunun bilgileriyle açar; kaydedilince randevu tamamlanır.</summary>
    private void Examine()
    {
        if (Selected is not { IsPlanned: true } row) return;
        Open(new ExaminationDialog(_examinations, _animals, _veterinarians, new ExaminationForm
        {
            AppointmentId = row.Id, AnimalId = row.AnimalId, VeterinarianId = row.VeterinarianId, Complaint = row.Complaint, Date = DateTime.Now
        }, customerId: row.CustomerId));
    }

    private void OpenForm(AppointmentForm form, string title, int postponeDays = 0) =>
        Open(new AppointmentDialog(_service, _customers, _animals, _veterinarians, form, title, form.StartsAt.AddDays(postponeDays)));
}
