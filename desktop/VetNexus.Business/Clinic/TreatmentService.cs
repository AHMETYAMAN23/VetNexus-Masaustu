using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Clinic;

/// <summary>İlaçlı tedavi: arınmayı hesaplar, stoktan düşer ve ilacın satış fiyatından borç yazar.</summary>
public interface ITreatmentService
{
    IReadOnlyList<TreatmentRow> List(DateOnly from, DateOnly to, string? search = null, Guid? veterinarianId = null);

    /// <summary>Hayvanın türüne uygun ilaçlar.</summary>
    IReadOnlyList<MedicineOption> Medicines(Guid animalId);

    /// <summary>Kaydetmeden arınmayı, stoğu, borcu ve engelleri hesaplar. Zorunlu alan eksikse başarısız döner.</summary>
    Result<TreatmentPreview> Preview(TreatmentForm form);
    Result<Guid> Save(TreatmentForm form);

    /// <summary>Yanlış girilen tedaviyi siler; stoğu geri koyar, borcu ters kayıtla iptal eder.</summary>
    Result Delete(Guid id);
}

internal sealed class TreatmentService(ServiceContext context) : ServiceBase(context), ITreatmentService
{
    /// <summary>Doğrulanmış tedavi; kaydetme ve önizleme aynı hesabı kullanır.</summary>
    private sealed record Prepared(TreatmentPreview Preview, Validator Blocks, RegisteredAnimal Animal, StockItem Item, Guid? BatchId, ServiceCharge? Charge);

