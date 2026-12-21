using VetNexus.Business.Animals;

namespace VetNexus.Business.Stock;

public interface IStockService
{
    IReadOnlyList<StockItemRow> List(string? search = null, StockType? type = null, StockStatus? status = null);
    Result<StockItemDetails> GetDetails(Guid id);
    Result<StockItemForm> GetForm(Guid id);
    Result<Guid> Save(StockItemForm form);

    /// <summary>Yalnız deposunda mal kalmayan kalem listeden kaldırılabilir.</summary>
    Result Deactivate(Guid id);

    IReadOnlyList<LookupItem> Products();
    IReadOnlyList<ReceivableItem> ReceivableItems();
    IReadOnlyList<LookupItem> NitrogenTanks();

    /// <summary>Okunan karekodu ürün numarasıyla kaleme, lotla partiye eşler.</summary>
    Result<BarcodeMatch> ResolveBarcode(string text);

    Result<Guid> Receive(ReceiveForm form);

    /// <summary>Fire ya da imha.</summary>
    Result Withdraw(Guid batchId, StockMovementType type, decimal amount, string? reason);

    /// <summary>Son kullanma tarihi geçmiş partinin tamamını imha eder.</summary>
    Result DisposeExpired(Guid batchId, string? reason);

    Result Count(Guid batchId, decimal countedAmount, string? note);

    Result<IReadOnlyList<StockMovementRow>> Movements(MovementFilter filter);
}

internal sealed class StockService(ServiceContext context) : ServiceBase(context), IStockService
{
    private const int ExpiryWarningDays = 30;
    private const int MaxReason = 250;

    /// <summary>Arınma süresi girilebilen türler.</summary>
    private static readonly AnimalKind[] FoodKinds = [AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Chicken];

    private StockLedger Ledger(IUnitOfWork uow) => new(uow, Now, CurrentUserId);

    // --- Listeler ---

    public IReadOnlyList<StockItemRow> List(string? search, StockType? type, StockStatus? status) => Read(uow =>
        uow.Query<StockItem>().AsNoTracking().Include(i => i.Batches.Where(b => b.Amount > 0)).Where(i => type == null || i.Type == type).ToList()
            .Where(i => i.Name.Matches(search) || i.ActiveIngredient.Matches(search) || (search?.Trim().Length > 5 && i.Gtin?.Contains(search.Trim()) == true))
            .Select(ToRow).Where(r => status is null || r.Status == status)
            .OrderByDescending(r => r.Status).ThenBy(r => r.Name, StringComparer.Create(Formatting.Turkish, true)).ToList());

    private StockItemRow ToRow(StockItem item)
    {
        var usable = item.Batches.Where(b => StockLedger.IsUsable(b, Today)).ToList();
        var available = usable.Sum(b => b.Amount);
        var nearest = usable.Select(b => (DateOnly?)b.ExpiresOn).Min();
        var status = available <= 0 ? StockStatus.OutOfStock
            : available <= item.CriticalLevel ? StockStatus.Critical
            : nearest <= Today.AddDays(ExpiryWarningDays) ? StockStatus.ExpiringSoon : StockStatus.Normal;
        return new StockItemRow(item.Id, item.Name, item.Type, item.Unit, available, item.CriticalLevel, nearest, status, item.SalePrice,
            item.Batches.Where(b => b.ExpiresOn < Today).Sum(b => b.Amount), item.IsAntibiotic);
    }

