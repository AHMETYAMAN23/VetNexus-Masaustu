using VetNexus.Business.People;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class VeterinarianServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static int _number;
    private IVeterinarianService Service => Get<IVeterinarianService>();

    private static VeterinarianForm NewForm() => new()
    {
        FirstName = " Işıl ", LastName = "Deneme", DiplomaNo = $"TEST-{++_number}", Phone = "0532 000 00 01",
        Specialties = AnimalGroup.Pet | AnimalGroup.Exotic
    };

    private VeterinarianRow Row(Guid id) => Service.List(includeInactive: true).Single(v => v.Id == id);

    [Fact]
    public void Add_list_edit_deactivate_activate()
    {
        var id = Ok(Service.Save(NewForm()));
        var row = Row(id);
        Assert.Equal("Işıl Deneme", row.FullName);
        Assert.Equal("05320000001", row.Phone);
        Assert.Equal(8, row.DailyWorkHours);

        var form = Ok(Service.GetForm(id));
        var result = Service.Save(form with { LastName = "Değişti", Email = "isil@ornek.com" });
        Ok(result);
        Assert.Equal("Veteriner güncellendi.", result.Message);
        Assert.Equal("Işıl Değişti", Row(id).FullName);

        Ok(Service.Deactivate(id));
        Assert.DoesNotContain(Service.List(), v => v.Id == id);
        Assert.DoesNotContain(Service.Lookup(), v => v.Id == id);
        Assert.False(Row(id).IsActive);
        Fails(Service.GetForm(id), "bulunamadı");

        Ok(Service.Activate(id));
        Assert.Contains(Service.List(), v => v.Id == id);
    }

    [Fact]
    public void Invalid_form_reports_every_field()
    {
        var result = Service.Save(new VeterinarianForm { Phone = "123", Email = "gecersiz", CalendarColor = "yeşil" });
        Assert.False(result.IsSuccess);
        Assert.Equal(["CalendarColor", "DiplomaNo", "Email", "FirstName", "LastName", "Phone", "Specialties"], result.FieldErrors.Keys.Order());
    }

    [Fact]
    public void Diploma_number_is_unique_even_against_inactive_veterinarians()
    {
        var form = NewForm();
        Ok(Service.Deactivate(Ok(Service.Save(form))));
        var result = Service.Save(form);
        Fails(result, "başka bir veterinerde kayıtlı");
        Assert.Contains("DiplomaNo", result.FieldErrors.Keys);
    }

    [Fact]
    public void Stale_edit_is_rejected()
    {
        var id = Ok(Service.Save(NewForm()));
        var stale = Ok(Service.GetForm(id));
        Ok(Service.Save(stale with { FirstName = "Birinci" }));
        Fails(Service.Save(stale with { FirstName = "İkinci" }), "başka bir kullanıcı tarafından değiştirildi");
        Assert.StartsWith("Birinci", Row(id).FullName);
    }

    [Fact]
    public void Veterinarian_with_upcoming_appointment_cannot_be_deactivated()
    {
        var id = Ok(Service.Save(NewForm()));
        using (var uow = Get<IUnitOfWorkFactory>().Create())
        {
            Appointment At(int days, AppointmentStatus status) => new()
            {
                VeterinarianId = id, CustomerId = uow.Query<Customer>().First().Id, Complaint = "Kontrol", Status = status,
                StartsAt = DateTime.Now.AddDays(days), EndsAt = DateTime.Now.AddDays(days).AddMinutes(30)
            };
            uow.Add(At(2, AppointmentStatus.Planned));
            uow.Add(At(3, AppointmentStatus.Cancelled));
            uow.Add(At(-2, AppointmentStatus.Planned));
            uow.SaveChanges();
        }

        Fails(Service.Deactivate(id), "için 1 ileri tarihli randevu var");
        Assert.True(Row(id).IsActive);
    }

    [Theory]
    [InlineData("ışıl", null, true)]
    [InlineData("IŞIL", null, true)]
    [InlineData("işil", null, false)]
    [InlineData(null, AnimalGroup.Exotic, true)]
    [InlineData(null, AnimalGroup.Cattle, false)]
    public void Search_uses_turkish_letters_and_specialty(string? search, AnimalGroup? specialty, bool found)
    {
        var id = Ok(Service.Save(NewForm()));
        Assert.Equal(found, Service.List(search, specialty).Any(v => v.Id == id));
    }

    [Fact]
    public void Schedule_replaces_previous_days()
    {
        var id = Ok(Service.Save(NewForm()));
        WorkingHours Day(DayOfWeek day, int start, int end) => new(day, new TimeOnly(start, 0), new TimeOnly(end, 0));
        Ok(Service.SaveSchedule(id, new WorkSchedule(480, [Day(DayOfWeek.Monday, 8, 17), Day(DayOfWeek.Tuesday, 8, 17)])));
        Ok(Service.SaveSchedule(id, new WorkSchedule(390, [Day(DayOfWeek.Monday, 9, 12)])));

        var saved = Ok(Service.GetSchedule(id));
        Assert.Equal(390, saved.DailyWorkMinutes);
        Assert.Equal(Day(DayOfWeek.Monday, 9, 12), Assert.Single(saved.Days));

        Fails(Service.SaveSchedule(id, new WorkSchedule(480, [Day(DayOfWeek.Friday, 17, 8)])), "Cuma: bitiş saati başlangıçtan sonra");
        Fails(Service.SaveSchedule(id, new WorkSchedule(30, [])), "1–15 saat");
        Assert.Single(Ok(Service.GetSchedule(id)).Days);
    }

    [Fact]
    public void Leaves_can_be_added_and_removed()
    {
        var id = Ok(Service.Save(NewForm()));
        var start = DateTime.Today.AddDays(5);
        Fails(Service.AddLeave(id, start, start, "İzin"), "Bitiş tarihi başlangıçtan sonra");
        Fails(Service.AddLeave(id, start, start.AddDays(1), " "), "Neden zorunludur");
        Ok(Service.AddLeave(id, start, start.AddDays(1), "Yıllık izin"));
        var leave = Assert.Single(Service.ListLeaves(id));
        Assert.Equal("Yıllık izin", leave.Reason);
        Ok(Service.RemoveLeave(leave.Id));
        Assert.Empty(Service.ListLeaves(id));
    }

    [Theory]
    [InlineData(Role.Veterinarian)]
    [InlineData(Role.Secretary)]
    public void Only_administrators_can_change_veterinarians(Role role)
    {
        var id = Ok(Service.Save(NewForm()));
        LoginAs(role);
        const string denied = "yetkiniz yok";
        Fails(Service.Save(NewForm()), denied);
        Fails(Service.Deactivate(id), denied);
        Fails(Service.SaveSchedule(id, new WorkSchedule(480, [])), denied);
        Fails(Service.AddLeave(id, DateTime.Today, DateTime.Today.AddDays(1), "İzin"), denied);
        Assert.Contains(Service.List(), v => v.Id == id);
    }
}
