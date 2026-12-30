using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.Business.Finance;
using VetNexus.Business.Identity;
using VetNexus.Business.Producer;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

/// <summary>Üretici hesabı yalnız kendi müşteri kaydına bağlı verileri görür ve yalnız randevu talebi gönderebilir.</summary>
public class ProducerServiceTests(TestDatabase database) : ServiceTest(database)
{
    private IProducerService Service => Get<IProducerService>();

    private SessionUser LoginAsProducer() => Ok(Get<IAuthService>().Login("uretici", TestDatabase.DemoPassword));

    private Guid ProducerCustomer() => Db(uow => uow.Query<User>().Where(u => u.UserName == "uretici").Select(u => u.CustomerId!.Value).First());

    /// <summary>Müşterinin (ya da başka bir müşterinin) aktif hayvanı; yönetici oturumunda çağrılır.</summary>
    private Guid AnimalOf(Guid customer, bool own)
    {
        var mine = Get<IAnimalService>().List(new AnimalFilter { CustomerId = customer }).Select(a => a.Id).ToHashSet();
        return Get<IAnimalService>().List(new AnimalFilter()).First(a => mine.Contains(a.Id) == own).Id;
    }

    /// <summary>İki hafta sonraki ilk hafta içi günün verilen saati; örnek randevularla çakışmaz.</summary>
    private static DateTime FreeWeekday(int hour, int extraDays = 0)
    {
        var day = DateTime.Today.AddDays(14 + extraDays);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day = day.AddDays(1);
        return day.AddHours(hour);
    }

    [Fact]
    public void Producer_session_carries_the_linked_customer()
    {
        var user = LoginAsProducer();
        Assert.Equal(Role.Farmer, user.Role);
        Assert.Equal(ProducerCustomer(), user.CustomerId);
        Assert.Equal("Yılmaz Tarım A.Ş.", user.DisplayName);
    }

    [Fact]
    public void Producer_account_without_customer_cannot_log_in()
    {
        var name = "uretici-" + Guid.NewGuid().ToString("N")[..8];
        Db(uow =>
        {
            uow.Add(new User { UserName = name, PasswordHash = BCrypt.Net.BCrypt.HashPassword(TestDatabase.DemoPassword), Role = Role.Farmer });
            uow.SaveChanges();
            return 0;
        });
        Fails(Get<IAuthService>().Login(name, TestDatabase.DemoPassword), "müşteriye bağlı değil");
    }

    [Fact]
    public void Producer_sees_only_own_animals_and_their_history()
    {
        var customer = ProducerCustomer();
        var expected = Get<IAnimalService>().List(new AnimalFilter { CustomerId = customer }).Select(a => a.Id).Order().ToList();
        var (mine, other) = (AnimalOf(customer, own: true), AnimalOf(customer, own: false));
        LoginAsProducer();

        var animals = Service.Animals();
        Assert.NotEmpty(animals);
        Assert.Equal(expected, animals.Select(a => a.Id).Order().ToList());
        Ok(Service.AnimalHistory(mine));
        Fails(Service.AnimalHistory(other), "bulunamadı");
    }

    [Fact]
    public void Producer_cannot_read_clinic_services_directly()
    {
        LoginAsProducer();
        Assert.Throws<UnauthorizedAccessException>(() => Get<IAnimalService>().List(new AnimalFilter()));
        Assert.Throws<UnauthorizedAccessException>(() => Get<IAccountService>().Customers());
        Assert.Throws<UnauthorizedAccessException>(() => Get<IAppointmentService>().Week(Today));
    }

