using VetNexus.Business.Finance;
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
        var prepared = new TreatmentWriter(uow, Now, CurrentUserId).Prepare(form);
        return prepared.IsSuccess ? prepared.Value.Preview : Result<TreatmentPreview>.Invalid(prepared.FieldErrors);
    });

    public Result<Guid> Save(TreatmentForm form) => Write(Permission.EditRecords, uow =>
    {
        var result = new TreatmentWriter(uow, Now, CurrentUserId).Add(form);
        return result.IsSuccess ? Result<Guid>.Ok(result.Value.Id, result.Message)
            : result.FieldErrors.Count > 0 ? Result<Guid>.Invalid(result.FieldErrors) : Result<Guid>.Fail(result.Message);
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
