namespace VetNexus.Business.Settings;

public sealed record LabParameterForm
{
    public Guid? Id { get; init; }
    public Guid? PanelId { get; init; }
    public string Panel { get; init; } = "";

    /// <summary>Sonuçlar bu kodla saklandığı için sonradan değişmez.</summary>
    public string? Code { get; init; }
    public string? Name { get; init; }
    public string? Unit { get; init; }
    public int Decimals { get; init; } = 1;
    public string? Synonyms { get; init; }
    public byte[]? RowVersion { get; init; }
    public IReadOnlyList<LabRangeForm> Ranges { get; init; } = [];
}

public sealed record LabRangeForm
{
    public Guid? Id { get; init; }
    public Guid ParameterId { get; init; }
    public AnimalKind Kind { get; init; }

    /// <summary>Boşsa bütün yaşlar.</summary>
    public LabAgeGroup? AgeGroup { get; init; }
    public decimal? Low { get; init; }
    public decimal? High { get; init; }
    public decimal? CriticalLow { get; init; }
    public decimal? CriticalHigh { get; init; }
    public string? Source { get; init; }
    public byte[]? RowVersion { get; init; }
}

/// <summary>Laboratuvar panelleri, parametreleri ve referans aralıkları.</summary>
public interface ILabDefinitionService
{
    IReadOnlyList<LookupItem> Panels();
    Result AddPanel(string? name);
    IReadOnlyList<LabParameterForm> Parameters(Guid? panelId = null);
    Result SaveParameter(LabParameterForm form);

    /// <summary>Parametreyi aralıklarıyla siler; kayıtlı sonuçlar kalır.</summary>
    Result DeleteParameter(Guid id);
    Result SaveRange(LabRangeForm form);
    Result DeleteRange(Guid id);
}

internal sealed class LabDefinitionService(ServiceContext context) : ServiceBase(context), ILabDefinitionService
{
    public IReadOnlyList<LookupItem> Panels() => Read(uow => uow.Query<LabPanel>().OrderBy(p => p.SortOrder).Select(p => new LookupItem(p.Id, p.Name)).ToList());

