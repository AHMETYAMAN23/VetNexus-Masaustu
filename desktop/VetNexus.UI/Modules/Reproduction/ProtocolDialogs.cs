using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Reproduction;

namespace VetNexus.UI.Modules.Reproduction;

/// <summary>Seçilen hayvanda senkronizasyon protokolü başlatır.</summary>
public sealed class ProtocolStartDialog : EditDialog
{
    private readonly ISyncProtocolService _service;
    private readonly Choice<Guid?> _protocol, _animal, _veterinarian;
    private readonly DateInput _startsOn;

    public ProtocolStartDialog(ISyncProtocolService service, IInseminationService inseminations, IVeterinarianService veterinarians, Guid? veterinarianId)
        : base("Senkronizasyon protokolü başlat", saveText: "Başlat")
    {
        _service = service;
        var templates = service.Templates();
        _protocol = Add("ProtocolId", "Protokol", new Choice<Guid?>().Fill(templates.Select(t => ((Guid?)t.Id, t.Name)), "Seçin"), true, wide: true);
        var steps = Note("", Theme.Surface);
        _animal = Add("AnimalId", "Hayvan", new Choice<Guid?>().Fill(inseminations.Candidates().Select(a => ((Guid?)a.Id, a.Text)), "Seçin"), true, wide: true);
        _startsOn = Add("StartsOn", "Başlangıç (0. gün)", new DateInput(), true);
        _veterinarian = Add("VeterinarianId", "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _protocol.EditValueChanged += (_, _) =>
        {
            var template = templates.FirstOrDefault(t => t.Id == _protocol.Value);
            steps.Text = template is null ? "" : string.Join(Environment.NewLine, new[] { template.Steps, template.Description }.OfType<string>());
        };
    }

    protected override Result Save() => _service.Start(_protocol.Value, _animal.Value, _veterinarian.Value, _startsOn.Required);
}

/// <summary>Protokolün ilaç adımını tedavi kaydıyla uygular.</summary>
public sealed class ProtocolStepDialog : EditDialog
{
    private readonly ISyncProtocolService _service;
    private readonly ReproductionTask _task;
    private readonly DateInput _date;
    private readonly Choice<Guid?> _veterinarian;

    public ProtocolStepDialog(ISyncProtocolService service, IVeterinarianService veterinarians, ReproductionTask task, Guid? veterinarianId)
        : base($"Protokol adımı: {task.Animal}", saveText: "Uygula")
    {
        (_service, _task) = (service, task);
        Note($"{task.Detail}{Environment.NewLine}Planlanan gün {task.Date.ToText()}. İlaç stoktan düşülür, arınma ve borç tedavi kaydıyla yazılır.", Theme.Surface);
        _date = Add("Date", "Uygulama tarihi", new DateInput(), true);
        _veterinarian = Add("VeterinarianId", "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
    }

    protected override Result Save() => _service.CompleteStep(_task.ProtocolTaskId!.Value, _veterinarian.Value, _date.Required);
}

/// <summary>Protokol şablonu ve adımları.</summary>
public sealed class ProtocolTemplateDialog : EditDialog
{
    private sealed record StepRow(ProtocolStepForm Step, string Medicine)
    {
        public int Day => Step.Day;
        public string? Description => Step.Description;
        public string Dose => Step.IsInsemination ? "" : Step.Dose.ToAmount();
        public AdministrationRoute? Route => Step.IsInsemination ? null : Step.Route;
    }

    private readonly ISyncProtocolService _service;
    private readonly ProtocolForm _form;
    private readonly IReadOnlyList<LookupItem> _medicines;
    private readonly List<ProtocolStepForm> _steps;
    private readonly TextEdit _name, _stepText;
    private readonly MemoEdit _description;
    private readonly DataGrid _grid = new();
    private readonly NumberInput _day, _dose;
    private readonly Choice<Guid?> _medicine;
    private readonly Choice<AdministrationRoute?> _route;
    private readonly CheckEdit _isInsemination;

    public ProtocolTemplateDialog(ISyncProtocolService service, ProtocolForm form) : base(form.Id is null ? "Yeni protokol şablonu" : "Protokol şablonunu düzenle")
    {
        (_service, _form, _medicines, _steps) = (service, form, service.Medicines(), form.Steps.ToList());
        _name = TextField(nameof(ProtocolForm.Name), "Protokol adı", form.Name, required: true, maxLength: 100, wide: true);
        _description = MemoField(nameof(ProtocolForm.Description), "Açıklama", form.Description, height: 50);
        Section("Adımlar");
        _grid.Column("Gün", nameof(StepRow.Day), 40, "N0").Column("İlaç ya da işlem", nameof(StepRow.Medicine), 170).Column("Açıklama", nameof(StepRow.Description), 170)
            .Column("Doz", nameof(StepRow.Dose), 50, right: true).Column("Yol", nameof(StepRow.Route), 80);
        Host(_grid, 170, nameof(ProtocolForm.Steps));
        _day = Add("Day", "Kaçıncı gün", new NumberInput(0, 0, 60));
        _isInsemination = CheckField("IsInsemination", "Tohumlama adımı (ilaç yok)");
        _medicine = Add("StepMedicine", "İlaç", Choices.OfLookup(_medicines, "Seçin"));
        _dose = Add("StepDose", "Doz", new NumberInput(2, 0, 1000, 2));
        _route = Add("StepRoute", "Uygulama yolu", Choices.OfEnum<AdministrationRoute>());
        _stepText = TextField("StepText", "Adım açıklaması", maxLength: 150);
        ButtonRow(Theme.Button("Adım ekle", onClick: (_, _) => AddStep()), Theme.Button("Seçili adımı çıkar", onClick: (_, _) => RemoveStep()));
        _isInsemination.CheckedChanged += (_, _) => _medicine.Enabled = _dose.Enabled = _route.Enabled = !_isInsemination.Checked;
        ShowSteps();
    }

    private void AddStep()
    {
        if (!_isInsemination.Checked && (_medicine.Value is null || _dose.Value <= 0))
        {
            Dialogs.Info(this, "İlaç adımında ilaç ve doz seçin.");
            return;
        }

        _steps.Add(new ProtocolStepForm
        {
            Day = _day.Integer, Description = _stepText.Text, IsInsemination = _isInsemination.Checked, StockItemId = _isInsemination.Checked ? null : _medicine.Value,
            Dose = _isInsemination.Checked ? 0 : _dose.Value, Route = _route.Value ?? AdministrationRoute.IM
        });
        _stepText.Text = "";
        ShowSteps();
    }

    private void RemoveStep()
    {
        if (_grid.Selected<StepRow>() is not { } row) return;
        _steps.Remove(row.Step);
        ShowSteps();
    }

    private void ShowSteps() => _grid.SetRows(_steps.OrderBy(s => s.Day)
        .Select(s => new StepRow(s, s.IsInsemination ? "Tohumlama" : _medicines.FirstOrDefault(m => m.Id == s.StockItemId)?.Text ?? "Silinmiş ilaç")));

    protected override Result Save() => _service.SaveTemplate(_form with { Name = _name.Text, Description = _description.Text, Steps = _steps });
}
