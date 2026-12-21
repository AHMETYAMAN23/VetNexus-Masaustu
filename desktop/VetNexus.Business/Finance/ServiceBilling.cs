namespace VetNexus.Business.Finance;

/// <summary>Hizmetin kimin hesabına, kaç liraya ve hangi vadeyle yazılacağı.</summary>
internal sealed record ServiceCharge(Customer Customer, decimal Amount, DateOnly DueDate);

internal static class BillingExtensions
{
    /// <summary>Hayvanın borcunun yazıldığı müşteri: sahibi, yoksa işletmesinin sahibi.</summary>
    public static Customer? PayingCustomer(this RegisteredAnimal animal) => animal.OwnerCustomer ?? animal.Farm?.Customer;
}

/// <summary>
/// Hizmet fiyat listesinden borç üretir; koruyucu işlem, muayene, operasyon ve yatış aynı kuralı kullanır.
/// Fiyat yoksa ya da sıfırsa borç yazılmaz. Kaydetmez.
/// </summary>
internal sealed class ServiceBilling(IUnitOfWork uow, DateTime now)
{
    private readonly DateOnly _today = DateOnly.FromDateTime(now);
    private List<ServicePrice>? _prices;

    /// <summary>Hayvan grubuna özel fiyat varsa o, yoksa genel fiyat; ikisinde de en son geçerli olan.</summary>
    public decimal? FindPrice(ServiceType service, AnimalGroup group)
    {
        _prices ??= uow.Query<ServicePrice>().AsNoTracking().Where(p => !p.IsDeleted && p.ValidFrom <= _today).ToList();
        return _prices.Where(p => p.Service == service && (p.AnimalGroup == group || p.AnimalGroup is null))
            .OrderByDescending(p => p.AnimalGroup is not null).ThenByDescending(p => p.ValidFrom).FirstOrDefault()?.UnitPrice;
    }

    /// <param name="animal">İşletmesi (müşterisiyle) ya da sahibi yüklenmiş hayvan.</param>
    /// <param name="services">Fiyatı aranacak hizmetler; ilk bulunan geçerlidir.</param>
    public ServiceCharge? Quote(RegisteredAnimal animal, params ServiceType[] services) =>
        ChargeFor(animal, (FindPrice(animal.Kind.Group(), services) ?? 0) * animal.HeadCount);

    public decimal? FindPrice(AnimalGroup group, params ServiceType[] services) => services.Select(s => FindPrice(s, group)).FirstOrDefault(p => p is not null);

    /// <summary>Koruyucu işlemin fiyatı önce kendi türünden, yoksa genel koruyucu işlem fiyatından bulunur.</summary>
    public static ServiceType[] ServicesOf(PreventiveProcedure procedure) =>
    [
        procedure.Type switch
        {
            ProcedureType.Vaccine => ServiceType.Vaccine,
            ProcedureType.Parasite => ServiceType.Parasite,
            ProcedureType.Screening => ServiceType.LabTest,
            _ => ServiceType.Preventive
        },
        ServiceType.Preventive
    ];

    /// <summary>Hayvanın sahibine, tutarı belli borç; tutar sıfırsa ya da müşterisi yoksa boş.</summary>
    public ServiceCharge? ChargeFor(RegisteredAnimal animal, decimal amount) =>
        Math.Round(amount, 2) is > 0 and var rounded && animal.PayingCustomer() is { } customer
            ? new ServiceCharge(customer, rounded, _today.AddDays(customer.DefaultDueDays))
            : null;

    public void Bill(ServiceCharge charge, string description, string sourceType, Guid sourceId, Guid? veterinarianId) => uow.Add(new AccountEntry
    {
        CustomerId = charge.Customer.Id, Date = now, Type = EntryType.Debt, Amount = charge.Amount, DueDate = charge.DueDate,
        Description = description, SourceType = sourceType, SourceId = sourceId, VeterinarianId = veterinarianId
    });

    /// <summary>İşlemden doğan ve henüz iptal edilmemiş borçları ters kayıtla kapatır.</summary>
    public void Cancel(string sourceType, Guid sourceId, string reason)
    {
        var entries = uow.Query<AccountEntry>().Where(e => e.SourceType == sourceType && e.SourceId == sourceId).ToList();
        foreach (var debt in entries.Valid().Where(e => e.Type == EntryType.Debt)) uow.Add(debt.Reverse(now, reason));
    }
}
