using VetNexus.Business.Finance;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Preventive;

/// <summary>Koruyucu hekimlik: aşı, parazit, test, bakım ve kontrol takvimi ile uygulama kayıtları.</summary>
public interface IPreventiveService
{
    PreventiveList List(PreventiveFilter filter);

    /// <summary>Tek hayvanın bütün takvimi; 30 günden sonrası da görünür.</summary>
    IReadOnlyList<PreventiveRow> AnimalSchedule(Guid animalId);

    Result<ApplyOptions> GetApplyOptions(Guid animalId);

    /// <summary>Uygulamayı kaydeder; ürün depodaysa stoktan düşer, fiyatı tanımlıysa müşteriye borç yazar.</summary>
    Result<Guid> Apply(PreventiveForm form);

    /// <summary>Yanlış girilen uygulamayı siler; stoğu geri koyar, borcu ters kayıtla iptal eder.</summary>
    Result Cancel(Guid applicationId);

    /// <summary>İşlemi bu hayvan için "uygulanmayacak" diye işaretler; stok ve borç oluşmaz.</summary>
    Result Skip(Guid animalId, Guid procedureId, Guid? veterinarianId, string? reason);
    Result UndoSkip(Guid skipId);

    IReadOnlyList<ApplicationRow> Applications(DateOnly from, DateOnly to, string? search = null, Guid? veterinarianId = null);

    IReadOnlyList<CampaignRow> Campaigns();
    Result SaveCampaignMonths(Guid procedureId, int startMonth, int endMonth);
}

internal sealed class PreventiveService(ServiceContext context) : ServiceBase(context), IPreventiveService
{
    private const int WeekDays = 7, HorizonDays = 30;
    private const string AnimalNotFound = "Hayvan bulunamadı ya da kayıttan çıkarılmış.";

    // --- Takvim ---

    public PreventiveList List(PreventiveFilter filter) => Read(uow =>
    {
        var animals = PreventiveCalendar.Animals(uow);
        if (filter.FarmId is { } farm) animals = animals.Where(a => a.FarmId == farm);
        if (filter.CustomerId is { } customer) animals = animals.Where(a => a.OwnerCustomerId == customer || a.Farm!.CustomerId == customer);
        var specialties = uow.Find<Veterinarian>(filter.VeterinarianId)?.Specialties ?? 0;
        var calendar = new PreventiveCalendar(uow, Today);
        var rows = animals.ToList()
            .Where(a => filter.VeterinarianId is not { } vet || (a.Farm is null ? specialties.HasFlag(a.Kind.Group()) : a.Farm.ResponsibleVeterinarianId == vet))
            .SelectMany(calendar.RowsFor)
            .Where(r => (r.IsSkipped || r.DaysLeft <= HorizonDays) && (filter.Type is null || r.Type == filter.Type))
            .Where(r => string.IsNullOrWhiteSpace(filter.Search) || r.Animal.Matches(filter.Search) || r.Procedure.Matches(filter.Search) || r.Owner.Matches(filter.Search))
            .OrderBy(r => r.DaysLeft).ThenBy(r => r.Procedure).ThenBy(r => r.Animal).ToList();

        static bool Is(PreventiveRow row, PreventiveStatus status) => status switch
        {
            PreventiveStatus.Skipped => row.IsSkipped,
            PreventiveStatus.Overdue => row.IsOverdue,
            PreventiveStatus.ThisWeek => row is { IsSkipped: false, DaysLeft: >= 0 and <= WeekDays },
            _ => row is { IsSkipped: false, DaysLeft: >= 0 }
        };
        return new PreventiveList(rows.Where(r => filter.Status is { } status ? Is(r, status) : !r.IsSkipped).ToList(),
            rows.Count(r => Is(r, PreventiveStatus.Overdue)), rows.Count(r => Is(r, PreventiveStatus.ThisWeek)),
            rows.Count(r => Is(r, PreventiveStatus.ThisMonth)), rows.Count(r => r.IsSkipped));
    });

