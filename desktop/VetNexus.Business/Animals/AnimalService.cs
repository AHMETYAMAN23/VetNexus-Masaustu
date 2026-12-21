using VetNexus.Business.Clinic;

namespace VetNexus.Business.Animals;

public interface IAnimalService
{
    IReadOnlyList<AnimalRow> List(AnimalFilter filter);

    /// <summary>Künye bilgileri ve bütün modüllerdeki geçmişi.</summary>
    Result<AnimalDetails> GetDetails(Guid id);

    Result<AnimalForm> GetForm(Guid id);
    Result<Guid> Save(AnimalForm form);

    IReadOnlyList<LookupItem> Breeds(AnimalKind kind);
    IReadOnlyList<LookupItem> ExoticSpecies();
}

internal sealed class AnimalService(ServiceContext context) : ServiceBase(context), IAnimalService
{
    /// <summary>PETVET kaydı bu aydan sonra zorunludur.</summary>
    private const int PetvetRequiredAfterMonths = 6;

    public IReadOnlyList<AnimalRow> List(AnimalFilter filter) => Read(uow =>
    {
        var query = filter.IncludeInactive ? uow.QueryAll<RegisteredAnimal>() : uow.Query<RegisteredAnimal>();
        if (filter.Kind is { } kind) query = query.Where(a => a.Kind == kind);
        if (filter.FarmId is { } farm) query = query.Where(a => a.FarmId == farm);
        if (filter.CustomerId is { } customer) query = query.Where(a => a.OwnerCustomerId == customer || a.Farm!.CustomerId == customer);
        var withdrawals = uow.ActiveWithdrawals(Today);
        return WithRelations(query).OrderBy(a => a.IsDeleted).ThenBy(a => a.Kind).ThenBy(a => a.Identity).ToList()
            .Where(a => MatchesSearch(a, filter.Search)).Select(a => ToRow(a, withdrawals.GetValueOrDefault(a.Id))).ToList();
    });

    private static IQueryable<RegisteredAnimal> WithRelations(IQueryable<RegisteredAnimal> query) =>
        query.AsNoTracking().Include(a => a.Farm).Include(a => a.OwnerCustomer).Include(a => a.Breed).Include(a => ((ExoticAnimal)a).Species);

    /// <summary>Kimlik, ad, küpe (bitişik de yazılabilir), mikroçip, halka no ya da numaranın son en az dört hanesi.</summary>
    private static bool MatchesSearch(RegisteredAnimal animal, string? search)
    {
        if (string.IsNullOrWhiteSpace(search) || animal.Identity.Matches(search)) return true;
        if (animal is not Animal a) return false;
        if (a.Name.Matches(search) || a.EarTag == EarTagRules.Normalize(search) || (a as ExoticAnimal)?.RingNo.Matches(search) == true) return true;
        var digits = EarTagRules.Digits(search);
        return digits.Length >= EarTagRules.MinSearchDigits && digits.Length == search.Trim().Length
            && (EarTagRules.Digits(a.EarTag).EndsWith(digits) || EarTagRules.Digits(a.MicrochipNo).EndsWith(digits));
    }

    private AnimalRow ToRow(RegisteredAnimal a, Withdrawal? withdrawal)
    {
        var animal = a as Animal;
        var isFemaleFarmAnimal = animal?.Sex == Sex.Female && !a.Kind.HasOwner();
        return new AnimalRow(a.Id, a.Identity, a.Kind, BreedOrSpecies(a), animal?.Sex, a.AgeInDays(a.ExitedOn ?? Today), a.FarmId, OwnerName(a),
            isFemaleFarmAnimal ? animal!.ReproductiveStatus : null, (a as Cattle)?.GetMilkStatus(Today), (a as Pet)?.IsNeutered,
            NeedsPetvet(a), a.HeadCount, a.ExitReason, a.ExitedOn, !a.IsDeleted, withdrawal?.Describe(Today) ?? "");
    }

    private static string? BreedOrSpecies(RegisteredAnimal a) => a is ExoticAnimal e ? e.Species.Name : a.Breed?.Name;
    private static string OwnerName(RegisteredAnimal a) => a.Farm?.Name ?? a.OwnerCustomer?.DisplayName ?? "";

