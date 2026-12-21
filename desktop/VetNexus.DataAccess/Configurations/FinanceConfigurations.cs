using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class AccountEntryConfiguration() : EntityConfiguration<AccountEntry>("AccountEntries")
{
    protected override void Map(EntityTypeBuilder<AccountEntry> b)
    {
        b.Property(e => e.SourceType).HasMaxLength(30);
        b.Property(e => e.Description).HasMaxLength(500);
        b.HasIndex(e => new { e.CustomerId, e.Date });
        b.HasIndex(e => e.Date);
        b.HasIndex(e => new { e.SourceType, e.SourceId });
        b.HasIndex(e => e.ReceiptNo).IsUnique();
        // Bir hareket yalnız bir kez ters kayıtla iptal edilebilir.
        b.HasIndex(e => e.ReversedEntryId).IsUnique();
        b.HasOne(e => e.ReversedEntry).WithMany().HasForeignKey(e => e.ReversedEntryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentAllocationConfiguration() : EntityConfiguration<PaymentAllocation>("PaymentAllocations")
{
    protected override void Map(EntityTypeBuilder<PaymentAllocation> b) { }
}

public class ChequeNoteConfiguration() : EntityConfiguration<ChequeNote>("ChequeNotes")
{
    protected override void Map(EntityTypeBuilder<ChequeNote> b)
    {
        b.Property(e => e.BankOrDebtor).HasMaxLength(150);
        b.Property(e => e.SerialNo).HasMaxLength(50);
        b.HasIndex(e => e.PaymentEntryId).IsUnique();
        b.HasIndex(e => new { e.Status, e.DueDate });
        b.HasOne(e => e.PaymentEntry).WithMany().HasForeignKey(e => e.PaymentEntryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ExpenseConfiguration() : EntityConfiguration<Expense>("Expenses")
{
    protected override void Map(EntityTypeBuilder<Expense> b)
    {
        b.Property(e => e.Description).HasMaxLength(300);
        b.Property(e => e.DocumentNo).HasMaxLength(50);
        b.HasIndex(e => e.Date);
    }
}

public class ServicePriceConfiguration() : EntityConfiguration<ServicePrice>("ServicePrices")
{
    protected override void Map(EntityTypeBuilder<ServicePrice> b) => b.HasIndex(e => new { e.Service, e.AnimalGroup });
}
