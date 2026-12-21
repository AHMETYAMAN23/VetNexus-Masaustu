using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Field;
using VetNexus.Business.Finance;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Preventive;
using VetNexus.Business.Reproduction;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Reports;

/// <summary>Uyarının ait olduğu modül; ekran çift tıklanınca o sayfayı açar.</summary>
public enum AlertTopic
{
    [System.ComponentModel.Description("Laboratuvar")] Laboratory,
    [System.ComponentModel.Description("Depo")] Stock,
    [System.ComponentModel.Description("Azot tankı")] Nitrogen,
    [System.ComponentModel.Description("Çek / senet")] Cheque,
    [System.ComponentModel.Description("Onam")] Consent,
    [System.ComponentModel.Description("Kurban")] Feast,
    [System.ComponentModel.Description("Bölgesel risk")] Risk,
    [System.ComponentModel.Description("Saha planı")] FieldPlan
}

/// <param name="IsUrgent">Hemen ilgilenilmesi gereken; listenin başında ve kırmızı gösterilir.</param>
public sealed record DashboardAlert(AlertTopic Topic, string Text, bool IsUrgent);

/// <param name="Animals">Aktif kayıt sayısı; kanatlıda sürü.</param>
/// <param name="Overdue">Gecikmiş koruyucu işlem.</param>
/// <param name="Births">7 gün içinde beklenen doğum.</param>
public sealed record GroupSummary(AnimalGroup Group, int Animals, int Overdue, int Births);

public sealed record DashboardData(
    IReadOnlyList<AppointmentRow> Agenda, IReadOnlyList<DashboardAlert> Alerts, IReadOnlyList<GroupSummary> Groups, IReadOnlyList<ReproductionTask> Reproduction,
    IReadOnlyList<AgingBucket> Aging, AccountSummary Account, int OverdueProcedures, int ProceduresThisWeek, int Inpatients, int InWithdrawal, int LowStock);

/// <summary>Açılış ekranının özeti. Kendi hesabı yoktur; her sayı ilgili modülün servisinden gelir, böylece ekranlar çelişmez.</summary>
public interface IDashboardService
{
    DashboardData Get();
}

