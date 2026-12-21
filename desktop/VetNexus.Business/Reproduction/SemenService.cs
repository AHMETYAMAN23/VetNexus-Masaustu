namespace VetNexus.Business.Reproduction;

public sealed record BullForm
{
    public Guid? Id { get; init; }
    public string? Name { get; init; }
    public AnimalKind Kind { get; init; } = AnimalKind.Cattle;
    public string? BreedName { get; init; }
    public string? RegistryNo { get; init; }
    public string? ProductionCentre { get; init; }
    public string? Note { get; init; }
    public decimal StrawPrice { get; init; }
    public byte[]? RowVersion { get; init; }
}

public sealed record BullRow(
    Guid Id, string Name, AnimalKind Kind, string? BreedName, string RegistryNo, string? ProductionCentre, int Straws, DateOnly? NextExpiry, decimal StrawPrice, string? Note, byte[] RowVersion);

public sealed record InseminatorForm(Guid? Id, string? FullName, string? CertificateNo, string? Phone);

public sealed record TankForm(Guid? Id, string? Name, string? Location, int CanisterCount, DateOnly LastFilledOn);

public sealed record TankRow(Guid Id, string Name, string? Location, int CanisterCount, DateOnly LastFilledOn, DateOnly NextFill, int DaysLeft, int Straws, bool IsWarning)
{
    public string Status => DaysLeft < 0 ? "Dolum gecikti" : IsWarning ? "Dolum yaklaşıyor" : "Yeterli";
}

public sealed record StrawRow(string Tank, int? Canister, string Bull, string LotNo, decimal Amount, DateOnly ExpiresOn);

public sealed record SemenOverview(IReadOnlyList<BullRow> Bulls, IReadOnlyList<TankRow> Tanks, IReadOnlyList<StrawRow> Straws, IReadOnlyList<Inseminator> Inseminators);

/// <summary>Boğalar, sperma stoğu, azot tankları ve tohumlayıcılar.</summary>
public interface ISemenService
{
    SemenOverview Overview();

    /// <summary>Boğanın "Sperma" depo kalemini de oluşturur ya da günceller.</summary>
    Result<Guid> SaveBull(BullForm form);
    Result DeleteBull(Guid id);
    Result<Guid> SaveInseminator(InseminatorForm form);
    Result DeleteInseminator(Guid id);
    Result<Guid> SaveTank(TankForm form);
    Result RecordFill(Guid tankId, DateOnly date);
    Result DeleteTank(Guid id);
}

internal sealed class SemenService(ServiceContext context) : ServiceBase(context), ISemenService
{
    private const decimal DefaultCriticalLevel = 5;

    public SemenOverview Overview() => Read(uow =>
    {
        var settings = uow.InseminationSettings();
        var batches = uow.Query<StockBatch>().AsNoTracking().Include(b => b.StockItem.Bull).Include(b => b.NitrogenTank)
            .Where(b => b.StockItem.Type == StockType.Semen && b.Amount > 0).OrderBy(b => b.ExpiresOn).ToList();
        var items = uow.Query<StockItem>().Where(i => i.BullId != null).ToList().ToLookup(i => i.BullId!.Value);
        var bulls = uow.Query<Bull>().AsNoTracking().OrderBy(b => b.Name).ToList().Select(b =>
        {
            var usable = batches.Where(x => x.StockItem.BullId == b.Id && x.ExpiresOn >= Today).ToList();
            return new BullRow(b.Id, b.Name, b.Kind, b.BreedName, b.RegistryNo, b.ProductionCentre, (int)usable.Sum(x => x.Amount), usable.FirstOrDefault()?.ExpiresOn,
                items[b.Id].FirstOrDefault()?.SalePrice ?? 0, b.Note, b.RowVersion);
        }).ToList();
        var tanks = uow.Query<NitrogenTank>().AsNoTracking().OrderBy(t => t.LastFilledOn).ToList().Select(t =>
        {
            var next = t.LastFilledOn.AddDays(settings.NitrogenRefillIntervalDays);
            var left = next.DayNumber - Today.DayNumber;
            return new TankRow(t.Id, t.Name, t.Location, t.CanisterCount, t.LastFilledOn, next, left, (int)batches.Where(b => b.NitrogenTankId == t.Id).Sum(b => b.Amount),
                left <= settings.NitrogenWarningDays);
        }).ToList();
        var straws = batches.Select(b => new StrawRow(b.NitrogenTank?.Name ?? "Tank yok", b.Canister, b.StockItem.Bull?.Name ?? b.StockItem.Name, b.LotNo, b.Amount, b.ExpiresOn))
            .OrderBy(s => s.Tank).ThenBy(s => s.Canister).ToList();
        return new SemenOverview(bulls, tanks, straws, uow.Query<Inseminator>().AsNoTracking().OrderBy(i => i.FullName).ToList());
    });

