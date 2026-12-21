using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Laboratuvar paneli türü.</summary>
public enum PanelType
{
    [Description("Hemogram")] Hemogram,
    [Description("Biyokimya")] Biochemistry,
    [Description("Kan gazı ve elektrolit")] BloodGasElectrolyte,
    [Description("Serbest")] Custom,
}

/// <summary>Laboratuvar sonucunun kaynağı.</summary>
public enum LabSource
{
    [Description("Klinik içi cihaz")] InHouseDevice,
    [Description("Dış laboratuvar")] ExternalLab,
    [Description("Elle giriş")] ManualEntry,
}

/// <summary>Değerin referansa göre işareti.</summary>
public enum LabFlag
{
    [Description("Normal")] Normal,
    [Description("Düşük")] Low,
    [Description("Yüksek")] High,
    [Description("Kritik düşük")] CriticalLow,
    [Description("Kritik yüksek")] CriticalHigh,
    [Description("Referans yok")] NoReference,
}

/// <summary>Referans aralığının yaş grubu.</summary>
public enum LabAgeGroup
{
    [Description("Yavru")] Young,
    [Description("Yetişkin")] Adult,
}

/// <summary>Gelen sonucun durumu.</summary>
public enum IncomingResultStatus
{
    [Description("Bekliyor")] Pending,
    [Description("Onaylandı")] Approved,
    [Description("Reddedildi")] Rejected,
}

/// <summary>Hasta eşleştirme güveni.</summary>
public enum MatchConfidence
{
    [Description("Yok")] None,
    [Description("Düşük")] Low,
    [Description("Orta")] Medium,
    [Description("Yüksek")] High,
    [Description("Kesin")] Exact,
}