    public IReadOnlyList<PreventiveRow> AnimalSchedule(Guid animalId) => Read(uow => FindAnimal(uow, animalId) is { } animal
        ? new PreventiveCalendar(uow, Today, animalId).RowsFor(animal).OrderBy(r => r.IsSkipped).ThenBy(r => r.DaysLeft).ToList()
        : []);

    private static RegisteredAnimal? FindAnimal(IUnitOfWork uow, Guid id) => PreventiveCalendar.Animals(uow).FirstOrDefault(a => a.Id == id);

    // --- Uygulama ---

    public Result<ApplyOptions> GetApplyOptions(Guid animalId) => Read(uow =>
    {
        if (FindAnimal(uow, animalId) is not { } animal) return Result<ApplyOptions>.Fail(AnimalNotFound);
        var billing = new ServiceBilling(uow, Now);
        var veterinarians = uow.Query<Veterinarian>().AsNoTracking().OrderBy(v => v.FirstName).ThenBy(v => v.LastName).ToList();
        var procedures = uow.Query<PreventiveProcedure>().AsNoTracking().Where(p => p.TargetKind == animal.Kind).OrderBy(p => p.Name).ToList()
            .Where(p => animal.Matches(p, Today))
            .Select(p => new ProcedureOption(p.Id, p.Name, p.Type, p.DefaultProductId, Describe(Quote(billing, animal, p)),
                veterinarians.Where(v => v.Specialties.HasFlag(p.RequiredSpecialty)).Select(v => new LookupItem(v.Id, v.FullName)).ToList())).ToList();

        var ledger = new StockLedger(uow, Now, CurrentUserId);
        var items = uow.Query<StockItem>().AsNoTracking().Where(i => i.ProductId != null).ToList().ToLookup(i => i.ProductId!.Value);
        var products = uow.Query<Product>().AsNoTracking().OrderBy(p => p.Name).ToList().Select(p =>
        {
            var stock = items[p.Id].Select(i => (Item: i, Amount: ledger.Available(i))).OrderByDescending(s => s.Amount).FirstOrDefault();
            return new ProductOption(p.Id, p.Name, p.Type == ProductType.Vaccine, PreventiveCalendar.IsRisky(p, animal), stock.Item is not null,
                stock.Item is null ? "Bu ürün depoda izlenmiyor; stok düşülmez." : $"Depoda kullanılabilir: {stock.Amount.ToAmount(stock.Item.Unit)}");
        }).ToList();
        return new ApplyOptions(animal.Identity, animal.HeadCount, procedures, products);
    });

    private static ServiceCharge? Quote(ServiceBilling billing, RegisteredAnimal animal, PreventiveProcedure procedure) => billing.Quote(animal, procedure.Type switch
    {
        ProcedureType.Vaccine => ServiceType.Vaccine,
        ProcedureType.Parasite => ServiceType.Parasite,
        ProcedureType.Screening => ServiceType.LabTest,
        _ => ServiceType.Preventive
    }, ServiceType.Preventive);

    private static string Describe(ServiceCharge? charge) => charge is null
        ? "Fiyat tanımlı olmadığı için borç yazılmayacak."
        : $"Kaydedilince {charge.Customer.DisplayName} hesabına {charge.Amount.ToMoney()} borç yazılır (vade {charge.DueDate.ToText()}).";

