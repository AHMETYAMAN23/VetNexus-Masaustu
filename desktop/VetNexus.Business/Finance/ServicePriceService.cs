namespace VetNexus.Business.Finance;

public sealed record ServicePriceForm
{
    public Guid? Id { get; init; }
    public ServiceType Service { get; init; }

    /// <summary>Boşsa bütün hayvan grupları için genel fiyat.</summary>
    public AnimalGroup? AnimalGroup { get; init; }
    public decimal UnitPrice { get; init; }
    public byte[]? RowVersion { get; init; }
}

public sealed record ServicePriceRow(Guid Id, ServiceType Service, AnimalGroup? AnimalGroup, decimal UnitPrice, DateOnly ValidFrom)
{
    public string Group => AnimalGroup?.Text() ?? "Tüm gruplar";
}

/// <summary>Hizmet fiyat listesi. Değişiklik yalnız bundan sonra kendiliğinden yazılan borçları etkiler.</summary>
public interface IServicePriceService
{
    IReadOnlyList<ServicePriceRow> List();
    Result<ServicePriceForm> GetForm(Guid id);
    Result<Guid> Save(ServicePriceForm form);
    Result Delete(Guid id);
}

internal sealed class ServicePriceService(ServiceContext context) : ServiceBase(context), IServicePriceService
{
    private static IQueryable<ServicePrice> Active(IUnitOfWork uow) => uow.Query<ServicePrice>().Where(p => !p.IsDeleted);

    public IReadOnlyList<ServicePriceRow> List() => Read(uow =>
        Active(uow).ToList().OrderBy(p => p.Service).ThenBy(p => p.AnimalGroup is not null).ThenBy(p => p.AnimalGroup)
            .Select(p => new ServicePriceRow(p.Id, p.Service, p.AnimalGroup, p.UnitPrice, p.ValidFrom)).ToList());

    public Result<ServicePriceForm> GetForm(Guid id) => Read(uow => uow.Find<ServicePrice>(id) is { IsDeleted: false } p
        ? new ServicePriceForm { Id = p.Id, Service = p.Service, AnimalGroup = p.AnimalGroup, UnitPrice = p.UnitPrice, RowVersion = p.RowVersion }
        : Result<ServicePriceForm>.Fail(NotFound));

    public Result<Guid> Save(ServicePriceForm form) => Write(Permission.ManageSettings, uow =>
    {
        var validator = new Validator()
            .Check(form.UnitPrice is >= 0 and <= 1_000_000, nameof(form.UnitPrice), "Birim fiyat 0 ile 1.000.000 TL arasında olmalıdır.")
            .Check(!Active(uow).Any(p => p.Service == form.Service && p.AnimalGroup == form.AnimalGroup && p.Id != form.Id), nameof(form.Service),
                "Bu hizmet ve hayvan grubu için zaten bir fiyat var; o satırı düzenleyin.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var price = form.Id is { } id ? uow.Find<ServicePrice>(id) : new ServicePrice();
        if (price is not { IsDeleted: false }) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(price);
        else uow.ExpectVersion(price, form.RowVersion);
        price.Service = form.Service;
        price.AnimalGroup = form.AnimalGroup;
        price.UnitPrice = form.UnitPrice;
        price.ValidFrom = Today;
        return Result<Guid>.Ok(price.Id, $"{price.Service.Text()} fiyatı kaydedildi.");
    });

    public Result Delete(Guid id) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<ServicePrice>(id) is not { IsDeleted: false } price) return Result.Fail(NotFound);
        price.IsDeleted = true;
        return Result.Ok($"{price.Service.Text()} fiyatı silindi.");
    });
}
