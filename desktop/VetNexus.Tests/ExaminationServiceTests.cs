using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.Business.Finance;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class ExaminationServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static int _tag = 810000;
    private IExaminationService Service => Get<IExaminationService>();

    private Farm Farm => Db(uow => uow.Query<Farm>().First(f => f.Name == "Öztürk Aile İşletmesi"));
    private Guid Vet => Db(uow => uow.Query<Veterinarian>().First().Id);
    private decimal Balance(Guid customer) => Ok(Get<IAccountService>().GetAccount(customer)).Balance;

    private Guid NewCattle() => AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Cattle, FarmId = Farm.Id, EarTag = $"TR23-{++_tag}", Sex = Sex.Female, BirthDate = Today.AddDays(-900)
    })));

    private ExaminationForm Form(Guid? animal) => new()
    {
        AnimalId = animal, VeterinarianId = Vet, Date = DateTime.Now.AddMinutes(-1), Complaint = " Öksürük ", Findings = "Burun akıntısı", Diagnosis = "Bronkopnömoni", Temperature = 39.8m
    };

    private Guid AppointmentFor(Guid customer, Guid? animal, AppointmentStatus status = AppointmentStatus.Planned) => Db(uow =>
    {
        var appointment = new Appointment
        {
            CustomerId = customer, AnimalId = animal, VeterinarianId = Vet, StartsAt = DateTime.Today.AddDays(-20), EndsAt = DateTime.Today.AddDays(-20).AddMinutes(30),
            Complaint = "Kontrol", Status = status
        };
        uow.Add(appointment);
        uow.SaveChanges();
        return appointment.Id;
    });

    private AppointmentStatus Status(Guid appointment) => Db(uow => uow.Find<Appointment>(appointment)!.Status);

    [Fact]
    public void Save_completes_the_appointment_records_weight_and_bills_then_delete_reverts()
    {
        var (animal, customer) = (NewCattle(), Farm.CustomerId);
        var appointment = AppointmentFor(customer, null);
        var balance = Balance(customer);
        var product = Service.Products()[0];
        var id = Ok(Service.Save(Form(animal) with
        {
            AppointmentId = appointment, Weight = 512.5m, Prescriptions = [new(product.Id, product.Text, "10 ml", 5, "Kas içi (IM)")]
        }));
        Assert.Equal(balance + 600, Balance(customer));
        Assert.Equal(AppointmentStatus.Completed, Status(appointment));
        Assert.Equal(animal, Db(uow => uow.Find<Appointment>(appointment)!.AnimalId));
        Assert.Equal(512.5m, Db(uow => uow.Query<WeightMeasurement>().Single(w => w.AnimalId == animal).Kilograms));
        var row = Service.List(Today, Today).Single(e => e.Id == id);
        Assert.Equal(("Öksürük", 39.8m, true, product.Text), (row.Complaint, row.Temperature, row.HasAppointment, row.Prescriptions.Single().Product));

        Fails(Service.Save(Form(animal) with { AppointmentId = appointment }), "artık planlanmış durumda değil");
        Ok(Service.Delete(id));
        Assert.Equal(balance, Balance(customer));
        Assert.Equal(AppointmentStatus.Planned, Status(appointment));
        Fails(Service.Delete(id), "bulunamadı");
    }

    [Fact]
    public void Edit_replaces_the_prescription_without_billing_again()
    {
        var animal = NewCattle();
        var products = Service.Products();
        var id = Ok(Service.Save(Form(animal) with { Prescriptions = [new(products[0].Id, "", "1 doz", 1, "Ağızdan"), new(products[1].Id, "", "2 doz", 2, "Ağızdan")] }));
        var balance = Balance(Farm.CustomerId);
        var form = Ok(Service.GetForm(id));
        Assert.Equal(2, form.Prescriptions.Count);
        Ok(Service.Save(form with { Diagnosis = "Pnömoni", Prescriptions = [new(products[2].Id, "", "3 doz", 3, "Ağızdan")] }));
        var saved = Ok(Service.GetForm(id));
        Assert.Equal(("Pnömoni", products[2].Id), (saved.Diagnosis, saved.Prescriptions.Single().ProductId));
        Assert.Equal(balance, Balance(Farm.CustomerId));
        Fails(Service.Save(form), "başka bir kullanıcı tarafından değiştirildi");
    }

    [Fact]
    public void Invalid_examinations_are_rejected()
    {
        var animal = NewCattle();
        var result = Service.Save(new ExaminationForm { Date = DateTime.Now.AddDays(1), Temperature = 60, Weight = -1, Prescriptions = [new(Guid.NewGuid(), "", "", 0, "")] });
        Assert.Equal(["AnimalId", "Complaint", "Date", "Diagnosis", "Prescriptions", "Temperature", "VeterinarianId", "Weight"], result.FieldErrors.Keys.Order());
        Fails(Service.Save(Form(animal) with { Date = DateTime.Now.AddDays(-1000) }), "doğumundan önce");
        Fails(Service.Save(Form(Db(uow => uow.Query<PoultryFlock>().First().Id)) with { Weight = 2 }), "Kanatlı partisine kilo girilmez");

        var stranger = Db(uow => uow.Query<Customer>().AsEnumerable().First(c => c.DisplayName == "Zeynep Kara").Id);
        Fails(Service.Save(Form(animal) with { AppointmentId = AppointmentFor(stranger, null) }), "bu randevuya ait değil");
        Fails(Service.Save(Form(animal) with { AppointmentId = AppointmentFor(Farm.CustomerId, NewCattle()) }), "bu randevuya ait değil");
        Fails(Service.Save(Form(animal) with { AppointmentId = AppointmentFor(Farm.CustomerId, animal, AppointmentStatus.Cancelled) }), "artık planlanmış durumda değil");

        Get<Session>().Start(new SessionUser(Guid.NewGuid(), "ciftci", Role.Farmer, null, "Çiftçi"));
        Fails(Service.Save(Form(animal)), "yetkiniz yok");
    }
}
