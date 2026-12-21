using System.Text.RegularExpressions;

namespace VetNexus.Business.People;

public interface ICustomerService
{
    IReadOnlyList<CustomerRow> List(string? search = null, bool? isCompany = null, bool includeInactive = false);

    /// <summary>Seçim listeleri için aktif müşteriler.</summary>
    IReadOnlyList<LookupItem> Lookup();

    Result<CustomerForm> GetForm(Guid id);
    Result<Guid> Save(CustomerForm form);

    /// <summary>Aktif hayvanı ya da işletmesi olan müşteri pasifleştirilemez.</summary>
    Result Deactivate(Guid id);
    Result Activate(Guid id);
}

internal sealed partial class CustomerService(ServiceContext context) : ServiceBase(context), ICustomerService
{
    public IReadOnlyList<CustomerRow> List(string? search, bool? isCompany, bool includeInactive) => Read(uow =>
    {
        var query = includeInactive ? uow.QueryAll<Customer>() : uow.Query<Customer>();
        if (isCompany is { } company) query = query.Where(c => c is CompanyCustomer == company);
        var animals = uow.Query<RegisteredAnimal>();
        return query.OrderBy(c => c.IsDeleted).ThenBy(c => c.DisplayName)
            .Select(c => new CustomerRow(c.Id, c.DisplayName, c is CompanyCustomer, c.IdentityNo, c.Phone, c.Email, c.Address,
                c.Farms.Count(f => !f.IsDeleted), animals.Count(a => a.OwnerCustomerId == c.Id || a.Farm!.CustomerId == c.Id),
                c.AllowsSms, c.AllowsWhatsApp, c.ConsentGivenAt, !c.IsDeleted))
            .ToList()
            .Where(r => r.DisplayName.Matches(search) || r.IdentityNo.Matches(search) || r.Phone.Matches(search?.Replace(" ", "")))
            .ToList();
    });

    public IReadOnlyList<LookupItem> Lookup() => Read(uow =>
        uow.Query<Customer>().OrderBy(c => c.DisplayName).Select(c => new LookupItem(c.Id, c.DisplayName)).ToList());

    public Result<CustomerForm> GetForm(Guid id) => Read(uow =>
    {
        if (uow.Find<Customer>(id) is not { IsDeleted: false } customer) return Result<CustomerForm>.Fail(NotFound);
        var form = new CustomerForm
        {
            Id = customer.Id, Phone = customer.Phone, Email = customer.Email, Address = customer.Address, DefaultDueDays = customer.DefaultDueDays,
            Note = customer.Note, AllowsSms = customer.AllowsSms, AllowsWhatsApp = customer.AllowsWhatsApp, RowVersion = customer.RowVersion
        };
        return customer switch
        {
            PersonCustomer p => form with { FirstName = p.FirstName, LastName = p.LastName, NationalId = p.NationalId },
            CompanyCustomer c => form with { IsCompany = true, Title = c.Title, TaxNo = c.TaxNo, TaxOffice = c.TaxOffice, ContactPerson = c.ContactPerson },
            _ => form
        };
    });

    public Result<Guid> Save(CustomerForm form)
    {
        var phone = form.Phone.Replace(" ", "");
        var identityNo = Clean(form.IsCompany ? form.TaxNo : form.NationalId) ?? "";
        var validator = Validate(form, phone, identityNo);

        return Write(Permission.EditCustomers, uow =>
        {
            if (!validator.IsValid) return validator.Fail<Guid>();
            if (uow.QueryAll<Customer>().Any(c => c.IdentityNo == identityNo && c.Id != form.Id))
            {
                return form.IsCompany
                    ? validator.Check(false, nameof(form.TaxNo), $"'{identityNo}' vergi numarası ile kayıtlı başka bir firma var.").Fail<Guid>()
                    : validator.Check(false, nameof(form.NationalId), $"'{identityNo}' TC kimlik numarası ile kayıtlı başka bir müşteri var.").Fail<Guid>();
            }

            Customer customer;
            if (form.Id is { } id)
            {
                if (uow.Find<Customer>(id) is not { IsDeleted: false } existing) return Result<Guid>.Fail(NotFound);
                if (existing is CompanyCustomer != form.IsCompany) return Result<Guid>.Fail("Şahıs/kurum türü değiştirilemez.");
                customer = existing;
                uow.ExpectVersion(customer, form.RowVersion);
            }
            else
            {
                customer = form.IsCompany ? new CompanyCustomer() : new PersonCustomer();
                uow.Add(customer);
            }

            Apply(customer, form, phone, identityNo);
            return Result<Guid>.Ok(customer.Id, form.Id is null ? "Müşteri eklendi." : "Müşteri güncellendi.");
        });
    }