    public Result<StockItemDetails> GetDetails(Guid id) => Read(uow =>
    {
        var item = uow.QueryAll<StockItem>().AsNoTracking().Include(i => i.Product).Include(i => i.WithdrawalPeriods)
            .Include(i => i.Batches.Where(b => b.Amount > 0)).ThenInclude(b => b.NitrogenTank).FirstOrDefault(i => i.Id == id);
        if (item is null) return Result<StockItemDetails>.Fail(NotFound);
        var info = new List<DetailLine>
        {
            new("Tür / birim", $"{item.Type.Text()} · {item.Unit.Text()}"), new("Kutu/şişe başına", item.AmountPerPackage.ToAmount(item.Unit)),
            new("Kritik seviye", item.CriticalLevel.ToAmount(item.Unit)), new("Satış fiyatı", $"{item.SalePrice.ToMoney()} / {item.Unit.Text().ToLower(Formatting.Turkish)}"),
            new("Uygun türler", item.SuitableKinds.Count == 0 ? "Tüm türler" : string.Join(", ", item.SuitableKinds.Select(k => k.Text())))
        };
        void Line(string label, string? value)
        {
            if (value is not null) info.Add(new DetailLine(label, value));
        }

        Line("Bağlı ürün", item.Product?.Name);
        Line("Etken madde", item.ActiveIngredient);
        Line("Antibiyotik sınıfı", item.AntibioticClass);
        Line("Süt veren hayvanda", item.ForbiddenInLactation ? "Kullanılmaz" : null);
        foreach (var w in item.WithdrawalPeriods.OrderBy(w => w.Kind))
            Line($"Arınma: {w.Kind.Text()}", w.Kind == AnimalKind.Chicken ? $"et {w.MeatDays}, yumurta {w.EggDays} gün" : $"süt {w.MilkDays}, et {w.MeatDays} gün");
        Line("Karekod (GTIN)", item.Gtin);

        return new StockItemDetails(info, item.Batches.OrderBy(b => b.ExpiresOn).ThenBy(b => b.ReceivedOn)
            .Select(b => new StockBatchRow(b.Id, b.LotNo, b.ExpiresOn, b.ExpiresOn.DayNumber - Today.DayNumber, b.Amount, b.PurchasePrice, b.Supplier, b.ReceivedOn,
                b.NitrogenTank is { } tank ? tank.Name + (b.Canister is { } c ? $" / kanister {c}" : "") : null)).ToList());
    });

    public IReadOnlyList<LookupItem> Products() => Read(uow =>
        uow.Query<Product>().OrderBy(p => p.Name).Select(p => new LookupItem(p.Id, p.Name)).ToList());

    public IReadOnlyList<ReceivableItem> ReceivableItems() => Read(uow =>
        uow.Query<StockItem>().OrderBy(i => i.Name).Select(i => new ReceivableItem(i.Id, i.Name, i.Type, i.Unit, i.AmountPerPackage)).ToList());

    public IReadOnlyList<LookupItem> NitrogenTanks() => Read(uow =>
        uow.Query<NitrogenTank>().OrderBy(t => t.Name).Select(t => new { t.Id, t.Name, t.CanisterCount }).ToList()
            .Select(t => new LookupItem(t.Id, $"{t.Name} ({t.CanisterCount} kanister)")).ToList());

