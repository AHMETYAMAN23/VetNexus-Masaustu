namespace VetNexus.Business.Field;

/// <summary>Rotada uğranacak işletme; konumu bilinmeyen yol hesabına katılmaz.</summary>
public sealed record RouteStop(Guid FarmId, string Name, GeoPoint? Location, int WorkMinutes, BiosecurityClass Biosecurity);

public sealed record RouteOptions(GeoPoint Clinic, double CurveFactor, double SpeedKmh)
{
    public double RoadKm(GeoPoint a, GeoPoint b) => a.DistanceKm(b) * CurveFactor;
    public int Minutes(double km) => (int)Math.Round(km / SpeedKmh * 60, MidpointRounding.AwayFromZero);
}

/// <summary>Belirli bir durak sırasının yolu ve süresi. <c>LegKm[i]</c>, i. durağa varış yoludur.</summary>
public sealed record RouteResult(IReadOnlyList<RouteStop> Stops, IReadOnlyList<double> LegKm, IReadOnlyList<int> LegMinutes, double ReturnKm, int ReturnMinutes)
{
    public double TotalKm => LegKm.Sum() + ReturnKm;
    public int TravelMinutes => LegMinutes.Sum() + ReturnMinutes;
    public int WorkMinutes => Stops.Sum(s => s.WorkMinutes);
    public int TotalMinutes => TravelMinutes + WorkMinutes;
}

/// <summary>Seçim adayı. İş süresi sabit süre ile birimlerin toplamıdır; işletme güne sığmazsa baştan sığan birimler alınır.</summary>
public sealed record RouteCandidate(RouteStop Stop, double Score, int FixedMinutes, IReadOnlyList<int> UnitMinutes);

/// <param name="TakenUnits">Bölünen işletmelerden alınan birim sayısı.</param>
public sealed record RouteSelection(RouteResult Route, int LeftOut, IReadOnlyDictionary<Guid, int> TakenUnits);

/// <summary>
/// Saha rotasının kuralları: temizden kirliye sıra, en yakın komşu ve 2-opt, kapasiteye göre seçim. Veritabanından bağımsızdır.
/// </summary>
public static class RoutePlanner
{
    private const int MaxLateDays = 90, MaxUpcoming = 30, FarCheckCount = 3;

    /// <summary>Uzak işletmeye ayrılan günde, yoldan en çok bu kadar sapan ya da hedefe bu kadar yakın işletmeler eklenir (km).</summary>
    public const double NearbyKm = 15;

    /// <summary>Yüksek riskli ya da bildirimi gereken hastalık şüphesi olan işletme şüpheli, orta riskli izlemede.</summary>
    public static BiosecurityClass Biosecurity(RiskLevel risk, bool hasSuspicion) =>
        hasSuspicion || risk >= RiskLevel.High ? BiosecurityClass.Suspicious : risk == RiskLevel.Medium ? BiosecurityClass.Monitored : BiosecurityClass.Clean;

    /// <summary>Gecikme günü (en çok 90) + ilçe riski + işletme riski + yaklaşan iş sayısı (en çok 30).</summary>
    public static int Priority(int daysLate, RiskLevel region, RiskLevel farm, int upcoming) =>
        Math.Clamp(daysLate, 0, MaxLateDays) + RiskPoints(region) + RiskPoints(farm) + Math.Clamp(upcoming, 0, MaxUpcoming);

    private static int RiskPoints(RiskLevel level) => level switch
    {
        RiskLevel.Low => 5, RiskLevel.Medium => 10, RiskLevel.High => 20, RiskLevel.VeryHigh => 30, _ => 0
    };

    public static RouteResult Measure(IReadOnlyList<RouteStop> stops, RouteOptions options)
    {
        var (km, minutes, position) = (new List<double>(), new List<int>(), options.Clinic);
        foreach (var stop in stops)
        {
            var leg = stop.Location is { } location ? options.RoadKm(position, location) : 0;
            km.Add(leg);
            minutes.Add(options.Minutes(leg));
            position = stop.Location ?? position;
        }

        var back = options.RoadKm(position, options.Clinic);
        return new RouteResult(stops, km, minutes, back, options.Minutes(back));
    }

