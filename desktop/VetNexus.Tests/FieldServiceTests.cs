using Microsoft.EntityFrameworkCore;
using VetNexus.Business.Field;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class FieldServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static readonly RouteOptions Options = new(new GeoPoint(38.68, 39.22), 1.3, 50);
    private static readonly DateOnly Day = new(2026, 12, 21);

    private static RouteStop Stop(string name, double latitude, BiosecurityClass biosecurity = BiosecurityClass.Clean, int minutes = 60) =>
        new(Guid.NewGuid(), name, new GeoPoint(latitude, 39.22), minutes, biosecurity);

    [Fact]
    public void Distance_is_haversine() => Assert.InRange(new GeoPoint(38.675, 39.223).DistanceKm(new GeoPoint(38.445, 39.310)), 26, 27.5);

    [Fact]
    public void Symptoms_are_read_from_text()
    {
        Assert.Equal(SymptomReader.FootAndMouth, SymptomReader.Read(40m, "Ağızda SALYA", "ön ayakta topallama"));
        Assert.Equal(Symptoms.None, SymptomReader.Read(38.5m, "Gebelik olumlu, kontrol iyi oldu"));
        Assert.Equal(Symptoms.Death, SymptomReader.Read(null, "İki kuzu öldü"));
    }

    [Fact]
    public void Risk_grows_with_symptoms_and_neighbours()
    {
        FarmRiskInput Farm(string name, double latitude, params (DateOnly, Symptoms)[] visits) =>
            new(Guid.NewGuid(), name, "Palu", "Köy") { Location = new GeoPoint(latitude, 39.9), HasRuminants = true, LastRecordOn = Day, Visits = visits };
        var risks = RiskRules.Calculate([Farm("Hasta", 38.70, (Day, SymptomReader.FootAndMouth), (Day, SymptomReader.FootAndMouth)), Farm("Komşu", 38.71), Farm("Uzak", 39.70),
            Farm("Kayıtsız", 38.70) with { LastRecordOn = null }], Day.AddDays(-30), Day);
        Assert.Equal((RiskLevel.VeryHigh, RiskRules.FootAndMouthWarning), (risks[0].Level, risks[0].Suspicion));
        Assert.True(risks[1].Level >= RiskLevel.Medium);
        Assert.Contains("şap şüphesi", risks[1].Reasons[^1]);
        Assert.Equal((RiskLevel.Healthy, RiskLevel.NoData), (risks[2].Level, risks[3].Level));
    }

    [Fact]
    public void Route_goes_from_clean_to_suspicious()
    {
        var (near, middle, far) = (Stop("Yakın", 38.70, BiosecurityClass.Suspicious), Stop("Orta", 38.80), Stop("Uzak", 38.90));
        var order = RoutePlanner.Order([near, far, middle], Options);
        Assert.Equal(["Orta", "Uzak", "Yakın"], order.Select(s => s.Name));
        Assert.Null(RoutePlanner.OrderViolation(order));
        Assert.Equal(1, RoutePlanner.OrderViolation([near, middle, far]));
        Assert.Equal(RoutePlanner.Measure([middle], Options).ReturnKm, RoutePlanner.Measure([middle], Options).LegKm[0], 6);
    }

    [Fact]
    public void Selection_respects_capacity_and_travel_limit()
    {
        var (close, big, distant) = (Stop("Yakın", 38.70, minutes: 100), Stop("Büyük", 38.72, minutes: 610), Stop("Uzak", 40.70));
        RouteCandidate[] candidates = [new(close, 50, 10, [30, 30, 30]), new(big, 40, 10, Enumerable.Repeat(20, 30).ToList()), new(distant, 90, 10, [50])];
        var selection = RoutePlanner.Select(candidates, 480, 192, Options);
        Assert.Equal(["Büyük", "Yakın"], selection.Route.Stops.Select(s => s.Name).Order());
        Assert.InRange(selection.Route.TotalMinutes, 440, 480);
        Assert.InRange(selection.TakenUnits[big.FarmId], 1, 29);
        Assert.Equal("Uzak", Assert.Single(RoutePlanner.TooFar(candidates, selection.Route, 192, Options)).Name);
        Assert.Equal("Uzak", Assert.Single(RoutePlanner.Dedicate(candidates[2], candidates, 765, Options).Route.Stops).Name);
        Assert.Empty(RoutePlanner.Dedicate(candidates[2], candidates, 480, Options).Route.Stops);
    }

    [Fact]
    public void Regions_cover_all_districts()
    {
        var regions = Get<IRegionalRiskService>().Regions(new RiskFilter()).Value;
        Assert.True(regions.Count >= 11);
        Assert.Contains(regions, r => r.Farms.Count > 0 && r.Level != RiskLevel.NoData);
        Fails(Get<IRegionalRiskService>().Regions(new RiskFilter(From: Today.AddDays(1))), "Başlangıç");
    }

    [Fact]
    public void Suggested_plan_is_saved_replaced_and_deleted()
    {
        var service = Get<IFieldPlanService>();
        var date = Today.AddDays(3);
        var vet = Db(uow => uow.Query<Veterinarian>().Include(v => v.Leaves).Where(v => v.WorksInField).ToList()).First(v => service.Pool(v.Id, date, []) is { Farms.Count: > 1, Obstacle: null });
        var pool = service.Pool(vet.Id, date, []);
        var suggestion = service.Suggest(vet.Id, date, false, []).Value;
        Assert.NotEmpty(suggestion.Route.Stops);
        Assert.True(suggestion.Route.Main.TotalMinutes <= pool.CapacityMinutes);
        Assert.Empty(suggestion.Keys.Except(pool.Farms.SelectMany(f => f.Tasks).Select(t => t.Key)));

        var request = new FieldRequest(vet.Id, date, suggestion.Keys);
        Fails(service.Save(request with { Keys = [] }), "seçilmedi");
        Fails(service.Save(request with { Date = Today.AddDays(-1) }), "Geçmiş");
        var id = service.Save(request).Value;
        var tasks = service.Tasks(id);
        Assert.Equal(suggestion.Keys.Count, tasks.Count);
        Assert.Empty(service.Pool(vet.Id, date.AddDays(1), []).Farms.SelectMany(f => f.Tasks).Select(t => t.Key).Intersect(suggestion.Keys));

        Assert.Equal(id, service.Save(request with { Keys = suggestion.Keys.Take(1).ToList() }).Value);
        var single = Assert.Single(service.Tasks(id));
        Ok(service.SetStatus([single.Id], FieldTaskStatus.Completed));
        Fails(service.Save(request), "yeniden kurulamaz");
        Assert.Equal("1/1", service.Plans(date, date, vet.Id).Single().Progress);
        Ok(service.Delete(id));
        Assert.Empty(service.Plans(date, date, vet.Id));
    }

    [Fact]
    public void Risky_farm_without_work_becomes_surveillance_visit()
    {
        var service = Get<IFieldPlanService>();
        var vet = service.Veterinarians()[0].Id;
        var farm = Db(uow =>
        {
            var added = new Farm { CustomerId = uow.Query<Customer>().First().Id, Name = "Gözetim Çiftliği", Province = "Elazığ", District = "Palu", Village = "Merkez" };
            uow.Add(added);
            uow.SaveChanges();
            return added.Id;
        });
        var work = Assert.Single(service.Pool(vet, Today.AddDays(1), [farm]).Farms.Single(f => f.Id == farm).Tasks);
        Assert.Equal(FieldTaskType.Surveillance, work.Type);
        var route = service.Route(new FieldRequest(vet, Today.AddDays(1), [work.Key])).Value;
        Assert.Contains(route.Main.Warnings, w => w.Contains("Gözetim Çiftliği"));
    }
}
