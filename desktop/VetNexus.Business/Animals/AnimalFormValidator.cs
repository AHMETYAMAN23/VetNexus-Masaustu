using System.Text.RegularExpressions;

namespace VetNexus.Business.Animals;

/// <summary>Hayvan formunun veritabanı gerektirmeyen, türe göre değişen kuralları.</summary>
internal static partial class AnimalFormValidator
{
    private const int MaxAgeYears = 40;

    public static Validator Validate(AnimalForm form, DateOnly today)
    {
        var v = new Validator();
        if (form.Kind.HasOwner()) v.Required(form.OwnerCustomerId, nameof(form.OwnerCustomerId), "Sahip müşteri");
        else v.Required(form.FarmId, nameof(form.FarmId), "İşletme");

        if (form.Kind == AnimalKind.Chicken)
        {
            ValidateFlock(v, form, today);
            return v;
        }

        v.Check(form.Sex != Sex.Unknown || form.Kind == AnimalKind.Exotic, nameof(form.Sex), "Cinsiyet \"Belirlenmedi\" yalnız egzotik hayvanlarda seçilebilir.")
            .MaxLength(form.Color, nameof(form.Color), "Renk / işaret", 100)
            .Check(form.BirthDate is not null, nameof(form.BirthDate), "Doğum tarihi zorunludur.")
            .Check(form.BirthDate <= today, nameof(form.BirthDate), "Doğum tarihi bugünden sonra olamaz.")
            .Check(form.BirthDate > today.AddYears(-MaxAgeYears) || form.IsBirthDateEstimated, nameof(form.BirthDate), $"Doğum tarihi {MaxAgeYears} yıldan eski olamaz.");

        if (form.Kind.HasEarTag()) ValidateEarTags(v, form);
        else ValidateNamed(v, form);
        if (form.Kind.HasOwner()) ValidateOwned(v, form, today);
        if (form.Kind == AnimalKind.Exotic) ValidateExotic(v, form);
        return v;
    }

    private static void ValidateEarTags(Validator v, AnimalForm form)
    {
        v.Check(form.EarTag is not null || form.Id is not null, nameof(form.EarTag), "Küpe numarası zorunludur.")
            .Check(form.EarTag is null || EarTagRules.IsValid(form.EarTag), nameof(form.EarTag), $"Geçersiz küpe numarası. {EarTagRules.FormatHint}")
            .Check(form.MotherEarTag is null || EarTagRules.IsValid(form.MotherEarTag), nameof(form.MotherEarTag), $"Geçersiz anne küpe numarası. {EarTagRules.FormatHint}")
            .Check(form.MotherEarTag is null || form.MotherEarTag != form.EarTag, nameof(form.MotherEarTag), "Anne küpe numarası hayvanın kendi küpe numarası olamaz.");
    }

    private static void ValidateNamed(Validator v, AnimalForm form) =>
        v.Required(form.Name, nameof(form.Name), "Ad", 100)
            .Check(form.MicrochipNo is null || MicrochipPattern().IsMatch(form.MicrochipNo), nameof(form.MicrochipNo), "Mikroçip numarası 15 haneli olmalıdır.");

    private static void ValidateOwned(Validator v, AnimalForm form, DateOnly today)
    {
        if (form.IsPetvetRegistered)
        {
            v.Check(form.PetvetRegisteredOn is not null, nameof(form.PetvetRegisteredOn), "PETVET kayıt tarihini girin.")
                .Check(form.PetvetRegisteredOn <= today, nameof(form.PetvetRegisteredOn), "PETVET kayıt tarihi bugünden sonra olamaz.")
                .Check(form.BirthDate is null || form.PetvetRegisteredOn >= form.BirthDate, nameof(form.PetvetRegisteredOn), "PETVET kayıt tarihi doğum tarihinden önce olamaz.");
        }

        v.Check(!form.IsNeutered || form.NeuteredOn is null || form.NeuteredOn <= today, nameof(form.NeuteredOn), "Kısırlaştırma tarihi bugünden sonra olamaz.")
            .MaxLength(form.Allergies, nameof(form.Allergies), "Alerjiler", 300)
            .MaxLength(form.BehaviourNote, nameof(form.BehaviourNote), "Davranış notu", 300);
    }

    private static void ValidateExotic(Validator v, AnimalForm form)
    {
        v.Required(form.SpeciesId, nameof(form.SpeciesId), "Egzotik tür")
            .MaxLength(form.RingNo, nameof(form.RingNo), "Halka / bilezik no", 30)
            .MaxLength(form.CitesDocumentNo, nameof(form.CitesDocumentNo), "CITES belge no", 50);
        if (!form.IsBirthDateEstimated) return;
        v.Range(form.EstimatedYears, 0, 100, nameof(form.EstimatedYears), "Tahmini yaş (yıl)")
            .Range(form.EstimatedMonths, 0, 11, nameof(form.EstimatedMonths), "Tahmini yaş (ay)");
    }

    private static void ValidateFlock(Validator v, AnimalForm form, DateOnly today) =>
        v.Required(form.BatchNo, nameof(form.BatchNo), "Parti numarası", 50)
            .Check(form.InitialCount is >= 1 and <= 1_000_000, nameof(form.InitialCount), "Başlangıç sayısı 1 ile 1.000.000 arasında olmalıdır.")
            .Check(form.EnteredOn is not null, nameof(form.EnteredOn), "Giriş tarihi zorunludur.")
            .Check(form.EnteredOn <= today, nameof(form.EnteredOn), "Giriş tarihi bugünden sonra olamaz.")
            .Check(form.EntryAgeDays is >= 0 and <= 1000, nameof(form.EntryAgeDays), "Giriş yaşı 0–1000 gün olmalıdır.")
            .Required(form.House, nameof(form.House), "Kümes", 50);

    [GeneratedRegex("^[0-9]{15}$")] private static partial Regex MicrochipPattern();
}
