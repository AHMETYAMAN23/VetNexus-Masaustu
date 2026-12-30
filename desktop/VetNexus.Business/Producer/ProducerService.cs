using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Producer;

/// <summary>Üreticinin işletmesi; hayvan sayısı yalnız aktif hayvanlardır.</summary>
public sealed record ProducerFarm(Guid Id, string Name, string Type, string? FarmNo, string Place, string? Veterinarian, int AnimalCount);

/// <summary>Üretici sayfasının özet kartları.</summary>
public sealed record ProducerOverview(
    string Customer, IReadOnlyList<ProducerFarm> Farms, int AnimalCount, decimal Balance, int OverdueCare, int UpcomingCare, int InWithdrawal);

/// <summary>Üreticinin randevuları ve talepleri.</summary>
public sealed record ProducerAppointment(
    Guid Id, DateTime StartsAt, string? Animal, string Veterinarian, string Complaint, bool IsFieldVisit, AppointmentStatus Status, string? CancelReason)
{
    public string Place => IsFieldVisit ? "Saha" : "Klinik";
    public bool IsRequested => Status == AppointmentStatus.Requested;
}

/// <summary>Üreticinin randevu talebi; veteriner sistem tarafından seçilir.</summary>
public sealed record AppointmentRequest
{
    public const int Minutes = 30;

    /// <summary>Boşsa genel bir ziyaret (ör. sürü kontrolü) istenmiştir.</summary>
    public Guid? AnimalId { get; init; }
    public DateTime StartsAt { get; init; }
    public string? Complaint { get; init; }
    public bool IsFieldVisit { get; init; }
}

/// <summary>
/// Üretici (çiftçi) hesabının gördüğü her şey: kendi işletmeleri, hayvanları, hastalık ve tedavi geçmişi, aşı ve parazit
/// takvimi, arınmadaki hayvanları ve kliniğe borcu. Bütün yöntemler salt okunurdur ve yalnız oturumdaki üreticinin
/// müşteri kaydına bağlı verileri döndürür; başka bir rol çağırırsa boş sonuç alır.
/// </summary>
public interface IProducerService
{
    ProducerOverview Overview();
    IReadOnlyList<AnimalRow> Animals(string? search = null);

    /// <summary>Hayvanın künyesi ve muayene, tedavi, aşı gibi bütün geçmişi; hayvan üreticinin değilse bulunamadı döner.</summary>
    Result<AnimalDetails> AnimalHistory(Guid animalId);

    /// <summary>Geciken ve önümüzdeki 30 gün içindeki aşı, parazit ve diğer koruyucu uygulamalar.</summary>
    IReadOnlyList<PreventiveRow> CareSchedule();

    /// <summary>Sütü, eti ya da yumurtası henüz kullanılamayan hayvanlar.</summary>
    IReadOnlyList<WithdrawalRow> Withdrawals();

    /// <summary>Kliniğe borç, ekstre ve vadesine göre dağılım.</summary>
    Result<CustomerAccount> Account();

    /// <summary>Son 60 günün ve ileri tarihli randevular ile talepler.</summary>
    IReadOnlyList<ProducerAppointment> Appointments();

    /// <summary>
    /// Randevu talebi yazar. Önce işletmenin sorumlu veterineri, o saatte boş değilse hayvanın türüne bakan başka bir
    /// veteriner seçilir; kimse boş değilse en yakın boş saatler önerilir. Talep klinik onaylayınca kesinleşir.
    /// </summary>
    Result<Guid> RequestAppointment(AppointmentRequest form);

    /// <summary>Henüz onaylanmamış kendi talebini geri çeker.</summary>
    Result WithdrawRequest(Guid appointmentId);
}

