using VetNexus.Business.Finance;
using VetNexus.Business.People;
using VetNexus.Business.Stock;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class AccountServiceTests(TestDatabase database) : ServiceTest(database)
{
    private IAccountService Accounts => Get<IAccountService>();
    private IChequeService Cheques => Get<IChequeService>();
    private ICashService Cash => Get<ICashService>();
    private IStockSaleService Sales => Get<IStockSaleService>();

    private Guid NewCustomer() => Ok(Get<ICustomerService>().Save(CustomerServiceTests.Person()));
    private Guid Debt(Guid customer, decimal amount, int dueIn = 30, string text = "Muayene") => Ok(Accounts.AddDebt(new DebtForm(customer, amount, text, Today.AddDays(dueIn))));
    private CustomerAccount Account(Guid customer) => Ok(Accounts.GetAccount(customer));

    [Fact]
    public void Payment_covers_the_oldest_due_debt_first()
    {
        var customer = NewCustomer();
        Debt(customer, 100, 30, "Yeni");
        Debt(customer, 200, -45, "Eski");
        var payment = Ok(Accounts.TakePayment(new PaymentForm(customer, 250, PaymentMethod.Cash)));

        var receipt = Ok(Accounts.GetReceipt(payment));
        Assert.Equal([("Eski", 200m), ("Yeni", 50m)], receipt.PaidDebts.Select(d => (d.Description, d.PaidAmount)));
        Assert.Equal((50m, "İki yüz elli Türk lirası", "Tahsilat"), (receipt.CurrentBalance, receipt.AmountInWords, receipt.Description));
        var account = Account(customer);
        Assert.Equal([50m, 0, 0, 0, 0], account.Aging.Select(b => b.Amount));
        Assert.Equal([100m, 300m, 50m], account.Statement.Select(l => l.Balance));
        Assert.Equal(receipt.No + 1, Ok(Accounts.GetReceipt(Ok(Accounts.TakePayment(new PaymentForm(customer, 10, PaymentMethod.Card))))).No);
    }

    [Fact]
    public void Aging_buckets_add_up_to_the_balance()
    {
        var customer = NewCustomer();
        foreach (var (amount, due) in new[] { (1m, 1), (2m, 0), (4m, -30), (8m, -31), (16m, -60), (32m, -61), (64m, -90), (128m, -91) }) Debt(customer, amount, due);
        var account = Account(customer);
        Assert.Equal([1m, 6m, 24m, 96m, 128m], account.Aging.Select(b => b.Amount));
        Assert.Equal(255, account.Balance);
        var row = Accounts.Customers(AccountListFilter.Overdue, account.Customer).Single(c => c.CustomerId == customer);
        Assert.Equal((255m, 252m, 0), (row.Balance, row.Overdue, row.OldestDebtDays));
    }

    [Fact]
    public void Cancelled_entry_leaves_the_balance_and_cannot_be_cancelled_twice()
    {
        var customer = NewCustomer();
        var debt = Debt(customer, 300);
        var payment = Ok(Accounts.TakePayment(new PaymentForm(customer, 100, PaymentMethod.Cash)));
        Ok(Accounts.Cancel(payment, "yanlış müşteri"));
        Assert.Equal(300, Account(customer).Balance);
        Assert.True(Ok(Accounts.GetReceipt(payment)).IsCancelled);
        Ok(Accounts.Cancel(debt));
        Fails(Accounts.Cancel(debt), "zaten iptal edilmiş");

        var account = Account(customer);
        Assert.Equal(0, account.Balance);
        Assert.Equal([300m, 200m, 300m, 0m], account.Statement.Select(l => l.Balance));
        Assert.All(account.Entries, e => Assert.True(e.IsCancelled));
        var list = Ok(Accounts.Entries(new EntryFilter(Period.Today, CustomerId: customer)));
        Assert.Equal((4, 0m, 0m), (list.Rows.Count, list.Totals.Debt, list.Totals.Payment));
        Assert.Single(Ok(Accounts.Entries(new EntryFilter(Period.Today, CustomerId: customer, Kind: AccountEntryKind.Payment))).Rows);
    }

    [Fact]
    public void Bounced_cheque_reopens_the_debt()
    {
        var customer = NewCustomer();
        Debt(customer, 500);
        Assert.Equal(["BankOrDebtor", "ChequeDueDate", "SerialNo"],
            Accounts.TakePayment(new PaymentForm(customer, 500, PaymentMethod.Cheque, ChequeDueDate: Today.AddDays(-1))).FieldErrors.Keys.Order());
        var serial = Guid.NewGuid().ToString("N");
        var payment = Ok(Accounts.TakePayment(new PaymentForm(customer, 500, PaymentMethod.Cheque, null, Today.AddDays(10), "Ziraat", serial)));
        Fails(Accounts.Cancel(payment), "Çek ve senet");
        Assert.Equal(0, Account(customer).Balance);

        var cheque = Cheques.List(ChequeStatus.InPortfolio).Single(c => c.SerialNo == serial);
        Assert.Equal("10 gün", cheque.Remaining);
        Ok(Cheques.MarkBounced(cheque.Id));
        Fails(Cheques.MarkCollected(cheque.Id), "Yalnız portföydeki");
        Assert.Equal(500, Account(customer).Balance);
        var second = Ok(Accounts.TakePayment(new PaymentForm(customer, 500, PaymentMethod.Transfer)));
        Assert.Equal(500, Assert.Single(Ok(Accounts.GetReceipt(second)).PaidDebts).PaidAmount);
    }

    [Fact]
    public void Sale_deducts_the_nearest_expiry_and_cancel_returns_it()
    {
        var customer = NewCustomer();
        var item = new StockItem { Name = "Test vitamini " + Guid.NewGuid().ToString("N"), Type = StockType.Medicine, Unit = StockUnit.Ml, SalePrice = 12.5m };
        StockBatch Batch(string lot, int expiresIn, decimal amount) => new() { StockItemId = item.Id, LotNo = lot, ExpiresOn = Today.AddDays(expiresIn), Amount = amount, ReceivedOn = Today };
        using (var uow = Get<IUnitOfWorkFactory>().Create())
        {
            uow.Add(item);
            foreach (var batch in new[] { Batch("UZAK", 200, 50), Batch("YAKIN", 20, 10), Batch("GEÇMİŞ", -1, 99) })
            {
                uow.Add(batch);
                uow.Add(new StockMovement { StockItemId = item.Id, StockBatchId = batch.Id, Type = StockMovementType.Entry, Amount = batch.Amount, Date = DateTime.Now });
            }

            uow.SaveChanges();
        }

        Dictionary<string, decimal> Amounts() => Db(uow => uow.Query<StockBatch>().Where(b => b.StockItemId == item.Id).ToDictionary(b => b.LotNo, b => b.Amount));
        Assert.Equal((60m, 12.5m), Sales.SellableItems().Where(i => i.Id == item.Id).Select(i => (i.Available, i.SalePrice)).Single());
        SaleForm form = new(customer, item.Id, 15, 12.5m, Today);
        Fails(Sales.Sell(form with { Quantity = 61 }), "stokta yetersiz: gereken 61 ml, mevcut 60 ml");
        Fails(Sales.Sell(form with { StockItemId = null }), "ürün seçilmelidir");

        var sale = Ok(Sales.Sell(form));
        Assert.Equal((0m, 45m, 99m), (Amounts()["YAKIN"], Amounts()["UZAK"], Amounts()["GEÇMİŞ"]));
        var entry = Assert.Single(Account(customer).Entries);
        Assert.Equal((187.5m, AccountEntryKind.ProductSale), (entry.Debt, entry.Kind));
        Ok(Accounts.Cancel(sale));
        Assert.Equal((10m, 50m), (Amounts()["YAKIN"], Amounts()["UZAK"]));
        Assert.Equal(0, Account(customer).Balance);
    }

    [Fact]
    public void Cash_report_carries_the_opening_and_counts_only_cash()
    {
        var customer = NewCustomer();
        var before = Cash.Report(Today);
        Ok(Accounts.TakePayment(new PaymentForm(customer, 400, PaymentMethod.Cash)));
        Ok(Accounts.TakePayment(new PaymentForm(customer, 999, PaymentMethod.Card)));
        var mistake = Ok(Accounts.TakePayment(new PaymentForm(customer, 70, PaymentMethod.Cash)));
        Ok(Accounts.Cancel(mistake));
        ExpenseForm expense = new(ExpenseCategory.Fuel, 150, Today, "Yakıt", null, PaymentMethod.Cash);
        var id = Ok(Cash.AddExpense(expense));
        Ok(Cash.AddExpense(expense with { Method = PaymentMethod.Card }));

        var after = Cash.Report(Today);
        Assert.Equal((470m, 220m), (after.CashIn - before.CashIn, after.CashOut - before.CashOut));
        Assert.Equal(before.Closing + 250, after.Closing);
        Assert.Equal(after.Closing, Cash.Report(Today.AddDays(1)).Opening);
        Ok(Cash.CancelExpense(id));
        Fails(Cash.CancelExpense(id), "bulunamadı");
        Assert.Equal(before.Closing + 400, Cash.Report(Today).Closing);
        Assert.Equal(["Amount", "Date", "Description", "Method"],
            Cash.AddExpense(new ExpenseForm(ExpenseCategory.Rent, 0, Today.AddDays(1), "", null, PaymentMethod.Cheque)).FieldErrors.Keys.Order());
    }

    [Fact]
    public void Summary_matches_the_lists()
    {
        var customer = NewCustomer();
        var before = Accounts.Summary();
        Debt(customer, 80, -3);
        Debt(customer, 20);
        var after = Accounts.Summary();
        Assert.Equal((100m, 80m, 100m), (after.OpenReceivables - before.OpenReceivables, after.Overdue - before.Overdue, after.Today.Debt - before.Today.Debt));
        Assert.Equal(after.OpenReceivables, Accounts.Customers(AccountListFilter.WithBalance).Sum(c => c.Balance));
        Assert.Equal(after.Overdue, Accounts.Customers(AccountListFilter.All).Sum(c => c.Overdue));
        Assert.Equal(after.Month.Debt, Ok(Accounts.Entries(new EntryFilter())).Totals.Debt);
        Fails(Accounts.Entries(new EntryFilter(Period.Custom, Today, Today.AddDays(-1))), "Bitiş tarihi");
        Fails(Accounts.AddDebt(new DebtForm(customer, 0, "", Today)), "sıfırdan büyük");
    }

    [Fact]
    public void Service_price_is_unique_per_service_and_group()
    {
        var prices = Get<IServicePriceService>();
        ServicePriceForm form = new() { Service = ServiceType.LabTest, AnimalGroup = AnimalGroup.Exotic, UnitPrice = 420 };
        var id = Ok(prices.Save(form));
        Fails(prices.Save(form), "zaten bir fiyat var");
        var opened = Ok(prices.GetForm(id));
        Ok(prices.Save(opened with { UnitPrice = 450 }));
        Fails(prices.Save(opened with { UnitPrice = 460 }), "başka bir kullanıcı tarafından değiştirildi");
        Assert.Equal(450, prices.List().Single(p => p.Id == id).UnitPrice);
        LoginAs(Role.Veterinarian);
        Fails(prices.Delete(id), "yetkiniz yok");
        LoginAs(Role.Administrator);
        Ok(prices.Delete(id));
        Ok(prices.Delete(Ok(prices.Save(form))));
    }

    [Theory]
    [InlineData(0, "Sıfır Türk lirası")]
    [InlineData(1000, "Bin Türk lirası")]
    [InlineData(1250.50, "Bin iki yüz elli Türk lirası elli kuruş")]
    [InlineData(2_001_105, "İki milyon bin yüz beş Türk lirası")]
    public void Amount_is_written_in_turkish(double amount, string expected) => Assert.Equal(expected, AmountInWords.Write((decimal)amount));
}
