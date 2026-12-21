using VetNexus.Business.Finance;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Preventive;

public sealed record BulkFilter(Guid ProcedureId, Guid FarmId, Sex? Sex = null);

/// <param name="IsSuggested">Önceden "uygulanmayacak" denenler ve bugün yapılmış olanlar kendiliğinden seçilmez.</param>
public sealed record BulkTarget(Guid Id, string Animal, Sex? Sex, string Age, int HeadCount, DateOnly? LastApplied, string Warning, bool IsSuggested);

/// <param name="Targets">İşleme uygun hayvanlar.</param>
/// <param name="Note">Koşul nedeniyle dışarıda kalanlar ya da listenin neden boş olduğu.</param>
/// <param name="ProductId">İşlemin varsayılan ürünü.</param>
/// <param name="UnitPrice">Hizmet listesindeki hayvan başı fiyat.</param>
/// <param name="Veterinarians">Gerekli uzmanlığı olan veterinerler.</param>
public sealed record BulkTargets(IReadOnlyList<BulkTarget> Targets, string Note, Guid? ProductId, decimal UnitPrice, IReadOnlyList<LookupItem> Veterinarians);

public sealed record BulkForm
{
    public Guid? ProcedureId { get; init; }
    public Guid? FarmId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public Guid? ProductId { get; init; }
    public DateTime Date { get; init; }

    /// <summary>Hayvan başı fiyat; kanatlı partisinde baş sayısıyla çarpılır.</summary>
    public decimal UnitPrice { get; init; }
    public IReadOnlyCollection<Guid> AnimalIds { get; init; } = [];
    public bool AcceptsPregnancyRisk { get; init; }
}

/// <summary>Kaydetmeden önce gösterilen özet; <c>Obstacle</c> doluysa işlem uygulanamaz.</summary>
public sealed record BulkPreview(int AnimalCount, int HeadCount, decimal Total, string Stock, string? Obstacle);

public sealed record BulkRow(
    Guid Id, DateTime Date, string Farm, string Procedure, string? Product, string Veterinarian, int AnimalCount, decimal UnitPrice, decimal Total, bool IsUndone, bool CanUndo)
{
    public string Status => IsUndone ? "Geri alındı" : "Uygulandı";
}

/// <summary>Bir işletmede aynı koruyucu işlemi birçok hayvana tek seferde uygular.</summary>
public interface IBulkApplicationService
{
    IReadOnlyList<LookupItem> Procedures();
    IReadOnlyList<LookupItem> Products();
    BulkTargets Targets(BulkFilter filter);
    BulkPreview Preview(BulkForm form);

    /// <summary>Uygulamaları, tek stok düşümünü ve müşteri borcunu birlikte kaydeder; biri olmazsa hiçbiri olmaz.</summary>
    Result<Guid> Apply(BulkForm form);

    /// <summary>Yalnız kaydedildiği gün: borcu ters kayıtla kapatır, stoğu iade eder, uygulamaları siler.</summary>
    Result Undo(Guid id);
    IReadOnlyList<BulkRow> List(DateOnly from, DateOnly to, Guid? farmId = null);
}

internal sealed class BulkApplicationService(ServiceContext context) : ServiceBase(context), IBulkApplicationService
{
    public IReadOnlyList<LookupItem> Procedures() => Read(uow => uow.Query<PreventiveProcedure>().AsNoTracking().OrderBy(p => p.Name).ToList()
        .Select(p => new LookupItem(p.Id, $"{p.Name} · {p.TargetKind.Text()}")).ToList());

    public IReadOnlyList<LookupItem> Products() => Read(uow => uow.Query<Product>().OrderBy(p => p.Name).Select(p => new LookupItem(p.Id, p.Name)).ToList());

