using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Kullanıcı rolü.</summary>
public enum Role
{
    [Description("Yönetici")] Administrator,
    [Description("Veteriner")] Veterinarian,
    [Description("Sekreter")] Secretary,
    [Description("Üretici")] Farmer,
}

/// <summary>İşletme türü.</summary>
public enum FarmType
{
    [Description("Büyükbaş")] Cattle,
    [Description("Küçükbaş")] SmallRuminant,
    [Description("Kanatlı")] Poultry,
    [Description("At çiftliği")] HorseFarm,
    [Description("Karma")] Mixed,
}
