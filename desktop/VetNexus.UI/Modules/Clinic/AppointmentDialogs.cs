using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Randevu yazma, düzenleme ve erteleme. Seçilen saat uygun değilse en yakın boş saatleri önerir.</summary>
public sealed class AppointmentDialog : EditDialog
{
    private static readonly int[] Durations = [15, 30, 45, 60, 90];

    private readonly IAppointmentService _service;
    private readonly IAnimalService _animals;
    private readonly AppointmentForm _form;
    private readonly Choice<Guid?> _customer, _animal, _veterinarian;
    private readonly DateTimeInput _startsAt;
    private readonly Choice<int> _minutes;
    private readonly Choice<Urgency?> _urgency;
    private readonly CheckEdit _isFieldVisit;
    private readonly MemoEdit _complaint;
    private readonly LabelControl _availability, _advice;
    private readonly SimpleButton[] _suggestions;
    private readonly DataGrid _suitable = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };

    public AppointmentDialog(IAppointmentService service, ICustomerService customers, IAnimalService animals, IVeterinarianService veterinarians,
        AppointmentForm form, string title, DateTime startsAt) : base(title)
    {
        (_service, _animals, _form) = (service, animals, form);
        _customer = Add(nameof(AppointmentForm.CustomerId), "Müşteri", Choices.OfLookup(customers.Lookup(), "Seçin"), true);
        _customer.Value = form.CustomerId;
        _animal = Add(nameof(AppointmentForm.AnimalId), "Hayvan (isteğe bağlı)", new Choice<Guid?>());
        FillAnimals();
        _animal.Value = form.AnimalId;
        _startsAt = Add(nameof(AppointmentForm.StartsAt), "Tarih ve saat", new DateTimeInput(startsAt), true);
        _minutes = Add(nameof(AppointmentForm.Minutes), "Süre", new Choice<int>().Fill(Durations.Append(form.Minutes).Distinct().Order().Select(m => (m, $"{m} dakika"))), true);
        _minutes.Value = form.Minutes;
        _veterinarian = Add(nameof(AppointmentForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = form.VeterinarianId;
        _urgency = Add(nameof(AppointmentForm.Urgency), "Aciliyet", Choices.OfEnum<Urgency>(), true);
        _urgency.Value = form.Urgency;

        _availability = Note("");
        _suggestions = [.. Enumerable.Range(0, 3).Select(_ => Theme.Button("", onClick: (sender, _) => UseSuggestion(sender)))];
        ButtonRow(_suggestions);
        _complaint = MemoField(nameof(AppointmentForm.Complaint), "Şikayet", form.Complaint, required: true);
        ButtonRow(Theme.Button("Aciliyet öner", onClick: (_, _) => Advise()));
        _advice = Note("");
        _isFieldVisit = CheckField(nameof(AppointmentForm.IsFieldVisit), "Saha ziyareti", form.IsFieldVisit);
        Section("O gün uygun veterinerler (seçmek için çift tıklayın)");
        _suitable.Column("Veteriner", nameof(SuitableVeterinarian.FullName), 160).Time("İlk boş saat", nameof(SuitableVeterinarian.FirstFree));
        _suitable.RowActivated += (_, _) => UseSuitable();
        Host(_suitable, 120);

        _customer.EditValueChanged += (_, _) => FillAnimals();
        foreach (var control in new BaseEdit[] { _animal, _startsAt, _minutes, _veterinarian })
            control.EditValueChanged += (_, _) =>
            {
                _timer.Stop();
                _timer.Start();
            };
        _timer.Tick += (_, _) => ShowAvailability();
        ShowAvailability();
    }

    private void FillAnimals()
    {
        var animals = _customer.Value is { } customer ? _animals.List(new AnimalFilter { CustomerId = customer }) : [];
        _animal.Fill(animals.Select(a => ((Guid?)a.Id, $"{a.Identity} ({a.Kind.Text()})")), "Seçilmedi");
    }

    private void ShowAvailability()
    {
        _timer.Stop();
        _suitable.SetRows(_service.SuitableVeterinarians(_animal.Value, DateOnly.FromDateTime(_startsAt.Value), _minutes.Value));
        var isUnchanged = _form.Id is not null && _startsAt.Value == _form.StartsAt && _minutes.Value == _form.Minutes && _veterinarian.Value == _form.VeterinarianId;
        var result = _veterinarian.Value is { } id && !isUnchanged ? _service.CheckAvailability(id, _startsAt.Value, _minutes.Value, _form.Id) : null;
        _availability.Text = result?.Message ?? "";
        _availability.Appearance.BackColor = result is { IsFree: true } ? Theme.SuccessBack : Theme.WarningBack;
        for (var i = 0; i < _suggestions.Length; i++)
        {
            var suggestion = result?.Suggestions.ElementAtOrDefault(i) is { } time && time != default ? time : (DateTime?)null;
            _suggestions[i].Tag = suggestion;
            _suggestions[i].Text = suggestion?.ToString("dd MMM ddd HH:mm", Formatting.Turkish) ?? "";
            _suggestions[i].Visible = suggestion is not null;
        }
    }

    private async void Advise()
    {
        var (complaint, animalId) = (_complaint.Text, _animal.Value);
        var (done, result) = await Waiting.RunAsync(this, () => _service.AdviseAsync(complaint, animalId));
        if (!done) return;
        if (!result!.IsSuccess)
        {
            Dialogs.Error(this, result.Message);
            return;
        }

        var advice = result.Value;
        _urgency.Value = advice.Urgency;
        if (Durations.Contains(advice.Minutes)) _minutes.Value = advice.Minutes;
        _advice.Text = $"Yapay zeka önerisi ({advice.Source}): {advice.Urgency.Text()}, {advice.Category}, {advice.Minutes} dakika. {advice.Reason} Veteriner hekim değerlendirmesinin yerine geçmez.";
    }

    private void UseSuggestion(object? sender)
    {
        if (sender is SimpleButton { Tag: DateTime time }) _startsAt.Value = time;
    }

    private void UseSuitable()
    {
        if (_suitable.Selected<SuitableVeterinarian>() is not { } vet) return;
        _veterinarian.Value = vet.Id;
        _startsAt.Value = vet.FirstFree;
    }

    protected override Result Save() => _service.Save(_form with
    {
        CustomerId = _customer.Value, AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, StartsAt = _startsAt.Value, Minutes = _minutes.Value,
        Urgency = _urgency.Value ?? Urgency.Normal, Complaint = _complaint.Text, IsFieldVisit = _isFieldVisit.Checked
    });

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

public sealed class AppointmentCancelDialog : EditDialog
{
    private readonly IAppointmentService _service;
    private readonly Guid _id;
    private readonly MemoEdit _reason;

    public AppointmentCancelDialog(IAppointmentService service, AppointmentRow row) : base("Randevuyu iptal et", columns: 1, saveText: "İptal et")
    {
        (_service, _id) = (service, row.Id);
        Note($"{row.Customer}, {row.StartsAt.ToText()}, Dr. {row.Veterinarian}. İptal edilen randevu listede kalır, saati boşalır.");
        _reason = MemoField("Reason", "İptal nedeni", required: true, maxLength: 300);
    }

    protected override Result Save() => _service.Cancel(_id, _reason.Text);
}
