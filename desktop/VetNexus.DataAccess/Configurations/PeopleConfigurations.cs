using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class UserConfiguration() : EntityConfiguration<User>("Users")
{
    protected override void Map(EntityTypeBuilder<User> b)
    {
        b.Property(e => e.UserName).HasMaxLength(50);
        b.Property(e => e.PasswordHash).HasMaxLength(100);
        b.HasIndex(e => e.UserName).IsUnique();
    }
}

public class VeterinarianConfiguration() : EntityConfiguration<Veterinarian>("Veterinarians")
{
    protected override void Map(EntityTypeBuilder<Veterinarian> b)
    {
        b.Property(e => e.FirstName).HasMaxLength(100);
        b.Property(e => e.LastName).HasMaxLength(100);
        b.Property(e => e.DiplomaNo).HasMaxLength(50);
        b.Property(e => e.Phone).HasMaxLength(20);
        b.Property(e => e.Email).HasMaxLength(100);
        b.Property(e => e.CalendarColor).HasMaxLength(10);
        b.Ignore(e => e.FullName);
        b.HasIndex(e => e.DiplomaNo).IsUnique();
        b.HasMany(e => e.WorkingHours).WithOne(e => e.Veterinarian).HasForeignKey(e => e.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Leaves).WithOne(e => e.Veterinarian).HasForeignKey(e => e.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class VeterinarianWorkingHourConfiguration() : EntityConfiguration<VeterinarianWorkingHour>("VeterinarianWorkingHours")
{
    protected override void Map(EntityTypeBuilder<VeterinarianWorkingHour> b) { }
}

public class VeterinarianLeaveConfiguration() : EntityConfiguration<VeterinarianLeave>("VeterinarianLeaves")
{
    protected override void Map(EntityTypeBuilder<VeterinarianLeave> b) { }
}

public class CustomerConfiguration() : EntityConfiguration<Customer>("Customers")
{
    protected override void Map(EntityTypeBuilder<Customer> b)
    {
        b.HasDiscriminator<string>("CustomerType")
            .HasValue<PersonCustomer>("Person").HasValue<CompanyCustomer>("Company");
        b.Property<string>("CustomerType").HasMaxLength(20);
        b.Property(e => e.DisplayName).UsePropertyAccessMode(PropertyAccessMode.Property);
        b.Property(e => e.IdentityNo).HasMaxLength(11).UsePropertyAccessMode(PropertyAccessMode.Property);
        b.Property(e => e.Phone).HasMaxLength(20);
        b.Property(e => e.Email).HasMaxLength(100);
        b.Property(e => e.Address).HasMaxLength(300);
        b.Property(e => e.Note).HasMaxLength(500);
        b.HasIndex(e => e.IdentityNo).IsUnique();
        b.HasIndex(e => e.DisplayName);
    }
}

public class PersonCustomerConfiguration : IEntityTypeConfiguration<PersonCustomer>
{
    public void Configure(EntityTypeBuilder<PersonCustomer> b)
    {
        b.Property(e => e.FirstName).HasMaxLength(100);
        b.Property(e => e.LastName).HasMaxLength(100);
        b.Property(e => e.NationalId).HasMaxLength(11);
    }
}

public class CompanyCustomerConfiguration : IEntityTypeConfiguration<CompanyCustomer>
{
    public void Configure(EntityTypeBuilder<CompanyCustomer> b)
    {
        b.Property(e => e.Title).HasMaxLength(200);
        b.Property(e => e.TaxNo).HasMaxLength(10);
        b.Property(e => e.TaxOffice).HasMaxLength(100);
        b.Property(e => e.ContactPerson).HasMaxLength(100);
    }
}

public class FarmConfiguration() : EntityConfiguration<Farm>("Farms")
{
    protected override void Map(EntityTypeBuilder<Farm> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.FarmNo).HasMaxLength(50);
        b.Property(e => e.Province).HasMaxLength(50);
        b.Property(e => e.District).HasMaxLength(50);
        b.Property(e => e.Village).HasMaxLength(100);
        b.HasOne(e => e.Customer).WithMany(e => e.Farms).HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
