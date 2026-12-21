namespace VetNexus.Business.Animals;

public interface IAnimalMeasurementService
{
    Result AddWeight(Guid animalId, DateOnly date, decimal kilograms, Guid? veterinarianId);

    /// <summary>Kanatlı partisinde ölen adedi kaydeder ve mevcut adetten düşer.</summary>
    Result RecordDeaths(Guid flockId, DateOnly date, int count);
}

internal sealed class AnimalMeasurementService(ServiceContext context) : ServiceBase(context), IAnimalMeasurementService
{
    internal const decimal MaxKilograms = 2000;

    public Result AddWeight(Guid animalId, DateOnly date, decimal kilograms, Guid? veterinarianId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Animal>(animalId) is not { IsDeleted: false } animal) return Result.Fail("Hayvan bulunamadı ya da kayıttan çıkarılmış.");
        var validator = new Validator()
            .Check(kilograms is > 0 and <= MaxKilograms, "Kilograms", $"Kilo 0'dan büyük ve en fazla {MaxKilograms:0} olmalıdır.")
            .Check(date <= Today, "Date", "Ölçüm tarihi bugünden sonra olamaz.")
            .Check(date >= animal.BirthDate, "Date", "Ölçüm tarihi doğum tarihinden önce olamaz.")
            .Required(veterinarianId, "VeterinarianId", "Veteriner");
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new WeightMeasurement { AnimalId = animalId, Date = date, Kilograms = kilograms, VeterinarianId = veterinarianId!.Value });
        return Result.Ok($"{animal.Identity}: {kilograms.ToAmount()} kg kaydedildi.");
    });

    public Result RecordDeaths(Guid flockId, DateOnly date, int count) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<PoultryFlock>(flockId) is not { IsDeleted: false } flock) return Result.Fail("Parti bulunamadı ya da kayıttan çıkarılmış.");
        var validator = new Validator()
            .Check(count > 0, "Count", "Ölüm adedi 0'dan büyük olmalıdır.")
            .Check(count <= flock.CurrentCount, "Count", $"Ölüm adedi mevcut adetten ({flock.CurrentCount:N0}) fazla olamaz.")
            .Check(date <= Today, "Date", "Tarih bugünden sonra olamaz.")
            .Check(date >= flock.EnteredOn, "Date", "Tarih partinin giriş tarihinden önce olamaz.");
        if (!validator.IsValid) return validator.Fail();
        flock.CurrentCount -= count;
        uow.Add(new PoultryDeath { FlockId = flockId, Date = date, Count = count });
        return Result.Ok($"{flock.BatchNo}: {count:N0} ölüm kaydedildi, {flock.CurrentCount:N0} kaldı.");
    });
}
