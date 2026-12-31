using DevExpress.XtraEditors;
using VetNexus.Business.Field;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Field;

/// <summary>İlçelerin ve işletmelerin hastalık riski, nedenleriyle; sağda işletmeler Elazığ haritasında risk rengiyle.</summary>
public sealed class RegionalRiskPage : ModulePage
{
    private readonly IRegionalRiskService _service;
    private readonly FieldSelection _selection;
    private readonly DataGrid _regions = new(), _farms = new();
    private readonly Choice<AnimalGroup?> _group;
    private readonly DateInput _from, _to;
    private readonly Choice<Guid?> _veterinarian;
    private readonly LabelControl _warning = Theme.Label("", Theme.BoldFont, Theme.Error);
    private readonly SimpleButton _add;
    private readonly RiskMap _map = new();

    public RegionalRiskPage(IRegionalRiskService service, IVeterinarianService veterinarians, FieldSelection selection, ICurrentUser user) : base("Bölgesel risk")
    {
        (_service, _selection) = (service, selection);
        _add = Command("İlçeyi saha planına ekle", AddRegion, ButtonKind.Primary, user.Can(Permission.EditRecords));
        _group = Filter(Choices.OfEnum<AnimalGroup>("Tümü", AnimalGroup.Cattle, AnimalGroup.SmallRuminant, AnimalGroup.Poultry, AnimalGroup.Horse), 120, "Hayvan grubu");
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-RiskRules.WindowDays))), 115, "Tarih aralığı");
        _to = Filter(new DateInput(), 115);
        _veterinarian = Filter(Choices.OfLookup(veterinarians.Lookup(), "Tümü"), 170, "Sorumlu veteriner");

        _regions.Column("İlçe", nameof(RiskRegion.District), 90).Column("Risk", nameof(RiskRegion.Level), 75).Column("Puan (%)", nameof(RiskRegion.Percent), 55, "N0")
            .Column("İşletme", nameof(RiskRegion.FarmCount), 55, "N0").Column("Nedenler", nameof(RiskRegion.Reasons), 480);
        _regions.RowColor = row => row is RiskRegion r ? ColorOf(r.Level) : null;
        _regions.SelectionChanged += (_, _) => ShowRegion();
        _farms.Column("İşletme", nameof(RiskFarmRow.Name), 160).Column("Köy", nameof(RiskFarmRow.Village), 90).Column("Risk", nameof(RiskFarmRow.Level), 75)
            .Column("Puan (%)", nameof(RiskFarmRow.Percent), 55, "N0").Column("Nedenler", nameof(RiskFarmRow.Reasons), 420);
        _farms.RowColor = row => row is RiskFarmRow r ? ColorOf(r.Level) : null;
        _warning.Dock = DockStyle.Top;
        _warning.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _warning.Padding = new Padding(4, 6, 4, 6);
        var bottom = new Panel();
        bottom.Controls.AddRange([_farms, _warning]);
        _farms.Dock = DockStyle.Fill;
        Body.Controls.Add(Split(Split(_regions, bottom, 260, below: true), _map, 520));
    }

    public static Color? ColorOf(RiskLevel level) => level switch
    {
        RiskLevel.High or RiskLevel.VeryHigh => Theme.ErrorBack, RiskLevel.Medium => Theme.WarningBack, _ => null
    };

    public override void Reload()
    {
        var filter = new RiskFilter(_group.Value, _from.Date, _to.Date, _veterinarian.Value);
        Fetch(() => _service.Regions(filter), result =>
        {
            var rows = result.IsSuccess ? result.Value : [];
            _regions.SetRows(rows);
            _map.Show(rows);
            ShowRegion();
            Idle(result.IsSuccess ? $"{rows.Sum(r => r.FarmCount)} işletme · {rows.Count(r => r.Level >= RiskLevel.High)} ilçede risk yüksek. İlçenin riski en riskli işletmesininkidir." : result.Message);
        });
    }

    private void ShowRegion()
    {
        var region = _regions.Selected<RiskRegion>();
        _farms.SetRows(region?.Farms ?? []);
        _warning.Text = region?.Warning ?? "";
        _warning.Visible = region?.Warning is not null;
        _add.Enabled = region is { FarmCount: > 0 };
        _map.ZoomTo(region);
    }

    private void AddRegion() => WithSelected<RiskRegion>(_regions, region =>
    {
        _selection.Farms.UnionWith(region.Farms.Select(f => f.Id));
        Success($"{region.District}: {region.FarmCount} işletme eklendi. Saha planı sayfasında seçili gelir.");
    });
}
