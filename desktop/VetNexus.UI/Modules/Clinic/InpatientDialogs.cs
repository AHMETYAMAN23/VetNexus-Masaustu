using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Messaging;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Operasyon planlama.</summary>
public sealed class SurgeryDialog : EditDialog
{
    private readonly ISurgeryService _service;
    private readonly SurgeryForm _form;
    private readonly Choice<Guid?> _animal, _veterinarian;
    private readonly DateTimeInput _date;
    private readonly Choice<SurgeryType?> _type;
    private readonly TextEdit _anaesthesia;
    private readonly Choice<int> _asa;

    public SurgeryDialog(ISurgeryService service, IAnimalService animals, IVeterinarianService veterinarians, SurgeryForm form) : base(form.Id is null ? "Yeni operasyon" : "Operasyonu düzenle")
    {
        (_service, _form) = (service, form);
        _animal = Add(nameof(SurgeryForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter()).Where(a => a.Kind != AnimalKind.Chicken)), true, wide: true);
        _animal.Value = form.AnimalId;
        _type = Add(nameof(SurgeryForm.Type), "Operasyon", Choices.OfEnum<SurgeryType>(), true);
        _type.Value = form.Type;
        _date = Add(nameof(SurgeryForm.Date), "Tarih ve saat", new DateTimeInput(form.Date), true);
        _veterinarian = Add(nameof(SurgeryForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = form.VeterinarianId;
        _anaesthesia = TextField(nameof(SurgeryForm.AnaesthesiaMethod), "Anestezi yöntemi (ör. Genel, izofluran)", form.AnaesthesiaMethod, true, 100);
        _asa = Add(nameof(SurgeryForm.AsaClass), "ASA sınıfı (anestezi riski)", new Choice<int>().Fill(
            [(1, "1 · Sağlıklı"), (2, "2 · Hafif sistemik hastalık"), (3, "3 · Ağır sistemik hastalık"), (4, "4 · Yaşamı tehdit eden hastalık"), (5, "5 · Operasyonsuz yaşaması beklenmiyor")]), true);
        _asa.Value = form.AsaClass;
        Note("Operasyon başlamadan önce sahibi onam formunu imzalar. Ücreti, operasyon tamamlanınca hizmet listesinden borç yazılır.", Theme.SuccessBack);
    }

    protected override Result Save() => _service.Save(_form with
    {
        AnimalId = _animal.Value, Type = _type.Value ?? SurgeryType.Other, Date = _date.Value, VeterinarianId = _veterinarian.Value, AnaesthesiaMethod = _anaesthesia.Text, AsaClass = _asa.Value
    });
}

/// <summary>Onamsız, acil operasyon başlatma.</summary>
public sealed class EmergencyStartDialog : EditDialog
{
    private readonly ISurgeryService _service;
    private readonly Guid _surgeryId;
    private readonly MemoEdit _reason;

    public EmergencyStartDialog(ISurgeryService service, SurgeryRow surgery) : base($"Acil başlat: {surgery.Animal}", saveText: "Onamsız başlat")
    {
        (_service, _surgeryId) = (service, surgery.Id);
        Note("Onam formu imzalanmamış. Yalnız gecikme hayati risk taşıyorsa başlatın; gerekçe kayda geçer ve form sonradan imzalatılır.", Theme.ErrorBack);
        _reason = MemoField("EmergencyReason", "Acil gerekçesi (en az 10 karakter)", required: true);
    }

    protected override Result Save() => _reason.Text.Trim().Length == 0
        ? new Validator().Check(false, "EmergencyReason", "Acil gerekçesi yazılmalıdır.").Fail()
        : _service.Start(_surgeryId, _reason.Text);
}

/// <summary>Operasyon sonucu.</summary>
public sealed class SurgeryResultDialog : EditDialog
{
    private readonly ISurgeryService _service;
    private readonly Guid _surgeryId;
    private readonly NumberInput _duration;
    private readonly MemoEdit _complications, _note;

    public SurgeryResultDialog(ISurgeryService service, SurgeryRow surgery) : base($"Operasyon sonucu: {surgery.Animal}")
    {
        (_service, _surgeryId) = (service, surgery.Id);
        var elapsed = surgery.StartedAt is { } start ? (int)Math.Clamp((DateTime.Now - start).TotalMinutes, 1, 1440) : 30;
        _duration = Add(nameof(SurgeryResultForm.DurationMinutes), "Süre (dakika)", new NumberInput(surgery.DurationMinutes > 0 ? surgery.DurationMinutes : elapsed, 1, 1440), true);
        _complications = MemoField(nameof(SurgeryResultForm.Complications), "Komplikasyon (yoksa boş)", surgery.Complications, maxLength: 1000);
        _note = MemoField(nameof(SurgeryResultForm.DischargeNote), "Bakım notu", surgery.DischargeNote, maxLength: 2000);
    }