internal sealed class DashboardService(
    ServiceContext context, IAppointmentService appointments, IAnimalService animals, IPreventiveService preventive, IReproductionService reproduction, IHospitalizationService stays,
    ISurgeryService surgeries, IWithdrawalService withdrawals, IStockService stock, ISemenService semen, IAccountService accounts, IChequeService cheques, ILaboratoryService laboratory,
    IDeviceImportService devices, IRegionalRiskService risks, IFieldPlanService plans)
    : ServiceBase(context), IDashboardService
{
    private const int DaysAhead = 7, CriticalDays = 14, FeastDays = 30, SurgeryDays = 30, NamesShown = 3;

    public DashboardData Get()
    {
        var agenda = appointments.Week(Today).Appointments.Where(a => DateOnly.FromDateTime(a.StartsAt) == Today && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.StartsAt).ToList();
        var procedures = preventive.List(new PreventiveFilter());
        var tasks = reproduction.Board(DaysAhead).Tasks.OrderBy(t => t.Date).ToList();
        var items = stock.List().Where(i => i.Status != StockStatus.Normal).ToList();
        var inpatients = stays.List().Active;
        return new DashboardData(agenda, Alerts(items, inpatients), Groups(procedures, tasks), tasks, Aging(), accounts.Summary(), procedures.Overdue, procedures.ThisWeek, inpatients.Count,
            withdrawals.Calendar().Active.Count, items.Count);
    }

    private List<GroupSummary> Groups(PreventiveList procedures, IReadOnlyList<ReproductionTask> tasks)
    {
        var overdue = procedures.Rows.Where(r => r.IsOverdue).ToLookup(r => r.Kind.Group());
        var births = tasks.Where(t => t.Type == ReproductionTaskType.Birth).ToLookup(t => t.Kind.Group());
        return animals.List(new AnimalFilter()).GroupBy(a => a.Kind.Group()).OrderBy(g => g.Key).Select(g => new GroupSummary(g.Key, g.Count(), overdue[g.Key].Count(), births[g.Key].Count())).ToList();
    }

    private IReadOnlyList<AgingBucket> Aging() => Read(uow =>
        uow.Query<AccountEntry>().AsNoTracking().ToList().GroupBy(e => e.CustomerId).SelectMany(g => g.ToList().Aging(Today)).GroupBy(b => b.Label)
            .Select(g => new AgingBucket(g.Key, g.Sum(b => b.Amount))).ToList());

    private List<DashboardAlert> Alerts(IReadOnlyList<StockItemRow> items, IReadOnlyList<HospitalizationRow> inpatients)
    {
        var alerts = new List<DashboardAlert>();
        void Add(bool condition, AlertTopic topic, Func<string> text, bool urgent = false)
        {
            if (condition) alerts.Add(new DashboardAlert(topic, text(), urgent));
        }

        foreach (var result in laboratory.List(Today.AddDays(-CriticalDays), Today, onlyUnseenCritical: true)) Add(true, AlertTopic.Laboratory, () => $"Kritik değer: {result.Animal}. {result.Summary}", true);
        var incoming = devices.Incoming().Count;
        Add(incoming > 0, AlertTopic.Laboratory, () => $"Cihazdan gelen {incoming} sonuç onay bekliyor.");

        void Stock(StockStatus status, string text, bool urgent)
        {
            var found = items.Where(i => i.Status == status).Select(i => i.Name).ToList();
            Add(found.Count > 0, AlertTopic.Stock, () => $"{text}: {Names(found)}", urgent);
        }

        Stock(StockStatus.OutOfStock, "Tükendi", true);
        Stock(StockStatus.Critical, "Kritik seviyenin altında", false);
        Stock(StockStatus.ExpiringSoon, "Son kullanma tarihi yaklaşıyor", false);
        var expired = items.Where(i => i.ExpiredAmount > 0).Select(i => i.Name).ToList();
        Add(expired.Count > 0, AlertTopic.Stock, () => $"Süresi geçti, imha bekliyor: {Names(expired)}");
        foreach (var tank in semen.Overview().Tanks.Where(t => t.IsWarning || t.DaysLeft < 0))
            Add(true, AlertTopic.Nitrogen, () => $"{tank.Name}: {tank.Status.ToLower(Formatting.Turkish)} ({tank.NextFill.ToText()})", tank.DaysLeft < 0);

        foreach (var cheque in cheques.List(ChequeStatus.InPortfolio).Where(c => c.DaysLeft <= DaysAhead))
            Add(true, AlertTopic.Cheque, () => $"{cheque.Customer}, {cheque.Amount.ToMoney()}: {cheque.Remaining.ToLower(Formatting.Turkish)}", cheque.DaysLeft < 0);

        var unsigned = surgeries.List(Today.AddDays(-SurgeryDays), Today).Where(s => s.NeedsConsent).Select(s => s.Animal).Concat(inpatients.Where(s => !s.HasConsent).Select(s => s.Animal)).Distinct().ToList();
        Add(unsigned.Count > 0, AlertTopic.Consent, () => $"İmzalı onamı yok: {Names(unsigned)}");

        var feast = withdrawals.NextFeast();
        Add(feast.DaysLeft <= FeastDays, AlertTopic.Feast, () => withdrawals.SlaughterCheck(feast.Day).Count is var count and > 0
            ? $"Bayrama {feast.DaysLeft} gün var; {count} hayvanın et arınması {feast.Day.ToText()} günü sürüyor olacak." : $"Bayrama {feast.DaysLeft} gün var; et arınması sürecek hayvan yok.");

        if (risks.Regions(new RiskFilter()) is { IsSuccess: true } regions)
            foreach (var region in regions.Value.Where(r => r.Level >= RiskLevel.High))
                Add(true, AlertTopic.Risk, () => $"{region.District}: {region.Level.Text().ToLower(Formatting.Turkish)} risk (%{region.Percent}). {region.Reasons}", region.Level == RiskLevel.VeryHigh);

        var tomorrow = plans.Plans(Today.AddDays(1), Today.AddDays(1));
        foreach (var plan in tomorrow) Add(true, AlertTopic.FieldPlan, () => $"Yarın Dr. {plan.Veterinarian}: {plan.Farms} işletme, {plan.Tasks} iş, {plan.Km:0.#} km, {plan.Duration}.");
        Add(tomorrow.Count == 0, AlertTopic.FieldPlan, () => "Yarın için kayıtlı saha planı yok.");
        return alerts.OrderByDescending(a => a.IsUrgent).ToList();
    }

    private static string Names(IReadOnlyList<string> names) =>
        string.Join(", ", names.Take(NamesShown)) + (names.Count > NamesShown ? $" ve {names.Count - NamesShown} kayıt daha" : "");
}
