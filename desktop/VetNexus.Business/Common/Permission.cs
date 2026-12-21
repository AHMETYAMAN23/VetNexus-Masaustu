namespace VetNexus.Business.Common;

public enum Permission
{
    /// <summary>Özel kısıtı olmayan klinik kayıtları (randevu, muayene, stok, cari ...).</summary>
    EditRecords,
    EditAnimals,
    ExitAnimals,
    DeleteAnimals,
    EditCustomers,
    EditVeterinarians,
    ManageSettings
}

/// <summary>Rol → izin eşlemesi (ANALIZ.md bölüm 2).</summary>
public static class Permissions
{
    public static bool Has(this Role role, Permission permission) => permission switch
    {
        Permission.EditRecords or Permission.EditAnimals => role is not Role.Farmer,
        Permission.ExitAnimals => role is Role.Administrator or Role.Veterinarian,
        Permission.EditCustomers => role is Role.Administrator or Role.Secretary,
        Permission.DeleteAnimals or Permission.EditVeterinarians or Permission.ManageSettings => role is Role.Administrator,
        _ => false
    };
}
