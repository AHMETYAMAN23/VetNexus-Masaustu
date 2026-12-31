using DevExpress.XtraEditors;
using DevExpress.XtraMap;
using VetNexus.Business.Field;
using VetNexus.Business.People;
using MapPoint = DevExpress.XtraMap.GeoPoint;

namespace VetNexus.UI.Modules.Field;

/// <summary>
/// Elazığ haritasında işletmeler risk rengiyle. Zemin OpenStreetMap'ten iner; internet yoksa zemin boş kalır ama
/// noktalar yine çizilir.
/// </summary>
public sealed class RiskMap : Panel
{
    private const string Agent = "VetNexus-Masaustu/1.0 (+https://github.com/AHMETYAMAN23/VetNexus-Masaustu)";
    private const string Referer = "https://github.com/AHMETYAMAN23/VetNexus-Masaustu";
    private static readonly MapPoint Center = new(38.67, 39.40);

    private readonly MapControl _map = new() { Dock = DockStyle.Fill, CenterPoint = Center, ZoomLevel = 9 };
    private readonly VectorItemsLayer _districts = new() { Data = new MapItemStorage(), ShapeTitlesVisibility = VisibilityMode.Visible };
    private readonly VectorItemsLayer _farms = new()
    {
        Data = new MapItemStorage(),
        ToolTipPattern = "<b>{Name}</b> ({Village})\r\nRisk: {Level} · %{Percent}\r\n{Reasons}",
        EnableHighlighting = true
    };

    public RiskMap()
    {
        // OpenStreetMap kullanım kuralı: istek uygulamayı tanıtan bir User-Agent taşımalı, yoksa "Access blocked" karosu döner.
        var tiles = new OpenStreetMapDataProvider { TileUriTemplate = "https://tile.openstreetmap.org/{1}/{2}/{3}.png" };
        tiles.WebRequest += (_, e) =>
        {
            e.UserAgent = Agent;
            e.Referer = Referer;        };
        _map.Layers.Add(new ImageLayer { DataProvider = tiles });
        _map.Layers.Add(_districts);
        _map.Layers.Add(_farms);
        _map.ToolTipController = new DevExpress.Utils.ToolTipController { AllowHtmlText = true };
        _map.ShowToolTips = true;
        _map.NavigationPanelOptions.Visible = false;

        var legend = new LabelControl
        {
            Dock = DockStyle.Bottom, AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(6, 4, 6, 4),
            Text = string.Join("   ", Enum.GetValues<RiskLevel>().Select(l => $"<color={Html(ColorOf(l))}>●</color> {l.Text()}"))
                + "<br><size=-1><color=gray>Harita: © OpenStreetMap katkıda bulunanlar</color></size>"
        };
        Controls.AddRange([_map, legend]);
        AddDistricts();
    }

    public static Color ColorOf(RiskLevel level) => level switch
    {
        RiskLevel.Healthy => Color.FromArgb(46, 139, 87),
        RiskLevel.Low => Color.FromArgb(154, 190, 60),
        RiskLevel.Medium => Color.FromArgb(232, 160, 32),
        RiskLevel.High => Color.FromArgb(214, 64, 40),
        RiskLevel.VeryHigh => Color.FromArgb(128, 16, 16),
        _ => Color.FromArgb(150, 150, 150)
    };

    /// <summary>Bütün işletmeleri risk rengiyle çizer.</summary>
    public void Show(IEnumerable<RiskRegion> regions)
    {
        var items = ((MapItemStorage)_farms.Data).Items;
        items.Clear();
        foreach (var farm in regions.SelectMany(r => r.Farms))
        {
            if (farm.Location is not { } at) continue;
            var dot = new MapDot { Location = new MapPoint(at.Latitude, at.Longitude), Size = farm.Level >= RiskLevel.High ? 16 : 12, Fill = ColorOf(farm.Level), Stroke = Color.White, StrokeWidth = 1, Tag = farm.Id };
            dot.Attributes.Add(new MapItemAttribute { Name = "Name", Value = farm.Name });
            dot.Attributes.Add(new MapItemAttribute { Name = "Village", Value = farm.Village });
            dot.Attributes.Add(new MapItemAttribute { Name = "Level", Value = farm.Level.Text() });
            dot.Attributes.Add(new MapItemAttribute { Name = "Percent", Value = farm.Percent });
            dot.Attributes.Add(new MapItemAttribute { Name = "Reasons", Value = farm.Reasons });
            items.Add(dot);
        }
    }

    /// <summary>Seçili ilçenin işletmelerine yakınlaşır; koordinatlı işletmesi yoksa ilçe merkezine gider.</summary>
    public void ZoomTo(RiskRegion? region)
    {
        if (region is null) return;
        var ids = region.Farms.Where(f => f.Location is not null).Select(f => f.Id).ToHashSet();
        var items = ((MapItemStorage)_farms.Data).Items.Where(i => i.Tag is Guid id && ids.Contains(id)).ToList();
        if (items.Count > 1) _map.ZoomToFit(items, 0.4);
        else if (items.Count == 1 || DistrictCatalog.Find(region.District) is not null)
        {
            _map.CenterPoint = items.Count == 1 ? ((MapDot)items[0]).Location : ToPoint(DistrictCatalog.Find(region.District)!);
            _map.ZoomLevel = 11;
        }
    }

    private void AddDistricts()
    {
        var items = ((MapItemStorage)_districts.Data).Items;
        foreach (var district in DistrictCatalog.All)
        {
            var label = new MapDot { Location = ToPoint(district), Size = 4, Fill = Theme.Primary, Stroke = Theme.Primary };
            label.TitleOptions.Pattern = district.Name;
            label.TitleOptions.TextColor = Theme.PrimaryDark;
            label.TitleOptions.TextGlowColor = Color.White;
            items.Add(label);
        }
    }

    private static MapPoint ToPoint(District district) => new(district.Latitude, district.Longitude);
    private static string Html(Color c) => $"{c.R},{c.G},{c.B}";
}
