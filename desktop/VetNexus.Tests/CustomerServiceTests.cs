using VetNexus.Business.People;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class CustomerServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static long _number = 10000000000;
    private ICustomerService Service => Get<ICustomerService>();

    internal static CustomerForm Person() => new()
    {
        FirstName = "İclal", LastName = "Deneme", NationalId = (++_number).ToString(), Phone = "0532 000 00 02"
    };

    private static CustomerForm Company() => new()
    {
        IsCompany = true, Title = "Deneme Tarım Ltd.", TaxNo = (++_number / 10).ToString(), Phone = "04240000001", ContactPerson = "Ali Veli"
    };

    private CustomerRow Row(Guid id) => Service.List(includeInactive: true).Single(c => c.Id == id);

    [Fact]
    public void Person_can_be_added_edited_deactivated_and_activated()
    {
        var id = Ok(Service.Save(Person()));
        Assert.Equal("İclal Deneme", Row(id).DisplayName);
        Assert.Equal("Şahıs", Row(id).Type);
        Assert.Contains(Service.List("iclal"), c => c.Id == id);
        Assert.Contains(Service.Lookup(), c => c.Id == id);

        Ok(Service.Save(Ok(Service.GetForm(id)) with { LastName = "Değişti", DefaultDueDays = 45 }));
        Assert.Equal("İclal Değişti", Row(id).DisplayName);
        Assert.Equal(45, Ok(Service.GetForm(id)).DefaultDueDays);

        Ok(Service.Deactivate(id));
        Assert.DoesNotContain(Service.List(), c => c.Id == id);
        Ok(Service.Activate(id));
        Assert.Contains(Service.List(), c => c.Id == id);
    }

    [Fact]
    public void Company_uses_title_and_tax_number()
    {
        // Vergi no üretimi on kayıtta bir değişir; her test kendi numarasını alsın.
        _number += 10;
        var form = Company();
        var id = Ok(Service.Save(form));
        Assert.Equal("Deneme Tarım Ltd.", Row(id).DisplayName);
        Assert.Equal(form.TaxNo, Row(id).IdentityNo);
        Assert.Contains(Service.List(isCompany: true), c => c.Id == id);
        Assert.DoesNotContain(Service.List(isCompany: false), c => c.Id == id);
        Fails(Service.Save(Ok(Service.GetForm(id)) with { IsCompany = false, FirstName = "A", LastName = "B", NationalId = "99999999999" }), "türü değiştirilemez");
    }

    [Fact]
    public void Invalid_forms_report_fields_of_their_own_type()
    {
        var person = Service.Save(new CustomerForm { NationalId = "123", Phone = "1", Email = "x", DefaultDueDays = 400 });
        Assert.Equal(["DefaultDueDays", "Email", "FirstName", "LastName", "NationalId", "Phone"], person.FieldErrors.Keys.Order());
        var company = Service.Save(new CustomerForm { IsCompany = true, TaxNo = "12", Phone = "05320000000" });
        Assert.Equal(["TaxNo", "Title"], company.FieldErrors.Keys.Order());
    }

    [Fact]
    public void National_id_is_unique_even_against_inactive_customers()
    {
        var form = Person();
        Ok(Service.Deactivate(Ok(Service.Save(form))));
        Fails(Service.Save(form), "kayıtlı başka bir müşteri var");
    }

    [Fact]
    public void Consent_date_is_set_when_a_channel_opens_and_cleared_when_all_close()
    {
        var id = Ok(Service.Save(Person() with { AllowsSms = true }));
        Assert.NotNull(Row(id).ConsentGivenAt);
        Assert.StartsWith("SMS (", Row(id).Consent);
        Ok(Service.Save(Ok(Service.GetForm(id)) with { AllowsSms = false }));
        Assert.Null(Row(id).ConsentGivenAt);
        Assert.Equal("Onay yok", Row(id).Consent);
    }

    [Fact]
    public void Customer_with_active_animal_or_farm_cannot_be_deactivated()
    {
        var petOwner = Db(uow => uow.Repository<Pet>().Query().First().OwnerCustomerId!.Value);
        Fails(Service.Deactivate(petOwner), "kayıtlı hayvanı var");
        var farmOwner = Db(uow => uow.Repository<Farm>().Query().Select(f => f.CustomerId)
            .First(id => !uow.Repository<RegisteredAnimal>().Query().Any(a => a.OwnerCustomerId == id)));
        Fails(Service.Deactivate(farmOwner), "aktif işletmesi var");
    }

    [Fact]
    public void Veterinarian_can_read_but_not_change_customers()
    {
        var id = Ok(Service.Save(Person()));
        LoginAs(Role.Veterinarian);
        Assert.Contains(Service.List(), c => c.Id == id);
        Fails(Service.Save(Person()), "yetkiniz yok");
        Fails(Service.Deactivate(id), "yetkiniz yok");
        LoginAs(Role.Secretary);
        Ok(Service.Save(Person()));
    }
}
