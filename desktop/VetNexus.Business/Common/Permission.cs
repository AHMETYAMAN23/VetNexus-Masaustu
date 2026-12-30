namespace VetNexus.Business.Common;

public enum Permission
{
    /// <summary>Özel kısıtı olmayan klinik kayıtları (randevu, muayene, stok, cari ...).</summary>
    EditRecords,
    /// <summary>Hayvan ve seri küpe ile sürü kaydı açmak ya da künyeyi değiştirmek; yalnız veteriner.</summary>
    EditAnimals,
    ExitAnimals,
    DeleteAnimals,
    EditCustomers,
    EditVeterinarians,
    ManageSettings,

    /// <summary>Kliniğin bütün kayıtlarını görmek; üretici dışındaki herkes.</summary>
    ViewClinic,

    /// <summary>Yalnız kendi işletmesini, hayvanlarını ve borcunu görmek; üretici (çiftçi) hesabı.</summary>
    ViewOwnFarm,

    /// <summary>Kendi hayvanı için randevu talebi göndermek; talep klinikte onaylanınca kesinleşir.</summary>
    RequestAppointment
}

/// <summary>Rol → izin eşlemesi (ANALIZ.md bölüm 2).</summary>
public static class Permissions
{
    public static bool Has(this Role role, Permission permission) => permission switch
    {
        Permission.EditRecords or Permission.ViewClinic => role is not Role.Farmer,
        // Hayvan kaydını yalnız veteriner açar ve değiştirir; künye ve sürü bilgisi başka kimse tarafından değiştirilemez.
        Permission.EditAnimals => role is Role.Veterinarian,
        Permission.ViewOwnFarm or Permission.RequestAppointment => role is Role.Farmer,
        Permission.ExitAnimals => role is Role.Administrator or Role.Veterinarian,
        Permission.EditCustomers => role is Role.Administrator or Role.Secretary,
        Permission.DeleteAnimals or Permission.EditVeterinarians or Permission.ManageSettings => role is Role.Administrator,
        _ => false
    };
}