    public Result<IReadOnlyList<StockMovementRow>> Movements(MovementFilter filter)
    {
        if (filter.To < filter.From) return Result<IReadOnlyList<StockMovementRow>>.Fail("Bitiş tarihi başlangıçtan önce olamaz.");
        var (start, end) = (filter.From.ToDateTime(TimeOnly.MinValue), filter.To.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return Result<IReadOnlyList<StockMovementRow>>.Ok(Read(uow => uow.Query<StockMovement>()
            .Where(m => m.Date >= start && m.Date < end && (filter.StockItemId == null || m.StockItemId == filter.StockItemId) && (filter.Type == null || m.Type == filter.Type))
            .OrderByDescending(m => m.Date)
            .Select(m => new { m.Id, m.Date, Item = m.StockItem.Name, m.StockBatch.LotNo, m.Type, m.Amount, m.StockItem.Unit, m.SourceType, m.Description, User = m.User!.UserName })
            .ToList()
            .Select(m => new StockMovementRow(m.Id, m.Date, m.Item, m.LotNo, m.Type, m.Amount, m.Unit, SourceText(m.SourceType), m.Description, m.User)).ToList()));
    }

    private static string? SourceText(string? sourceType) => sourceType switch
    {
        SourceTypes.Preventive => "Koruyucu uygulama",
        SourceTypes.BulkApplication => "Toplu işlem",
        SourceTypes.Treatment => "Tedavi",
        SourceTypes.ProductSale => "Ürün satışı",
        SourceTypes.Insemination => "Tohumlama",
        SourceTypes.Surgery => "Operasyon",
        SourceTypes.Hospitalization => "Yatış",
        _ => sourceType
    };

    // --- Kalem ---

    public Result<StockItemForm> GetForm(Guid id) => Read(uow =>
        uow.Query<StockItem>().AsNoTracking().Include(i => i.WithdrawalPeriods).FirstOrDefault(i => i.Id == id) is { } i
            ? new StockItemForm
            {
                Id = i.Id, Name = i.Name, Type = i.Type, Unit = i.Unit, AmountPerPackage = i.AmountPerPackage, CriticalLevel = i.CriticalLevel,
                SalePrice = i.SalePrice, ProductId = i.ProductId, SuitableKinds = i.SuitableKinds, ActiveIngredient = i.ActiveIngredient,
                IsAntibiotic = i.IsAntibiotic, AntibioticClass = i.AntibioticClass, ForbiddenInLactation = i.ForbiddenInLactation,
                WithdrawalPeriods = i.WithdrawalPeriods.Select(w => new WithdrawalForm(w.Kind, w.MilkDays, w.MeatDays, w.EggDays)).ToList(), RowVersion = i.RowVersion
            }
            : Result<StockItemForm>.Fail(NotFound));

    public Result<Guid> Save(StockItemForm form) => Write(Permission.EditRecords, uow =>
    {
        var item = form.Id is { } id
            ? uow.Query<StockItem>().Include(i => i.WithdrawalPeriods).FirstOrDefault(i => i.Id == id)
            : new StockItem();
        if (item is null) return Result<Guid>.Fail(NotFound);

        var isMedicine = form.Type == StockType.Medicine;
        var periods = isMedicine ? form.WithdrawalPeriods.Where(w => w.MilkDays != 0 || w.MeatDays != 0 || w.EggDays != 0).ToList() : [];
        var validator = new Validator()
            .Required(form.Name, nameof(form.Name), "Kalem adı", 150)
            .Check(form.AmountPerPackage is > 0 and <= 1_000_000, nameof(form.AmountPerPackage), "Kutu/şişe başına miktar sıfırdan büyük olmalıdır.")
            .Check(form.CriticalLevel is >= 0 and <= 100_000_000, nameof(form.CriticalLevel), "Kritik seviye negatif olamaz.")
            .Check(form.SalePrice is >= 0 and <= 1_000_000, nameof(form.SalePrice), "Satış fiyatı negatif olamaz.")
            .Check((form.Type == StockType.Semen) == (item.BullId is not null), nameof(form.Type),
                "Sperma kalemi boğayla birlikte oluşur; kalemin türü spermaya çevrilemez ya da spermadan değiştirilemez.")
            .Check(form.ProductId is null || !uow.Query<StockItem>().Any(i => i.ProductId == form.ProductId && i.Id != item.Id), nameof(form.ProductId),
                "Bu ürün için zaten bir depo kalemi var.")
            .MaxLength(form.ActiveIngredient, nameof(form.ActiveIngredient), "Etken madde", 150)
            .MaxLength(form.AntibioticClass, nameof(form.AntibioticClass), "Antibiyotik sınıfı", 100)
            .Check(!isMedicine || !form.IsAntibiotic || !string.IsNullOrWhiteSpace(form.AntibioticClass), nameof(form.AntibioticClass),
                "Antibiyotik için antibiyotik sınıfı girilmelidir.")
            .Check(periods.All(w => w is { MilkDays: >= 0 and <= 365, MeatDays: >= 0 and <= 365, EggDays: >= 0 and <= 365 } && FoodKinds.Contains(w.Kind)),
                nameof(form.WithdrawalPeriods), "Arınma süresi 0 ile 365 gün arasında olmalıdır.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        if (form.Id is null) uow.Add(item);
        else uow.ExpectVersion(item, form.RowVersion);
        item.Name = form.Name.Trim();
        item.Type = form.Type;
        item.Unit = form.Unit;
        item.AmountPerPackage = form.AmountPerPackage;
        item.CriticalLevel = form.CriticalLevel;
        item.SalePrice = form.SalePrice;
        item.ProductId = form.ProductId;
        item.SuitableKinds = form.SuitableKinds.Distinct().ToList();
        item.ActiveIngredient = isMedicine ? Clean(form.ActiveIngredient) : null;
        item.IsAntibiotic = isMedicine && form.IsAntibiotic;
        item.AntibioticClass = item.IsAntibiotic ? Clean(form.AntibioticClass) : null;
        item.ForbiddenInLactation = isMedicine && form.ForbiddenInLactation;
        SavePeriods(uow, item, periods);
        return Result<Guid>.Ok(item.Id, $"{item.Name} kaydedildi.");
    });

    private static void SavePeriods(IUnitOfWork uow, StockItem item, List<WithdrawalForm> periods)
    {
        uow.Repository<StockWithdrawalPeriod>().RemoveRange(item.WithdrawalPeriods.Where(w => periods.All(p => p.Kind != w.Kind)).ToList());
        foreach (var form in periods)
        {
            var period = item.WithdrawalPeriods.Find(w => w.Kind == form.Kind);
            if (period is null) uow.Add(period = new StockWithdrawalPeriod { StockItemId = item.Id, Kind = form.Kind });
            (period.MilkDays, period.MeatDays, period.EggDays) = (form.MilkDays, form.MeatDays, form.EggDays);
        }
    }

    public Result Deactivate(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<StockItem>(id) is not { IsDeleted: false } item) return Result.Fail(NotFound);
        if (item.BullId is not null) return Result.Fail("Sperma kalemi boğasıyla birlikte yönetilir.");
        if (uow.Query<StockBatch>().Any(b => b.StockItemId == id && b.Amount > 0))
            return Result.Fail($"{item.Name} kaleminin deposunda mal var; önce partileri sıfırlayın.");
        item.IsDeleted = true;
        return Result.Ok($"{item.Name} listeden kaldırıldı; geçmiş hareketleri korunur.");
    });

