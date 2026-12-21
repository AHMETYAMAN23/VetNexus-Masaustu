using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Reproduction;

namespace VetNexus.UI.Modules.Reproduction;

/// <summary>Kızgınlık, gebelik muayenesi, düşük ve doğum kaydı; alanlar olaya göre değişir.</summary>
public sealed class ReproductionEventDialog : EditDialog
{
    private readonly IReproductionService _service;
    private readonly Choice<Guid?> _animal, _veterinarian;
    private readonly Choice<ReproductionEventType?> _event;
    private readonly Choice<PregnancyResult?> _result;
    private readonly Choice<BirthEase?> _ease;
    private readonly DateInput _date, _expected;
    private readonly NumberInput _offspring;
    private readonly MemoEdit _note;

    public ReproductionEventDialog(IReproductionService service, IVeterinarianService veterinarians, ReproductionEventType type, Guid? animalId, Guid? veterinarianId)
        : base("Üreme olayı", height: 470)
    {
        _service = service;
        _event = Add(nameof(ReproductionEventForm.Event), "Olay", Choices.OfEnum(null, ReproductionEventType.PregnancyCheck, ReproductionEventType.Birth, ReproductionEventType.Estrus,
            ReproductionEventType.Abortion), true);
        _event.Value = type;
        _date = Add(nameof(ReproductionEventForm.Date), "Tarih", new DateInput(), true);
        _animal = Add(nameof(ReproductionEventForm.AnimalId), "Hayvan", Choices.OfLookup(service.Females(), "Seçin"), true, wide: true);
        _animal.Value = animalId;
        _veterinarian = Add(nameof(ReproductionEventForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _result = Add(nameof(ReproductionEventForm.Result), "Muayene sonucu", Choices.OfEnum<PregnancyResult>("Seçin"), true);
        _expected = Add(nameof(ReproductionEventForm.ExpectedBirthDate), "Beklenen doğum (tohumlama kaydı yoksa)", new DateInput(optional: true));
        _offspring = Add(nameof(ReproductionEventForm.OffspringCount), "Yavru sayısı", new NumberInput(1, 1, 20), true);
        _ease = Add(nameof(ReproductionEventForm.BirthEase), "Doğum kolaylığı", Choices.OfEnum<BirthEase>("Seçin"), true);
        _note = MemoField(nameof(ReproductionEventForm.Note), "Not", height: 60);
        _event.EditValueChanged += (_, _) => ShowFields();
        ShowFields();
    }

    private void ShowFields()
    {
        var (isCheck, isBirth) = (_event.Value == ReproductionEventType.PregnancyCheck, _event.Value == ReproductionEventType.Birth);
        ShowField(_result, isCheck);
        ShowField(_expected, isCheck);
        ShowField(_offspring, isBirth);
        ShowField(_ease, isBirth);
    }

    protected override Result Save()
    {
        var type = _event.Value ?? ReproductionEventType.PregnancyCheck;
        return _service.Save(new ReproductionEventForm
        {
            AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, Event = type, Date = _date.Required, Result = _result.Value, ExpectedBirthDate = _expected.Date,
            OffspringCount = type == ReproductionEventType.Birth ? _offspring.Integer : null, BirthEase = _ease.Value, Note = _note.Text
        });
    }
}

/// <summary>Gebe ineği kuruya ayırma; ilaç seçilirse meme içi tedavi de yazılır.</summary>
public sealed class DryOffDialog : EditDialog
{
    private readonly IReproductionService _service;
    private readonly Choice<Guid?> _cow, _veterinarian, _medicine;
    private readonly DateInput _date;
    private readonly NumberInput _dose, _quarters;

    public DryOffDialog(IReproductionService service, IVeterinarianService veterinarians, Guid? animalId, Guid? veterinarianId) : base("Kuruya ayır", saveText: "Kuruya ayır")
    {
        _service = service;
        _cow = Add(nameof(DryOffForm.AnimalId), "Gebe ve sağmal inek", Choices.OfLookup(service.DryOffCandidates(), "Seçin"), true, wide: true);
        _cow.Value = animalId;
        _date = Add(nameof(DryOffForm.Date), "Tarih", new DateInput(), true);
        _veterinarian = Add(nameof(DryOffForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _medicine = Add(nameof(DryOffForm.StockItemId), "Kuru dönem ilacı", new Choice<Guid?>().Fill(
            service.DryOffMedicines().Select(m => ((Guid?)m.Id, m.Text)), "İlaç verilmeyecek"), wide: true);
        _dose = Add(nameof(DryOffForm.Dose), "Meme başına doz", new NumberInput(1, 0.1m, 100, 1));
        _quarters = Add(nameof(DryOffForm.Quarters), "İlaç verilen meme lobu", new NumberInput(4, 1, 4));
        Note("İlaç seçilirse tedavi kaydı, stok düşümü, arınma süresi ve borç birlikte oluşur.", Theme.Surface);
        _medicine.EditValueChanged += (_, _) => _dose.Enabled = _quarters.Enabled = _medicine.Value is not null;
        _dose.Enabled = _quarters.Enabled = false;
    }

    protected override Result Save() => _service.DryOff(new DryOffForm
    {
        AnimalId = _cow.Value, VeterinarianId = _veterinarian.Value, Date = _date.Required, StockItemId = _medicine.Value, Dose = _dose.Value, Quarters = _quarters.Integer
    });
}

/// <summary>Suni tohumlama ya da doğal aşım. Sıra, uyarılar, tarihler ve borç altta hesaplanır.</summary>
public sealed class InseminationDialog : EditDialog
{
    private readonly IInseminationService _service;
    private readonly Dictionary<Guid, AnimalKind> _kinds;
    private readonly Choice<Guid?> _animal, _bull, _straw, _inseminator, _veterinarian;
    private readonly Choice<InseminationMethod?> _method;
    private readonly DateTimeInput _inseminatedAt, _estrusAt;
    private readonly CheckEdit _hasEstrus;
    private readonly Choice<EstrusDetectionMethod?> _detection;
    private readonly MemoEdit _note;
    private readonly LabelControl _errors, _warnings, _summary;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };

    public InseminationDialog(IInseminationService service, IVeterinarianService veterinarians, Guid? animalId, Guid? veterinarianId) : base("Tohumlama", height: 640)
    {
        _service = service;
        var animals = service.Candidates();
        _kinds = animals.ToDictionary(a => a.Id, a => a.Kind);
        _animal = Add(nameof(InseminationForm.AnimalId), "Hayvan (gebe olmayan dişiler)", new Choice<Guid?>().Fill(animals.Select(a => ((Guid?)a.Id, a.Text)), "Seçin"), true, wide: true);
        _animal.Value = animalId;
        _method = Add(nameof(InseminationForm.Method), "Yöntem", Choices.OfEnum<InseminationMethod>(), true);
        _inseminatedAt = Add(nameof(InseminationForm.InseminatedAt), "Tohumlama zamanı", new DateTimeInput(DateTime.Now), true);
        _bull = Add(nameof(InseminationForm.BullId), "Boğa", new Choice<Guid?>(), wide: true);
        _straw = Add(nameof(InseminationForm.StockBatchId), "Payet", new Choice<Guid?>(), wide: true);
        _inseminator = Add(nameof(InseminationForm.InseminatorId), "Tohumlayan", Choices.OfLookup(service.Inseminators(), "Veteriner hekim"));
        _veterinarian = Add(nameof(InseminationForm.VeterinarianId), "Sorumlu veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _hasEstrus = CheckField("HasEstrus", "Kızgınlık tespit edildi");
        _detection = Add(nameof(InseminationForm.EstrusDetection), "Tespit yöntemi", Choices.OfEnum<EstrusDetectionMethod>());
        _estrusAt = Add(nameof(InseminationForm.EstrusAt), "Kızgınlık zamanı", new DateTimeInput(DateTime.Now.AddHours(-12)));
        _errors = Note("", Theme.ErrorBack);
        _warnings = Note("");
        _summary = Note("", Theme.SuccessBack);
        _note = MemoField(nameof(InseminationForm.Note), "Not", height: 50);

        _animal.EditValueChanged += (_, _) => FillBulls();
        _bull.EditValueChanged += (_, _) => FillStraws();
        foreach (var control in new BaseEdit[] { _animal, _method, _inseminatedAt, _bull, _straw, _veterinarian, _hasEstrus, _estrusAt })
            control.EditValueChanged += (_, _) => Restart();
        _method.EditValueChanged += (_, _) => ShowFields();
        _hasEstrus.CheckedChanged += (_, _) => ShowFields();
        _timer.Tick += (_, _) => ShowPreview();
        FillBulls();
        FillStraws();
        ShowFields();
    }

    private void Restart()
    {
        _timer.Stop();
        _timer.Start();
    }

    private void FillBulls() => _bull.Refill(_animal.Value is { } id ? _service.Bulls(_kinds[id]) : [], "Seçin");

    private void FillStraws() => _straw.Refill(_bull.Value is { } id ? _service.Straws(id) : [], "Son kullanma tarihi en yakın payet");

    private void ShowFields()
    {
        ShowField(_straw, _method.Value != InseminationMethod.Natural);
        ShowField(_detection, _hasEstrus.Checked);
        ShowField(_estrusAt, _hasEstrus.Checked);
    }

    private InseminationForm Form => new()
    {
        AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, Method = _method.Value ?? InseminationMethod.Artificial, BullId = _bull.Value, StockBatchId = _straw.Value,
        InseminatorId = _inseminator.Value, InseminatedAt = _inseminatedAt.Value, EstrusAt = _hasEstrus.Checked ? _estrusAt.Value : null, EstrusDetection = _detection.Value, Note = _note.Text
    };

    private void ShowPreview()
    {
        _timer.Stop();
        var result = _service.Preview(Form);
        var preview = result.IsSuccess ? result.Value : null;
        _errors.Text = string.Join(Environment.NewLine, preview?.Errors ?? []);
        _warnings.Text = string.Join(Environment.NewLine, preview?.Warnings ?? []);
        _summary.Text = preview is null || preview.Errors.Count > 0 ? "" : string.Join(Environment.NewLine, new[]
        {
            $"{preview.Order}. tohumlama{(preview.LotNo is { } lot ? $" · payet {lot}" : "")}",
            $"Kızgınlığa dönüş kontrolü {preview.EstrusRecheck.ToText()}" + (preview.CheckFrom is { } from ? $" · gebelik muayenesi {from.ToText()} – {preview.CheckTo?.ToText()}" : ""),
            preview.ExpectedBirth is { } birth ? $"Gebe kalırsa beklenen doğum {birth.ToText()}" : "",
            preview.ServicePrice + preview.SemenPrice > 0
                ? $"Borç: hizmet {preview.ServicePrice.ToMoney()} + sperma {preview.SemenPrice.ToMoney()} = {(preview.ServicePrice + preview.SemenPrice).ToMoney()}" : "Borç yazılmayacak."
        }.Where(l => l.Length > 0));
    }

    protected override Result Save() => _service.Save(Form);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
