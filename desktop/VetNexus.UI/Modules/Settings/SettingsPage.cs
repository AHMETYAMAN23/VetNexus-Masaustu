using DevExpress.XtraEditors;
using VetNexus.Business.Settings;

namespace VetNexus.UI.Modules.Settings;

/// <summary>Yöneticinin düzenlediği süreler, eşikler ve tanım listeleri.</summary>
public sealed class SettingsPage : ModulePage
{
    private sealed record SettingLine(SettingsForm Form, SettingField Field)
    {
        public string Group => Form.Group;
        public string Label => Field.Label;
        public string Value => Field.ValueText;
        public string Range => Field.RangeText;
    }

    private readonly ISettingsService _settings;
    private readonly IDefinitionService _definitions;
    private readonly ILabDefinitionService _laboratory;
    private readonly DataGrid _values = new(), _breeds = new(), _species = new(), _parameters = new(), _ranges = new(), _consents = new(), _feasts = new(), _antibiotics = new();
    private readonly Choice<Guid?> _panel;

    public SettingsPage(ISettingsService settings, IDefinitionService definitions, ILabDefinitionService laboratory) : base("Ayarlar")
    {
        (_settings, _definitions, _laboratory) = (settings, definitions, laboratory);
        var tabs = Tabs();

        _values.Column("Grup", nameof(SettingLine.Group), 160).Column("Ayar", nameof(SettingLine.Label), 260).Column("Değer", nameof(SettingLine.Value), 80, right: true)
            .Column("İzin verilen aralık", nameof(SettingLine.Range), 120);
        Tab(tabs, "Süreler ve eşikler", _values, EditBar<SettingLine>(_values, null, line => new SettingGroupDialog(_settings, line.Form)));

        _breeds.Column("Tür", nameof(BreedForm.Kind), 70).Column("Irk", nameof(BreedForm.Name), 140).Column("Boyut", nameof(BreedForm.Size), 70).Column("Yerli", nameof(BreedForm.IsLocal), 50)
            .Column("Hayvan", nameof(BreedForm.AnimalCount), 55, "N0").Column("Dikkat notu", nameof(BreedForm.CautionNote), 320);
        Tab(tabs, "Irklar", _breeds, EditBar<BreedForm>(_breeds, () => new BreedDialog(_definitions, new BreedForm()), b => new BreedDialog(_definitions, b), b => _definitions.DeleteBreed(b.Id!.Value), b => b.Name!));

        _species.Column("Tür", nameof(SpeciesForm.Name), 140).Column("Sınıf", nameof(SpeciesForm.Class), 90).Column("CITES", nameof(SpeciesForm.IsCitesListed), 55)
            .Column("PETVET", nameof(SpeciesForm.RequiresPetvet), 55).Column("Gıda amaçlı", nameof(SpeciesForm.CanBeFoodAnimal), 65).Column("İzlenen konular", nameof(SpeciesForm.TrackingText), 260);
        Tab(tabs, "Egzotik türler", _species,
            EditBar<SpeciesForm>(_species, () => new SpeciesDialog(_definitions, new SpeciesForm()), s => new SpeciesDialog(_definitions, s), s => _definitions.DeleteSpecies(s.Id!.Value), s => s.Name!));

        _parameters.Column("Panel", nameof(LabParameterForm.Panel), 110).Column("Kod", nameof(LabParameterForm.Code), 60).Column("Parametre", nameof(LabParameterForm.Name), 140)
            .Column("Birim", nameof(LabParameterForm.Unit), 65).Column("Ondalık", nameof(LabParameterForm.Decimals), 55, "N0").Column("Diğer adları", nameof(LabParameterForm.Synonyms), 130);
        _parameters.SelectionChanged += (_, _) => ShowRanges();
        _ranges.Column("Tür", nameof(LabRangeForm.Kind), 65).Column("Yaş", nameof(LabRangeForm.AgeGroup), 50).Column("Alt", nameof(LabRangeForm.Low), 50, "0.####", right: true)
            .Column("Üst", nameof(LabRangeForm.High), 50, "0.####", right: true).Column("Kritik alt", nameof(LabRangeForm.CriticalLow), 55, "0.####", right: true)
            .Column("Kritik üst", nameof(LabRangeForm.CriticalHigh), 55, "0.####", right: true).Column("Kaynak", nameof(LabRangeForm.Source), 120);
        var parameterBar = EditBar<LabParameterForm>(_parameters, () => new LabParameterDialog(_laboratory, new LabParameterForm { PanelId = _panel!.Value }), p => new LabParameterDialog(_laboratory, p),
            p => _laboratory.DeleteParameter(p.Id!.Value), p => p.Name!, "Parametre");
        Command("Yeni panel", () => Open(new NameDialog("Yeni panel", "Panel adı", 100, _laboratory.AddPanel)), bar: parameterBar);
        _panel = Filter(Choices.OfLookup(laboratory.Panels(), "Tümü"), 170, "Panel", parameterBar);
        var rangeBar = EditBar<LabRangeForm>(_ranges, () => _parameters.Selected<LabParameterForm>() is { } p ? new LabRangeDialog(_laboratory, p, new LabRangeForm { ParameterId = p.Id!.Value }) : null,
            r => new LabRangeDialog(_laboratory, _parameters.Selected<LabParameterForm>()!, r), r => _laboratory.DeleteRange(r.Id!.Value), r => $"{r.Kind.Text()} aralığı", "Aralık");
        var ranges = new Panel();
        _ranges.Dock = DockStyle.Fill;
        ranges.Controls.AddRange([_ranges, rangeBar]);
        Tab(tabs, "Laboratuvar", Split(_parameters, ranges, 560), parameterBar);

        _consents.Column("İşlem", nameof(ConsentTemplateRow.Name), 160).Column("Risk metni", nameof(ConsentTemplateRow.Text), 620);
        Tab(tabs, "Onam metinleri", _consents, EditBar<ConsentTemplateRow>(_consents, null, c => new ConsentTemplateDialog(_definitions, c)));

        _feasts.Column("Yıl", nameof(FeastRow.Year), 60, "0").Date("Bayramın ilk günü", nameof(FeastRow.FirstDay), 120);
        Tab(tabs, "Kurban Bayramı", _feasts, EditBar<FeastRow>(_feasts, () => new FeastDialog(_definitions, DateOnly.FromDateTime(DateTime.Today)), f => new FeastDialog(_definitions, f.FirstDay),
            f => _definitions.DeleteFeast(f.Id), f => $"{f.Year} yılının tarihi"));

        _antibiotics.Column("Antibiyotik ya da sınıf", nameof(LookupItem.Text), 240);
        Tab(tabs, "Kritik antibiyotikler", _antibiotics, EditBar<LookupItem>(_antibiotics, () => new NameDialog("Kritik antibiyotik", "Antibiyotik ya da sınıf adı", 60, _definitions.AddCriticalAntibiotic),
            null, a => _definitions.DeleteCriticalAntibiotic(a.Id), a => a.Text));
        Body.Controls.Add(tabs);
    }

