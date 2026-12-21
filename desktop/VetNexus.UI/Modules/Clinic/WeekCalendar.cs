using System.ComponentModel;
using DevExpress.XtraScheduler;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Takvimde tek kutu.</summary>
/// <param name="Row">Kutunun gösterdiği kayıt.</param>
/// <param name="Start">Başlangıç.</param>
/// <param name="End">Bitiş.</param>
/// <param name="AllDay">Saatsiz iş; günün üst şeridinde görünür.</param>
/// <param name="Subject">Başlık.</param>
/// <param name="Description">Alt metin.</param>
/// <param name="Color">Zemin rengi.</param>
public sealed record CalendarEntry(object Row, DateTime Start, DateTime End, bool AllDay, string Subject, string Description, Color Color);

/// <summary>DevExpress takviminin salt okunur haftalık görünümü. Değişiklikler sayfanın pencerelerinden yapılır.</summary>
public sealed class WeekCalendar : SchedulerControl
{
    private DateTime _monday;
    private bool _isLoading;

    public WeekCalendar()
    {
        DataStorage = new SchedulerDataStorage();
        var mappings = DataStorage.Appointments.Mappings;
        mappings.Start = nameof(CalendarEntry.Start);
        mappings.End = nameof(CalendarEntry.End);
        mappings.AllDay = nameof(CalendarEntry.AllDay);
        mappings.Subject = nameof(CalendarEntry.Subject);
        mappings.Description = nameof(CalendarEntry.Description);

        ActiveViewType = SchedulerViewType.FullWeek;
        FullWeekView.WorkTime = new TimeOfDayInterval(TimeSpan.FromHours(8), TimeSpan.FromHours(18));
        FullWeekView.TopRowTime = TimeSpan.FromHours(8);
        OptionsView.FirstDayOfWeek = DevExpress.XtraScheduler.FirstDayOfWeek.Monday;
        OptionsView.NavigationButtons.Visibility = NavigationButtonVisibility.Never;
        OptionsBehavior.UseAsyncMode = false;

        var allowed = OptionsCustomization;
        allowed.AllowAppointmentCreate = allowed.AllowAppointmentEdit = allowed.AllowAppointmentDelete = allowed.AllowAppointmentDrag =
            allowed.AllowAppointmentResize = allowed.AllowAppointmentCopy = allowed.AllowInplaceEditor = UsedAppointmentType.None;
        allowed.AllowAppointmentMultiSelect = false;
        allowed.AllowDisplayAppointmentForm = AllowDisplayAppointmentForm.Never;
        allowed.AllowDisplayAppointmentFlyout = false;

        PopupMenuShowing += (_, e) => e.Menu = null;
        AppointmentViewInfoCustomizing += (_, e) =>
        {
            if (EntryOf(e.ViewInfo.Appointment) is { } entry) e.ViewInfo.Appearance.BackColor = entry.Color;
        };
        SelectedAppointments.CollectionChanged += (_, _) =>
        {
            if (!_isLoading) SelectedRowChanged?.Invoke(this, EventArgs.Empty);
        };
        VisibleIntervalChanged += (_, _) =>
        {
            var monday = MondayOf(Start);
            if (_isLoading || monday == _monday) return;
            _monday = monday;
            WeekChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    public event EventHandler? SelectedRowChanged;

    /// <summary>Kullanıcı ok tuşlarıyla başka haftaya geçti.</summary>
    public event EventHandler? WeekChanged;

    public object? SelectedRow => SelectedAppointments.Count > 0 ? EntryOf(SelectedAppointments[0])?.Row : null;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly Monday => DateOnly.FromDateTime(_monday);

    public void ShowWeek(DateOnly monday, IEnumerable<CalendarEntry> entries)
    {
        _isLoading = true;
        BeginUpdate();
        _monday = monday.ToDateTime(TimeOnly.MinValue);
        DataStorage.Appointments.DataSource = new BindingList<CalendarEntry>(entries.ToList());
        if (MondayOf(Start) != _monday) Start = _monday;
        EndUpdate();
        _isLoading = false;
        SelectedRowChanged?.Invoke(this, EventArgs.Empty);
    }

    private CalendarEntry? EntryOf(DevExpress.XtraScheduler.Appointment appointment) => appointment.GetSourceObject(DataStorage) as CalendarEntry;

    private static DateTime MondayOf(DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
