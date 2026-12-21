using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Clinic;

/// <summary>İmzaya hazır ya da imzalanmış onam formu.</summary>
public sealed record ConsentView(
    ConsentType Type, Guid SourceId, string Animal, string Customer, string Veterinarian, string ProcedureName, string RiskText, decimal FeeMin, decimal FeeMax,
    bool RequiresAnaesthesia, string? AnaesthesiaMethod, bool AnaesthesiaApproved, string SignedBy, byte[]? Signature, DateTime? SignedAt)
{
    public bool IsSigned => SignedAt is not null;
}

public sealed record ConsentSignature
{
    public ConsentType Type { get; init; }
    public Guid SourceId { get; init; }
    public decimal FeeMin { get; init; }
    public decimal FeeMax { get; init; }
    public bool AnaesthesiaApproved { get; init; }
    public string? SignedBy { get; init; }
    public byte[]? Signature { get; init; }
}

/// <summary>Operasyon ve yatıştan önce hayvan sahibinin imzaladığı onam formları.</summary>
public interface IConsentService
{
    Result<ConsentView> Get(ConsentType type, Guid sourceId);
    Result<Guid> Sign(ConsentSignature signature);
}

internal sealed class ConsentService(ServiceContext context) : ServiceBase(context), IConsentService
{
    private const decimal SurgeryFeeFactor = 1.5m;
    private const int EstimatedMaxDays = 5, MinSignerLength = 3;
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private sealed record Source(RegisteredAnimal Animal, Customer Customer, Veterinarian Veterinarian, Surgery? Surgery);

    public Result<ConsentView> Get(ConsentType type, Guid sourceId) => Read(uow =>
    {
        var signed = uow.Query<ConsentForm>().AsNoTracking().Include(c => c.Animal).Include(c => c.Customer).Include(c => c.Veterinarian)
            .FirstOrDefault(c => type == ConsentType.Surgery ? c.SurgeryId == sourceId : c.HospitalizationId == sourceId);
        if (signed is not null)
            return new ConsentView(type, sourceId, signed.Animal.Identity, signed.Customer.DisplayName, signed.Veterinarian.FullName, signed.ProcedureName, signed.RiskText,
                signed.EstimatedFeeMin, signed.EstimatedFeeMax, signed.RequiresAnaesthesia, null, signed.AnaesthesiaApproved, signed.SignedBy, signed.SignaturePng, signed.SignedAt);

        if (FindSource(uow, type, sourceId) is not { IsSuccess: true } found) return Result<ConsentView>.Fail(FindSource(uow, type, sourceId).Message);
        var source = found.Value;
        var price = new ServiceBilling(uow, Now).FindPrice(source.Animal.Kind.Group(), type == ConsentType.Surgery ? ServiceType.Surgery : ServiceType.Hospitalization) ?? 0;
        return new ConsentView(type, sourceId, source.Animal.Identity, source.Customer.DisplayName, source.Veterinarian.FullName, NameOf(source), Template(uow, source)?.RiskText ?? "",
            price, type == ConsentType.Surgery ? Math.Round(price * SurgeryFeeFactor) : price * EstimatedMaxDays, type == ConsentType.Surgery, source.Surgery?.AnaesthesiaMethod,
            false, "", null, null);
    });

    private static string NameOf(Source source) => source.Surgery?.Type.Text() ?? "Yatış (hospitalizasyon)";

    private static ConsentTemplate? Template(IUnitOfWork uow, Source source) => source.Surgery is { } surgery
        ? uow.Query<ConsentTemplate>().FirstOrDefault(t => t.Type == ConsentType.Surgery && t.SurgeryType == surgery.Type)
        : uow.Query<ConsentTemplate>().FirstOrDefault(t => t.Type == ConsentType.Hospitalization);

    private static Result<Source> FindSource(IUnitOfWork uow, ConsentType type, Guid id)
    {
        var surgery = type == ConsentType.Surgery ? uow.Query<Surgery>().Include(s => s.Veterinarian).FirstOrDefault(s => s.Id == id) : null;
        var stay = type == ConsentType.Hospitalization ? uow.Query<Hospitalization>().Include(h => h.Veterinarian).FirstOrDefault(h => h.Id == id) : null;
        if ((surgery?.AnimalId ?? stay?.AnimalId) is not { } animalId) return Result<Source>.Fail(NotFound);
        var animal = PreventiveCalendar.Animals(uow, includePassive: true).First(a => a.Id == animalId);
        return animal.PayingCustomer() is { } customer
            ? new Source(animal, customer, surgery?.Veterinarian ?? stay!.Veterinarian, surgery)
            : Result<Source>.Fail("Hayvanın sahibi bulunamadı; onam formunu sahibi imzalar.");
    }

    public Result<Guid> Sign(ConsentSignature form) => Write(Permission.EditRecords, uow =>
    {
        var found = FindSource(uow, form.Type, form.SourceId);
        if (!found.IsSuccess) return Result<Guid>.Fail(found.Message);
        var source = found.Value;
        if (uow.Query<ConsentForm>().Any(c => form.Type == ConsentType.Surgery ? c.SurgeryId == form.SourceId : c.HospitalizationId == form.SourceId))
            return Result<Guid>.Fail("Bu işlem için onam formu zaten imzalanmış.");
        if (Template(uow, source) is not { } template) return Result<Guid>.Fail("Bu işlem için onam metni tanımlı değil. Ayarlar'dan ekleyin.");
        var needsAnaesthesia = form.Type == ConsentType.Surgery;
        var validator = new Validator()
            .Check((form.SignedBy?.Trim().Length ?? 0) >= MinSignerLength, nameof(form.SignedBy), "İmzalayanın adı soyadı yazılmalıdır.")
            .MaxLength(form.SignedBy, nameof(form.SignedBy), "İmzalayan", 120)
            .Check(form.FeeMin >= 0, nameof(form.FeeMin), "Ücret eksi olamaz.")
            .Check(form.FeeMax >= form.FeeMin, nameof(form.FeeMax), "Üst ücret alt ücretten küçük olamaz.")
            .Check(!needsAnaesthesia || form.AnaesthesiaApproved, nameof(form.AnaesthesiaApproved), "Anestezi riski onaylanmalıdır.")
            .Check(form.Signature is { Length: > 8 } png && png.AsSpan(0, 8).SequenceEqual(PngHeader), nameof(form.Signature), "İmza alanı boş; sahibi imzalamalıdır.")
            .Check((form.Signature?.Length ?? 0) <= ConsentForm.MaxSignatureBytes, nameof(form.Signature), "İmza resmi çok büyük.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var consent = new ConsentForm
        {
            Type = form.Type, SurgeryId = needsAnaesthesia ? form.SourceId : null, HospitalizationId = needsAnaesthesia ? null : form.SourceId, AnimalId = source.Animal.Id,
            CustomerId = source.Customer.Id, VeterinarianId = source.Veterinarian.Id, ProcedureName = NameOf(source), RiskText = template.RiskText, EstimatedFeeMin = form.FeeMin,
            EstimatedFeeMax = form.FeeMax, RequiresAnaesthesia = needsAnaesthesia, AnaesthesiaApproved = form.AnaesthesiaApproved, SignedBy = form.SignedBy!.Trim(),
            SignaturePng = form.Signature!, SignedAt = Now
        };
        uow.Add(consent);
        return Result<Guid>.Ok(consent.Id, $"{source.Animal.Identity}: onam formu imzalandı.");
    });
}