    private static Validator Validate(CustomerForm form, string phone, string identityNo)
    {
        var validator = new Validator();
        if (form.IsCompany)
        {
            validator.Required(form.Title, nameof(form.Title), "Firma unvanı", 200)
                .Check(TaxNoPattern().IsMatch(identityNo), nameof(form.TaxNo), "Vergi numarası 10 haneli olmalıdır.")
                .MaxLength(form.TaxOffice, nameof(form.TaxOffice), "Vergi dairesi", 100)
                .MaxLength(form.ContactPerson, nameof(form.ContactPerson), "Yetkili kişi", 100);
        }
        else
        {
            validator.Required(form.FirstName, nameof(form.FirstName), "Ad", 100)
                .Required(form.LastName, nameof(form.LastName), "Soyad", 100)
                .Check(NationalIdPattern().IsMatch(identityNo), nameof(form.NationalId), "TC kimlik numarası 11 haneli olmalıdır.");
        }

        return validator.Phone(phone, nameof(form.Phone))
            .Email(form.Email, nameof(form.Email)).MaxLength(form.Email, nameof(form.Email), "E-posta", 100)
            .MaxLength(form.Address, nameof(form.Address), "Adres", 300)
            .MaxLength(form.Note, nameof(form.Note), "Not", 500)
            .Check(form.DefaultDueDays is >= 0 and <= 365, nameof(form.DefaultDueDays), "Vade 0–365 gün olmalıdır.");
    }

    private void Apply(Customer customer, CustomerForm form, string phone, string identityNo)
    {
        switch (customer)
        {
            case PersonCustomer person:
                person.FirstName = form.FirstName!.Trim();
                person.LastName = form.LastName!.Trim();
                person.NationalId = identityNo;
                break;
            case CompanyCustomer company:
                company.Title = form.Title!.Trim();
                company.TaxNo = identityNo;
                company.TaxOffice = Clean(form.TaxOffice);
                company.ContactPerson = Clean(form.ContactPerson);
                break;
        }

        customer.Phone = phone;
        customer.Email = Clean(form.Email);
        customer.Address = Clean(form.Address);
        customer.DefaultDueDays = form.DefaultDueDays;
        customer.Note = Clean(form.Note);
        customer.SetConsent(form.AllowsSms, form.AllowsWhatsApp, Now);
    }

    public Result Deactivate(Guid id) => Write(Permission.EditCustomers, uow =>
    {
        if (uow.Find<Customer>(id) is not { IsDeleted: false } customer) return Result.Fail(NotFound);
        if (uow.Query<RegisteredAnimal>().Any(a => a.OwnerCustomerId == id))
            return Result.Fail("Müşterinin kayıtlı hayvanı var; önce hayvanları kayıttan çıkarın.");
        if (uow.Query<Farm>().Any(f => f.CustomerId == id))
            return Result.Fail("Müşterinin aktif işletmesi var; önce işletmeleri pasifleştirin.");
        customer.IsDeleted = true;
        return Result.Ok("Müşteri pasifleştirildi.");
    });

    public Result Activate(Guid id) => Write(Permission.EditCustomers, uow =>
    {
        if (uow.Find<Customer>(id) is not { } customer) return Result.Fail(NotFound);
        customer.IsDeleted = false;
        return Result.Ok("Müşteri yeniden aktifleştirildi.");
    });

    [GeneratedRegex(@"^[0-9]{11}$")] private static partial Regex NationalIdPattern();
    [GeneratedRegex(@"^[0-9]{10}$")] private static partial Regex TaxNoPattern();
}