    public Result<Guid> Apply(PreventiveForm form) => Write(Permission.EditRecords, uow =>
    {
        if (FindAnimal(uow, form.AnimalId) is not { } animal) return Result<Guid>.Fail(AnimalNotFound);
        var procedure = uow.Find<PreventiveProcedure>(form.ProcedureId);
        var veterinarian = uow.Find<Veterinarian>(form.VeterinarianId);
        var product = uow.Find<Product>(form.ProductId);
        var day = DateOnly.FromDateTime(form.Date);
        var validator = new Validator()
            .Check(procedure is not null, nameof(form.ProcedureId), "Koruyucu işlem seçilmelidir.")
            .Check(procedure is null || (procedure.TargetKind == animal.Kind && animal.Matches(procedure, day)), nameof(form.ProcedureId), "Bu hayvan seçilen işlem için uygun değil.")
            .Check(veterinarian is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(procedure is null || veterinarian is null || veterinarian.Specialties.HasFlag(procedure.RequiredSpecialty), nameof(form.VeterinarianId),
                $"Dr. {veterinarian?.FullName} bu işlem için gerekli uzmanlığa sahip değil.")
            .Check(form.Date <= Now, nameof(form.Date), "Uygulama tarihi ileri bir tarih olamaz.")
            .Check(animal.AgeInDays(day) >= 0, nameof(form.Date), "Uygulama tarihi hayvanın doğumundan önce olamaz.")
            .Check(!uow.Query<PreventiveApplication>().Any(a => a.AnimalId == form.AnimalId && a.ProcedureId == form.ProcedureId && !a.IsSkipped
                && a.Date >= form.Date.Date && a.Date < form.Date.Date.AddDays(1)), nameof(form.Date), "Bu işlem bu hayvana aynı gün zaten kaydedilmiş.")
            .Check(form.Amount is null or > 0, nameof(form.Amount), "Miktar sıfırdan büyük olmalıdır.")
            .Required(form.Dose, nameof(form.Dose), "Doz", 100)
            .MaxLength(form.Result, nameof(form.Result), "Sonuç", 500)
            .MaxLength(form.Note, nameof(form.Note), "Not", 500)
            .Check(form.AcceptsPregnancyRisk || !PreventiveCalendar.IsRisky(product, animal), nameof(form.AcceptsPregnancyRisk),
                $"{animal.Identity} gebe ve {product?.Name} gebelikte yasak. Yine de uygulanacaksa riski onaylayın.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var application = new PreventiveApplication
        {
            AnimalId = animal.Id, ProcedureId = procedure!.Id, VeterinarianId = veterinarian!.Id, ProductId = product?.Id, Date = form.Date,
            Dose = form.Dose.Trim(), Result = Clean(form.Result), Note = Clean(form.Note)
        };
        var description = $"{procedure.Name} — {animal.Identity}";
        if (product is not null)
        {
            var ledger = new StockLedger(uow, Now, CurrentUserId);
            var amount = form.Amount ?? animal.HeadCount;
            var items = uow.Query<StockItem>().Where(i => i.ProductId == product.Id).ToList();
            if ((items.Find(i => ledger.Available(i) >= amount) ?? items.FirstOrDefault()) is { } item)
            {
                var lots = ledger.Deduct(item, amount, StockMovementType.Application, SourceTypes.Preventive, application.Id, description);
                if (!lots.IsSuccess) return Result<Guid>.Fail(lots.Message);
                application.LotNo = string.Join(", ", lots.Value.Distinct());
            }
        }

        // Karar değişip işlem uygulandıysa "uygulanmayacak" kaydının hükmü kalmaz.
        foreach (var skip in uow.Query<PreventiveApplication>().Where(a => a.AnimalId == animal.Id && a.ProcedureId == procedure.Id && a.IsSkipped).ToList())
            skip.IsDeleted = true;
        uow.Add(application);

        var billing = new ServiceBilling(uow, Now);
        var charge = Quote(billing, animal, procedure);
        if (charge is not null) billing.Bill(charge, description, SourceTypes.Preventive, application.Id, veterinarian.Id);
        return Result<Guid>.Ok(application.Id, $"{animal.Identity}: {procedure.Name} kaydedildi{(charge is null ? "" : $", {charge.Amount.ToMoney()} borç yazıldı")}.");
    });

    public Result Cancel(Guid applicationId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<PreventiveApplication>(applicationId) is not { IsDeleted: false, IsSkipped: false } application) return Result.Fail(NotFound);
        if (application.BulkApplicationId is not null) return Result.Fail("Bu uygulama toplu işlemle yazılmış; tek başına iptal edilemez.");
        application.IsDeleted = true;
        new StockLedger(uow, Now, CurrentUserId).Return(SourceTypes.Preventive, application.Id, "Koruyucu uygulama iptal edildi");
        new ServiceBilling(uow, Now).Cancel(SourceTypes.Preventive, application.Id, "uygulama iptal edildi");
        return Result.Ok("Uygulama iptal edildi; stoğu ve borcu geri alındı.");
    });