    public Result<Guid> SaveBull(BullForm form) => Write(Permission.EditRecords, uow =>
    {
        var registryNo = Clean(form.RegistryNo)?.ToUpperInvariant();
        var validator = new Validator().Required(form.Name, nameof(form.Name), "Ad", 100).Required(registryNo, nameof(form.RegistryNo), "Kayıt no", 50)
            .MaxLength(form.BreedName, nameof(form.BreedName), "Irk", 100).MaxLength(form.ProductionCentre, nameof(form.ProductionCentre), "Üretim merkezi", 150)
            .MaxLength(form.Note, nameof(form.Note), "Not", 500)
            .Check(ReproductionData.InseminableKinds.Contains(form.Kind), nameof(form.Kind), "Tür sığır, koyun, keçi ya da at olmalıdır.")
            .Check(form.StrawPrice >= 0, nameof(form.StrawPrice), "Fiyat eksi olamaz.")
            .Check(registryNo is null || !uow.Query<Bull>().Any(b => b.RegistryNo == registryNo && b.Id != form.Id), nameof(form.RegistryNo), "Bu kayıt no başka bir boğada kullanılıyor.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var bull = form.Id is null ? new Bull() : uow.Find<Bull>(form.Id);
        if (bull is null) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(bull);
        else uow.ExpectVersion(bull, form.RowVersion);
        if (bull.Kind != form.Kind && uow.Query<ReproductionRecord>().Any(r => r.BullId == bull.Id)) return Result<Guid>.Fail("Tohumlamada kullanılmış boğanın türü değiştirilemez.");
        (bull.Name, bull.Kind, bull.RegistryNo) = (form.Name!.Trim(), form.Kind, registryNo!);
        (bull.BreedName, bull.ProductionCentre, bull.Note) = (Clean(form.BreedName), Clean(form.ProductionCentre), Clean(form.Note));

        var item = uow.Query<StockItem>().FirstOrDefault(i => i.BullId == bull.Id);
        if (item is null)
        {
            item = new StockItem { Type = StockType.Semen, Unit = StockUnit.Straw, CriticalLevel = DefaultCriticalLevel, Bull = bull };
            uow.Add(item);
        }

        (item.Name, item.SalePrice, item.SuitableKinds) = ($"Sperma – {bull.Name} ({bull.RegistryNo})", form.StrawPrice, [bull.Kind]);
        return Result<Guid>.Ok(bull.Id, $"{bull.Name} kaydedildi. Payet girişi Depo › Stok girişi'nden yapılır.");
    });

    public Result DeleteBull(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Bull>(id) is not { } bull) return Result.Fail(NotFound);
        if (uow.Query<StockBatch>().Any(b => b.StockItem.BullId == id)) return Result.Fail("Boğanın sperma girişi var; silinemez.");
        if (uow.Query<ReproductionRecord>().Any(r => r.BullId == id) || uow.QueryAll<RegisteredAnimal>().OfType<Animal>().Any(a => a.SireBullId == id))
            return Result.Fail("Boğa üreme kayıtlarında kullanılıyor; silinemez.");
        uow.Repository<StockItem>().RemoveRange(uow.QueryAll<StockItem>().Where(i => i.BullId == id).ToList());
        uow.Remove(bull);
        return Result.Ok($"{bull.Name} silindi.");
    });

    public Result<Guid> SaveInseminator(InseminatorForm form) => Write(Permission.EditRecords, uow =>
    {
        var validator = new Validator().Required(form.FullName, nameof(form.FullName), "Ad soyad", 100).MaxLength(form.CertificateNo, nameof(form.CertificateNo), "Sertifika no", 50)
            .Phone(form.Phone, nameof(form.Phone));
        if (!validator.IsValid) return validator.Fail<Guid>();
        var inseminator = form.Id is null ? new Inseminator() : uow.Find<Inseminator>(form.Id);
        if (inseminator is null) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(inseminator);
        (inseminator.FullName, inseminator.CertificateNo, inseminator.Phone) = (form.FullName!.Trim(), Clean(form.CertificateNo), Clean(form.Phone));
        return Result<Guid>.Ok(inseminator.Id, $"{inseminator.FullName} kaydedildi.");
    });

    public Result DeleteInseminator(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Inseminator>(id) is not { } inseminator) return Result.Fail(NotFound);
        if (uow.Query<ReproductionRecord>().Any(r => r.InseminatorId == id)) return Result.Fail("Tohumlayıcının kayıtları var; silinemez.");
        uow.Remove(inseminator);
        return Result.Ok($"{inseminator.FullName} silindi.");
    });

    public Result<Guid> SaveTank(TankForm form) => Write(Permission.EditRecords, uow =>
    {
        var usedCanister = form.Id is null ? 0 : uow.Query<StockBatch>().Where(b => b.NitrogenTankId == form.Id && b.Amount > 0).Max(b => b.Canister) ?? 0;
        var validator = new Validator().Required(form.Name, nameof(form.Name), "Tank adı", 100).MaxLength(form.Location, nameof(form.Location), "Konum", 150)
            .Range(form.CanisterCount, 1, 50, nameof(form.CanisterCount), "Kanister sayısı")
            .Check(form.CanisterCount >= usedCanister, nameof(form.CanisterCount), $"{usedCanister}. kanisterde payet var; sayı daha küçük olamaz.")
            .Check(form.LastFilledOn <= Today, nameof(form.LastFilledOn), "Son dolum ileri bir tarih olamaz.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var tank = form.Id is null ? new NitrogenTank() : uow.Find<NitrogenTank>(form.Id);
        if (tank is null) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(tank);
        (tank.Name, tank.Location, tank.CanisterCount, tank.LastFilledOn) = (form.Name!.Trim(), Clean(form.Location), form.CanisterCount, form.LastFilledOn);
        return Result<Guid>.Ok(tank.Id, $"{tank.Name} kaydedildi.");
    });

    public Result RecordFill(Guid tankId, DateOnly date) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<NitrogenTank>(tankId) is not { } tank) return Result.Fail(NotFound);
        var validator = new Validator().Check(date <= Today, "Date", "Dolum ileri bir tarih olamaz.")
            .Check(date >= tank.LastFilledOn, "Date", $"Son dolum {tank.LastFilledOn.ToText()}; daha eski bir dolum girilemez.");
        if (!validator.IsValid) return validator.Fail();
        tank.LastFilledOn = date;
        return Result.Ok($"{tank.Name}: azot dolumu kaydedildi. Sonraki dolum {date.AddDays(uow.InseminationSettings().NitrogenRefillIntervalDays).ToText()}.");
    });

    public Result DeleteTank(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<NitrogenTank>(id) is not { } tank) return Result.Fail(NotFound);
        if (uow.Query<StockBatch>().Any(b => b.NitrogenTankId == id)) return Result.Fail("Tankta kayıtlı payet partisi var; silinemez.");
        uow.Remove(tank);
        return Result.Ok($"{tank.Name} silindi.");
    });
}