    public BulkTargets Targets(BulkFilter filter) => Read(uow =>
    {
        if (uow.Find<PreventiveProcedure>(filter.ProcedureId) is not { } procedure) return new BulkTargets([], "Önce işlemi ve işletmeyi seçin.", null, 0, []);
        var candidates = PreventiveCalendar.Animals(uow).Where(a => a.FarmId == filter.FarmId && a.Kind == procedure.TargetKind).ToList()
            .Where(a => filter.Sex is null || a is Animal animal && animal.Sex == filter.Sex).ToList();
        var suitable = candidates.Where(a => a.Matches(procedure, Today)).OrderBy(a => a.Identity).ToList();
        var last = uow.Query<PreventiveApplication>().AsNoTracking().Where(a => a.ProcedureId == procedure.Id && a.Animal.FarmId == filter.FarmId).ToList()
            .GroupBy(a => a.AnimalId).ToDictionary(g => g.Key, g => g.MaxBy(a => a.Date)!);
        var product = uow.Find<Product>(procedure.DefaultProductId);

        var targets = suitable.Select(animal =>
        {
            var previous = last.GetValueOrDefault(animal.Id);
            var isDone = previous is { IsSkipped: false } && DateOnly.FromDateTime(previous.Date) == Today;
            var warning = isDone ? "Bugün uygulanmış" : previous is { IsSkipped: true } ? "Uygulanmayacak diye işaretli"
                : PreventiveCalendar.IsRisky(product, animal) ? "Gebe; ürün gebelikte yasak" : "";
            return new BulkTarget(animal.Id, animal.Identity, (animal as Animal)?.Sex, animal.AgeInDays(Today).ToAgeText(), animal.HeadCount,
                previous is null or { IsSkipped: true } ? null : DateOnly.FromDateTime(previous.Date), warning, warning.Length == 0);
        }).ToList();

        var kind = procedure.TargetKind.Text().ToLower(Formatting.Turkish);
        var note = candidates.Count == 0 ? $"Bu seçimde {kind} yok; {procedure.Name} yalnız {kind} içindir."
            : suitable.Count < candidates.Count ? $"{candidates.Count - suitable.Count} hayvan yaş, cinsiyet ya da verim koşulu nedeniyle dışarıda." : "";
        return new BulkTargets(targets, note, procedure.DefaultProductId,
            new ServiceBilling(uow, Now).FindPrice(procedure.TargetKind.Group(), ServiceBilling.ServicesOf(procedure)) ?? 0,
            uow.Query<Veterinarian>().AsNoTracking().OrderBy(v => v.FirstName).ToList().Where(v => v.Specialties.HasFlag(procedure.RequiredSpecialty))
                .Select(v => new LookupItem(v.Id, v.FullName)).ToList());
    });

    public BulkPreview Preview(BulkForm form) => Read(uow =>
    {
        var animals = Selected(uow, form);
        var heads = animals.Sum(a => a.HeadCount);
        var (stock, obstacle) = ("Ürün seçilmedi; stok düşülmez.", (string?)null);
        if (form.ProductId is { } productId && heads > 0)
        {
            var ledger = new StockLedger(uow, Now, CurrentUserId);
            if (ledger.ItemFor(productId, heads) is { } item)
            {
                stock = $"Stoktan düşülecek: {((decimal)heads).ToAmount(item.Unit)} (kullanılabilir {ledger.Available(item).ToAmount(item.Unit)}).";
                if (ledger.Plan(item, heads) is { IsSuccess: false } plan) obstacle = plan.Message;
            }
            else
            {
                stock = "Bu ürün depoda izlenmiyor; stok düşülmez.";
            }
        }

        return new BulkPreview(animals.Count, heads, heads * form.UnitPrice, stock, obstacle ?? RiskMessage(uow.Find<Product>(form.ProductId), animals, form));
    });

    private static List<RegisteredAnimal> Selected(IUnitOfWork uow, BulkForm form)
    {
        var ids = form.AnimalIds.ToHashSet();
        return PreventiveCalendar.Animals(uow).Where(a => a.FarmId == form.FarmId).ToList().Where(a => ids.Contains(a.Id)).OrderBy(a => a.Identity).ToList();
    }

    private static string? RiskMessage(Product? product, IEnumerable<RegisteredAnimal> animals, BulkForm form)
    {
        var risky = form.AcceptsPregnancyRisk ? [] : animals.Where(a => PreventiveCalendar.IsRisky(product, a)).Select(a => a.Identity).ToList();
        return risky.Count == 0 ? null : $"{product!.Name} gebelikte yasak; gebe hayvanlar: {string.Join(", ", risky)}. Seçimden çıkarın ya da riski onaylayın.";
    }

