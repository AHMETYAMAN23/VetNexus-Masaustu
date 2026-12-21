using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Üreme durumu.</summary>
public enum ReproductiveStatus
{
    [Description("Boş")] Open,
    [Description("Tohumlandı")] Inseminated,
    [Description("Gebe")] Pregnant,
    [Description("Kuruda")] Dry,
    [Description("Doğum sonrası")] Postpartum,
}

/// <summary>Üreme olayı.</summary>
public enum ReproductionEventType
{
    [Description("Kızgınlık")] Estrus,
    [Description("Tohumlama")] Insemination,
    [Description("Gebelik muayenesi")] PregnancyCheck,
    [Description("Düşük")] Abortion,
    [Description("Kuruya çıkarma")] DryOff,
    [Description("Doğum")] Birth,
}

/// <summary>Gebelik muayenesi sonucu.</summary>
public enum PregnancyResult
{
    [Description("Gebe")] Pregnant,
    [Description("Boş")] Open,
    [Description("Şüpheli")] Suspicious,
}

/// <summary>Doğum kolaylığı.</summary>
public enum BirthEase
{
    [Description("Kolay")] Easy,
    [Description("Güç")] Difficult,
    [Description("Müdahaleli")] Assisted,
}

/// <summary>Tohumlama yöntemi.</summary>
public enum InseminationMethod
{
    [Description("Suni tohumlama")] Artificial,
    [Description("Doğal aşım")] Natural,
}

/// <summary>Kızgınlık tespit yöntemi.</summary>
public enum EstrusDetectionMethod
{
    [Description("Gözlem")] Observation,
    [Description("Pedometre")] Pedometer,
    [Description("Kuyruk boyası")] TailPaint,
}
