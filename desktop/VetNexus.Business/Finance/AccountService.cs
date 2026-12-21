using VetNexus.Business.Stock;

namespace VetNexus.Business.Finance;

public interface IAccountService
{
    AccountSummary Summary();
    IReadOnlyList<CustomerAccountRow> Customers(AccountListFilter filter = AccountListFilter.WithBalance, string? search = null);
    Result<CustomerAccount> GetAccount(Guid customerId);
    Result<EntryList> Entries(EntryFilter filter);

    Result<Guid> AddDebt(DebtForm form);
    Result<Guid> TakePayment(PaymentForm form);

    /// <summary>Ters kayıtla iptal eder; ürün satışıysa mal düşüldüğü partilere döner.</summary>
    Result Cancel(Guid entryId, string? reason = null);

    Result<Receipt> GetReceipt(Guid paymentId);
}

internal sealed class AccountService(ServiceContext context) : ServiceBase(context), IAccountService
{
    private const int ChequeWarningDays = 7;
    private const decimal MaxAmount = 100_000_000;

    private static IQueryable<AccountEntry> Entries(IUnitOfWork uow) => uow.Query<AccountEntry>().AsNoTracking();

    // --- Özet ve listeler ---

    public AccountSummary Summary() => Read(uow =>
    {
        var entries = Entries(uow).ToList();
        PeriodTotals Totals(Period period)
        {
            var (from, to) = period.Range(Today);
            return TotalsOf(entries.Where(e => e.Day() >= from && e.Day() <= to), entries.CancelledIds());
        }

        var open = entries.GroupBy(e => e.CustomerId).SelectMany(g => g.ToList().OpenDebts()).ToList();
        var (monthStart, _) = Period.ThisMonth.Range(Today);
        var expenses = uow.Query<Expense>().Where(e => !e.IsDeleted && e.Date >= monthStart && e.Date <= Today).Sum(e => e.Amount);
        var limit = Today.AddDays(ChequeWarningDays);
        var cheques = uow.Query<ChequeNote>().Count(c => c.Status == ChequeStatus.InPortfolio && c.DueDate <= limit);
        return new AccountSummary(Totals(Period.Today), Totals(Period.ThisWeek), Totals(Period.ThisMonth),
            open.Sum(o => o.Open), open.Where(o => o.Debt.Due() < Today).Sum(o => o.Open), expenses, cheques);
    });

    private static PeriodTotals TotalsOf(IEnumerable<AccountEntry> entries, HashSet<Guid> cancelled)
    {
        var valid = entries.Where(e => e.Type != EntryType.Reversal && !cancelled.Contains(e.Id)).ToLookup(e => e.Type, e => e.Amount);
        return new PeriodTotals(valid[EntryType.Debt].Count(), valid[EntryType.Debt].Sum(), valid[EntryType.Payment].Count(), valid[EntryType.Payment].Sum());
    }

