using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Koruyucu işlem türü.</summary>
public enum ProcedureType
{
    [Description("Aşı")] Vaccine,
    [Description("Parazit")] Parasite,
    [Description("Test / tarama")] Screening,
    [Description("Bakım")] Care,
    [Description("Kontrol")] Checkup,
}

/// <summary>Koruyucu takvim kuralı.</summary>
public enum RuleType
{
    [Description("Periyodik")] Periodic,
    [Description("Yaşa bağlı")] AgeBased,
    [Description("Olaya bağlı")] EventBased,
    [Description("Mevsimsel")] Seasonal,
    [Description("Manuel")] Manual,
    [Description("Kampanya")] Campaign,
}

/// <summary>Klinik ürün türü.</summary>
public enum ProductType
{
    [Description("Aşı")] Vaccine,
    [Description("İlaç")] Medicine,
    [Description("Antiparaziter")] Antiparasitic,
}
