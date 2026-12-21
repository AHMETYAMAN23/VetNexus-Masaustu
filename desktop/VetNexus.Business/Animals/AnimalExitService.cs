namespace VetNexus.Business.Animals;

public sealed record AnimalExitForm(Guid AnimalId, ExitReason Reason, DateOnly Date, Guid? TransferFarmId = null, string? DeathCause = null);

/// <summary>Kayıttan çıkarma, işletmeler arası nakil ve kalıcı silme.</summary>
public interface IAnimalExitService
{
    /// <summary>Türe göre seçilebilen çıkış nedenleri.</summary>
    IReadOnlyList<ExitReason> AllowedReasons(AnimalKind kind);

    Result Exit(AnimalExitForm form);

    /// <summary>Yalnız hiç işlem görmemiş kayıt silinebilir.</summary>
    Result Delete(Guid id);
}

internal sealed class AnimalExitService(ServiceContext context) : ServiceBase(context), IAnimalExitService
{
    public IReadOnlyList<ExitReason> AllowedReasons(AnimalKind kind) => kind switch
    {
        AnimalKind.Cat or AnimalKind.Dog or AnimalKind.Exotic => [ExitReason.Sale, ExitReason.Death, ExitReason.Lost],
        AnimalKind.Chicken => [ExitReason.Sale, ExitReason.Slaughter, ExitReason.Death],
        _ => [ExitReason.Sale, ExitReason.Slaughter, ExitReason.Death, ExitReason.Lost, ExitReason.Transfer]
    };

    public Result Exit(AnimalExitForm form) => Write(Permission.ExitAnimals, uow =>
    {
        if (uow.Find<RegisteredAnimal>(form.AnimalId) is not { IsDeleted: false } registered)
            return Result.Fail("Hayvan bulunamadı ya da zaten kayıttan çıkarılmış.");

        var animal = registered as Animal;
        var start = animal?.BirthDate ?? ((PoultryFlock)registered).EnteredOn;
        var isTransfer = form.Reason == ExitReason.Transfer;
        var validator = new Validator()
            .Check(AllowedReasons(registered.Kind).Contains(form.Reason), nameof(form.Reason), $"\"{form.Reason.Text()}\" bu tür için seçilemez.")
            .Check(form.Date <= Today, nameof(form.Date), "Çıkış tarihi bugünden sonra olamaz.")
            .Check(form.Date >= start, nameof(form.Date), "Çıkış tarihi doğum/giriş tarihinden önce olamaz.")
            .MaxLength(form.DeathCause, nameof(form.DeathCause), "Ölüm nedeni", 300);
        if (isTransfer)
        {
            validator.Check(form.TransferFarmId is not null, nameof(form.TransferFarmId), "Nakilde hedef işletme seçilmelidir.")
                .Check(form.TransferFarmId != registered.FarmId, nameof(form.TransferFarmId), "Hedef işletme mevcut işletmeyle aynı olamaz.")
                .Check(uow.Find<Farm>(form.TransferFarmId) is { IsDeleted: false }, nameof(form.TransferFarmId), "Hedef işletme bulunamadı.");
        }

        if (!validator.IsValid) return validator.Fail();
        if (isTransfer) TransferTo(uow, animal!, form.TransferFarmId!.Value, form.Date);

        registered.ExitedOn = form.Date;
        registered.ExitReason = form.Reason;
        registered.IsDeleted = true;
        if (animal is not null)
        {
            animal.DeathCause = form.Reason == ExitReason.Death ? Clean(form.DeathCause) : null;
            animal.TransferFarmId = isTransfer ? form.TransferFarmId : null;
        }

        return Result.Ok(isTransfer ? $"{registered.Identity} hedef işletmeye nakledildi." : $"{registered.Identity} kayıttan çıkarıldı.");
    });