    public Result Skip(Guid animalId, Guid procedureId, Guid? veterinarianId, string? reason) => Write(Permission.EditRecords, uow =>
    {
        if (FindAnimal(uow, animalId) is not { } animal) return Result.Fail(AnimalNotFound);
        if (uow.Find<PreventiveProcedure>(procedureId) is not { } procedure) return Result.Fail(NotFound);
        var validator = new Validator().Required(veterinarianId, "VeterinarianId", "Veteriner").MaxLength(reason, "Note", "Neden", 500);
        if (!validator.IsValid) return validator.Fail();
        var last = uow.Query<PreventiveApplication>().Where(a => a.AnimalId == animalId && a.ProcedureId == procedureId).OrderByDescending(a => a.Date).FirstOrDefault();
        if (last is { IsSkipped: true }) return Result.Fail("Bu işlem zaten uygulanmayacak diye işaretli.");
        uow.Add(new PreventiveApplication
        {
            AnimalId = animalId, ProcedureId = procedureId, VeterinarianId = veterinarianId!.Value, Date = Now, IsSkipped = true, Note = Clean(reason)
        });
        return Result.Ok($"{animal.Identity}: {procedure.Name} uygulanmayacak olarak işaretlendi.");
    });

    public Result UndoSkip(Guid skipId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<PreventiveApplication>(skipId) is not { IsDeleted: false, IsSkipped: true } skip) return Result.Fail(NotFound);
        skip.IsDeleted = true;
        return Result.Ok("İşlem yeniden takvime alındı.");
    });

    public IReadOnlyList<ApplicationRow> Applications(DateOnly from, DateOnly to, string? search, Guid? veterinarianId) => Read(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return uow.Query<PreventiveApplication>().AsNoTracking().Include(a => a.Animal.Farm).Include(a => a.Animal.OwnerCustomer).Include(a => a.Procedure)
            .Include(a => a.Product).Include(a => a.Veterinarian)
            .Where(a => !a.IsSkipped && a.Date >= start && a.Date < end && (veterinarianId == null || a.VeterinarianId == veterinarianId))
            .OrderByDescending(a => a.Date).ToList()
            .Select(a => new ApplicationRow(a.Id, a.Date, a.Animal.Identity, a.Animal.Kind, a.Animal.Farm?.Name ?? a.Animal.OwnerCustomer?.DisplayName ?? "",
                a.Procedure.Name, a.Procedure.Type, a.Dose, a.Product?.Name, a.LotNo, a.Veterinarian.FullName, a.Result, a.Note))
            .Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Procedure.Matches(search) || r.Owner.Matches(search)).ToList();
    });

    // --- Kampanyalar ---

    public IReadOnlyList<CampaignRow> Campaigns() =>
        Read(uow => new PreventiveCalendar(uow, Today).Campaigns(PreventiveCalendar.Animals(uow).ToList()));

    public Result SaveCampaignMonths(Guid procedureId, int startMonth, int endMonth) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<PreventiveProcedure>(procedureId) is not { Rule: RuleType.Campaign } procedure) return Result.Fail("Yalnız kampanya işlemlerinin ayları değiştirilebilir.");
        if (startMonth is < 1 or > 12 || endMonth is < 1 or > 12) return Result.Fail("Ay 1 ile 12 arasında olmalıdır.");
        (procedure.StartMonth, procedure.EndMonth) = (startMonth, endMonth);
        return Result.Ok($"{procedure.Name}: kampanya ayları kaydedildi.");
    });
}