    /// <summary>Tanım listesinin Yeni, Düzenle ve Sil düğmeleri; verilmeyen işlemin düğmesi çıkmaz.</summary>
    private FlowLayoutPanel EditBar<T>(DataGrid grid, Func<EditDialog?>? create, Func<T, EditDialog>? edit, Func<T, Result>? delete = null, Func<T, string>? name = null, string noun = "") where T : class
    {
        var bar = Bar();
        string Label(string verb) => noun.Length == 0 ? verb : $"{noun} {verb.ToLower(Formatting.Turkish)}";
        if (create is not null)
            Command(Label("Ekle"), () =>
            {
                if (create() is { } dialog) Open(dialog);
            }, ButtonKind.Primary, bar: bar);
        if (edit is not null)
        {
            void Edit() => WithSelected<T>(grid, row => Open(edit(row)));
            Command("Düzenle", Edit, create is null ? ButtonKind.Primary : ButtonKind.Secondary, bar: bar);
            grid.RowActivated += (_, _) => Edit();
        }

        if (delete is not null)
            Command("Sil", () => WithSelected<T>(grid, row => Execute(() => delete(row), $"{name!(row)} silinsin mi?")), ButtonKind.Danger, bar: bar);
        return bar;
    }

    public override void Reload()
    {
        var panel = _panel.Value;
        Fetch(() => (Settings: _settings.Groups(), Breeds: _definitions.Breeds(), Species: _definitions.Species(), Parameters: _laboratory.Parameters(panel),
            Consents: _definitions.ConsentTemplates(), Feasts: _definitions.Feasts(), Antibiotics: _definitions.CriticalAntibiotics(), Panels: _laboratory.Panels()), data =>
        {
            _values.SetRows(data.Settings.SelectMany(f => f.Fields.Select(field => new SettingLine(f, field))));
            _breeds.SetRows(data.Breeds);
            _species.SetRows(data.Species);
            _parameters.SetRows(data.Parameters);
            _consents.SetRows(data.Consents);
            _feasts.SetRows(data.Feasts);
            _antibiotics.SetRows(data.Antibiotics);
            _panel.Refill(data.Panels, "Tümü");
            ShowRanges();
            Idle("Değişiklikler bundan sonraki hesaplarda kullanılır; geçmiş kayıtlar değişmez. Hizmet fiyatları ve kampanya ayları kendi sayfalarında düzenlenir.");
        });
    }

    private void ShowRanges() => _ranges.SetRows(_parameters.Selected<LabParameterForm>()?.Ranges ?? []);
}
