namespace VetNexus.Business.People;

public sealed record District(string Name, double Latitude, double Longitude);

/// <summary>Elazığ'ın ilçeleri ve merkez koordinatları.</summary>
public static class DistrictCatalog
{
    public const string Province = "Elazığ";

    public static readonly IReadOnlyList<District> All =
    [
        new("Merkez", 38.675, 39.223), new("Ağın", 38.940, 38.710), new("Alacakaya", 38.480, 39.860), new("Arıcak", 38.560, 40.140),
        new("Baskil", 38.570, 38.820), new("Karakoçan", 38.955, 40.040), new("Keban", 38.790, 38.740), new("Kovancılar", 38.720, 39.860),
        new("Maden", 38.390, 39.670), new("Palu", 38.690, 39.930), new("Sivrice", 38.445, 39.310)
    ];

    public static District? Find(string? name) =>
        All.FirstOrDefault(d => string.Compare(d.Name, name?.Trim(), Formatting.Turkish, System.Globalization.CompareOptions.IgnoreCase) == 0);
}
