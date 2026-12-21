namespace VetNexus.Business.Laboratory;

public sealed record LabInput(string Code, decimal Value);

/// <summary>Girilen değerleri işaretler ve sonucu oluşturur. Elle giriş ile cihazdan gelen sonucun onayı ortak kullanır; kaydetmez.</summary>
internal sealed class LabResultWriter(IUnitOfWork uow, DateTime now)
{
    private readonly DateOnly _today = DateOnly.FromDateTime(now);
    private readonly List<LabParameter> _parameters = uow.Query<LabParameter>().Include(p => p.ReferenceRanges).ToList();

    public LabSettings Settings { get; } = uow.Query<LabSettings>().FirstOrDefault() ?? new LabSettings();

    /// <summary>Tanımsız ya da tekrarlanan kodda başarısız döner. Na, Cl ve HCO3 varsa anyon açığını ekler.</summary>
    public Result<List<LabValue>> Evaluate(RegisteredAnimal animal, Guid? panelId, IReadOnlyList<LabInput> inputs)
    {
        var values = new List<LabValue>();
        foreach (var input in inputs)
        {
            var code = input.Code.Trim().ToUpperInvariant();
            if (values.Any(v => v.Code == code)) return Result<List<LabValue>>.Fail($"{code} iki kez girilmiş.");
            if (Find(code, panelId) is not { } parameter) return Result<List<LabValue>>.Fail($"{code} tanımlı bir parametre değil.");
            values.Add(Value(parameter, input.Value, animal));
        }

        decimal? Get(string code) => values.Find(v => v.Code == code)?.Value;
        if (Get(LabRules.AnionGapCode) is null && LabRules.AnionGap(Get("NA"), Get("CL"), Get("HCO3")) is { } gap && Find(LabRules.AnionGapCode, panelId) is { } gapParameter)
        {
            var calculated = Value(gapParameter, gap, animal);
            calculated.IsCalculated = true;
            values.Add(calculated);
        }

        return values;
    }

    private LabParameter? Find(string code, Guid? panelId) => _parameters.Find(p => p.Code == code && p.PanelId == panelId) ?? _parameters.Find(p => p.Code == code);

    private LabValue Value(LabParameter parameter, decimal value, RegisteredAnimal animal)
    {
        var range = LabRules.RangeFor(parameter, animal, _today);
        value = Math.Round(value, parameter.Decimals, MidpointRounding.AwayFromZero);
        return new LabValue
        {
            Code = parameter.Code, ParameterName = parameter.Name, Unit = parameter.Unit, Decimals = parameter.Decimals, Value = value, Flag = LabRules.Flag(value, range),
            RefLow = range?.Low, RefHigh = range?.High, CriticalLow = range?.CriticalLow, CriticalHigh = range?.CriticalHigh
        };
    }

    public Result<TestResult> Add(LabResultForm form, LabFile? file = null)
    {
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId);
        var panel = uow.Find<LabPanel>(form.PanelId);
        var validator = new Validator().Check(animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(panel is not null, nameof(form.PanelId), "Panel seçilmelidir.").Check(form.SampleType is not null, nameof(form.SampleType), "Numune türü seçilmelidir.")
            .Check(form.CollectedAt <= now, nameof(form.CollectedAt), "Numune alınış zamanı ileri bir zaman olamaz.")
            .MaxLength(form.DeviceName, nameof(form.DeviceName), "Cihaz / laboratuvar", 100).MaxLength(form.SampleNo, nameof(form.SampleNo), "Numune no", 30)
            .Check(form.Values.Count > 0, nameof(form.Values), "En az bir parametre değeri girilmelidir.");
        if (!validator.IsValid) return validator.Fail<TestResult>();
        var values = Evaluate(animal!, panel!.Id, form.Values);
        if (!values.IsSuccess) return Result<TestResult>.Fail(values.Message);

        var outside = values.Value.Where(v => v.Flag is not (LabFlag.Normal or LabFlag.NoReference)).Select(v => $"{v.ParameterName} {v.Flag.Text().ToLower(Formatting.Turkish)}").ToList();
        var test = new TestResult
        {
            AnimalId = animal!.Id, VeterinarianId = form.VeterinarianId!.Value, Date = now, PanelId = panel.Id, SampleType = form.SampleType, CollectedAt = form.CollectedAt, Source = form.Source,
            Type = panel.Type switch
            {
                PanelType.Hemogram => TestType.Hemogram, PanelType.Biochemistry => TestType.Biochemistry, PanelType.BloodGasElectrolyte => TestType.BloodGas, _ => TestType.Other
            },
            DeviceName = string.IsNullOrWhiteSpace(form.DeviceName) ? null : form.DeviceName.Trim(), SampleNo = string.IsNullOrWhiteSpace(form.SampleNo) ? null : form.SampleNo.Trim(),
            LabFileId = file?.Id, Values = values.Value, Summary = outside.Count == 0 ? $"{panel.Name}: referans dışı değer yok" : $"{panel.Name}: {string.Join(", ", outside)}"
        };
        uow.Add(test);
        var hasCritical = test.HasCriticalValue;
        return Result<TestResult>.Ok(test, $"{animal.Identity}: {panel.Name} sonucu kaydedildi.{(hasCritical ? " Kritik değer var!" : "")}");
    }
}