    public Result<Guid> Apply(BulkForm form) => Write(Permission.EditRecords, uow =>
    {
        var procedure = uow.Find<PreventiveProcedure>(form.ProcedureId);
        var veterinarian = uow.Find<Veterinarian>(form.VeterinarianId);
        var product = uow.Find<Product>(form.ProductId);
        var animals = Selected(uow, form);
        var day = DateOnly.FromDateTime(form.Date);
        var ids = animals.Select(a => a.Id).ToHashSet();
        var previous = procedure is null ? [] : uow.Query<PreventiveApplication>().Where(a => a.ProcedureId == procedure.Id && a.Animal.FarmId == form.FarmId).ToList()
            .Where(a => ids.Contains(a.AnimalId)).ToList();
        var repeated = previous.Where(a => !a.IsSkipped && DateOnly.FromDateTime(a.Date) == day).Select(a => animals.Find(x => x.Id == a.AnimalId)!.Identity).Order().ToList();
        var unsuitable = procedure is null ? [] : animals.Where(a => a.Kind != procedure.TargetKind || !a.Matches(procedure, day) || a.AgeInDays(day) < 0).Select(a => a.Identity).ToList();
        var validator = new Validator()
            .Check(procedure is not null, nameof(form.ProcedureId), "Koruyucu işlem seçilmelidir.")
            .Check(uow.Find<Farm>(form.FarmId) is { IsDeleted: false }, nameof(form.FarmId), "İşletme seçilmelidir.")
            .Check(veterinarian is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(procedure is null || veterinarian is null || veterinarian.Specialties.HasFlag(procedure.RequiredSpecialty), nameof(form.VeterinarianId),
                $"Dr. {veterinarian?.FullName} bu işlem için gerekli uzmanlığa sahip değil.")
            .Check(form.Date <= Now, nameof(form.Date), "Uygulama tarihi ileri bir tarih olamaz.")
            .Check(form.UnitPrice is >= 0 and < 10_000_000, nameof(form.UnitPrice), "Birim fiyat eksi olamaz.")
            .Check(form.AnimalIds.Count > 0, nameof(form.AnimalIds), "En az bir hayvan seçin.")
            .Check(animals.Count == form.AnimalIds.Distinct().Count(), nameof(form.AnimalIds), "Seçilen hayvanlardan bazıları artık bu işletmede değil. Listeyi yenileyin.")
            .Check(unsuitable.Count == 0, nameof(form.AnimalIds), $"İşleme uygun olmayan hayvanlar var: {string.Join(", ", unsuitable)}.")
            .Check(repeated.Count == 0, nameof(form.AnimalIds), $"Bu işlem aynı gün zaten kaydedilmiş: {string.Join(", ", repeated)}.")
            .Check(RiskMessage(product, animals, form) is null, nameof(form.AcceptsPregnancyRisk), RiskMessage(product, animals, form) ?? "");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var bulk = new BulkApplication
        {
            FarmId = form.FarmId!.Value, ProcedureId = procedure!.Id, ProductId = product?.Id, VeterinarianId = veterinarian!.Id, Date = form.Date,
            AnimalCount = animals.Count, UnitPrice = form.UnitPrice
        };
        uow.Add(bulk);
        var lots = DeductStock(uow, bulk, procedure, animals);
        if (!lots.IsSuccess) return Result<Guid>.Fail(lots.Message);

        // Karar değişip işlem uygulandıysa "uygulanmayacak" kaydının hükmü kalmaz.
        foreach (var skip in previous.Where(a => a.IsSkipped)) skip.IsDeleted = true;
        foreach (var animal in animals)
            uow.Add(new PreventiveApplication
            {
                AnimalId = animal.Id, ProcedureId = procedure.Id, VeterinarianId = veterinarian.Id, ProductId = product?.Id, Date = form.Date, BulkApplicationId = bulk.Id,
                LotNo = lots.Value.GetValueOrDefault(animal.Id)
            });

        var billing = new ServiceBilling(uow, Now);
        var total = 0m;
        foreach (var owner in animals.GroupBy(a => (a.OwnerCustomer ?? a.Farm!.Customer).Id))
        {
            if (billing.ChargeFor(owner.First(), owner.Sum(a => a.HeadCount) * form.UnitPrice) is not { } charge) continue;
            billing.Bill(charge, $"Toplu işlem: {procedure.Name} ({owner.Count()} kayıt)", SourceTypes.BulkApplication, bulk.Id, veterinarian.Id);
            total += charge.Amount;
        }

        return Result<Guid>.Ok(bulk.Id, $"{animals.Count} hayvana {procedure.Name} uygulandı{(total > 0 ? $", {total.ToMoney()} borç yazıldı" : "")}.");
    });

    /// <summary>Toplam dozu bir kerede düşer; lotları hayvanlara kullanım sırasıyla dağıtır.</summary>
    private Result<Dictionary<Guid, string>> DeductStock(IUnitOfWork uow, BulkApplication bulk, PreventiveProcedure procedure, List<RegisteredAnimal> animals)
    {
        var lotOf = new Dictionary<Guid, string>();
        decimal total = animals.Sum(a => a.HeadCount);
        var ledger = new StockLedger(uow, Now, CurrentUserId);
        if (bulk.ProductId is not { } productId || ledger.ItemFor(productId, total) is not { } item) return lotOf;
        var plan = ledger.Plan(item, total);
        if (!plan.IsSuccess) return Result<Dictionary<Guid, string>>.Fail(plan.Message);

        var lots = plan.Value.Select(p => (p.Batch.LotNo, Left: p.Amount)).ToList();
        var index = 0;
        foreach (var animal in animals)
        {
            var used = new List<string>();
            for (decimal need = animal.HeadCount; need > 0 && index < lots.Count;)
            {
                var part = Math.Min(need, lots[index].Left);
                if (part > 0) used.Add(lots[index].LotNo);
                need -= part;
                lots[index] = (lots[index].LotNo, lots[index].Left - part);
                if (lots[index].Left == 0) index++;
            }

            lotOf[animal.Id] = string.Join(", ", used.Distinct());
        }

        ledger.Deduct(item, total, StockMovementType.Application, SourceTypes.BulkApplication, bulk.Id, $"Toplu işlem: {procedure.Name}");
        return lotOf;
    }

    public Result Undo(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<BulkApplication>(id) is not { } bulk) return Result.Fail(NotFound);
        if (bulk.IsUndone) return Result.Fail("Toplu işlem zaten geri alınmış.");
        if (DateOnly.FromDateTime(bulk.CreatedAt) != Today) return Result.Fail("Toplu işlem yalnız kaydedildiği gün geri alınabilir.");
        bulk.IsUndone = true;
        foreach (var application in uow.Query<PreventiveApplication>().Where(a => a.BulkApplicationId == id).ToList()) application.IsDeleted = true;
        new StockLedger(uow, Now, CurrentUserId).Return(SourceTypes.BulkApplication, id, "Toplu işlem geri alındı");
        new ServiceBilling(uow, Now).Cancel(SourceTypes.BulkApplication, id, "toplu işlem geri alındı");
        return Result.Ok("Toplu işlem geri alındı; stoğu ve borcu iade edildi.");
    });

    public IReadOnlyList<BulkRow> List(DateOnly from, DateOnly to, Guid? farmId) => Read(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var totals = uow.Query<AccountEntry>().Where(e => e.SourceType == SourceTypes.BulkApplication && e.Type == EntryType.Debt)
            .GroupBy(e => e.SourceId).Select(g => new { g.Key, Total = g.Sum(e => e.Amount) }).ToList().ToDictionary(t => t.Key!.Value, t => t.Total);
        return uow.Query<BulkApplication>().AsNoTracking().Include(b => b.Farm).Include(b => b.Procedure).Include(b => b.Product).Include(b => b.Veterinarian)
            .Where(b => b.Date >= start && b.Date < end && (farmId == null || b.FarmId == farmId)).OrderByDescending(b => b.Date).ToList()
            .Select(b => new BulkRow(b.Id, b.Date, b.Farm.Name, b.Procedure.Name, b.Product?.Name, b.Veterinarian.FullName, b.AnimalCount, b.UnitPrice,
                totals.GetValueOrDefault(b.Id), b.IsUndone, !b.IsUndone && DateOnly.FromDateTime(b.CreatedAt) == Today)).ToList();
    });
}
