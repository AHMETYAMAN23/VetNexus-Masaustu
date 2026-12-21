namespace VetNexus.Business.People;

public sealed record FarmRow(
    Guid Id, Guid CustomerId, string CustomerName, string Name, FarmType Type, string? FarmNo, string Province, string District, string Village,
    double? Latitude, double? Longitude, string? ResponsibleVeterinarian, int AnimalCount, bool IsActive)
{
    public string Location => Latitude is { } lat && Longitude is { } lon ? FormattableString.Invariant($"{lat:F5}, {lon:F5}") : "";
    public string Status => IsActive ? "Aktif" : "Pasif";
}

public sealed record FarmForm
{
    public Guid? Id { get; init; }
    public Guid? CustomerId { get; init; }
    public string Name { get; init; } = "";
    public FarmType Type { get; init; } = FarmType.Cattle;
    public string? FarmNo { get; init; }
    public string Province { get; init; } = DistrictCatalog.Province;
    public string District { get; init; } = "";
    public string? Village { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public Guid? ResponsibleVeterinarianId { get; init; }
    public byte[]? RowVersion { get; init; }
}

public interface IFarmService
{
    IReadOnlyList<FarmRow> List(string? search = null, Guid? customerId = null, FarmType? type = null, bool includeInactive = false);
    IReadOnlyList<LookupItem> Lookup();
    Result<FarmForm> GetForm(Guid id);
    Result<Guid> Save(FarmForm form);
    Result Deactivate(Guid id);
    Result Activate(Guid id);
}

internal sealed class FarmService(ServiceContext context) : ServiceBase(context), IFarmService
{
    // Türkiye'nin yaklaşık sınır kutusu; ters girilen ya da kaymış koordinatı yakalar.
    private const double MinLatitude = 35.8, MaxLatitude = 42.2, MinLongitude = 25.6, MaxLongitude = 44.9;

    public IReadOnlyList<FarmRow> List(string? search, Guid? customerId, FarmType? type, bool includeInactive) => Read(uow =>
    {
        var query = includeInactive ? uow.QueryAll<Farm>() : uow.Query<Farm>();
        if (customerId is { } customer) query = query.Where(f => f.CustomerId == customer);
        if (type is { } farmType) query = query.Where(f => f.Type == farmType);
        return query.OrderBy(f => f.IsDeleted).ThenBy(f => f.Name)
            .Select(f => new FarmRow(f.Id, f.CustomerId, f.Customer.DisplayName, f.Name, f.Type, f.FarmNo, f.Province, f.District, f.Village,
                f.Latitude, f.Longitude,
                f.ResponsibleVeterinarian == null ? null : f.ResponsibleVeterinarian.FirstName + " " + f.ResponsibleVeterinarian.LastName,
                f.Animals.Count(a => !a.IsDeleted), !f.IsDeleted))
            .ToList()
            .Where(r => r.Name.Matches(search) || r.CustomerName.Matches(search) || r.FarmNo.Matches(search) || r.District.Matches(search) || r.Village.Matches(search))
            .ToList();
    });

    public IReadOnlyList<LookupItem> Lookup() => Read(uow =>
        uow.Query<Farm>().OrderBy(f => f.Name).Select(f => new LookupItem(f.Id, f.Name)).ToList());

    public Result<FarmForm> GetForm(Guid id) => Read(uow => uow.Find<Farm>(id) is not { IsDeleted: false } f
        ? Result<FarmForm>.Fail(NotFound)
        : new FarmForm
        {
            Id = f.Id, CustomerId = f.CustomerId, Name = f.Name, Type = f.Type, FarmNo = f.FarmNo, Province = f.Province, District = f.District,
            Village = f.Village, Latitude = f.Latitude, Longitude = f.Longitude, ResponsibleVeterinarianId = f.ResponsibleVeterinarianId,
            RowVersion = f.RowVersion
        });

    public Result<Guid> Save(FarmForm form)
    {
        var hasNoLocation = form.Latitude is null && form.Longitude is null;
        var validator = new Validator()
            .Required(form.CustomerId, nameof(form.CustomerId), "Müşteri")
            .Required(form.Name, nameof(form.Name), "İşletme adı", 100)
            .MaxLength(form.FarmNo, nameof(form.FarmNo), "İşletme no", 50)
            .Required(form.Province, nameof(form.Province), "İl", 50)
            .Required(form.District, nameof(form.District), "İlçe", 50)
            .MaxLength(form.Village, nameof(form.Village), "Köy / mahalle", 100)
            .Check(hasNoLocation || form.Latitude is >= MinLatitude and <= MaxLatitude, nameof(form.Latitude), "Enlem Türkiye sınırları içinde olmalı (35,8–42,2).")
            .Check(hasNoLocation || form.Longitude is >= MinLongitude and <= MaxLongitude, nameof(form.Longitude), "Boylam Türkiye sınırları içinde olmalı (25,6–44,9).");

        return Write(Permission.EditRecords, uow =>
        {
            if (!validator.IsValid) return validator.Fail<Guid>();
            if (uow.Find<Customer>(form.CustomerId) is not { } customer) return Result<Guid>.Fail("Müşteri bulunamadı.");
            if (customer.IsDeleted) return Result<Guid>.Fail("Pasif müşteriye işletme eklenemez.");

            Farm farm;
            if (form.Id is { } id)
            {
                if (uow.Find<Farm>(id) is not { IsDeleted: false } existing) return Result<Guid>.Fail(NotFound);
                farm = existing;
                uow.ExpectVersion(farm, form.RowVersion);
            }
            else
            {
                uow.Add(farm = new Farm { CustomerId = customer.Id });
            }

            farm.Name = form.Name.Trim();
            farm.Type = form.Type;
            farm.FarmNo = Clean(form.FarmNo);
            farm.Province = form.Province.Trim();
            farm.District = form.District.Trim();
            farm.Village = Clean(form.Village) ?? "";
            farm.Latitude = form.Latitude;
            farm.Longitude = form.Longitude;
            farm.ResponsibleVeterinarianId = form.ResponsibleVeterinarianId;
            return Result<Guid>.Ok(farm.Id, form.Id is null ? "İşletme eklendi." : "İşletme güncellendi.");
        });
    }

    public Result Deactivate(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Farm>(id) is not { IsDeleted: false } farm) return Result.Fail(NotFound);
        farm.IsDeleted = true;
        return Result.Ok("İşletme pasifleştirildi.");
    });

    public Result Activate(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Farm>(id) is not { } farm) return Result.Fail(NotFound);
        if (uow.Find<Customer>(farm.CustomerId) is not { IsDeleted: false }) return Result.Fail("Müşterisi pasif olan işletme aktifleştirilemez.");
        farm.IsDeleted = false;
        return Result.Ok("İşletme yeniden aktifleştirildi.");
    });
}