    /// <summary>Daha riskli bir işletmeden sonra gelen ilk durağın sırası; sıra doğruysa null.</summary>
    public static int? OrderViolation(IReadOnlyList<RouteStop> stops)
    {
        for (var i = 1; i < stops.Count; i++)
            if (stops.Take(i).Any(s => s.Biosecurity > stops[i].Biosecurity)) return i;
        return null;
    }

    /// <summary>Temizden şüpheliye; her sınıfta en yakın komşu sırası 2-opt ile kısaltılır. Konumu bilinmeyenler sınıfının sonundadır.</summary>
    public static List<RouteStop> Order(IEnumerable<RouteStop> stops, RouteOptions options)
    {
        var groups = stops.GroupBy(s => s.Biosecurity).OrderBy(g => g.Key).ToList();
        var (located, position) = (new List<RouteStop>(), options.Clinic);
        foreach (var group in groups)
        {
            var left = group.Where(s => s.Location is not null).OrderBy(s => s.Name, StringComparer.Ordinal).ThenBy(s => s.FarmId).ToList();
            while (left.Count > 0)
            {
                var nearest = left.MinBy(s => position.DistanceKm(s.Location!.Value))!;
                located.Add(nearest);
                left.Remove(nearest);
                position = nearest.Location!.Value;
            }
        }

        Improve(located, options.Clinic);
        return groups.SelectMany(g => located.Where(s => s.Biosecurity == g.Key).Concat(g.Where(s => s.Location is null))).ToList();
    }

    /// <summary>2-opt: aynı sınıftaki bir bölümü ters çevirmek yolu kısaltıyorsa çevirir.</summary>
    private static void Improve(List<RouteStop> stops, GeoPoint clinic)
    {
        GeoPoint At(int i) => i < 0 || i >= stops.Count ? clinic : stops[i].Location!.Value;
        double Km(int a, int b) => At(a).DistanceKm(At(b));
        for (var improved = true; improved;)
        {
            improved = false;
            for (var i = 0; i < stops.Count; i++)
                for (var j = i + 1; j < stops.Count && stops[j].Biosecurity == stops[i].Biosecurity; j++)
                {
                    if (Km(i - 1, j) + Km(i, j + 1) - Km(i - 1, i) - Km(j, j + 1) > -1e-6) continue;
                    stops.Reverse(i, j - i + 1);
                    improved = true;
                }
        }
    }