    public IReadOnlyList<TreatmentRow> List(DateOnly from, DateOnly to, string? search, Guid? veterinarianId) => Read(uow =>
        uow.Query<Treatment>().AsNoTracking().Include(t => t.Animal.Farm).Include(t => t.Animal.OwnerCustomer).Include(t => t.StockItem).Include(t => t.Veterinarian)
            .Where(t => t.StartsOn >= from && t.StartsOn <= to && (veterinarianId == null || t.VeterinarianId == veterinarianId))
            .OrderByDescending(t => t.StartsOn).ThenByDescending(t => t.CreatedAt).ToList()
            .Select(t => new TreatmentRow(t.Id, t.StartsOn, t.LastDay, t.AnimalId, t.Animal.Identity, t.Animal.Farm?.Name ?? t.Animal.OwnerCustomer?.DisplayName ?? "",
                t.Diagnosis, t.StockItem.Name, t.LotNo, t.Dose.ToAmount(t.DoseUnit), t.Route, t.Days, t.TimesPerDay, t.Veterinarian.FullName, t.Withdrawal(), t.Note,
                t.Withdrawal().IsActive(Today)))
            .Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Owner.Matches(search) || r.Diagnosis.Matches(search) || r.Medicine.Matches(search))
            .ToList());

    public IReadOnlyList<MedicineOption> Medicines(Guid animalId) => Read(uow =>
    {
        if (uow.Find<RegisteredAnimal>(animalId) is not { } animal) return [];
        var ledger = new StockLedger(uow, Now, CurrentUserId);
        return uow.Query<StockItem>().AsNoTracking().Where(i => i.Type == StockType.Medicine).OrderBy(i => i.Name).ToList().Where(i => i.SuitsKind(animal.Kind))
            .Select(i => new MedicineOption(i.Id, i.Name, i.Unit, ledger.Available(i), i.ForbiddenInLactation)).ToList();
    });

    public Result<TreatmentPreview> Preview(TreatmentForm form) => Read(uow =>
    {
        var prepared = Prepare(uow, form);
        return prepared.IsSuccess ? prepared.Value.Preview : Result<TreatmentPreview>.Invalid(prepared.FieldErrors);
    });

    private Result<Prepared> Prepare(IUnitOfWork uow, TreatmentForm form)
    {
        var animal = PreventiveCalendar.Animals(uow).FirstOrDefault(a => a.Id == form.AnimalId);
        var item = uow.Query<StockItem>().Include(i => i.WithdrawalPeriods).FirstOrDefault(i => i.Id == form.StockItemId);
        var validator = new Validator()
            .Check(animal is not null, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Required(form.Diagnosis, nameof(form.Diagnosis), "Tanı", 200)
            .Check(item is not null, nameof(form.StockItemId), "İlaç seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Dose > 0, nameof(form.Dose), "Doz sıfırdan büyük olmalıdır.")
            .Range(form.Days, 1, Treatment.MaxDays, nameof(form.Days), "Gün sayısı")
            .Range(form.TimesPerDay, 1, Treatment.MaxTimesPerDay, nameof(form.TimesPerDay), "Günlük tekrar")
            .Check(animal is null || animal.AgeInDays(form.StartsOn) >= 0, nameof(form.StartsOn), "Başlangıç tarihi hayvanın doğumundan önce olamaz.")
            .MaxLength(form.Note, nameof(form.Note), "Not", 500);
        if (!validator.IsValid) return validator.Fail<Prepared>();

        var lastDay = form.StartsOn.AddDays(form.Days - 1);
        var total = form.Dose * form.TimesPerDay * form.Days;
        // Egzotik hayvanda arınma yalnız gıda amaçlıysa izlenir.
        var period = animal is ExoticAnimal { IsForFood: false } ? null : item!.WithdrawalPeriods.Find(p => p.Kind == animal!.Kind);
        var withdrawal = Withdrawal.After(lastDay, period, hasMilk: animal is Animal { Sex: Sex.Female } and not ExoticAnimal);

        var errors = new List<string>();
        void Block(bool isBlocked, string field, string message)
        {
            if (!isBlocked) return;
            errors.Add(message);
            validator.Check(false, field, message);
        }

        Block(item!.Type != StockType.Medicine, nameof(form.StockItemId), "Tedavide yalnız ilaç seçilebilir; aşılar koruyucu hekimlikten uygulanır.");
        Block(!item.SuitsKind(animal!.Kind), nameof(form.StockItemId), $"{item.Name} bu hayvan türünde kullanılmaz.");
        Block(item.ForbiddenInLactation && animal.GivesMilk(form.StartsOn), nameof(form.StockItemId),
            $"{item.Name} süt veren hayvanda kullanılmaz; {animal.Identity} laktasyonda. Başka bir ilaç seçin.");
        Block(animal.IsFoodAnimal && period is null, nameof(form.StockItemId), $"{item.Name} için bu türde arınma süresi tanımlı değil; Depo'da ilaç kartına ekleyin.");
        var batch = FindScannedBatch(uow, form.Barcode, item);
        Block(!batch.IsSuccess, nameof(form.Barcode), batch.Message);
        var batchId = batch.IsSuccess ? batch.Value : null;
        var parts = new StockLedger(uow, Now, CurrentUserId).Plan(item, total, batchId);
        Block(!parts.IsSuccess, nameof(form.Dose), parts.Message);

        var warnings = new List<string>();
        if (item.IsAntibiotic) warnings.Add($"Antibiyotik ({item.AntibioticClass}): tam süre ve doza uyulmalıdır.");
        if (animal is PoultryFlock { Purpose: PoultryPurpose.Egg } && withdrawal.Egg is { } egg) warnings.Add($"Yumurtacı parti: yumurtalar {egg.ToText()} tarihine kadar satılamaz.");
        if (uow.Query<Treatment>().AsNoTracking().Where(t => t.AnimalId == animal.Id).ToList().Merged().IsActive(Today))
            warnings.Add("Hayvan zaten arınmada; her ürün için en geç bitiş tarihi geçerli olur.");
        if (form.StartsOn > Today) warnings.Add("Başlangıç ileri bir tarih; ilaç stoktan bugün düşülür.");

        var charge = new ServiceBilling(uow, Now).ChargeFor(animal, total * item.SalePrice);
        return new Prepared(new TreatmentPreview(errors, warnings, lastDay, withdrawal, total, item.Unit, charge?.Amount ?? 0,
            parts.IsSuccess ? parts.Value.Select(p => p.Batch.LotNo).Distinct().ToList() : []), validator, animal, item, batchId, charge);
    }

    /// <summary>Okunan kutu seçilen ilaca ait, tarihi geçmemiş ve lotu depoda olmalıdır. Karekodda lot yoksa boş döner.</summary>
    private Result<Guid?> FindScannedBatch(IUnitOfWork uow, string? barcode, StockItem item)
    {
        if (string.IsNullOrWhiteSpace(barcode)) return Result<Guid?>.Ok(null);
        var parsed = Gs1Barcode.Parse(barcode);
        if (!parsed.IsSuccess) return Result<Guid?>.Fail($"Karekod okunamadı: {parsed.Message}");
        var code = parsed.Value;
        if (item.Gtin is null) return Result<Guid?>.Fail($"{item.Name} için karekod tanımlı değil; Depo'da karekodla stok girişi yapın.");
        if (item.Gtin != code.Gtin) return Result<Guid?>.Fail($"Okunan karekod {item.Name} ilacına ait değil.");
        var batch = code.LotNo is null ? null : uow.Query<StockBatch>().FirstOrDefault(b => b.StockItemId == item.Id && b.LotNo == code.LotNo);
        // Kutu ile depo kaydı çelişirse erken olan tarih geçerlidir.
        var expired = new[] { code.ExpiresOn, batch?.ExpiresOn }.Where(d => d < Today).Min();
        if (expired is { } day) return Result<Guid?>.Fail($"Son kullanma tarihi geçmiş ({day.ToText()}): bu kutu tedavide kullanılamaz.");
        if (code.LotNo is null) return Result<Guid?>.Ok(null);
        if (batch is null) return Result<Guid?>.Fail($"Okunan lot ({code.LotNo}) depoda kayıtlı değil; önce stok girişi yapın.");
        return batch.Amount <= 0
            ? Result<Guid?>.Fail($"Okunan lot ({code.LotNo}) depoda tükenmiş görünüyor; sayımı kontrol edin.")
            : Result<Guid?>.Ok(batch.Id);
    }

    public Result<Guid> Save(TreatmentForm form) => Write(Permission.EditRecords, uow =>
    {
        var result = Prepare(uow, form);
        if (!result.IsSuccess) return Result<Guid>.Invalid(result.FieldErrors);
        var (preview, blocks, animal, item, batchId, charge) = result.Value;
        if (!blocks.IsValid) return blocks.Fail<Guid>();

        var treatment = new Treatment
        {
            AnimalId = animal.Id, Diagnosis = form.Diagnosis!.Trim(), StockItemId = item.Id, Dose = form.Dose, DoseUnit = item.Unit, Route = form.Route, Days = form.Days,
            TimesPerDay = form.TimesPerDay, VeterinarianId = form.VeterinarianId!.Value, StartsOn = form.StartsOn, Note = Clean(form.Note), ScannedBatchId = batchId,
            MilkWithdrawalEnd = preview.Withdrawal.Milk, MeatWithdrawalEnd = preview.Withdrawal.Meat, EggWithdrawalEnd = preview.Withdrawal.Egg
        };
        var lots = new StockLedger(uow, Now, CurrentUserId)
            .Deduct(item, preview.TotalAmount, StockMovementType.Application, SourceTypes.Treatment, treatment.Id, $"Tedavi — {treatment.Diagnosis}", batchId);
        if (!lots.IsSuccess) return Result<Guid>.Fail(lots.Message);
        treatment.LotNo = string.Join(", ", lots.Value.Distinct());
        uow.Add(treatment);

        if (charge is not null)
            new ServiceBilling(uow, Now).Bill(charge, $"Tedavi — {item.Name} × {preview.TotalAmount.ToAmount(item.Unit)} — {animal.Identity}", SourceTypes.Treatment,
                treatment.Id, treatment.VeterinarianId);
        return Result<Guid>.Ok(treatment.Id, $"{animal.Identity}: tedavi kaydedildi, {preview.TotalAmount.ToAmount(item.Unit)} stoktan düşüldü"
            + (charge is null ? "." : $", {charge.Amount.ToMoney()} borç yazıldı."));
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Treatment>(id) is not { } treatment) return Result.Fail(NotFound);
        new StockLedger(uow, Now, CurrentUserId).Return(SourceTypes.Treatment, id, "Tedavi kaydı silindi");
        new ServiceBilling(uow, Now).Cancel(SourceTypes.Treatment, id, "tedavi kaydı silindi");
        uow.Remove(treatment);
        return Result.Ok("Tedavi silindi; stoğu ve borcu geri alındı.");
    });
}
