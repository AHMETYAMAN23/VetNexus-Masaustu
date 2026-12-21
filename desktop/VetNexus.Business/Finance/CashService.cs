namespace VetNexus.Business.Finance;

public sealed record ExpenseForm(ExpenseCategory Category, decimal Amount, DateOnly Date, string Description, string? DocumentNo, PaymentMethod Method);

public sealed record ExpenseRow(Guid Id, DateOnly Date, ExpenseCategory Category, string Description, string? DocumentNo, PaymentMethod Method, decimal Amount);

public sealed record PaymentMethodTotal(PaymentMethod Method, int Count, decimal Amount);
public sealed record VeterinarianRevenue(string Veterinarian, int Count, decimal Amount);

/// <summary>
/// Gün sonu nakit kasası: kapanış = açılış + giriş − çıkış. Nakit tahsilatın iptali ve nakit gider çıkıştır;
/// kart, havale, çek ve senet kasaya girmez, yalnız bilgi olarak listelenir.
/// </summary>
public sealed record CashReport(
    DateOnly Day, decimal Opening, decimal CashIn, decimal CashOut, decimal CancelledCash, IReadOnlyList<PaymentMethodTotal> Payments,
    IReadOnlyList<ExpenseRow> Expenses, IReadOnlyList<EntryRow> Entries, IReadOnlyList<VeterinarianRevenue> Revenues)
{
    public decimal Closing => Opening + CashIn - CashOut;
}

public interface ICashService
{
    IReadOnlyList<ExpenseRow> Expenses(DateOnly from, DateOnly to);
    Result<Guid> AddExpense(ExpenseForm form);
    Result CancelExpense(Guid id);
    CashReport Report(DateOnly day);
}

internal sealed class CashService(ServiceContext context, IAccountService accounts) : ServiceBase(context), ICashService
{
    public static readonly PaymentMethod[] ExpenseMethods = [PaymentMethod.Cash, PaymentMethod.Card, PaymentMethod.Transfer];

    public IReadOnlyList<ExpenseRow> Expenses(DateOnly from, DateOnly to) => Read(uow =>
        uow.Query<Expense>().Where(e => !e.IsDeleted && e.Date >= from && e.Date <= to).OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedAt)
            .Select(e => new ExpenseRow(e.Id, e.Date, e.Category, e.Description, e.DocumentNo, e.PaymentMethod, e.Amount)).ToList());

    public Result<Guid> AddExpense(ExpenseForm form) => Write(Permission.EditRecords, uow =>
    {
        var validator = new Validator()
            .Check(form.Amount is > 0 and <= 100_000_000, nameof(form.Amount), "Gider tutarı sıfırdan büyük olmalıdır.")
            .Check(form.Date <= Today, nameof(form.Date), "Gider tarihi bugünden sonra olamaz.")
            .Required(form.Description, nameof(form.Description), "Açıklama", 300)
            .MaxLength(form.DocumentNo, nameof(form.DocumentNo), "Belge no", 50)
            .Check(ExpenseMethods.Contains(form.Method), nameof(form.Method), "Gider nakit, kart ya da havale ile ödenir.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var expense = new Expense
        {
            Category = form.Category, Amount = Math.Round(form.Amount, 2), Date = form.Date, Description = form.Description.Trim(),
            DocumentNo = Clean(form.DocumentNo), PaymentMethod = form.Method
        };
        uow.Add(expense);
        return Result<Guid>.Ok(expense.Id, $"{expense.Amount.ToMoney()} gider kaydedildi.");
    });

    public Result CancelExpense(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Expense>(id) is not { IsDeleted: false } expense) return Result.Fail(NotFound);
        expense.IsDeleted = true;
        return Result.Ok($"{expense.Description} gideri iptal edildi.");
    });

    public CashReport Report(DateOnly day)
    {
        var entries = accounts.Entries(new EntryFilter(Period.Custom, day, day)).Value.Rows;
        return Read(uow =>
        {
            var end = day.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var payments = uow.Query<AccountEntry>().Where(e => e.Type == EntryType.Payment && e.Date < end)
                .Select(e => new { e.Date, e.Amount, e.PaymentMethod }).ToList();
            var cancelled = uow.Query<AccountEntry>()
                .Where(e => e.Date < end && e.ReversedEntry!.Type == EntryType.Payment && e.ReversedEntry.PaymentMethod == PaymentMethod.Cash)
                .Select(e => new { e.Date, e.Amount }).ToList();
            var expenses = Expenses(DateOnly.MinValue, day);

            var cash = payments.Where(p => p.PaymentMethod == PaymentMethod.Cash).Select(p => (Day: DateOnly.FromDateTime(p.Date), p.Amount))
                .Concat(cancelled.Select(c => (Day: DateOnly.FromDateTime(c.Date), Amount: -c.Amount)))
                .Concat(expenses.Where(e => e.Method == PaymentMethod.Cash).Select(e => (Day: e.Date, Amount: -e.Amount))).ToList();
            var today = cash.Where(c => c.Day == day).Select(c => c.Amount).ToList();
            return new CashReport(day, cash.Where(c => c.Day < day).Sum(c => c.Amount), today.Where(a => a > 0).Sum(), -today.Where(a => a < 0).Sum(),
                cancelled.Where(c => DateOnly.FromDateTime(c.Date) == day).Sum(c => c.Amount),
                Enum.GetValues<PaymentMethod>().Select(m =>
                {
                    var amounts = payments.Where(p => p.PaymentMethod == m && DateOnly.FromDateTime(p.Date) == day).Select(p => p.Amount).ToList();
                    return new PaymentMethodTotal(m, amounts.Count, amounts.Sum());
                }).ToList(),
                expenses.Where(e => e.Date == day).ToList(), entries,
                entries.Where(e => e is { Debt: not null, IsCancelled: false }).GroupBy(e => e.Veterinarian ?? "Veteriner atanmamış")
                    .Select(g => new VeterinarianRevenue(g.Key, g.Count(), g.Sum(e => e.Debt!.Value))).OrderByDescending(r => r.Amount).ToList());
        });
    }
}
