using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

/// <summary>Haftalık çalışma saatleri ve saha planının günlük kapasitesi.</summary>
public sealed class WorkScheduleDialog : EditDialog
{
    private static readonly DayOfWeek[] Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    private readonly IVeterinarianService _service;
    private readonly Guid _veterinarianId;
    private readonly NumberInput _dailyHours;
    private readonly List<(DayOfWeek Day, CheckEdit Works, TimeEdit Start, TimeEdit End)> _days = [];

    public WorkScheduleDialog(IVeterinarianService service, VeterinarianRow veterinarian, WorkSchedule schedule)
        : base($"Çalışma saatleri: {veterinarian.FullName}", columns: 1)
    {
        _service = service;
        _veterinarianId = veterinarian.Id;
        foreach (var day in Week) AddDay(day, schedule.Days.FirstOrDefault(d => d.Day == day));
        _dailyHours = Add(nameof(schedule.DailyWorkMinutes), "Günlük çalışma süresi, saat (saha planı kapasitesi)",
            new NumberInput(schedule.DailyWorkMinutes / 60m, 1, 15, 1), true);
    }

    private void AddDay(DayOfWeek day, WorkingHours? hours)
    {
        var works = new CheckEdit { Text = day.ToText(), Checked = hours is not null, Location = new Point(0, 4), Width = 110, TabIndex = 0 };
        var start = Time(hours?.StartsAt ?? new TimeOnly(8, 0), 116, $"{day.ToText()} başlangıç", 1);
        var end = Time(hours?.EndsAt ?? new TimeOnly(17, 0), 214, $"{day.ToText()} bitiş", 2);
        start.Enabled = end.Enabled = works.Checked;
        works.CheckedChanged += (_, _) => start.Enabled = end.Enabled = works.Checked;

        var row = new Panel();
        row.Controls.AddRange([works, start, end]);
        Host(row, 34);
        _days.Add((day, works, start, end));
    }

    private static TimeEdit Time(TimeOnly value, int left, string name, int tabIndex)
    {
        var box = new TimeEdit { Location = new Point(left, 2), Width = 90, AccessibleName = name, TabIndex = tabIndex, Time = DateTime.Today + value.ToTimeSpan() };
        box.Properties.MaskSettings.MaskExpression = "HH:mm";
        box.Properties.UseMaskAsDisplayFormat = true;
        return box;
    }

    protected override Result Save()
    {
        var days = _days.Where(d => d.Works.Checked)
            .Select(d => new WorkingHours(d.Day, TimeOnly.FromDateTime(d.Start.Time), TimeOnly.FromDateTime(d.End.Time))).ToList();
        return _service.SaveSchedule(_veterinarianId, new WorkSchedule((int)Math.Round(_dailyHours.Value * 60), days));
    }
}