    // --- Giriş ---

    public Result<BarcodeMatch> ResolveBarcode(string text) => Read(uow =>
    {
        var parsed = Gs1Barcode.Parse(text);
        if (!parsed.IsSuccess) return Result<BarcodeMatch>.Fail(parsed.Message);
        var code = parsed.Value;
        var item = uow.Query<StockItem>().FirstOrDefault(i => i.Gtin == code.Gtin);
        var batch = item is null || code.LotNo is null ? null : uow.Query<StockBatch>().FirstOrDefault(b => b.StockItemId == item.Id && b.LotNo == code.LotNo);

        var warnings = new List<string>();
        if (item is null) warnings.Add("Bu karekod henüz bir depo kalemine bağlı değil; kalemi seçin, ilk girişte bağlanır.");
        if (code.ExpiresOn is null) warnings.Add("Karekodda son kullanma tarihi yok; kutudan girin.");
        if (code.LotNo is null) warnings.Add("Karekodda lot numarası yok; kutudan girin.");
        if (batch is not null && code.ExpiresOn is { } read && read != batch.ExpiresOn)
            warnings.Add($"Depodaki {batch.LotNo} lotunun son kullanma tarihi {batch.ExpiresOn.ToText()}; karekodda {read.ToText()}.");
        var expiresOn = code.ExpiresOn ?? batch?.ExpiresOn;
        return new BarcodeMatch(code, item?.Id, item?.Name,
            expiresOn < Today ? $"Son kullanma tarihi geçmiş ({expiresOn.Value.ToText()}): bu kutu stoğa girilemez." : null, warnings);
    });