    private bool NeedsPetvet(RegisteredAnimal a) => !a.IsDeleted && NeedsPetvetRegistration(a, Today);

    internal static bool NeedsPetvetRegistration(RegisteredAnimal animal, DateOnly today) => animal switch
    {
        Pet p => !p.IsPetvetRegistered && p.BirthDate.AddMonths(PetvetRequiredAfterMonths) <= today,
        ExoticAnimal e => e.Species.RequiresPetvet && !e.IsPetvetRegistered && e.BirthDate.AddMonths(PetvetRequiredAfterMonths) <= today,
        _ => false
    };

    // --- Ayrıntı ---

    public Result<AnimalDetails> GetDetails(Guid id) => Read(uow =>
        WithRelations(uow.QueryAll<RegisteredAnimal>()).FirstOrDefault(a => a.Id == id) is { } animal
            ? new AnimalDetails(Describe(animal), History(uow, id))
            : Result<AnimalDetails>.Fail(NotFound));

    private List<DetailLine> Describe(RegisteredAnimal a)
    {
        var lines = new List<DetailLine>();
        void Line(string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) lines.Add(new DetailLine(label, value));
        }

        Line("Kimlik", a.Identity);
        Line("Tür", a.Kind.Text());
        Line(a is ExoticAnimal ? "Egzotik tür" : "Irk", BreedOrSpecies(a));
        Line("Yaş", a.AgeInDays(a.ExitedOn ?? Today).ToAgeText());
        Line(a.FarmId is null ? "Sahip" : "İşletme", OwnerName(a));
        if (a is Animal animal)
        {
            Line("Ad", animal.Name);
            Line("Cinsiyet", animal.Sex.Text());
            Line("Doğum tarihi", animal.BirthDate.ToText() + (a is ExoticAnimal { IsBirthDateEstimated: true } ? " (tahmini)" : ""));
            Line("Mikroçip", animal.MicrochipNo);
            Line("Renk / işaret", animal.Color);
            Line("Anne küpe no", animal.MotherEarTag);
            if (animal.Sex == Sex.Female && !a.Kind.HasOwner()) Line("Üreme durumu", animal.ReproductiveStatus.Text());
            Line("Beklenen doğum", animal.ExpectedBirthDate?.ToText());
        }

        switch (a)
        {
            case Cattle c:
                Line("Verim yönü", c.Use.Text());
                Line("Süt durumu", c.GetMilkStatus(Today)?.Text());
                if (c.LactationNo > 0) Line("Laktasyon", c.LactationNo.ToString());
                break;
            case Horse h:
                Line("Kullanım", h.Use.Text());
                break;
            case Pet p:
                Line("Kısır", p.IsNeutered ? $"Evet {p.NeuteredOn?.ToText()}".Trim() : "Hayır");
                Line("Yaşam alanı", p.LivingArea.Text());
                Line("Alerjiler", p.Allergies);
                Line("Kronik hastalıklar", p.ChronicDiseases);
                Line("Davranış notu", p.BehaviourNote);
                Line("PETVET", p.IsPetvetRegistered ? $"Kayıtlı {p.PetvetRegisteredOn?.ToText()}".Trim() : "Kayıt yok");
                break;
            case ExoticAnimal e:
                Line("Halka / bilezik no", e.RingNo);
                Line("CITES belge no", e.CitesDocumentNo ?? (e.Species.IsCitesListed ? "Belge girilmemiş" : null));
                if (e.Species.RequiresPetvet) Line("PETVET", e.IsPetvetRegistered ? $"Kayıtlı {e.PetvetRegisteredOn?.ToText()}".Trim() : "Kayıt yok");
                if (e.IsForFood) Line("Gıda amaçlı", "Evet");
                break;
            case PoultryFlock f:
                Line("Kümes", f.House);
                Line("Üretim amacı", f.Purpose.Text());
                Line("Giriş", $"{f.EnteredOn.ToText()}, {f.EntryAgeDays} günlük");
                Line("Adet", $"{f.CurrentCount:N0} / {f.InitialCount:N0}");
                Line("Ölüm oranı", $"%{f.MortalityPercent.ToString("0.##", Formatting.Turkish)}");
                break;
        }

        Line("Kayıt tarihi", a.RegisteredOn.ToText());
        if (a.IsDeleted) Line("Kayıttan çıkış", $"{a.ExitReason?.Text()} {a.ExitedOn?.ToText()}".Trim());
        Line("Ölüm nedeni", (a as Animal)?.DeathCause);
        return lines;
    }

