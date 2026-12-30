using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class InpatientServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
    private ISurgeryService Surgeries => Get<ISurgeryService>();
    private IHospitalizationService Stays => Get<IHospitalizationService>();
    private IConsentService Consents => Get<IConsentService>();
    private IDischargeService Discharges => Get<IDischargeService>();
    private Guid Vet(string name) => Db(uow => uow.Query<Veterinarian>().First(v => v.FirstName == name).Id);
    private Guid Owner => Db(uow => uow.Query<Customer>().AsEnumerable().First(c => c.DisplayName == "Mehmet Arslan").Id);
    private decimal Balance => Ok(Get<IAccountService>().GetAccount(Owner)).Balance;

    private Guid NewDog(Sex sex = Sex.Female) => AsVeterinarian(() => Ok(Get<IAnimalService>().Save(new AnimalForm
    {
        Kind = AnimalKind.Dog, OwnerCustomerId = Owner, Name = $"Deneme {Guid.NewGuid():N}"[..16], Sex = sex, BirthDate = Today.AddDays(-800)
    })));

    private SurgeryForm Form(Guid animal) => new()
    {
        AnimalId = animal, VeterinarianId = Vet("Mehmet"), Date = DateTime.Now.AddHours(1), Type = SurgeryType.Neutering, AnaesthesiaMethod = "Genel", AsaClass = 2
    };

    private static ConsentSignature Signature(ConsentType type, Guid source) => new()
    {
        Type = type, SourceId = source, FeeMin = 100, FeeMax = 200, SignedBy = "Mehmet Arslan", AnaesthesiaApproved = true, Signature = Png
    };

    [Fact]
    public void Surgery_needs_consent_and_bills_and_neuters_when_completed()
    {
        var (dog, balance) = (NewDog(), Balance);
        var id = Ok(Surgeries.Save(Form(dog)));
        Assert.Equal(balance, Balance);
        Fails(Surgeries.SaveResult(new SurgeryResultForm(id, 40, null, null)), "Başlatılmamış operasyonun");
        Fails(Surgeries.Start(id), "Onam formu imzalanmadan");

        var view = Ok(Consents.Get(ConsentType.Surgery, id));
        Assert.Equal((2500m, 3750m, false, "Mehmet Arslan"), (view.FeeMin, view.FeeMax, view.IsSigned, view.Customer));
        Fails(Consents.Sign(Signature(ConsentType.Surgery, id) with { AnaesthesiaApproved = false }), "Anestezi riski");
        Fails(Consents.Sign(Signature(ConsentType.Surgery, id) with { Signature = null }), "İmza alanı boş");
        Fails(Consents.Sign(Signature(ConsentType.Surgery, id) with { FeeMax = 1 }), "Üst ücret");
        Ok(Consents.Sign(Signature(ConsentType.Surgery, id)));
        Fails(Consents.Sign(Signature(ConsentType.Surgery, id)), "zaten imzalanmış");
        Assert.True(Ok(Consents.Get(ConsentType.Surgery, id)).IsSigned);
        Fails(Surgeries.Delete(id), "imzalanmış operasyon silinemez");

        Ok(Surgeries.Start(id));
        Ok(Surgeries.SaveResult(new SurgeryResultForm(id, 40, null, "Yaka takın")));
        Assert.Equal(balance + 2500, Balance);
        Assert.True(Db(uow => ((Pet)uow.Find<RegisteredAnimal>(dog)!).IsNeutered));
        Ok(Surgeries.SaveResult(new SurgeryResultForm(id, 45, "Hafif kanama", null)));
        Assert.Equal(balance + 2500, Balance);
        Assert.Equal((SurgeryStatus.Completed, 45, "İmzalı"), Surgeries.List(Today, Today.AddDays(1)).Where(s => s.Id == id).Select(s => (s.Status, s.DurationMinutes, s.Consent)).Single());
        Fails(Surgeries.Save(Form(dog)), "zaten kısırlaştırılmış");
    }

    [Fact]
    public void Emergency_starts_with_a_reason_and_waits_for_the_signature()
    {
        var id = Ok(Surgeries.Save(Form(NewDog()) with { Type = SurgeryType.ForeignBody }));
        Fails(Surgeries.Start(id, "kısa"), "Acil gerekçesi 10");
        Ok(Surgeries.Start(id, "Bağırsak tıkanması, hayati risk"));
        Assert.True(Surgeries.List(Today, Today.AddDays(1)).Single(s => s.Id == id).NeedsConsent);
        Fails(Surgeries.Start(id), "zaten başlatılmış");
        Ok(Consents.Sign(Signature(ConsentType.Surgery, id)));
        Assert.False(Surgeries.List(Today, Today.AddDays(1)).Single(s => s.Id == id).NeedsConsent);
    }

    [Fact]
    public void Invalid_surgeries_are_rejected()
    {
        Fails(Surgeries.Save(Form(NewDog(Sex.Male)) with { Type = SurgeryType.Caesarean }), "yalnız dişi");
        Fails(Surgeries.Save(Form(NewDog()) with { VeterinarianId = Vet("Ayşe") }), "uzman değil");
        Assert.Equal(["AnaesthesiaMethod", "AnimalId", "AsaClass", "Date", "VeterinarianId"],
            Surgeries.Save(new SurgeryForm { AsaClass = 9, Date = DateTime.Now.AddDays(-1) }).FieldErrors.Keys.Order());
        Fails(Surgeries.Save(Form(Db(uow => uow.Query<PoultryFlock>().First().Id))), "Hayvan seçilmelidir");
    }

    [Fact]
    public void Stay_is_noted_discharged_and_billed_by_the_day()
    {
        var (dog, balance) = (NewDog(), Balance);
        var admission = new AdmissionForm { AnimalId = dog, VeterinarianId = Vet("Mehmet"), AdmittedAt = DateTime.Now.AddDays(-2).AddHours(-1), CageNo = "K-9" };
        var id = Ok(Stays.Admit(admission));
        Fails(Stays.Admit(admission), "zaten yatışta");
        Fails(Stays.AddNote(new InpatientNoteForm { HospitalizationId = id, VeterinarianId = Vet("Mehmet") }), "Not zorunludur");
        Ok(Stays.AddNote(new InpatientNoteForm { HospitalizationId = id, VeterinarianId = Vet("Mehmet"), Note = "İştahı açıldı", Temperature = 38.5m }));
        Assert.Equal((3, 1), Stays.List().Active.Where(s => s.Id == id).Select(s => (s.Days, s.Notes.Count)).Single());
        Fails(Stays.Delete(id), "Notu, onamı ya da talimatı olan");
        Assert.Contains("900,00 TL", Stays.DischargeSummary(id, DateTime.Now));
        Fails(Stays.Discharge(id, DateTime.Now.AddDays(-5)), "girişten önce");
        Ok(Stays.Discharge(id, DateTime.Now));
        Assert.Equal(balance + 900, Balance);
        Fails(Stays.Discharge(id, DateTime.Now), "zaten taburcu");
        Fails(Stays.AddNote(new InpatientNoteForm { HospitalizationId = id, VeterinarianId = Vet("Mehmet"), Note = "x" }), "Taburcu edilmiş");
        Assert.Contains(Stays.List().Discharged, s => s.Id == id);
    }

    [Fact]
    public void Instruction_is_drafted_from_records_and_locked_by_the_veterinarian()
    {
        var dog = NewDog();
        var id = Ok(Stays.Admit(new AdmissionForm { AnimalId = dog, VeterinarianId = Vet("Mehmet"), AdmittedAt = DateTime.Now.AddHours(-3), CageNo = "K-8" }));
        Ok(Stays.AddNote(new InpatientNoteForm { HospitalizationId = id, VeterinarianId = Vet("Mehmet"), Note = "Genel durumu iyi" }));
        Assert.Null(Ok(Discharges.Get(id)));
        var draft = Ok(Discharges.CreateDraft(id))!;
        Assert.Contains("Evde verilecek ilaç yok.", draft.Text);
        Assert.Contains("Klinikteki son durum: Genel durumu iyi", draft.Text);
        Assert.DoesNotContain("ARINMA", draft.Text);
        Assert.Equal(Today.AddDays(7), draft.CheckupDate);
        Fails(Discharges.Approve(draft.Id, draft.Text, draft.CheckupDate, draft.RowVersion), "yalnız veteriner hekim");
        LoginAs(Role.Veterinarian);
        Ok(Discharges.Approve(draft.Id, draft.Text + " Ek.", draft.CheckupDate, draft.RowVersion));
        Assert.True(Ok(Discharges.Get(id))!.IsApproved);
        Fails(Discharges.SaveDraft(draft.Id, "x", null, null), "Onaylanmış");
        Fails(Discharges.CreateDraft(id), "Onaylanmış");
    }

    [Fact]
    public void Writer_uses_only_the_recorded_medicines_and_dates()
    {
        DateOnly day = new(2027, 3, 1);
        Assert.Equal(day.AddDays(10), DischargeWriter.CheckupDate(day, [], true));
        Assert.Equal(day.AddDays(13), DischargeWriter.CheckupDate(day, [day.AddDays(12)], true));
        var text = DischargeWriter.Write(new DischargeFacts("Sığır", "3 yıl", true, day, "Sezaryen", [], [new("PenStrep", "25 ml", "Kas içi (IM)", 2, day.AddDays(2))],
            [("PenStrep", new Withdrawal(day.AddDays(5), day.AddDays(20), null))], day.AddDays(10)));
        Assert.Contains("PenStrep: 25 ml, kas içi (ım), 08:00 ve 20:00; 3 Mart 2027 tarihine kadar (3 gün)", text);
        Assert.Contains("sütü 6 Mart 2027, eti 21 Mart 2027", text);
        Assert.Contains("Sezaryen sonrası", text);
        Assert.Contains("11 Mart 2027 Perşembe", text);
    }

    [Fact]
    public void Passive_animals_records_stay_usable()
    {
        var stay = Db(uow =>
        {
            var animal = new Pet { Kind = AnimalKind.Dog, Name = "Pasif", BirthDate = Today.AddYears(-2), RegisteredOn = Today.AddDays(-30), IsDeleted = true, OwnerCustomerId = uow.Query<Customer>().First().Id };
            var added = new Hospitalization { AnimalId = animal.Id, VeterinarianId = uow.Query<Veterinarian>().First().Id, CageNo = "P-9", AdmittedAt = DateTime.Now.AddDays(-2) };
            uow.Add<RegisteredAnimal>(animal);
            uow.Add(added);
            uow.SaveChanges();
            return added.Id;
        });
        Assert.NotNull(Ok(Get<IDischargeService>().CreateDraft(stay)));
        Assert.Equal("Pasif", Ok(Get<IConsentService>().Get(ConsentType.Hospitalization, stay)).Animal);
        Ok(Stays.Discharge(stay, DateTime.Now));
    }
}