    /// <summary>
    /// Hedef işletmede aynı kimlikle yeni kayıt açar. Koruyucu geçmişi taşınır ki takvim kaldığı yerden sürsün; etkin
    /// üreme döngüsü varsa son tohumlamadan bu yana olan kayıtlar da taşınır.
    /// </summary>
    private static void TransferTo(IUnitOfWork uow, Animal source, Guid farmId, DateOnly date)
    {
        Animal copy = source switch
        {
            Cattle c => new Cattle { Use = c.Use, LactationNo = c.LactationNo },
            SmallRuminant => new SmallRuminant(),
            Horse h => new Horse { Use = h.Use },
            _ => throw new InvalidOperationException("Bu hayvan nakledilemez.")
        };
        copy.Kind = source.Kind;
        copy.FarmId = farmId;
        copy.BreedId = source.BreedId;
        copy.RegisteredOn = date;
        copy.Sex = source.Sex;
        copy.BirthDate = source.BirthDate;
        copy.EarTag = source.EarTag;
        copy.Name = source.Name;
        copy.MicrochipNo = source.MicrochipNo;
        copy.PassportNo = source.PassportNo;
        copy.Color = source.Color;
        copy.MotherId = source.MotherId;
        copy.MotherEarTag = source.MotherEarTag;
        copy.SireBullId = source.SireBullId;
        uow.Add<RegisteredAnimal>(copy);

        uow.Repository<PreventiveApplication>().AddRange(uow.Query<PreventiveApplication>().Where(p => p.AnimalId == source.Id).AsNoTracking().ToList()
            .Select(p => new PreventiveApplication
            {
                ProcedureId = p.ProcedureId, AnimalId = copy.Id, ProductId = p.ProductId, VeterinarianId = p.VeterinarianId, Date = p.Date,
                Dose = p.Dose, IsSkipped = p.IsSkipped, LotNo = p.LotNo
            }));

        if (!source.HasActiveCycle) return;
        copy.ReproductiveStatus = source.ReproductiveStatus;
        copy.ExpectedBirthDate = source.ExpectedBirthDate;
        var records = uow.Query<ReproductionRecord>().Where(r => r.AnimalId == source.Id).AsNoTracking().ToList();
        if (records.Where(r => r.Event == ReproductionEventType.Insemination).MaxBy(r => r.Date) is not { } last) return;
        uow.Repository<ReproductionRecord>().AddRange(records
            .Where(r => r.Date >= last.Date && r.Event is ReproductionEventType.Insemination or ReproductionEventType.PregnancyCheck or ReproductionEventType.DryOff)
            .Select(r => new ReproductionRecord
            {
                AnimalId = copy.Id, VeterinarianId = r.VeterinarianId, Event = r.Event, Date = r.Date, Result = r.Result, SemenInfo = r.SemenInfo,
                Method = r.Method, BullId = r.BullId, InseminatorId = r.InseminatorId, InseminatedAt = r.InseminatedAt, InseminationOrder = r.InseminationOrder
            }));
    }

    public Result Delete(Guid id) => Write(Permission.DeleteAnimals, uow =>
    {
        if (uow.Find<RegisteredAnimal>(id) is not { } animal) return Result.Fail(NotFound);
        if (UsedBy(uow, id) is { } usage) return Result.Fail($"Bu kayıt işlem görmüş ({usage}); silinemez. Kayıttan çıkarın.");
        uow.Remove(animal);
        return Result.Ok($"{animal.Identity} kalıcı olarak silindi.");
    });

    private static string? UsedBy(IUnitOfWork uow, Guid id)
    {
        if (uow.QueryAll<PreventiveApplication>().Any(p => p.AnimalId == id)) return "koruyucu uygulama";
        if (uow.Query<Examination>().Any(e => e.AnimalId == id)) return "muayene";
        if (uow.Query<Treatment>().Any(t => t.AnimalId == id)) return "tedavi";
        if (uow.QueryAll<Appointment>().Any(a => a.AnimalId == id)) return "randevu";
        if (uow.Query<Surgery>().Any(s => s.AnimalId == id)) return "operasyon";
        if (uow.Query<Hospitalization>().Any(h => h.AnimalId == id)) return "yatış";
        if (uow.Query<TestResult>().Any(t => t.AnimalId == id)) return "tahlil";
        if (uow.Query<ReproductionRecord>().Any(r => r.AnimalId == id)) return "üreme kaydı";
        if (uow.Query<WeightMeasurement>().Any(w => w.AnimalId == id)) return "kilo ölçümü";
        if (uow.Query<MilkMeasurement>().Any(m => m.AnimalId == id)) return "süt ölçümü";
        if (uow.Query<FieldTask>().Any(t => t.AnimalId == id)) return "saha görevi";
        if (uow.Query<PoultryDeath>().Any(d => d.FlockId == id)) return "ölüm kaydı";
        return uow.QueryAll<Animal>().Any(a => a.MotherId == id) ? "yavru kaydı" : null;
    }
}