    public Result<Guid> Receive(ReceiveForm form) => Write(Permission.EditRecords, uow =>
    {
        var item = uow.Find<StockItem>(form.StockItemId) is { IsDeleted: false } found ? found : null;
        var amount = form.Packages is > 0 ? form.Packages.Value * (item?.AmountPerPackage ?? 0) : form.Amount ?? 0;
        var validator = new Validator()
            .Check(item is not null, nameof(form.StockItemId), "Depo kalemi seçilmelidir.")
            .Required(form.LotNo, nameof(form.LotNo), "Lot / seri numarası", 50)
            .Check(form.ExpiresOn is not null, nameof(form.ExpiresOn), "Son kullanma tarihi zorunludur.")
            .Check(form.ExpiresOn is null || form.ExpiresOn >= Today, nameof(form.ExpiresOn), "Son kullanma tarihi geçmiş parti girilemez.")
            .Check(item is null || amount is > 0 and <= 100_000_000, nameof(form.Amount), "Kutu adedi ya da miktar sıfırdan büyük olmalıdır.")
            .Check(form.PurchasePrice is >= 0 and <= 1_000_000, nameof(form.PurchasePrice), "Alış fiyatı negatif olamaz.")
            .MaxLength(form.Supplier, nameof(form.Supplier), "Tedarikçi", 150);
        if (item is not null)
        {
            CheckTank(uow, form, item, validator);
            CheckBarcode(uow, form, item, validator);
        }

        if (!validator.IsValid) return validator.Fail<Guid>();

        // Aynı lot yeniden gelirse aynı partiye eklenir.
        var lotNo = form.LotNo.Trim();
        var batch = uow.Query<StockBatch>().FirstOrDefault(b => b.StockItemId == item!.Id && b.LotNo == lotNo);
        validator.Check(batch is null || batch.ExpiresOn == form.ExpiresOn, nameof(form.ExpiresOn),
            $"{lotNo} lot numarası farklı bir son kullanma tarihiyle ({batch?.ExpiresOn.ToText()}) kayıtlı.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        if (batch is null)
        {
            batch = new StockBatch
            {
                StockItemId = item!.Id, LotNo = lotNo, ExpiresOn = form.ExpiresOn!.Value, PurchasePrice = form.PurchasePrice, Supplier = Clean(form.Supplier),
                ReceivedOn = Today, NitrogenTankId = form.NitrogenTankId, Canister = form.Canister
            };
            uow.Add(batch);
        }

        if (form.Gtin is not null) item!.Gtin = form.Gtin;
        Ledger(uow).Move(batch, StockMovementType.Entry, amount, description: Clean(form.Supplier));
        return Result<Guid>.Ok(batch.Id, $"{item!.Name}: {lotNo} partisine {amount.ToAmount(item.Unit)} girildi.");
    });

    private static void CheckTank(IUnitOfWork uow, ReceiveForm form, StockItem item, Validator validator)
    {
        if (item.Type != StockType.Semen)
        {
            validator.Check(form.NitrogenTankId is null && form.Canister is null, nameof(form.NitrogenTankId), "Azot tankı yalnız sperma girişinde seçilir.");
            return;
        }

        var tank = uow.Find<NitrogenTank>(form.NitrogenTankId);
        validator.Check(tank is not null, nameof(form.NitrogenTankId), "Sperma girişinde azot tankı seçilmelidir.")
            .Check(form.Canister is null || tank is null || (form.Canister >= 1 && form.Canister <= tank.CanisterCount), nameof(form.Canister),
                $"{tank?.Name} için kanister 1 ile {tank?.CanisterCount} arasında olmalıdır.");
    }

    private static void CheckBarcode(IUnitOfWork uow, ReceiveForm form, StockItem item, Validator validator)
    {
        if (form.Gtin is not { } gtin) return;
        var other = uow.Query<StockItem>().FirstOrDefault(i => i.Gtin == gtin && i.Id != item.Id);
        validator.Check(Gs1Barcode.IsValidGtin(gtin) && gtin.Length == 14, nameof(form.StockItemId), $"Ürün numarası (GTIN) geçersiz: {gtin}")
            .Check(item.Gtin is null || item.Gtin == gtin, nameof(form.StockItemId), $"Okunan karekod {item.Name} kalemine ait değil.")
            .Check(other is null, nameof(form.StockItemId), $"Bu karekod {other?.Name} kalemine bağlı.");
    }

    // --- Çıkış ve sayım ---

    public Result Withdraw(Guid batchId, StockMovementType type, decimal amount, string? reason) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<StockBatch>(batchId) is not { } batch) return Result.Fail(NotFound);
        var validator = new Validator()
            .Check(type is StockMovementType.Waste or StockMovementType.Disposal, "Type", "Çıkış türü fire ya da imha olmalıdır.")
            .Check(amount > 0, "Amount", "Miktar sıfırdan büyük olmalıdır.")
            .Check(amount <= batch.Amount, "Amount", $"{batch.LotNo} partisinde {batch.Amount.ToAmount()} var; daha fazlası çıkarılamaz.")
            .Required(reason, "Reason", "Gerekçe", MaxReason);
        if (!validator.IsValid) return validator.Fail();
        Ledger(uow).Move(batch, type, -amount, description: reason!.Trim());
        return Result.Ok($"{batch.LotNo} partisinden {amount.ToAmount()} {type.Text().ToLower(Formatting.Turkish)} olarak düşüldü.");
    });

    public Result DisposeExpired(Guid batchId, string? reason) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<StockBatch>(batchId) is not { } batch) return Result.Fail(NotFound);
        if (batch.ExpiresOn >= Today) return Result.Fail("Bu partinin son kullanma tarihi henüz geçmedi.");
        if (batch.Amount <= 0) return Result.Fail("Partide imha edilecek miktar yok.");
        var validator = new Validator().Required(reason, "Reason", "Gerekçe", MaxReason);
        if (!validator.IsValid) return validator.Fail();
        var amount = batch.Amount;
        Ledger(uow).Move(batch, StockMovementType.Disposal, -amount, description: $"SKT geçmiş ({batch.ExpiresOn.ToText()}): {reason!.Trim()}");
        return Result.Ok($"{batch.LotNo} partisinin kalan {amount.ToAmount()} birimi imha edildi.");
    });

    public Result Count(Guid batchId, decimal countedAmount, string? note) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<StockBatch>(batchId) is not { } batch) return Result.Fail(NotFound);
        var validator = new Validator()
            .Check(countedAmount is >= 0 and <= 100_000_000, "Amount", "Sayılan miktar negatif olamaz.").MaxLength(note, "Reason", "Açıklama", MaxReason);
        if (!validator.IsValid) return validator.Fail();
        var difference = countedAmount - batch.Amount;
        if (difference == 0) return Result.Ok($"{batch.LotNo}: sayım kayıtla aynı.");
        Ledger(uow).Move(batch, StockMovementType.CountAdjustment, difference, description: Clean(note) ?? "Sayım farkı");
        return Result.Ok($"{batch.LotNo}: sayım farkı {(difference > 0 ? "+" : "")}{difference.ToAmount()} işlendi.");
    });
}