    protected override Result Save() => _service.SaveResult(new SurgeryResultForm(_surgeryId, _duration.Integer, _complications.Text, _note.Text));
}

/// <summary>Hayvanı yatışa alma.</summary>
public sealed class AdmissionDialog : EditDialog
{
    private readonly IHospitalizationService _service;
    private readonly Choice<Guid?> _animal, _veterinarian;
    private readonly DateTimeInput _admittedAt;
    private readonly TextEdit _cage;

    public AdmissionDialog(IHospitalizationService service, IAnimalService animals, IVeterinarianService veterinarians, Guid? veterinarianId) : base("Yatışa al")
    {
        _service = service;
        _animal = Add(nameof(AdmissionForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter()).Where(a => a.Kind != AnimalKind.Chicken)), true, wide: true);
        _admittedAt = Add(nameof(AdmissionForm.AdmittedAt), "Giriş", new DateTimeInput(DateTime.Now), true);
        _cage = TextField(nameof(AdmissionForm.CageNo), "Kafes / bölme no", required: true, maxLength: 20);
        _veterinarian = Add(nameof(AdmissionForm.VeterinarianId), "Sorumlu veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
    }

    protected override Result Save() => _service.Admit(new AdmissionForm
    {
        AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, AdmittedAt = _admittedAt.Value, CageNo = _cage.Text
    });
}

/// <summary>Yatan hayvan için takip notu.</summary>
public sealed class InpatientNoteDialog : EditDialog
{
    private readonly IHospitalizationService _service;
    private readonly Guid _stayId;
    private readonly MemoEdit _note;
    private readonly OptionalNumberInput _temperature;
    private readonly TextEdit _medicines;
    private readonly Choice<Guid?> _veterinarian;