    /// <summary>Pasif müşteri yalnız bakiyesi kaldıysa listelenir.</summary>
    public IReadOnlyList<CustomerAccountRow> Customers(AccountListFilter filter, string? search) => Read(uow =>
    {
        var entries = Entries(uow).ToList().ToLookup(e => e.CustomerId);
        var farms = uow.Query<Farm>().Select(f => new { f.CustomerId, f.Name, f.District }).ToList().OrderBy(f => f.Name).ToLookup(f => f.CustomerId);
        return uow.QueryAll<Customer>().Select(c => new { c.Id, c.DisplayName, c.IsDeleted }).ToList()
            .Select(c =>
            {
                var all = entries[c.Id].ToList();
                var valid = all.Valid().ToLookup(e => e.Type);
                var open = all.OpenDebts();
                var row = new CustomerAccountRow(c.Id, c.DisplayName, string.Join(", ", farms[c.Id].Select(f => f.Name)),
                    farms[c.Id].Select(f => f.District).FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)),
                    valid[EntryType.Debt].Sum(e => e.Amount), valid[EntryType.Payment].Sum(e => e.Amount), all.Balance(),
                    open.Where(o => o.Debt.Due() < Today).Sum(o => o.Open),
                    open.Count > 0 ? Today.DayNumber - open.Min(o => o.Debt.Day()).DayNumber : null,
                    valid[EntryType.Payment].Select(e => (DateOnly?)e.Day()).Max());
                return (Row: row, c.IsDeleted);
            })
            .Where(c => !c.IsDeleted || c.Row.Balance != 0).Select(c => c.Row)
            .Where(r => filter switch { AccountListFilter.WithBalance => r.Balance > 0, AccountListFilter.Overdue => r.Overdue > 0, _ => true })
            .Where(r => r.Customer.Matches(search) || r.Farms.Matches(search) || r.District.Matches(search))
            .OrderByDescending(r => r.Balance).ThenBy(r => r.Customer, StringComparer.Create(Formatting.Turkish, true)).ToList();
    });

    public Result<CustomerAccount> GetAccount(Guid customerId) => Read(uow =>
    {
        if (uow.Find<Customer>(customerId) is not { } customer) return Result<CustomerAccount>.Fail(NotFound);
        var entries = WithNames(uow).Where(e => e.CustomerId == customerId).OrderBy(e => e.Date).ToList();
        var rows = ToRows(uow, entries.Where(e => e.Type != EntryType.Reversal).Reverse().ToList(), entries.CancelledIds());
        return new CustomerAccount(customer.Id, customer.DisplayName, entries.Balance(), customer.DefaultDueDays, rows, Statement(entries), Aging(entries));
    });

    private static List<StatementLine> Statement(List<AccountEntry> entries)
    {
        var types = entries.ToDictionary(e => e.Id, e => e.Type);
        var balance = 0m;
        return entries.Select(e =>
        {
            var isDebt = e.Type == EntryType.Debt || (e.ReversedEntryId is { } reversed && types.GetValueOrDefault(reversed) == EntryType.Payment);
            balance += isDebt ? e.Amount : -e.Amount;
            return new StatementLine(e.Date, e.Description, isDebt ? e.Amount : null, isDebt ? null : e.Amount, balance);
        }).ToList();
    }

    private List<AgingBucket> Aging(List<AccountEntry> entries)
    {
        var open = entries.OpenDebts().Select(o => (Days: Today.DayNumber - o.Debt.Due().DayNumber, o.Open)).ToList();
        AgingBucket Bucket(string label, int min, int max) => new(label, open.Where(o => o.Days >= min && o.Days <= max).Sum(o => o.Open));
        return
        [
            Bucket("Vadesi gelmemiş", int.MinValue, -1), Bucket("0-30 gün", 0, 30), Bucket("31-60 gün", 31, 60),
            Bucket("61-90 gün", 61, 90), Bucket("90 günden eski", 91, int.MaxValue)
        ];
    }

    public Result<EntryList> Entries(EntryFilter filter) => Read(uow =>
    {
        var (from, to) = filter.Period.Range(Today, filter.From, filter.To);
        if (to < from) return Result<EntryList>.Fail("Bitiş tarihi başlangıçtan önce olamaz.");
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var query = WithNames(uow).Where(e => e.Date >= start && e.Date < end);
        if (filter.CustomerId is { } customer) query = query.Where(e => e.CustomerId == customer);
        if (filter.VeterinarianId is { } vet) query = query.Where(e => e.VeterinarianId == vet);
        var entries = query.OrderByDescending(e => e.Date).ToList().Where(e => filter.Kind is null || e.Kind() == filter.Kind).ToList();

        // İptal, hareketten sonraki bir günde yapılmış olabilir.
        var cancelled = uow.Query<AccountEntry>().Where(e => e.ReversedEntryId != null && e.Date >= start).Select(e => e.ReversedEntryId!.Value).ToHashSet();
        return new EntryList(from, to, ToRows(uow, entries, cancelled), TotalsOf(entries, cancelled));
    });

    private static IQueryable<AccountEntry> WithNames(IUnitOfWork uow) => Entries(uow).Include(e => e.Customer).Include(e => e.Veterinarian);

    private static List<EntryRow> ToRows(IUnitOfWork uow, List<AccountEntry> entries, HashSet<Guid> cancelled)
    {
        var animals = AnimalsOf(uow, entries);
        return entries.Select(e => new EntryRow(e.Id, e.Date, e.Customer.DisplayName, e.Veterinarian?.FullName, e.Kind(), e.Description,
            e.Type == EntryType.Debt ? e.Amount : null, e.Type == EntryType.Payment ? e.Amount : null, e.DueDate, e.PaymentMethod, e.ReceiptNo,
            e.SourceId is { } source ? animals.GetValueOrDefault(source) : null, cancelled.Contains(e.Id))).ToList();
    }

    /// <summary>Borcu doğuran klinik kaydın hayvanı.</summary>
    private static Dictionary<Guid, string> AnimalsOf(IUnitOfWork uow, List<AccountEntry> entries)
    {
        List<Guid> Ids(string type) => entries.Where(e => e.SourceType == type).Select(e => e.SourceId).OfType<Guid>().Distinct().ToList();
        var (examinations, preventives, surgeries, stays, treatments) = (Ids(SourceTypes.Examination), Ids(SourceTypes.Preventive), Ids(SourceTypes.Surgery),
            Ids(SourceTypes.Hospitalization), Ids(SourceTypes.Treatment));
        var animals = new List<KeyValuePair<Guid, RegisteredAnimal>>();
        if (examinations.Count > 0)
            animals.AddRange(uow.Query<Examination>().Where(x => examinations.Contains(x.Id)).Select(x => KeyValuePair.Create(x.Id, x.Animal)));
        if (preventives.Count > 0)
            animals.AddRange(uow.QueryAll<PreventiveApplication>().Where(x => preventives.Contains(x.Id)).Select(x => KeyValuePair.Create(x.Id, x.Animal)));
        if (surgeries.Count > 0)
            animals.AddRange(uow.Query<Surgery>().Where(x => surgeries.Contains(x.Id)).Select(x => KeyValuePair.Create(x.Id, (RegisteredAnimal)x.Animal)));
        if (stays.Count > 0)
            animals.AddRange(uow.Query<Hospitalization>().Where(x => stays.Contains(x.Id)).Select(x => KeyValuePair.Create(x.Id, (RegisteredAnimal)x.Animal)));
        if (treatments.Count > 0)
            animals.AddRange(uow.Query<Treatment>().Where(x => treatments.Contains(x.Id)).Select(x => KeyValuePair.Create(x.Id, x.Animal)));
        return animals.ToDictionary(a => a.Key, a => a.Value.Identity);
    }

    // --- Borç, tahsilat, iptal ---

    public Result<Guid> AddDebt(DebtForm form) => Write(Permission.EditRecords, uow =>
    {
        var validator = new Validator()
            .Check(form.Amount is > 0 and <= MaxAmount, nameof(form.Amount), "Borç tutarı sıfırdan büyük olmalıdır.")
            .Required(form.Description, nameof(form.Description), "Açıklama", 300)
            .Check(uow.Find<Customer>(form.CustomerId) is { IsDeleted: false }, nameof(form.CustomerId), "Müşteri bulunamadı ya da pasif.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var debt = new AccountEntry
        {
            CustomerId = form.CustomerId, Date = Now, Type = EntryType.Debt, Amount = Math.Round(form.Amount, 2), Description = form.Description.Trim(),
            DueDate = form.DueDate, SourceType = Clean(form.SourceType), VeterinarianId = User.CurrentUser?.VeterinarianId
        };
        uow.Add(debt);
        return Result<Guid>.Ok(debt.Id, $"{debt.Amount.ToMoney()} borç yazıldı.");
    });

    public Result<Guid> TakePayment(PaymentForm form) => Write(Permission.EditRecords, uow =>
    {
        var isCheque = form.Method is PaymentMethod.Cheque or PaymentMethod.PromissoryNote;
        var name = form.Method.Text();
        var validator = new Validator()
            .Check(form.Amount is > 0 and <= MaxAmount, nameof(form.Amount), "Tahsilat tutarı sıfırdan büyük olmalıdır.")
            .MaxLength(form.Description, nameof(form.Description), "Açıklama", 300)
            // Pasifleştirilen müşterinin kalan borcu da tahsil edilebilir.
            .Check(uow.Find<Customer>(form.CustomerId) is not null, nameof(form.CustomerId), "Müşteri bulunamadı.");
        if (isCheque)
        {
            validator.Check(form.ChequeDueDate >= Today, nameof(form.ChequeDueDate), $"{name} vadesi girilmeli ve bugünden önce olmamalıdır.")
                .Required(form.BankOrDebtor, nameof(form.BankOrDebtor), form.Method == PaymentMethod.Cheque ? "Banka / şube" : "Borçlu", 150)
                .Required(form.SerialNo, nameof(form.SerialNo), "Seri no", 50);
        }

        if (!validator.IsValid) return validator.Fail<Guid>();

        var receiptNo = (uow.Query<AccountEntry>().Max(e => e.ReceiptNo) ?? 0) + 1;
        var payment = new AccountEntry
        {
            CustomerId = form.CustomerId, Date = Now, Type = EntryType.Payment, Amount = Math.Round(form.Amount, 2), PaymentMethod = form.Method,
            Description = Clean(form.Description) ?? "Tahsilat", ReceiptNo = receiptNo, CollectedByUserId = CurrentUserId
        };
        Allocate(uow, payment);
        uow.Add(payment);
        if (isCheque)
        {
            uow.Add(new ChequeNote
            {
                PaymentEntryId = payment.Id, CustomerId = payment.CustomerId, Type = form.Method, Amount = payment.Amount,
                DueDate = form.ChequeDueDate!.Value, BankOrDebtor = form.BankOrDebtor!.Trim(), SerialNo = form.SerialNo!.Trim()
            });
        }

        return Result<Guid>.Ok(payment.Id, $"{payment.Amount.ToMoney()} tahsil edildi, makbuz no {receiptNo:D6}.");
    });

    /// <summary>
    /// Ödemenin hangi borçları kapattığını makbuz için saklar. İptal edilmiş borçlar ve ödemeler sayılmaz; böylece
    /// karşılıksız çekle geri açılan borç sonraki ödemeyle yeniden kapanabilir.
    /// </summary>
    private static void Allocate(IUnitOfWork uow, AccountEntry payment)
    {
        var entries = Entries(uow).Where(e => e.CustomerId == payment.CustomerId).ToList();
        var valid = entries.Valid();
        var validIds = valid.Select(e => e.Id).ToHashSet();
        var paid = uow.Query<PaymentAllocation>().Where(a => a.DebtEntry.CustomerId == payment.CustomerId).ToList()
            .Where(a => validIds.Contains(a.PaymentEntryId)).GroupBy(a => a.DebtEntryId).ToDictionary(g => g.Key, g => g.Sum(a => a.Amount));

        var left = payment.Amount;
        foreach (var debt in valid.Where(e => e.Type == EntryType.Debt).OrderBy(AccountRules.Due).ThenBy(e => e.Date))
        {
            var part = Math.Min(left, debt.Amount - paid.GetValueOrDefault(debt.Id));
            if (part <= 0) continue;
            uow.Add(new PaymentAllocation { PaymentEntryId = payment.Id, DebtEntryId = debt.Id, Amount = part });
            left -= part;
        }
    }

    public Result Cancel(Guid entryId, string? reason) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<AccountEntry>(entryId) is not { } entry) return Result.Fail(NotFound);
        if (entry.Type == EntryType.Reversal || uow.Query<AccountEntry>().Any(e => e.ReversedEntryId == entryId))
            return Result.Fail("Bu hareket zaten iptal edilmiş.");
        if (entry.PaymentMethod is PaymentMethod.Cheque or PaymentMethod.PromissoryNote)
            return Result.Fail("Çek ve senet tahsilatı, \"Çek ve senetler\" listesinden karşılıksız işaretlenerek geri alınır.");

        uow.Add(entry.Reverse(Now, Clean(reason)));
        if (entry.Kind() == AccountEntryKind.ProductSale)
            new StockLedger(uow, Now, CurrentUserId).Return(SourceTypes.ProductSale, entry.Id, "Satış iptal edildi");
        return Result.Ok($"{entry.Amount.ToMoney()} tutarındaki hareket ters kayıtla iptal edildi.");
    });

    // --- Makbuz ---

    public Result<Receipt> GetReceipt(Guid paymentId) => Read(uow =>
    {
        var payment = WithNames(uow).Include(e => e.CollectedByUser!.Veterinarian).FirstOrDefault(e => e.Id == paymentId);
        if (payment is not { Type: EntryType.Payment, ReceiptNo: { } no }) return Result<Receipt>.Fail("Makbuz yalnız tahsilat için görüntülenir.");
        var entries = Entries(uow).Where(e => e.CustomerId == payment.CustomerId).ToList();
        var paid = uow.Query<PaymentAllocation>().AsNoTracking().Include(a => a.DebtEntry).Where(a => a.PaymentEntryId == paymentId).ToList()
            .OrderBy(a => a.DebtEntry.Due()).ThenBy(a => a.DebtEntry.Date)
            .Select(a => new ReceiptLine(a.DebtEntry.Day(), a.DebtEntry.Description, a.DebtEntry.Amount, a.Amount)).ToList();
        var cheque = uow.Query<ChequeNote>().FirstOrDefault(c => c.PaymentEntryId == paymentId);
        return new Receipt(no, payment.Date, payment.Customer.DisplayName, payment.Amount, AmountInWords.Write(payment.Amount), payment.PaymentMethod ?? PaymentMethod.Cash,
            cheque is null ? null : $"Vade {cheque.DueDate.ToText()} · {cheque.BankOrDebtor} · Seri {cheque.SerialNo}", paid, entries.Balance(),
            payment.CollectedByUser?.Veterinarian?.FullName ?? payment.CollectedByUser?.UserName ?? "", payment.Description, entries.CancelledIds().Contains(paymentId));
    });
}