    public Result AddPanel(string? name) => Write(Permission.ManageSettings, uow =>
    {
        var clean = Clean(name);
        var validator = new Validator().Required(clean, nameof(LabPanel.Name), "Panel adı", 100)
            .Check(!uow.Query<LabPanel>().Any(p => p.Name == clean), nameof(LabPanel.Name), "Bu adda bir panel zaten var.");
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new LabPanel { Name = clean!, Type = PanelType.Custom, SortOrder = (uow.Query<LabPanel>().Max(p => (int?)p.SortOrder) ?? 0) + 1 });
        return Result.Ok($"{clean} paneli eklendi. Şimdi parametrelerini ekleyin.");
    });

    public IReadOnlyList<LabParameterForm> Parameters(Guid? panelId) => Read(uow =>
        uow.Query<LabParameter>().AsNoTracking().Include(p => p.Panel).Include(p => p.ReferenceRanges).Where(p => panelId == null || p.PanelId == panelId)
            .OrderBy(p => p.Panel.SortOrder).ThenBy(p => p.SortOrder).ToList().Select(p => new LabParameterForm
            {
                Id = p.Id, PanelId = p.PanelId, Panel = p.Panel.Name, Code = p.Code, Name = p.Name, Unit = p.Unit, Decimals = p.Decimals, Synonyms = p.Synonyms, RowVersion = p.RowVersion,
                Ranges = p.ReferenceRanges.OrderBy(r => r.Kind).ThenBy(r => r.AgeGroup).Select(r => new LabRangeForm
                {
                    Id = r.Id, ParameterId = p.Id, Kind = r.Kind, AgeGroup = r.AgeGroup, Low = r.Low, High = r.High, CriticalLow = r.CriticalLow, CriticalHigh = r.CriticalHigh, Source = r.Source,
                    RowVersion = r.RowVersion
                }).ToList()
            }).ToList());

    public Result SaveParameter(LabParameterForm form) => Write(Permission.ManageSettings, uow =>
    {
        var parameter = form.Id is null ? new LabParameter { PanelId = form.PanelId ?? Guid.Empty, Code = Clean(form.Code)?.ToUpperInvariant() ?? "" } : uow.Find<LabParameter>(form.Id);
        if (parameter is null) return Result.Fail(NotFound);
        var validator = new Validator().Check(form.Id is not null || uow.Find<LabPanel>(form.PanelId) is not null, nameof(form.PanelId), "Panel seçilmelidir.")
            .Required(parameter.Code, nameof(form.Code), "Kod", 20).Required(form.Name, nameof(form.Name), "Parametre adı", 100).Required(form.Unit, nameof(form.Unit), "Birim", 30)
            .Range(form.Decimals, 0, 4, nameof(form.Decimals), "Ondalık").MaxLength(form.Synonyms, nameof(form.Synonyms), "Diğer adlar", 300)
            .Check(form.Id is not null || !uow.Query<LabParameter>().Any(p => p.PanelId == form.PanelId && p.Code == parameter.Code), nameof(form.Code), "Bu kod bu panelde zaten var.");
        if (!validator.IsValid) return validator.Fail();
        if (form.Id is not null) uow.ExpectVersion(parameter, form.RowVersion);
        else
        {
            parameter.SortOrder = (uow.Query<LabParameter>().Where(p => p.PanelId == form.PanelId).Max(p => (int?)p.SortOrder) ?? 0) + 1;
            uow.Add(parameter);
        }

        (parameter.Name, parameter.Unit, parameter.Decimals, parameter.Synonyms) = (form.Name!.Trim(), form.Unit!.Trim(), form.Decimals, Clean(form.Synonyms));
        return Result.Ok($"{parameter.Name} parametresi kaydedildi.");
    });

    public Result DeleteParameter(Guid id) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<LabParameter>(id) is not { } parameter) return Result.Fail(NotFound);
        uow.Remove(parameter);
        return Result.Ok($"{parameter.Name} parametresi silindi; kayıtlı sonuçlar duruyor.");
    });

    public Result SaveRange(LabRangeForm form) => Write(Permission.ManageSettings, uow =>
    {
        var range = form.Id is null ? new LabReferenceRange { ParameterId = form.ParameterId } : uow.Find<LabReferenceRange>(form.Id);
        if (range is null || uow.Find<LabParameter>(range.ParameterId) is not { } parameter) return Result.Fail(NotFound);
        var validator = new Validator().Check(form.Low is not null, nameof(form.Low), "Alt sınır zorunludur.").Check(form.High is not null, nameof(form.High), "Üst sınır zorunludur.")
            .Check(!(form.Low > form.High), nameof(form.High), "Üst sınır alt sınırdan küçük olamaz.")
            .Check(!(form.CriticalLow > form.Low), nameof(form.CriticalLow), "Kritik alt sınır alt sınırdan büyük olamaz.")
            .Check(!(form.CriticalHigh < form.High), nameof(form.CriticalHigh), "Kritik üst sınır üst sınırdan küçük olamaz.")
            .MaxLength(form.Source, nameof(form.Source), "Kaynak", 200)
            .Check(!uow.Query<LabReferenceRange>().Any(r => r.ParameterId == parameter.Id && r.Kind == form.Kind && r.AgeGroup == form.AgeGroup && r.Id != form.Id), nameof(form.Kind),
                "Bu tür ve yaş grubunun aralığı zaten var.");
        if (!validator.IsValid) return validator.Fail();
        if (form.Id is null) uow.Add(range);
        else uow.ExpectVersion(range, form.RowVersion);
        (range.Kind, range.AgeGroup, range.Low, range.High) = (form.Kind, form.AgeGroup, form.Low!.Value, form.High!.Value);
        (range.CriticalLow, range.CriticalHigh, range.Source) = (form.CriticalLow, form.CriticalHigh, Clean(form.Source));
        return Result.Ok($"{parameter.Name}: {range.Kind.Text().ToLower(Formatting.Turkish)} aralığı kaydedildi. Eski sonuçların değerlendirmesi değişmez.");
    });

    public Result DeleteRange(Guid id) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<LabReferenceRange>(id) is not { } range) return Result.Fail(NotFound);
        uow.Remove(range);
        return Result.Ok("Referans aralığı silindi.");
    });
}