internal sealed class ProducerService(
    ServiceContext context, IAnimalService animals, IPreventiveService preventive, IWithdrawalService withdrawals, IAccountService accounts)
    : ServiceBase(context), IProducerService
{
    private const string NoAccess = "Bu bilgi yalnız üretici hesabıyla görülebilir.";

    /// <summary>Oturumdaki üreticinin müşteri kaydı; üretici değilse boş.</summary>
    private Guid? CustomerId => User.CurrentUser is { Role: Role.Farmer, CustomerId: { } id } ? id : null;

    public ProducerOverview Overview()
    {
        if (CustomerId is not { } customer) return new ProducerOverview("", [], 0, 0, 0, 0, 0);
        return ProducerScope.Run(() =>
        {
            var (name, farms) = Read(uow => (
                uow.Query<Customer>().Where(c => c.Id == customer).Select(c => c.DisplayName).FirstOrDefault() ?? "",
                uow.Query<Farm>().AsNoTracking().Where(f => f.CustomerId == customer).OrderBy(f => f.Name)
                    .Select(f => new
                    {
                        f.Id, f.Name, f.Type, f.FarmNo, f.Village, f.District, Veterinarian = f.ResponsibleVeterinarian == null ? null
                            : f.ResponsibleVeterinarian.FirstName + " " + f.ResponsibleVeterinarian.LastName,
                        Count = f.Animals.Count
                    }).ToList()));
            var schedule = preventive.List(new PreventiveFilter { CustomerId = customer }).Rows;
            var account = accounts.GetAccount(customer);
            return new ProducerOverview(name,
                farms.Select(f => new ProducerFarm(f.Id, f.Name, f.Type.Text(), f.FarmNo, $"{f.Village} / {f.District}", f.Veterinarian, f.Count)).ToList(),
                OwnAnimals(customer).Count, account.IsSuccess ? account.Value!.Balance : 0,
                schedule.Count(r => r.IsOverdue), schedule.Count(r => !r.IsOverdue), OwnWithdrawals(customer).Count);
        });
    }

    public IReadOnlyList<AnimalRow> Animals(string? search = null) =>
        CustomerId is { } customer ? ProducerScope.Run(() => animals.List(new AnimalFilter { CustomerId = customer, Search = Clean(search) })) : [];

    public Result<AnimalDetails> AnimalHistory(Guid animalId)
    {
        if (CustomerId is not { } customer) return Result<AnimalDetails>.Fail(NoAccess);
        return ProducerScope.Run(() => OwnAnimals(customer).Contains(animalId) ? animals.GetDetails(animalId) : Result<AnimalDetails>.Fail(NotFound));
    }

    public IReadOnlyList<PreventiveRow> CareSchedule() =>
        CustomerId is { } customer ? ProducerScope.Run(() => preventive.List(new PreventiveFilter { CustomerId = customer }).Rows) : [];

    public IReadOnlyList<WithdrawalRow> Withdrawals() => CustomerId is { } customer ? ProducerScope.Run(() => OwnWithdrawals(customer)) : [];

    public Result<CustomerAccount> Account() =>
        CustomerId is { } customer ? ProducerScope.Run(() => accounts.GetAccount(customer)) : Result<CustomerAccount>.Fail(NoAccess);

    public IReadOnlyList<ProducerAppointment> Appointments()
    {
        if (CustomerId is not { } customer) return [];
        var since = Today.AddDays(-60).ToDateTime(TimeOnly.MinValue);
        return ProducerScope.Run(() => Read(uow => uow.Query<Appointment>().AsNoTracking().Include(a => a.Animal).Include(a => a.Veterinarian)
            .Where(a => a.CustomerId == customer && a.StartsAt >= since).OrderByDescending(a => a.StartsAt).ToList()
            .Select(a => new ProducerAppointment(a.Id, a.StartsAt, a.Animal?.Identity, a.Veterinarian.FullName, a.Complaint, a.IsFieldVisit, a.Status, a.CancelReason))
            .ToList()));
    }

    public Result<Guid> RequestAppointment(AppointmentRequest form) => Write(Permission.RequestAppointment, uow =>
    {
        if (CustomerId is not { } customer) return Result<Guid>.Fail(NoAccess);
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId);
        var farm = uow.Find<Farm>(animal?.FarmId);
        var complaint = Clean(form.Complaint);
        var endsAt = form.StartsAt.AddMinutes(AppointmentRequest.Minutes);
        var validator = new Validator()
            .Check(form.AnimalId is null || (animal is { IsDeleted: false } && (animal.OwnerCustomerId ?? farm?.CustomerId) == customer),
                nameof(form.AnimalId), "Hayvan bulunamadı.")
            .Required(complaint, nameof(form.Complaint), "Şikayet ya da istek", 500)
            .Check(form.StartsAt >= Now, nameof(form.StartsAt), "Randevu zamanı geçmiş bir tarih olamaz.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var group = animal?.Kind.Group();
        var responsible = farm?.ResponsibleVeterinarianId;
        var candidates = uow.Query<Veterinarian>().AsNoTracking().ToList()
            .Where(v => (group is not { } g || v.Specialties.HasFlag(g)) && (!form.IsFieldVisit || v.WorksInField))
            .OrderBy(v => v.Id == responsible ? 0 : 1).ThenBy(v => v.FullName)
            .Select(v => (Vet: v, Agenda: VeterinarianAgenda.Load(uow, v.Id))).ToList();
        var chosen = candidates.FirstOrDefault(c => c.Agenda.IsWorking(form.StartsAt, endsAt) && !c.Agenda.HasAppointment(form.StartsAt, endsAt));
        if (chosen.Vet is null)
        {
            var free = candidates.SelectMany(c => c.Agenda.NearestFree(form.StartsAt, AppointmentRequest.Minutes, Now)).Distinct()
                .OrderBy(t => (t - form.StartsAt).Duration()).Take(3).Order().ToList();
            return validator.Check(false, nameof(form.StartsAt), free.Count == 0
                ? "Bu saatte uygun veteriner yok ve önümüzdeki bir haftada boş saat bulunamadı. Kliniği arayın."
                : "Bu saatte uygun veteriner yok. En yakın boş saatler: " + string.Join(", ", free.Select(t => t.ToText()))).Fail<Guid>();
        }

        var appointment = new Appointment
        {
            CustomerId = customer, AnimalId = animal?.Id, VeterinarianId = chosen.Vet.Id, StartsAt = form.StartsAt, EndsAt = endsAt,
            Complaint = complaint!, IsFieldVisit = form.IsFieldVisit, Status = AppointmentStatus.Requested
        };
        uow.Add(appointment);
        return Result<Guid>.Ok(appointment.Id,
            $"Randevu talebiniz alındı: {form.StartsAt.ToText()}, Dr. {chosen.Vet.FullName}. Klinik onaylayınca kesinleşecek.");
    });

    public Result WithdrawRequest(Guid appointmentId) => Write(Permission.RequestAppointment, uow =>
    {
        if (CustomerId is not { } customer || uow.Find<Appointment>(appointmentId) is not { IsDeleted: false } appointment || appointment.CustomerId != customer)
            return Result.Fail(NotFound);
        if (appointment.Status != AppointmentStatus.Requested) return Result.Fail("Yalnız onay bekleyen talep geri çekilebilir. Onaylanmış randevu için kliniği arayın.");
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelReason = "Üretici talebi geri çekti.";
        return Result.Ok("Randevu talebi geri çekildi.");
    });

    /// <summary>Müşterinin kendi hayvanları ve işletmelerindeki aktif hayvanlar.</summary>
    private HashSet<Guid> OwnAnimals(Guid customer) => animals.List(new AnimalFilter { CustomerId = customer }).Select(a => a.Id).ToHashSet();

    private List<WithdrawalRow> OwnWithdrawals(Guid customer)
    {
        var own = OwnAnimals(customer);
        return withdrawals.Calendar().Active.Where(r => own.Contains(r.AnimalId)).ToList();
    }
}
