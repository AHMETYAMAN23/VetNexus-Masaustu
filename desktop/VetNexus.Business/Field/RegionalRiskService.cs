using VetNexus.Business.People;

namespace VetNexus.Business.Field;

public sealed record RiskFarmRow(Guid Id, string Name, string Village, RiskLevel Level, double Score, string Reasons)
{
    /// <summary>İşletmenin haritadaki yeri; koordinatı girilmemişse null.</summary>
    public GeoPoint? Location { get; init; }

    public int Percent => (int)Math.Round(Score * 100);
}

/// <param name="Warning">Bildirimi gerekebilecek hastalık şüphesi.</param>
public sealed record RiskRegion(string District, RiskLevel Level, double Score, string Reasons, string? Warning, IReadOnlyList<RiskFarmRow> Farms)
{
    public int Percent => (int)Math.Round(Score * 100);
    public int FarmCount => Farms.Count;
}

/// <summary>İlçelerin hastalık riski: belirtiler, koruyucu işlem kapsamı, ölümler, süt düşüşü ve komşu etkisi.</summary>
public interface IRegionalRiskService
{
    Result<IReadOnlyList<RiskRegion>> Regions(RiskFilter filter);
}

internal sealed class RegionalRiskService(ServiceContext context) : ServiceBase(context), IRegionalRiskService
{
    private const int MaxReasons = 5;

    public Result<IReadOnlyList<RiskRegion>> Regions(RiskFilter filter)
    {
        var to = filter.To ?? Today;
        if (filter.From > to) return new Validator().Check(false, "From", "Başlangıç tarihi bitişten sonra olamaz.").Fail<IReadOnlyList<RiskRegion>>();
        var farms = Read(uow => RiskData.Load(uow, filter, Today)).Farms;
        var groups = farms.ToLookup(f => f.Farm.District.ToSearchKey());
        var names = DistrictCatalog.All.Select(d => d.Name).Concat(farms.Select(f => f.Farm.District)).DistinctBy(n => n.ToSearchKey());
        return Result<IReadOnlyList<RiskRegion>>.Ok(names.Select(n => Region(n, [.. groups[n.ToSearchKey()]], to))
            .OrderByDescending(r => r.Score).ThenByDescending(r => r.Level).ThenBy(r => r.District, StringComparer.Create(Formatting.Turkish, true)).ToList());
    }

    /// <summary>İlçenin riski en riskli işletmesininkidir; kaydı olmayan ilçe "Veri yok" görünür.</summary>
    private static RiskRegion Region(string district, List<FarmRisk> farms, DateOnly to)
    {
        var rows = farms.OrderByDescending(f => f.Score).Select(f => new RiskFarmRow(f.Farm.Id, f.Farm.Name, f.Farm.Village, f.Level, f.Score, string.Join(" · ", f.Reasons)) { Location = f.Farm.Location }).ToList();
        var known = farms.Where(f => f.Level != RiskLevel.NoData).OrderByDescending(f => f.Score).ToList();
        if (known.Count == 0)
            return new RiskRegion(district, RiskLevel.NoData, 0, farms.Count == 0 ? "Kayıtlı işletme yok" : $"Son {RiskRules.NoDataDays} günde kayıt yok", null, rows);
        var clusters = known.Where(f => f.ClusterStart is not null).ToList();
        var reasons = known.SelectMany(f => f.Reasons).Distinct().Take(MaxReasons).ToList();
        if (clusters.Count > 0)
            reasons.Insert(0, $"Son {to.DayNumber - clusters.Min(c => c.ClusterStart!.Value).DayNumber + 1} günde {clusters.Count} işletmede ateş, salya ve topallık birlikte");
        return new RiskRegion(district, known[0].Level, known[0].Score, reasons.Count == 0 ? "Risk işareti yok" : string.Join(" · ", reasons),
            known.Select(f => f.Suspicion).Where(s => s is not null).OrderBy(s => s == RiskRules.FootAndMouthWarning ? 0 : 1).FirstOrDefault(), rows);
    }
}
