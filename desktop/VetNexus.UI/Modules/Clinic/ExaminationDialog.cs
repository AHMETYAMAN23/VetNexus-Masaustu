using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Muayene kaydı ve reçetesi. Düzenlerken hayvan ve kilo değiştirilemez.</summary>
public sealed class ExaminationDialog : EditDialog
{
    private readonly IExaminationService _service;
    private readonly ExaminationForm _form;
    private readonly Choice<Guid?>? _animal;
    private readonly DateTimeInput _date;
    private readonly Choice<Guid?> _veterinarian, _product;
    private readonly MemoEdit _note, _complaint, _findings, _diagnosis, _notes;
    private readonly LabelControl _draftInfo;
    private readonly OptionalNumberInput _temperature;
    private readonly OptionalNumberInput? _weight;
    private readonly TextEdit _dose;
    private readonly NumberInput _days;
    private readonly Choice<AdministrationRoute?> _route;
    private readonly DataGrid _lines = new();
    private readonly List<PrescriptionLine> _prescriptions;

    /// <param name="service">Muayene servisi.</param>
    /// <param name="animals">Hayvan listesi.</param>
    /// <param name="veterinarians">Veteriner listesi.</param>
    /// <param name="form">Yeni ya da düzenlenecek muayene.</param>
    /// <param name="animalName">Düzenlenen muayenenin hayvanı; yenide boş.</param>
    /// <param name="customerId">Randevudan açıldıysa yalnız bu müşterinin hayvanları seçilir.</param>
    public ExaminationDialog(IExaminationService service, IAnimalService animals, IVeterinarianService veterinarians, ExaminationForm form,
        string? animalName = null, Guid? customerId = null) : base(animalName is null ? "Yeni muayene" : $"Muayene: {animalName}")
    {
        (_service, _form, _prescriptions) = (service, form, [.. form.Prescriptions]);
        if (form.Id is null)
        {
            _animal = Add(nameof(ExaminationForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter { CustomerId = customerId })), true, wide: true);
            _animal.Value = form.AnimalId;
        }

        _date = Add(nameof(ExaminationForm.Date), "Tarih", new DateTimeInput(form.Date), true);
        _veterinarian = Add(nameof(ExaminationForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = form.VeterinarianId;
        _note = MemoField("Note", "Hızlı not (isteğe bağlı): muayeneyi serbestçe yazın, yapay zeka aşağıdaki alanlara dağıtsın", maxLength: 4000, height: 60);
        ButtonRow(Theme.Button("Alanlara dağıt", onClick: (_, _) => Draft()));
        _draftInfo = Note("");
        _complaint = MemoField(nameof(ExaminationForm.Complaint), "Şikayet", form.Complaint, required: true, height: 50);
        _findings = MemoField(nameof(ExaminationForm.Findings), "Bulgular", form.Findings, maxLength: 4000);
        _diagnosis = MemoField(nameof(ExaminationForm.Diagnosis), "Tanı", form.Diagnosis, required: true, height: 50);
        _notes = MemoField(nameof(ExaminationForm.Notes), "Plan / not", form.Notes, maxLength: 4000, height: 50);
        _temperature = Add(nameof(ExaminationForm.Temperature), "Ateş (°C)", new OptionalNumberInput(form.Temperature));
        if (form.Id is null) _weight = Add(nameof(ExaminationForm.Weight), "Kilo (kg)", new OptionalNumberInput(form.Weight));

        Section("Reçete (stoktan düşmez)");
        _product = Add("Product", "Ürün", Choices.OfLookup(service.Products(), "Seçin"));
        _dose = TextField("Dose", "Doz", maxLength: 100);
        _route = Add("Route", "Uygulama yolu", Choices.OfEnum<AdministrationRoute>());
        _days = Add("Days", "Gün sayısı", new NumberInput(1, 1, Treatment.MaxDays));
        ButtonRow(Theme.Button("Reçeteye ekle", onClick: (_, _) => AddLine()), Theme.Button("Seçileni çıkar", onClick: (_, _) => RemoveLine()));
        _lines.Column("Ürün", nameof(PrescriptionLine.Product), 180).Column("Doz", nameof(PrescriptionLine.Dose), 80)
            .Column("Gün", nameof(PrescriptionLine.Days), 40).Column("Yol", nameof(PrescriptionLine.Route), 90);
        Host(_lines, 110, nameof(ExaminationForm.Prescriptions));
        _lines.SetRows(_prescriptions);
    }

    private async void Draft()
    {
        var (note, animalId) = (_note.Text, _animal is null ? _form.AnimalId : _animal.Value);
        var isEmpty = new[] { _complaint, _findings, _diagnosis, _notes }.All(b => b.Text.Trim().Length == 0);
        if (!isEmpty && !Dialogs.Confirm(this, "Şikayet, bulgu, tanı ve plan alanlarının yerine taslak yazılacak. Devam edilsin mi?")) return;
        var (done, result) = await Waiting.RunAsync(this, () => _service.DraftAsync(note, animalId));
        if (!done) return;
        if (!result!.IsSuccess)
        {
            Dialogs.Error(this, result.Message);
            return;
        }

        var draft = result.Value;
        (_complaint.Text, _findings.Text, _diagnosis.Text, _notes.Text) = (draft.Complaint, draft.Findings, draft.Diagnosis, draft.Plan);
        if (draft.Temperature is { } temperature) _temperature.Number = temperature;
        _draftInfo.Text = $"Yapay zeka taslağı ({draft.Source}). Kaydetmeden önce denetleyip düzeltin. {draft.Warning}".Trim();
    }

    private void AddLine()
    {
        if (_product.Value is not { } product || _dose.Text.Trim().Length == 0)
        {
            Dialogs.Error(this, "Reçeteye eklemek için ürünü seçin ve dozu yazın.");
            return;
        }

        _prescriptions.Add(new PrescriptionLine(product, _product.Text, _dose.Text.Trim(), _days.Integer, _route.Value!.Value.Text()));
        _lines.SetRows(_prescriptions.ToList());
        _product.Value = null;
        _dose.Text = "";
    }

    private void RemoveLine()
    {
        if (_lines.Selected<PrescriptionLine>() is not { } line) return;
        _prescriptions.Remove(line);
        _lines.SetRows(_prescriptions.ToList());
    }

    protected override Result Save() => _service.Save(_form with
    {
        AnimalId = _animal is null ? _form.AnimalId : _animal.Value, Date = _date.Value, VeterinarianId = _veterinarian.Value, Complaint = _complaint.Text,
        Findings = _findings.Text, Diagnosis = _diagnosis.Text, Notes = _notes.Text, Temperature = _temperature.Number, Weight = _weight?.Number, Prescriptions = _prescriptions
    });
}

internal static class AnimalChoices
{
    public static Choice<Guid?> FillAnimals(this Choice<Guid?> choice, IEnumerable<AnimalRow> animals) =>
        choice.Fill(animals.Select(a => ((Guid?)a.Id, $"{a.Identity} · {a.Kind.Text()} · {a.Owner}")), "Seçin");
}