    /// <summary>
    /// Önce yol sınırına sığan en yüksek öncelikli işletme alınır; sonra her adımda öncelik / ek süre oranı en yüksek işletme eklenir.
    /// Tam sığan kalmayınca oranı en yüksek işletmenin sığan kısmı alınır.
    /// </summary>
    /// <param name="candidates">Adaylar.</param>
    /// <param name="capacity">Günlük çalışma süresi (dakika).</param>
    /// <param name="travelLimit">En çok yol süresi (dakika).</param>
    /// <param name="options">Klinik konumu ve hız.</param>
    /// <param name="firstFarm">Verilirse ilk alınacak işletme; uzak işletmeye gün ayırmada kullanılır.</param>
    public static RouteSelection Select(IEnumerable<RouteCandidate> candidates, int capacity, int travelLimit, RouteOptions options, Guid? firstFarm = null)
    {
        var left = ByPriority(candidates, options);
        var total = left.Count;
        var (chosen, taken, route) = (new List<RouteStop>(), new Dictionary<Guid, int>(), Measure([], options));
        RouteResult With(RouteStop stop) => Measure(Order(chosen.Append(stop), options), options);
        double Rate(RouteCandidate c, RouteResult r) => c.Score / Math.Max(1, r.TotalMinutes - route.TotalMinutes);

        (RouteCandidate Candidate, RouteResult Route, int Units)? Part(RouteCandidate c)
        {
            var empty = With(c.Stop with { WorkMinutes = c.FixedMinutes });
            if (empty.TravelMinutes > travelLimit) return null;
            var (units, minutes) = (0, 0);
            while (units < c.UnitMinutes.Count && empty.TotalMinutes + minutes + c.UnitMinutes[units] <= capacity) minutes += c.UnitMinutes[units++];
            return units == 0 ? null : (c, With(c.Stop with { WorkMinutes = c.FixedMinutes + minutes }), units);
        }

        void Take(RouteCandidate c, RouteResult r)
        {
            chosen.Add(r.Stops.First(s => s.FarmId == c.Stop.FarmId));
            route = r;
            left.Remove(c);
        }

        var first = left.Find(c => firstFarm is { } id ? c.Stop.FarmId == id : With(c.Stop).TravelMinutes <= travelLimit) ?? left.FirstOrDefault();
        if (first is null) return new RouteSelection(route, 0, taken);
        var alone = With(first.Stop);
        travelLimit = Math.Max(travelLimit, alone.TravelMinutes);
        if (alone.TotalMinutes <= capacity) Take(first, alone);
        else
        {
            if (Part(first) is { } part)
            {
                Take(first, part.Route);
                taken[first.Stop.FarmId] = part.Units;
            }

            return new RouteSelection(route, total - chosen.Count, taken);
        }

        while (left.Count > 0)
        {
            var fits = left.Select(c => (Candidate: c, Route: With(c.Stop))).Where(f => f.Route.TotalMinutes <= capacity && f.Route.TravelMinutes <= travelLimit).ToList();
            if (fits.Count > 0)
            {
                var best = fits.MaxBy(f => Rate(f.Candidate, f.Route));
                Take(best.Candidate, best.Route);
                continue;
            }

            var parts = left.Select(Part).Where(p => p is not null).Select(p => p!.Value).ToList();
            if (parts.Count > 0)
            {
                var best = parts.MaxBy(p => Rate(p.Candidate, p.Route));
                Take(best.Candidate, best.Route);
                taken[best.Candidate.Stop.FarmId] = best.Units;
            }

            break;
        }

        return new RouteSelection(route, total - chosen.Count, taken);
    }

    /// <summary>Günü tek bir uzak işletmeye ayırır; yalnız yol üstündekiler ve hedefe yakın olanlar eklenir, yol sınırı uygulanmaz.</summary>
    public static RouteSelection Dedicate(RouteCandidate target, IEnumerable<RouteCandidate> others, int capacity, RouteOptions options)
    {
        var nearby = others.Where(o => o.Stop.FarmId != target.Stop.FarmId && target.Stop.Location is { } t && o.Stop.Location is { } l && IsOnTheWay(l, t, options));
        return Select(nearby.Append(target), capacity, int.MaxValue, options, target.Stop.FarmId);
    }

    private static bool IsOnTheWay(GeoPoint point, GeoPoint target, RouteOptions options)
    {
        var toTarget = options.RoadKm(point, target);
        return toTarget <= NearbyKm || options.RoadKm(options.Clinic, point) + toTarget - options.RoadKm(options.Clinic, target) <= NearbyKm;
    }

    /// <summary>Önceliği ilk üçte olduğu hâlde yol sınırı yüzünden seçilemeyen işletmeler.</summary>
    public static List<RouteStop> TooFar(IEnumerable<RouteCandidate> candidates, RouteResult route, int travelLimit, RouteOptions options) =>
        ByPriority(candidates, options).Take(FarCheckCount).Select(c => c.Stop).Where(s => s.Location is not null && route.Stops.All(r => r.FarmId != s.FarmId))
            .Where(s => Measure([s], options).TravelMinutes > travelLimit || Measure(Order(route.Stops.Append(s), options), options).TravelMinutes > travelLimit).ToList();

    private static List<RouteCandidate> ByPriority(IEnumerable<RouteCandidate> candidates, RouteOptions options) =>
        candidates.OrderByDescending(c => c.Score).ThenBy(c => c.Stop.Location is { } l ? options.Clinic.DistanceKm(l) : double.MaxValue)
            .ThenBy(c => c.Stop.Name, StringComparer.Ordinal).ThenBy(c => c.Stop.FarmId).ToList();
}
