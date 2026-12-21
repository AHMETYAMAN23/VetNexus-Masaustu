namespace VetNexus.Business.Clinic;

/// <summary>Bir hayvanın bütün ilaçlarından birleşik arınma durumu.</summary>
public sealed record WithdrawalRow(
    Guid AnimalId, string Animal, AnimalKind Kind, string Owner, Withdrawal Ends, string Medicines, string Diagnoses, DateOnly Today)
{
    public string Milk => Text(Ends.Milk);
    public string Meat => Text(Ends.Meat);
    public string Egg => Text(Ends.Egg);
    public DateOnly? MeatEnd => Ends.Meat;

    /// <summary>Arınması bugün biten ürünler, örneğin "süt, et".</summary>
    public string EndedProducts => string.Join(", ",
        new[] { Ends.Milk == Today ? "süt" : null, Ends.Meat == Today ? "et" : null, Ends.Egg == Today ? "yumurta" : null }.OfType<string>());

    private string Text(DateOnly? end) => end is { } day ? $"{day.ToText()} ({day.DayNumber - Today.DayNumber} gün)" : "";
}

/// <param name="Active">Bugün arınmada olanlar; yalnız süren ürünleriyle.</param>
/// <param name="EndingToday">En az bir ürünü bugünden itibaren yeniden kullanılabilenler.</param>
public sealed record WithdrawalCalendar(IReadOnlyList<WithdrawalRow> Active, IReadOnlyList<WithdrawalRow> EndingToday);

/// <param name="Day">Bayramın ilk günü.</param>
/// <param name="IsEstimate">Listede ileri tarih yok; son tarihten hicri yılla tahmin edildi.</param>
public sealed record FeastDay(DateOnly Day, int DaysLeft, bool IsEstimate);

/// <summary>Arınma takvimi ve kesim (kurban) kontrolü.</summary>
public interface IWithdrawalService
{
    const string Footnote = "Arınma süreleri demo amaçlıdır; gerçek kullanımda ürün prospektüsüne bakılmalıdır.";

    WithdrawalCalendar Calendar(Guid? farmId = null);

    /// <summary>Kesim gününde et arınması hâlâ sürecek sığır, koyun ve keçiler.</summary>
    IReadOnlyList<WithdrawalRow> SlaughterCheck(DateOnly day, Guid? farmId = null);

    /// <summary>Bugün ya da sonraki ilk Kurban Bayramı.</summary>
    FeastDay NextFeast();
}

internal sealed class WithdrawalService(ServiceContext context) : ServiceBase(context), IWithdrawalService
{
    private const int HijriYearDays = 354;

    public WithdrawalCalendar Calendar(Guid? farmId) => Read(uow =>
    {
        var rows = Rows(uow, uow.Query<Treatment>().WithWithdrawalFrom(Today), farmId);
        return new WithdrawalCalendar(
            rows.Where(r => r.Ends.IsActive(Today)).Select(r => r with { Ends = r.Ends.ActiveOn(Today) }).ToList(),
            rows.Where(r => r.Ends.EndsOn(Today)).ToList());
    });

    public IReadOnlyList<WithdrawalRow> SlaughterCheck(DateOnly day, Guid? farmId) => Read(uow =>
        Rows(uow, uow.Query<Treatment>().Where(t => t.MeatWithdrawalEnd > day), farmId)
            .Where(r => r.Kind is AnimalKind.Cattle or AnimalKind.Sheep or AnimalKind.Goat).ToList());

    /// <summary>Hayvan başına tek satır; kayıttan çıkmış hayvanlar listelenmez.</summary>
    private List<WithdrawalRow> Rows(IUnitOfWork uow, IQueryable<Treatment> treatments, Guid? farmId) => treatments.AsNoTracking()
        .Include(t => t.Animal.Farm).Include(t => t.Animal.OwnerCustomer).Include(t => t.StockItem)
        .Where(t => !t.Animal.IsDeleted && (farmId == null || t.Animal.FarmId == farmId)).ToList()
        .GroupBy(t => t.AnimalId).Select(g =>
        {
            var animal = g.First().Animal;
            return new WithdrawalRow(animal.Id, animal.Identity, animal.Kind, animal.Farm?.Name ?? animal.OwnerCustomer?.DisplayName ?? "", g.Merged(),
                string.Join(", ", g.Select(t => t.StockItem.Name).Distinct()), string.Join(", ", g.Select(t => t.Diagnosis).Distinct()), Today);
        }).OrderBy(r => r.Owner).ThenBy(r => r.Animal).ToList();

    public FeastDay NextFeast() => Read(uow => NextFeast(Today, uow.Query<FeastOfSacrificeDate>().Select(d => d.FirstDay).ToList()));

    /// <summary>Listede ileri tarih kalmadıysa son tarih 354 günlük hicri yılla ötelenir; liste boşsa varsayılan tarihler kullanılır.</summary>
    internal static FeastDay NextFeast(DateOnly today, IReadOnlyCollection<DateOnly> dates)
    {
        if (dates.Count == 0) dates = FeastOfSacrificeDate.DefaultDays;
        var known = dates.Where(d => d >= today).Order().ToList();
        var day = known.Count > 0 ? known[0] : dates.Max();
        while (day < today) day = day.AddDays(HijriYearDays);
        return new FeastDay(day, day.DayNumber - today.DayNumber, known.Count == 0);
    }
}
