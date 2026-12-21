using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.Business.People;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class AppointmentServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static int _number;
    private IAppointmentService Service => Get<IAppointmentService>();

    /// <summary>En az bir hafta sonraki pazartesi; testler saat ve günden etkilenmesin.</summary>
    private static readonly DateTime Monday = DateTime.Today.AddDays(14 - ((int)DateTime.Today.DayOfWeek + 6) % 7);

    private static DateTime At(int hour, int minute = 0, int day = 0) => Monday.AddDays(day).AddHours(hour).AddMinutes(minute);

    /// <summary>Yalnız pazartesi ve salı 09:00–12:00 çalışan yeni veteriner.</summary>
    private Guid NewVet(AnimalGroup specialties = AnimalGroup.Pet)
    {
        var id = Ok(Get<IVeterinarianService>().Save(new VeterinarianForm
        {
            FirstName = "Randevu", LastName = $"Deneme{++_number}", DiplomaNo = $"RND-{_number}", Phone = "05320000002", Specialties = specialties
        }));
        Ok(Get<IVeterinarianService>().SaveSchedule(id, new WorkSchedule(480,
            [new(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0)), new(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(12, 0))])));
        return id;
    }

    private Guid Customer(string name) => Db(uow => uow.Query<Customer>().AsEnumerable().First(c => c.DisplayName == name).Id);
    private Guid Animal(string identity) => Db(uow => uow.Query<RegisteredAnimal>().First(a => a.Identity == identity).Id);

    private AppointmentForm Form(Guid vet, DateTime startsAt, int minutes = 30) =>
        new() { CustomerId = Customer("Ahmet Yılmaz"), VeterinarianId = vet, StartsAt = startsAt, Minutes = minutes, Complaint = " Öksürük " };

    [Fact]
    public void Create_edit_postpone_and_cancel()
    {
        var (vet, other) = (NewVet(), NewVet());
        var id = Ok(Service.Save(Form(vet, At(9)) with { AnimalId = Animal("Karabaş"), Urgency = Urgency.Emergency, IsFieldVisit = true }));
        AppointmentRow Row(Guid v) => Service.Week(DateOnly.FromDateTime(Monday.AddDays(3)), v).Appointments.Single();
        Assert.Equal(("Öksürük", "ACİL", "Karabaş", "Saha", AppointmentStatus.Planned), (Row(vet).Complaint, Row(vet).Badge, Row(vet).Animal, Row(vet).Place, Row(vet).Status));

        var form = Ok(Service.GetForm(id));
        Assert.Equal(30, form.Minutes);
        Ok(Service.Save(form with { StartsAt = form.StartsAt.AddDays(1), VeterinarianId = other }));
        Assert.Empty(Service.Week(DateOnly.FromDateTime(Monday), vet).Appointments);
        Assert.Equal(At(9, day: 1), Row(other).StartsAt);
        Fails(Service.Save(form with { Complaint = "Eski pencere" }), "başka bir kullanıcı tarafından değiştirildi");

        Fails(Service.Cancel(id, " "), "İptal nedeni zorunludur");
        Ok(Service.Cancel(id, "Müşteri aradı"));
        Assert.Equal((AppointmentStatus.Cancelled, "Müşteri aradı"), (Row(other).Status, Row(other).CancelReason));
        Fails(Service.Cancel(id, "Yine"), "Yalnız planlanmış");
        Fails(Service.Save(Ok(Service.GetForm(id))), "Yalnız planlanmış");
        Ok(Service.Save(Form(other, At(9, day: 1)))); // iptal edilenin saati boşalır
    }

    [Fact]
    public void Invalid_forms_are_rejected()
    {
        var vet = NewVet();
        var form = Form(vet, At(9));
        var result = Service.Save(new AppointmentForm { StartsAt = DateTime.Now.AddDays(-1), Minutes = 5 });
        Assert.Equal(["Complaint", "CustomerId", "Minutes", "StartsAt", "VeterinarianId"], result.FieldErrors.Keys.Order());
        Fails(Service.Save(form with { Minutes = 481 }), "10-480 dakika");
        Fails(Service.Save(form with { Complaint = new string('a', 501) }), "en fazla 500");
        Fails(Service.Save(form with { AnimalId = Animal("Max") }), "bu müşteriye ait değil");
        Ok(Service.Save(form with { CustomerId = Customer("Yılmaz Tarım A.Ş."), AnimalId = Db(uow => uow.Query<Cattle>().First(c => c.Farm!.Name == "Yılmaz Büyükbaş-1").Id) }));

        Get<Session>().Start(new SessionUser(Guid.NewGuid(), "ciftci", Role.Farmer, null, "Çiftçi"));
        Fails(Service.Save(form with { StartsAt = At(10) }), "yetkiniz yok");
    }

    [Fact]
    public void Working_hours_leave_and_overlap_block_the_time()
    {
        var vet = NewVet();
        Fails(Service.Save(Form(vet, At(8, 45))), "müsait değil veya izinli");
        Fails(Service.Save(Form(vet, At(11, 45))), "müsait değil veya izinli");
        Fails(Service.Save(Form(vet, At(10, day: 2))), "müsait değil veya izinli");
        Fails(Service.Save(Form(vet, At(23, 45))), "müsait değil veya izinli");
        Ok(Service.Save(Form(vet, At(11, 30))));

        var id = Ok(Service.Save(Form(vet, At(10), 60)));
        Fails(Service.Save(Form(vet, At(9, 45))), "başka bir randevu var");
        Fails(Service.Save(Form(vet, At(10, 15), 15)), "başka bir randevu var");
        Ok(Service.Save(Form(vet, At(9, 30)))); // bitişi öbürünün başlangıcı
        Ok(Service.Save(Ok(Service.GetForm(id)) with { StartsAt = At(10, 15), Minutes = 45 })); // kendi saatiyle çakışmaz

        Ok(Get<IVeterinarianService>().AddLeave(vet, At(9, day: 1), At(10, day: 1), "Toplantı"));
        Fails(Service.Save(Form(vet, At(9, 30, 1))), "müsait değil veya izinli");
        Ok(Service.Save(Form(vet, At(10, 0, 1))));
    }

    [Fact]
    public void Suggestions_are_the_nearest_free_times_in_order()
    {
        var vet = NewVet();
        Assert.True(Service.CheckAvailability(vet, At(10), 30).IsFree);
        var id = Ok(Service.Save(Form(vet, At(10), 45)));
        var busy = Service.CheckAvailability(vet, At(10), 30);
        Assert.False(busy.IsFree);
        Assert.Contains("dolu", busy.Message);
        Assert.Equal([At(9, 15), At(9, 30), At(10, 45)], busy.Suggestions);
        Assert.True(Service.CheckAvailability(vet, At(10), 30, id).IsFree);

        // Pazar istenirse ertesi hafta pazartesiye bakılır.
        var closed = Service.CheckAvailability(vet, At(10, day: 6), 30);
        Assert.Contains("çalışmıyor ya da izinli", closed.Message);
        Assert.Equal([At(9, 0, 7), At(9, 15, 7), At(9, 30, 7)], closed.Suggestions);

        Assert.Contains("boş saat yok", Service.CheckAvailability(vet, At(9), 200).Message);
        var past = Service.CheckAvailability(vet, DateTime.Now.AddDays(-3), 30);
        Assert.Contains("geçmişte", past.Message);
        Assert.All(past.Suggestions, s => Assert.True(s >= DateTime.Now));
    }

    [Fact]
    public void Suitable_veterinarians_match_specialty_and_have_free_time()
    {
        var (pets, cattle) = (NewVet(), NewVet(AnimalGroup.Cattle));
        Ok(Service.Save(Form(pets, At(9), 45)));
        var day = DateOnly.FromDateTime(Monday);
        var suitable = Service.SuitableVeterinarians(Animal("Karabaş"), day, 30);
        Assert.Equal(At(9, 45), suitable.Single(v => v.Id == pets).FirstFree);
        Assert.DoesNotContain(suitable, v => v.Id == cattle);
        Assert.Contains(Service.SuitableVeterinarians(null, day, 30), v => v.Id == cattle);
        Assert.DoesNotContain(Service.SuitableVeterinarians(null, day.AddDays(2), 30), v => v.Id == cattle);
    }

    [Fact]
    public void Week_runs_from_monday_to_sunday_and_shows_open_protocol_tasks()
    {
        var vet = NewVet(AnimalGroup.Cattle);
        var monday = DateOnly.FromDateTime(Monday);
        Db(uow =>
        {
            var run = new SyncProtocolRun
            {
                ProtocolId = uow.Query<SyncProtocol>().First().Id, ProtocolName = "Ovsynch", AnimalId = uow.Query<Cattle>().First().Id, VeterinarianId = vet, StartsOn = monday,
                Tasks =
                [
                    new() { Order = 1, Date = monday, Description = "GnRH", IsCompleted = true },
                    new() { Order = 2, Date = monday.AddDays(6), Description = "PGF2α" },
                    new() { Order = 3, Date = monday.AddDays(7), Description = "GnRH" }
                ]
            };
            uow.Add(run);
            uow.SaveChanges();
            return run.Id;
        });
        foreach (var day in new[] { monday, monday.AddDays(6) })
        {
            var week = Service.Week(day, vet);
            Assert.Equal(monday, week.Monday);
            Assert.Equal(("PGF2α", false), (week.Tasks.Single().Description, week.Tasks.Single().IsOverdue));
        }

        Assert.Equal("GnRH", Service.Week(monday.AddDays(7), vet).Tasks.Single().Description);
    }
}