    private static List<AnimalEvent> History(IUnitOfWork uow, Guid id)
    {
        var events = new List<AnimalEvent>();
        void Add(DateTime date, string type, string description, string? vet) => events.Add(new AnimalEvent(date, type, description, vet));
        static DateTime Midnight(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

        foreach (var e in uow.Query<Examination>().Where(e => e.AnimalId == id).Select(e => new { e.Date, e.Diagnosis, e.Veterinarian }).ToList())
            Add(e.Date, "Muayene", e.Diagnosis, e.Veterinarian.FullName);
        foreach (var t in uow.Query<Treatment>().Where(t => t.AnimalId == id).Select(t => new { t.StartsOn, Drug = t.StockItem.Name, t.Days, t.Diagnosis, t.Veterinarian }).ToList())
            Add(Midnight(t.StartsOn), "Tedavi", $"{t.Drug}, {t.Days} gün ({t.Diagnosis})", t.Veterinarian.FullName);
        foreach (var p in uow.Query<PreventiveApplication>().Where(p => p.AnimalId == id).Select(p => new { p.Date, p.Procedure.Name, p.Dose, p.IsSkipped, p.Veterinarian }).ToList())
            Add(p.Date, "Koruyucu", p.IsSkipped ? $"{p.Name}: uygulanmayacak" : string.Join(", ", new[] { p.Name, p.Dose }.Where(s => s.Length > 0)), p.Veterinarian.FullName);
        foreach (var r in uow.Query<ReproductionRecord>().Where(r => r.AnimalId == id).Select(r => new { r.Date, r.Event, r.Result, r.Veterinarian }).ToList())
            Add(Midnight(r.Date), "Üreme", r.Result is { } result ? $"{r.Event.Text()}: {result.Text()}" : r.Event.Text(), r.Veterinarian.FullName);
        foreach (var s in uow.Query<Surgery>().Where(s => s.AnimalId == id).Select(s => new { s.Date, s.Type, s.Status, s.Veterinarian }).ToList())
            Add(s.Date, "Operasyon", $"{s.Type.Text()} ({s.Status.Text()})", s.Veterinarian.FullName);
        foreach (var h in uow.Query<Hospitalization>().Where(h => h.AnimalId == id).Select(h => new { h.AdmittedAt, h.DischargedAt, h.Veterinarian }).ToList())
            Add(h.AdmittedAt, "Yatış", h.DischargedAt is { } end ? $"{end.ToText()} tarihinde taburcu" : "Yatıyor", h.Veterinarian.FullName);
        foreach (var t in uow.Query<TestResult>().Where(t => t.AnimalId == id).Select(t => new { t.Date, t.Type, t.Summary, t.Veterinarian }).ToList())
            Add(t.Date, "Tahlil", $"{t.Type.Text()}: {t.Summary}", t.Veterinarian.FullName);
        foreach (var w in uow.Query<WeightMeasurement>().Where(w => w.AnimalId == id).Select(w => new { w.Date, w.Kilograms, w.Veterinarian }).ToList())
            Add(Midnight(w.Date), "Kilo", $"{w.Kilograms.ToAmount()} kg", w.Veterinarian.FullName);
        foreach (var d in uow.Query<PoultryDeath>().Where(d => d.FlockId == id).Select(d => new { d.Date, d.Count }).ToList())
            Add(Midnight(d.Date), "Ölüm", $"{d.Count:N0} adet", null);
        return events.OrderByDescending(e => e.Date).ToList();
    }

    // --- Form ---

    public Result<AnimalForm> GetForm(Guid id) => Read(uow =>
    {
        if (uow.Find<RegisteredAnimal>(id) is not { IsDeleted: false } animal) return Result<AnimalForm>.Fail("Hayvan bulunamadı ya da kayıttan çıkarılmış.");
        var form = new AnimalForm
        {
            Id = animal.Id, Kind = animal.Kind, FarmId = animal.FarmId, OwnerCustomerId = animal.OwnerCustomerId, BreedId = animal.BreedId, RowVersion = animal.RowVersion
        };
        if (animal is Animal a)
        {
            form = form with
            {
                EarTag = a.EarTag, Name = a.Name, MicrochipNo = a.MicrochipNo, Sex = a.Sex, BirthDate = a.BirthDate, Color = a.Color, MotherEarTag = a.MotherEarTag
            };
        }

        var months = (Today.Year - (form.BirthDate ?? Today).Year) * 12 + Today.Month - (form.BirthDate ?? Today).Month;
        return animal switch
        {
            Cattle c => form with { CattleUse = c.Use },
            Horse h => form with { HorseUse = h.Use },
            Pet p => form with
            {
                IsNeutered = p.IsNeutered, NeuteredOn = p.NeuteredOn, LivingArea = p.LivingArea, Allergies = p.Allergies, BehaviourNote = p.BehaviourNote,
                IsPetvetRegistered = p.IsPetvetRegistered, PetvetRegisteredOn = p.PetvetRegisteredOn
            },
            ExoticAnimal e => form with
            {
                SpeciesId = e.SpeciesId, RingNo = e.RingNo, CitesDocumentNo = e.CitesDocumentNo, IsForFood = e.IsForFood,
                IsPetvetRegistered = e.IsPetvetRegistered, PetvetRegisteredOn = e.PetvetRegisteredOn,
                IsBirthDateEstimated = e.IsBirthDateEstimated, EstimatedYears = months / 12, EstimatedMonths = months % 12
            },
            PoultryFlock f => form with
            {
                BatchNo = f.BatchNo, Purpose = f.Purpose, EnteredOn = f.EnteredOn, InitialCount = f.InitialCount, EntryAgeDays = f.EntryAgeDays, House = f.House
            },
            _ => form
        };
    });

    public Result<Guid> Save(AnimalForm input)
    {
        var form = Normalize(input);
        var validator = AnimalFormValidator.Validate(form, Today);
        return Write(Permission.EditAnimals, uow =>
        {
            if (!validator.IsValid) return validator.Fail<Guid>();

            RegisteredAnimal? existing = null;
            if (form.Id is { } id)
            {
                existing = uow.Find<RegisteredAnimal>(id);
                if (existing is not { IsDeleted: false }) return Result<Guid>.Fail("Hayvan bulunamadı ya da kayıttan çıkarılmış.");
                if (existing.Kind.Group() != form.Kind.Group())
                    return Result<Guid>.Fail("Kayıt türü değiştirilemez; yanlış türde girilen kaydı silip yeniden ekleyin.");
                uow.ExpectVersion(existing, form.RowVersion);
            }

            CheckRelations(uow, form, validator, out var species);
            CheckUnique(uow, form, validator);
            var mother = FindMother(uow, form, validator);
            if (existing is PoultryFlock flock)
            {
                var deaths = flock.InitialCount - flock.CurrentCount;
                validator.Check(form.InitialCount >= deaths, nameof(form.InitialCount), $"Başlangıç adedi kayıtlı ölüm sayısından ({deaths}) az olamaz.");
            }

            if (!validator.IsValid) return validator.Fail<Guid>();

            var animal = existing ?? Create(form.Kind);
            if (existing is null)
            {
                animal.RegisteredOn = Today;
                uow.Add(animal);
            }

            Apply(animal, form, mother?.Id, species);
            return Result<Guid>.Ok(animal.Id, existing is null ? $"{animal.Identity} eklendi." : $"{animal.Identity} güncellendi.");
        });
    }

    private AnimalForm Normalize(AnimalForm form)
    {
        var estimated = form.Kind == AnimalKind.Exotic && form.IsBirthDateEstimated;
        var estimatedDate = Today.AddYears(-Math.Clamp(form.EstimatedYears, 0, 100)).AddMonths(-Math.Clamp(form.EstimatedMonths, 0, 11));
        return form with
        {
            FarmId = form.Kind.HasOwner() ? null : form.FarmId,
            OwnerCustomerId = form.Kind.HasOwner() ? form.OwnerCustomerId : null,
            BreedId = form.Kind == AnimalKind.Exotic ? null : form.BreedId,
            EarTag = form.Kind.HasEarTag() ? EarTagRules.Normalize(form.EarTag) : null,
            MotherEarTag = form.Kind.HasEarTag() ? EarTagRules.Normalize(form.MotherEarTag) : null,
            Name = form.Kind.HasEarTag() ? null : Clean(form.Name),
            MicrochipNo = form.Kind.HasEarTag() ? null : Clean(form.MicrochipNo)?.Replace(" ", ""),
            RingNo = Clean(form.RingNo)?.ToUpperInvariant(),
            BatchNo = Clean(form.BatchNo),
            IsBirthDateEstimated = estimated,
            BirthDate = estimated ? new DateOnly(estimatedDate.Year, estimatedDate.Month, 1) : form.BirthDate
        };
    }

    private static void CheckRelations(IUnitOfWork uow, AnimalForm form, Validator validator, out ExoticSpecies? species)
    {
        species = null;
        if (form.BreedId is { } breedId)
            validator.Check(uow.Find<Breed>(breedId)?.Kind == form.Kind, nameof(form.BreedId), "Seçilen ırk bu türe ait değil.");
        if (form.Kind.HasOwner())
            validator.Check(uow.Find<Customer>(form.OwnerCustomerId) is { IsDeleted: false }, nameof(form.OwnerCustomerId), "Sahip müşteri bulunamadı ya da pasif.");
        else
            validator.Check(uow.Find<Farm>(form.FarmId) is { IsDeleted: false }, nameof(form.FarmId), "İşletme bulunamadı ya da pasif.");
        if (form.Kind != AnimalKind.Exotic) return;
        species = uow.Find<ExoticSpecies>(form.SpeciesId);
        validator.Check(species is not null, nameof(form.SpeciesId), "Egzotik tür bulunamadı.")
            .Check(!form.IsForFood || species?.CanBeFoodAnimal != false, nameof(form.IsForFood), $"{species?.Name} için gıda amaçlı işareti kullanılamaz.");
    }

    /// <summary>Kayıttan çıkarılmış hayvanlar da sayılır; nakille ayrılan kaydın numarası hedef işletmedeki kopyadadır.</summary>
    private static void CheckUnique(IUnitOfWork uow, AnimalForm form, Validator validator)
    {
        var others = uow.QueryAll<Animal>().Where(a => a.Id != form.Id && a.ExitReason != ExitReason.Transfer);
        if (form.EarTag is { } tag)
            validator.Check(!others.Any(a => a.EarTag == tag), nameof(form.EarTag), $"'{tag}' küpe numarası başka bir hayvanda kayıtlı.");
        if (form.MicrochipNo is { } chip)
            validator.Check(!others.Any(a => a.MicrochipNo == chip), nameof(form.MicrochipNo), $"'{chip}' mikroçip numarası başka bir hayvanda kayıtlı.");
        if (form.Kind == AnimalKind.Chicken)
        {
            validator.Check(!uow.QueryAll<PoultryFlock>().Any(f => f.BatchNo == form.BatchNo && f.Id != form.Id),
                nameof(form.BatchNo), $"'{form.BatchNo}' parti numarası zaten kayıtlı.");
        }
    }

    /// <summary>Anne sistemde kayıtlıysa bağlanır; kayıtlı değilse yalnız küpe numarası saklanır.</summary>
    private static Animal? FindMother(IUnitOfWork uow, AnimalForm form, Validator validator)
    {
        if (form.MotherEarTag is not { } tag) return null;
        var mother = uow.QueryAll<Animal>().FirstOrDefault(a => a.EarTag == tag && a.Id != form.Id && a.ExitReason != ExitReason.Transfer);
        if (mother is null) return null;
        validator.Check(mother.Sex == Sex.Female, nameof(form.MotherEarTag), "Anne küpe numarası erkek bir hayvana ait.")
            .Check(mother.Kind == form.Kind, nameof(form.MotherEarTag), "Anne küpe numarası farklı türde bir hayvana ait.")
            .Check(mother.BirthDate < form.BirthDate, nameof(form.MotherEarTag), "Anne, hayvandan önce doğmuş olmalıdır.");
        return mother;
    }

    private static RegisteredAnimal Create(AnimalKind kind) => kind switch
    {
        AnimalKind.Cattle => new Cattle(),
        AnimalKind.Sheep or AnimalKind.Goat => new SmallRuminant(),
        AnimalKind.Horse => new Horse(),
        AnimalKind.Cat or AnimalKind.Dog => new Pet(),
        AnimalKind.Exotic => new ExoticAnimal(),
        AnimalKind.Chicken => new PoultryFlock(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static void Apply(RegisteredAnimal target, AnimalForm form, Guid? motherId, ExoticSpecies? species)
    {
        target.Kind = form.Kind;
        target.FarmId = form.FarmId;
        target.OwnerCustomerId = form.OwnerCustomerId;
        target.BreedId = form.BreedId;
        if (target is Animal a)
        {
            a.EarTag = form.EarTag;
            a.Name = form.Name;
            a.MicrochipNo = form.MicrochipNo;
            a.Sex = form.Sex;
            a.BirthDate = form.BirthDate!.Value;
            a.Color = Clean(form.Color);
            a.MotherEarTag = form.MotherEarTag;
            a.MotherId = motherId;
        }

        switch (target)
        {
            case Cattle c:
                c.Use = form.CattleUse;
                break;
            case Horse h:
                h.Use = form.HorseUse;
                break;
            case Pet p:
                p.IsNeutered = form.IsNeutered;
                p.NeuteredOn = form.IsNeutered ? form.NeuteredOn : null;
                p.LivingArea = form.LivingArea;
                p.Allergies = Clean(form.Allergies);
                p.BehaviourNote = Clean(form.BehaviourNote);
                p.IsPetvetRegistered = form.IsPetvetRegistered;
                p.PetvetRegisteredOn = form.IsPetvetRegistered ? form.PetvetRegisteredOn : null;
                break;
            case ExoticAnimal e:
                e.SpeciesId = species!.Id;
                e.Class = species.Class;
                e.RingNo = form.RingNo;
                e.CitesDocumentNo = Clean(form.CitesDocumentNo);
                e.IsForFood = form.IsForFood;
                e.IsBirthDateEstimated = form.IsBirthDateEstimated;
                e.IsPetvetRegistered = form.IsPetvetRegistered;
                e.PetvetRegisteredOn = form.IsPetvetRegistered ? form.PetvetRegisteredOn : null;
                break;
            case PoultryFlock f:
                // Başlangıç adedi değişirse kayıtlı ölümler korunur.
                f.CurrentCount = form.InitialCount - (f.InitialCount - f.CurrentCount);
                f.InitialCount = form.InitialCount;
                f.BatchNo = form.BatchNo!;
                f.Purpose = form.Purpose;
                f.EnteredOn = f.RegisteredOn = form.EnteredOn!.Value;
                f.EntryAgeDays = form.EntryAgeDays;
                f.House = form.House!.Trim();
                break;
        }
    }

    // --- Seçim listeleri ---

    public IReadOnlyList<LookupItem> Breeds(AnimalKind kind) => Read(uow =>
        uow.Query<Breed>().Where(b => b.Kind == kind).OrderBy(b => b.Name).Select(b => new LookupItem(b.Id, b.Name)).ToList());

    public IReadOnlyList<LookupItem> ExoticSpecies() => Read(uow =>
        uow.Query<ExoticSpecies>().OrderBy(s => s.SortOrder).ThenBy(s => s.Name).Select(s => new LookupItem(s.Id, s.Name)).ToList());
}