    [Fact]
    public void Producer_overview_schedule_and_account_cover_only_own_records()
    {
        var customer = ProducerCustomer();
        var balance = Ok(Get<IAccountService>().GetAccount(customer)).Balance;
        var own = Get<IAnimalService>().List(new AnimalFilter { CustomerId = customer }).Select(a => a.Id).ToHashSet();
        var farms = Db(uow => uow.Query<Farm>().Count(f => f.CustomerId == customer));
        LoginAsProducer();

        var overview = Service.Overview();
        Assert.Equal("Yılmaz Tarım A.Ş.", overview.Customer);
        Assert.Equal(farms, overview.Farms.Count);
        Assert.Equal(own.Count, overview.AnimalCount);
        Assert.Equal(balance, overview.Balance);
        Assert.Equal(balance, Ok(Service.Account()).Balance);
        Assert.All(Service.CareSchedule(), r => Assert.Contains(r.AnimalId, own));
        Assert.All(Service.Withdrawals(), r => Assert.Contains(r.AnimalId, own));
    }

    [Fact]
    public void Other_roles_get_nothing_from_the_producer_service()
    {
        LoginAs(Role.Administrator);
        Assert.Empty(Service.Overview().Farms);
        Assert.Empty(Service.Animals());
        Assert.False(Service.Account().IsSuccess);
        Fails(Service.RequestAppointment(new AppointmentRequest { StartsAt = FreeWeekday(10), Complaint = "Kontrol" }), "yetkiniz yok");
    }

    [Fact]
    public void Producer_has_no_write_permission_except_appointment_requests()
    {
        foreach (var permission in Enum.GetValues<Permission>())
            Assert.Equal(permission is Permission.ViewOwnFarm or Permission.RequestAppointment, Role.Farmer.Has(permission));
    }

    [Fact]
    public void Request_is_assigned_a_vet_and_waits_for_clinic_confirmation()
    {
        var customer = ProducerCustomer();
        var animal = AnimalOf(customer, own: true);
        var startsAt = FreeWeekday(15);
        LoginAsProducer();

        var id = Ok(Service.RequestAppointment(new AppointmentRequest { AnimalId = animal, StartsAt = startsAt, Complaint = "Topallık" }));
        var request = Service.Appointments().Single(a => a.Id == id);
        Assert.Equal(AppointmentStatus.Requested, request.Status);
        Assert.False(string.IsNullOrEmpty(request.Veterinarian));
        Fails(Get<IAppointmentService>().Confirm(id), "yetkiniz yok");

        LoginAs(Role.Secretary);
        Ok(Get<IAppointmentService>().Confirm(id));
        Assert.Equal(AppointmentStatus.Planned, Db(uow => uow.Find<Appointment>(id)!.Status));

        LoginAsProducer();
        Fails(Service.WithdrawRequest(id), "Yalnız onay bekleyen");
    }

    [Fact]
    public void Producer_can_withdraw_own_pending_request()
    {
        LoginAsProducer();
        var id = Ok(Service.RequestAppointment(new AppointmentRequest { StartsAt = FreeWeekday(11, 1), Complaint = "Sürü kontrolü", IsFieldVisit = true }));
        Ok(Service.WithdrawRequest(id));
        Assert.Equal(AppointmentStatus.Cancelled, Service.Appointments().Single(a => a.Id == id).Status);
    }

    [Fact]
    public void Request_is_refused_for_another_customers_animal_or_a_past_time()
    {
        var other = AnimalOf(ProducerCustomer(), own: false);
        LoginAsProducer();
        Fails(Service.RequestAppointment(new AppointmentRequest { AnimalId = other, StartsAt = FreeWeekday(10), Complaint = "x" }),
            "Hayvan bulunamadı");
        Fails(Service.RequestAppointment(new AppointmentRequest { StartsAt = DateTime.Now.AddHours(-2), Complaint = "x" }), "geçmiş");
    }

    [Fact]
    public void Request_outside_working_hours_suggests_free_times()
    {
        LoginAsProducer();
        var sunday = DateTime.Today.AddDays(14);
        while (sunday.DayOfWeek != DayOfWeek.Sunday) sunday = sunday.AddDays(1);
        Fails(Service.RequestAppointment(new AppointmentRequest { StartsAt = sunday.AddHours(10), Complaint = "Kontrol" }), "En yakın boş saatler");
    }
}
