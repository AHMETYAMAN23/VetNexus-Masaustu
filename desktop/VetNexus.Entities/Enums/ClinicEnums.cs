using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Randevu aciliyeti.</summary>
public enum Urgency
{
    [Description("Acil")] Emergency,
    [Description("Bugün")] Today,
    [Description("Normal")] Normal,
}

/// <summary>Randevu durumu.</summary>
public enum AppointmentStatus
{
    [Description("Planlandı")] Planned,
    [Description("Geldi")] Arrived,
    [Description("Tamamlandı")] Completed,
    [Description("İptal")] Cancelled,
    [Description("Gelmedi")] NoShow,

    /// <summary>Üreticinin gönderdiği, klinikte onay bekleyen randevu; saati dolu sayılır.</summary>
    [Description("Onay bekliyor")] Requested,
}

/// <summary>İlaç uygulama yolu.</summary>
public enum AdministrationRoute
{
    [Description("Kas içi (IM)")] IM,
    [Description("Damar içi (IV)")] IV,
    [Description("Deri altı (SC)")] SC,
    [Description("Ağızdan")] Oral,
    [Description("İçme suyu")] DrinkingWater,
    [Description("Meme içi")] Intramammary,
}

/// <summary>Operasyon türü.</summary>
public enum SurgeryType
{
    [Description("Kısırlaştırma")] Neutering,
    [Description("Diş taşı temizliği")] DentalScaling,
    [Description("Diş çekimi")] ToothExtraction,
    [Description("Yumuşak doku")] SoftTissue,
    [Description("Sezaryen")] Caesarean,
    [Description("Yabancı cisim")] ForeignBody,
    [Description("Diğer")] Other,
}

/// <summary>Operasyon durumu.</summary>
public enum SurgeryStatus
{
    [Description("Planlandı")] Planned,
    [Description("Başladı")] Started,
    [Description("Tamamlandı")] Completed,
}

/// <summary>Onam türü.</summary>
public enum ConsentType
{
    [Description("Operasyon")] Surgery,
    [Description("Yatış")] Hospitalization,
}

/// <summary>Taburcu talimatının durumu.</summary>
public enum DischargeInstructionStatus
{
    [Description("Taslak")] Draft,
    [Description("Onaylandı")] Approved,
}

/// <summary>Tahlil türü.</summary>
public enum TestType
{
    [Description("Hemogram")] Hemogram,
    [Description("Biyokimya")] Biochemistry,
    [Description("İdrar")] Urine,
    [Description("Hızlı test")] RapidTest,
    [Description("Röntgen")] XRay,
    [Description("Ultrason")] Ultrasound,
    [Description("Diğer")] Other,
    [Description("Antibiyogram")] Antibiogram,
    [Description("Kan gazı")] BloodGas,
}

/// <summary>Numune türü.</summary>
public enum SampleType
{
    [Description("Süt")] Milk,
    [Description("Dışkı")] Feces,
    [Description("Burun svabı")] NasalSwab,
    [Description("Trakea svabı")] TrachealSwab,
    [Description("Kan")] Blood,
    [Description("İdrar")] Urine,
    [Description("Doku")] Tissue,
    [Description("Diğer")] Other,
    [Description("Serum")] Serum,
    [Description("Plazma")] Plasma,
    [Description("Arteriyel kan")] ArterialBlood,
    [Description("Venöz kan")] VenousBlood,
}

/// <summary>Antibiyotik duyarlılık sonucu.</summary>
public enum SusceptibilityResult
{
    [Description("Duyarlı (S)")] Susceptible = 1,
    [Description("Orta (I)")] Intermediate = 2,
    [Description("Dirençli (R)")] Resistant = 3,
}
