using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Laboratory;
using VetNexus.Business.People;
using VetNexus.UI.Modules.Clinic;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Panel sonucunu elle girme ya da cihazdan geleni kontrol edip onaylama.</summary>
public sealed class LabResultDialog : EditDialog
{
    private const decimal MaxValue = 1_000_000;

    private readonly ILaboratoryService _service;
    private readonly Func<LabResultForm, Result> _save;
    private readonly Choice<Guid?> _animal, _veterinarian, _panel;
    private readonly Choice<SampleType?> _sample;
    private readonly DateTimeInput _collected;
    private readonly Choice<LabSource?>? _source;
    private readonly TextEdit _device, _sampleNo;
    private readonly DataGrid _values = new();
    private readonly LabelControl _warnings;
    private readonly IReadOnlyList<LabInput> _read;

    /// <param name="service">Laboratuvar servisi.</param>
    /// <param name="animals">Hayvan listesi.</param>
    /// <param name="veterinarians">Veteriner listesi.</param>
    /// <param name="veterinarianId">Seçili gelecek veteriner.</param>
    /// <param name="incoming">Onaylanacak gelen sonuç; elle girişte null.</param>
    /// <param name="import">Gelen sonucu onaylayan servis.</param>
    public LabResultDialog(ILaboratoryService service, IAnimalService animals, IVeterinarianService veterinarians, Guid? veterinarianId, IncomingRow? incoming = null,
        IDeviceImportService? import = null) : base(incoming is null ? "Laboratuvar sonucu" : $"Gelen sonucu onayla: {incoming.FileName}, satır {incoming.RowNo}", columns: 3, height: 690,
        saveText: incoming is null ? "Kaydet" : "Onayla ve kaydet")
    {
        _service = service;
        _save = incoming is null ? form => service.Save(form) : form => import!.Approve(incoming.Id, form);
        _read = incoming?.Parsed.Values ?? [];
        if (incoming is not null)
            Note($"Dosyadaki numune no: {incoming.SampleNo ?? "yok"}, hasta: {incoming.Patient ?? "yok"}. Eşleştirme: {incoming.Reason} ({incoming.Confidence.Text().ToLower(Formatting.Turkish)} güven)."
                + (incoming.Unreadable.Length > 0 ? $" Okunamayan: {incoming.Unreadable}." : ""), incoming.Confidence >= MatchConfidence.High ? Theme.Surface : Theme.WarningBack);
        _animal = Add(nameof(LabResultForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter())), true);
        _animal.Value = incoming?.AnimalId;
        _veterinarian = Add(nameof(LabResultForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _panel = Add(nameof(LabResultForm.PanelId), "Panel", Choices.OfLookup(service.Panels(), "Seçin"), true);
        _panel.Value = incoming is null ? service.Panels().FirstOrDefault()?.Id : import!.SuggestPanel(incoming.Id);
        _sample = Add(nameof(LabResultForm.SampleType), "Numune türü", Choices.OfEnum<SampleType>("Seçin"), true);
        _collected = Add(nameof(LabResultForm.CollectedAt), "Numune alınışı", new DateTimeInput(incoming?.Parsed.Date?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Now), true);
        _sampleNo = TextField(nameof(LabResultForm.SampleNo), "Numune no", incoming?.SampleNo, maxLength: 30);
        if (incoming is null)
        {
            _source = Add(nameof(LabResultForm.Source), "Kaynak", Choices.OfEnum<LabSource>(), true);
            _source.Value = LabSource.ManualEntry;
        }

        _device = TextField(nameof(LabResultForm.DeviceName), "Cihaz / laboratuvar", incoming?.Profile, maxLength: 100);
        _values.Column("Parametre", nameof(LabEntryRow.Name), 170).Column("Kod", nameof(LabEntryRow.Code), 60).Column("Birim", nameof(LabEntryRow.Unit), 70)
            .Column("Referans", nameof(LabEntryRow.Reference), 100).Column("Durum", nameof(LabEntryRow.Flag), 90)
            .Editable("Değer (yazın)", nameof(LabEntryRow.Value), 100, MaxValue, 2, -MaxValue);
        _values.RowColor = row => (row as LabEntryRow)?.Flag switch
        {
            LabFlag.CriticalLow or LabFlag.CriticalHigh => Theme.ErrorBack, LabFlag.Low or LabFlag.High => Theme.WarningBack, _ => null
        };
        Host(_values, 280, nameof(LabResultForm.Values));
        ButtonRow(Theme.Button("Değerleri kontrol et", onClick: (_, _) => Check()));
        _warnings = Note("");
        _panel.EditValueChanged += (_, _) => ShowRows();
        _animal.EditValueChanged += (_, _) => ShowRows();
        ShowRows(_read);
    }

    private List<LabInput> Inputs() => _values.EditedRows<LabEntryRow>().Where(r => r.Value is not null).Select(r => new LabInput(r.Code, r.Value!.Value)).ToList();

    /// <summary>Panelin satırlarını yazılmış değerleri koruyarak yeniler.</summary>
    private void ShowRows(IReadOnlyList<LabInput>? known = null)
    {
        known ??= Inputs();
        var rows = _panel.Value is { } panel ? _service.EntryRows(panel, _animal.Value).ToList() : [];
        foreach (var row in rows) row.Value = known.FirstOrDefault(k => k.Code == row.Code)?.Value;
        // Cihaz dosyasındaki başka panele ait değerler de kaybolmasın.
        rows.AddRange(_read.Where(r => rows.All(x => x.Code != r.Code)).Select(r => new LabEntryRow { Code = r.Code, Name = r.Code, Unit = "", Value = r.Value }));
        _values.SetRows(rows);
        _warnings.Text = "";
        if (_animal.Value is not null && rows.Any(r => r.Value is not null)) Check();
    }

    private IReadOnlyList<string> Check()
    {
        var rows = _values.EditedRows<LabEntryRow>();
        if (_animal.Value is not { } animal || _panel.Value is not { } panel)
        {
            _warnings.Text = "Değerlerin kontrolü için hayvan ve panel seçin.";
            return [];
        }

        var preview = _service.Preview(animal, panel, Inputs());
        if (!preview.IsSuccess)
        {
            _warnings.Text = preview.Message;
            return [];
        }

        foreach (var row in rows)
        {
            var value = preview.Value.Values.FirstOrDefault(v => v.Code == row.Code);
            row.Flag = value?.Flag;
            if (value is not null) row.Reference = value.Reference;
        }

        var calculated = preview.Value.Values.Where(v => v.IsCalculated).Select(v => $"Hesaplanan {v.Name.ToLower(Formatting.Turkish)}: {v.Value} ({v.Flag.Text().ToLower(Formatting.Turkish)})");
        _values.SetRows(rows);
        _warnings.Text = string.Join(Environment.NewLine, preview.Value.Warnings.Concat(calculated));
        return preview.Value.Warnings;
    }

    protected override Result Save()
    {
        var warnings = Check();
        if (warnings.Count > 0 && !Dialogs.Confirm(this, string.Join(Environment.NewLine, warnings.Append("").Append("Değerler doğru mu, kaydedilsin mi?")))) return Result.Fail("Kaydedilmedi. Değerleri düzeltip yeniden deneyin.");
        return _save(new LabResultForm
        {
            AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, PanelId = _panel.Value, SampleType = _sample.Value, CollectedAt = _collected.Value,
            Source = _source?.Value ?? LabSource.InHouseDevice, DeviceName = _device.Text, SampleNo = _sampleNo.Text, Values = Inputs()
        });
    }
}
