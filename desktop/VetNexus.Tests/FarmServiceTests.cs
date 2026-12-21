using VetNexus.Business.People;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class FarmServiceTests(TestDatabase database) : ServiceTest(database)
{
    private IFarmService Service => Get<IFarmService>();
    private Guid NewCustomer() => Ok(Get<ICustomerService>().Save(CustomerServiceTests.Person()));
    private static FarmForm Form(Guid customerId) => new() { CustomerId = customerId, Name = "Deneme Çiftliği", District = "Palu", Village = "Örnek" };

    [Fact]
    public void Add_list_edit_deactivate_activate()
    {
        var customer = NewCustomer();
        var id = Ok(Service.Save(Form(customer)));
        var row = Assert.Single(Service.List(customerId: customer));
        Assert.Equal(("Deneme Çiftliği", "Elazığ", "İclal Deneme", 0), (row.Name, row.Province, row.CustomerName, row.AnimalCount));
        Assert.Contains(Service.List("PALU"), f => f.Id == id);

        var vet = Get<IVeterinarianService>().Lookup()[0];
        Ok(Service.Save(Ok(Service.GetForm(id)) with { Name = "Yeni Ad", Latitude = 38.69, Longitude = 39.93, ResponsibleVeterinarianId = vet.Id }));
        row = Assert.Single(Service.List(customerId: customer));
        Assert.Equal(("Yeni Ad", "38.69000, 39.93000", vet.Text), (row.Name, row.Location, row.ResponsibleVeterinarian));

        Ok(Service.Deactivate(id));
        Assert.Empty(Service.List(customerId: customer));
        Ok(Service.Activate(id));
        Assert.Single(Service.List(customerId: customer));
    }

    [Theory]
    [InlineData(28.9, 41.0, "Latitude")]
    [InlineData(38.6, null, "Longitude")]
    [InlineData(48.0, 39.2, "Latitude")]
    public void Location_must_be_inside_turkey(double? latitude, double? longitude, string expected)
    {
        var result = Service.Save(Form(NewCustomer()) with { Latitude = latitude, Longitude = longitude });
        Assert.False(result.IsSuccess);
        Assert.Equal([expected], result.FieldErrors.Keys);
    }

    [Fact]
    public void Required_fields_and_passive_customer_are_checked()
    {
        var result = Service.Save(new FarmForm { Province = "" });
        Assert.Equal(["CustomerId", "District", "Name", "Province"], result.FieldErrors.Keys.Order());

        var customer = NewCustomer();
        var farm = Ok(Service.Save(Form(customer)));
        Ok(Service.Deactivate(farm));
        Ok(Get<ICustomerService>().Deactivate(customer));
        Fails(Service.Save(Form(customer)), "Pasif müşteriye işletme eklenemez");
        Fails(Service.Activate(farm), "Müşterisi pasif");
    }

    [Fact]
    public void District_catalog_ignores_turkish_letter_case()
    {
        Assert.Equal("Ağın", DistrictCatalog.Find("AĞIN")?.Name);
        Assert.Null(DistrictCatalog.Find("Çankaya"));
    }
}