    public InpatientNoteDialog(IHospitalizationService service, IVeterinarianService veterinarians, HospitalizationRow stay, Guid? veterinarianId) : base($"Takip notu: {stay.Animal}")
    {
        (_service, _stayId) = (service, stay.Id);
        _note = MemoField(nameof(InpatientNoteForm.Note), "Not", required: true, maxLength: 2000);
        _temperature = Add(nameof(InpatientNoteForm.Temperature), "Ateş (°C)", new OptionalNumberInput());
        _veterinarian = Add(nameof(InpatientNoteForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId ?? stay.VeterinarianId;
        _medicines = TextField(nameof(InpatientNoteForm.GivenMedicines), "Verilen ilaçlar (stoktan düşmez)", maxLength: 500, wide: true);
    }

    protected override Result Save() => _service.AddNote(new InpatientNoteForm
    {
        HospitalizationId = _stayId, Note = _note.Text, Temperature = _temperature.Number, GivenMedicines = _medicines.Text, VeterinarianId = _veterinarian.Value
    });
}

/// <summary>Taburcu etme; yazılacak borcu önceden gösterir.</summary>
public sealed class DischargeDialog : EditDialog
{
    private readonly IHospitalizationService _service;
    private readonly Guid _stayId;
    private readonly DateTimeInput _dischargedAt;

    public DischargeDialog(IHospitalizationService service, HospitalizationRow stay) : base($"Taburcu et: {stay.Animal}", saveText: "Taburcu et")
    {
        (_service, _stayId) = (service, stay.Id);
        _dischargedAt = Add("DischargedAt", "Çıkış", new DateTimeInput(DateTime.Now), true);
        var summary = Note(service.DischargeSummary(stay.Id, DateTime.Now), Theme.SuccessBack);
        _dischargedAt.EditValueChanged += (_, _) => summary.Text = service.DischargeSummary(stay.Id, _dischargedAt.Value);
    }

    protected override Result Save() => _service.Discharge(_stayId, _dischargedAt.Value);
}

/// <summary>Taburcu talimatı taslağını düzenleme ve onaylama; onaylanmışsa yalnız gösterir.</summary>
public sealed class DischargeInstructionDialog : EditDialog
{
    private readonly IDischargeService _service;
    private readonly MemoEdit _text;
    private readonly DateInput _checkup;
    private readonly CheckEdit? _approve;
    private DischargeInstructionView _view;

    public DischargeInstructionDialog(IDischargeService service, IMessageService messages, DischargeInstructionView view, bool canApprove)
        : base($"Taburcu talimatı: {view.Animal}", height: 640, saveText: view.IsApproved ? "Kapat" : "Kaydet", canCancel: !view.IsApproved)
    {
        (_service, _view) = (service, view);
        Note(view.IsApproved ? $"Dr. {view.ApprovedBy} tarafından {view.ApprovedAt?.ToText()} tarihinde onaylandı; artık değiştirilemez."
            : "Bu bir taslaktır. İlaç, kontrol ve arınma bölümleri kayıtlardan yazılır; yapay zeka yalnız beslenme, belirti ve bakım önerilerini yazar. Metni gözden geçirip düzeltin; sahibe yalnız veteriner onayından sonra verilir.", view.IsApproved ? Theme.SuccessBack : null);
        _text = MemoField("Text", "Talimat", view.Text, required: true, maxLength: DischargeInstruction.MaxTextLength, height: 340);
        _text.Properties.ReadOnly = view.IsApproved;
        _checkup = Add("CheckupDate", "Kontrol günü", new DateInput(view.CheckupDate, optional: true));
        _checkup.Properties.ReadOnly = view.IsApproved;
        if (view.IsApproved)
        {
            ButtonRow(Theme.Button("Sahibine SMS gönder", onClick: (_, _) =>
            {
                if (!Dialogs.Confirm(this, $"{view.Customer} için talimatın hazır olduğunu bildiren SMS gönderilsin mi?")) return;
                var sent = messages.SendDischargeNotice(view.HospitalizationId);
                if (sent.IsSuccess) Dialogs.Info(this, sent.Message);
                else Dialogs.Error(this, sent.Message);
            }));
            return;
        }

        if (canApprove) _approve = CheckField("Approve", "Okudum, onaylıyorum");
        ButtonRow(Theme.Button("Yapay zeka ile yaz", onClick: (_, _) => Rewrite(() => _service.CreateAiDraftAsync(_view.HospitalizationId))),
            Theme.Button("Kayıtlardan yeniden yaz", onClick: (_, _) => Rewrite(() => Task.FromResult(_service.CreateDraft(_view.HospitalizationId)))));
    }

    private async void Rewrite(Func<Task<Result<DischargeInstructionView?>>> write)
    {
        if (!Dialogs.Confirm(this, "Metin yeniden yazılacak; yaptığınız düzeltmeler silinir. Devam edilsin mi?")) return;
        var (done, result) = await Waiting.RunAsync(this, write);
        if (!done) return;
        if (!result!.IsSuccess)
        {
            Dialogs.Error(this, result.Message);
            return;
        }

        _view = result.Value!;
        (_text.Text, _checkup.Date) = (_view.Text, _view.CheckupDate);
    }

    protected override Result Save() => _view.IsApproved ? Result.Ok()
        : _approve is { Checked: true } ? _service.Approve(_view.Id, _text.Text, _checkup.Date, _view.RowVersion)
        : _service.SaveDraft(_view.Id, _text.Text, _checkup.Date, _view.RowVersion);
}

/// <summary>Onam formunu imzalatma ya da imzalanmış formu gösterme.</summary>
public sealed class ConsentDialog : EditDialog
{
    private readonly IConsentService _service;
    private readonly ConsentView _view;
    private readonly NumberInput _feeMin, _feeMax;
    private readonly CheckEdit? _anaesthesia;
    private readonly TextEdit _signedBy;
    private readonly SignaturePad _pad = new();

    public ConsentDialog(IConsentService service, ConsentView view)
        : base($"Onam formu: {view.Animal}", saveText: view.IsSigned ? "Kapat" : "İmzalandı, kaydet", canCancel: !view.IsSigned)
    {
        (_service, _view) = (service, view);
        Section($"{view.ProcedureName} · {view.Animal} · Dr. {view.Veterinarian}");
        var risks = MemoField("RiskText", "Riskler", view.RiskText.Length > 0 ? view.RiskText : "Bu işlem için onam metni tanımlı değil.", maxLength: ConsentTemplate.MaxTextLength, height: 90);
        risks.Properties.ReadOnly = true;
        _feeMin = Add(nameof(ConsentSignature.FeeMin), "Tahmini ücret, en az (TL)", new NumberInput(view.FeeMin, 0, 10_000_000, 2), true);
        _feeMax = Add(nameof(ConsentSignature.FeeMax), "Tahmini ücret, en çok (TL)", new NumberInput(view.FeeMax, 0, 10_000_000, 2), true);
        _signedBy = TextField(nameof(ConsentSignature.SignedBy), "İmzalayanın adı soyadı", view.IsSigned ? view.SignedBy : view.Customer, true, 120, wide: true);
        if (view.RequiresAnaesthesia)
            _anaesthesia = CheckField(nameof(ConsentSignature.AnaesthesiaApproved), $"Anestezi riskini kabul ediyorum{(view.AnaesthesiaMethod is null ? "" : $" ({view.AnaesthesiaMethod})")}", view.AnaesthesiaApproved);
        Host(_pad, 140, nameof(ConsentSignature.Signature));
        if (view.IsSigned)
        {
            _pad.Show(view.Signature!);
            Note($"{view.SignedAt?.ToText()} tarihinde imzalandı.", Theme.SuccessBack);
            foreach (var box in new BaseEdit?[] { _feeMin, _feeMax, _signedBy, _anaesthesia }) if (box is not null) box.Properties.ReadOnly = true;
        }
        else
        {
            ButtonRow(Theme.Button("İmzayı temizle", onClick: (_, _) => _pad.Clear()));
        }
    }

    protected override Result Save() => _view.IsSigned ? Result.Ok() : _service.Sign(new ConsentSignature
    {
        Type = _view.Type, SourceId = _view.SourceId, FeeMin = _feeMin.Value, FeeMax = _feeMax.Value, SignedBy = _signedBy.Text, AnaesthesiaApproved = _anaesthesia?.Checked ?? false,
        Signature = _pad.ToPng()
    });
}
