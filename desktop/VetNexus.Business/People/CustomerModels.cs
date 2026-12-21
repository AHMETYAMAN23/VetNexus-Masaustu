namespace VetNexus.Business.People;

/// <summary>Müşteri listesinin satırı.</summary>
public sealed record CustomerRow(
    Guid Id, string DisplayName, bool IsCompany, string IdentityNo, string Phone, string? Email, string? Address,
    int FarmCount, int AnimalCount, bool AllowsSms, bool AllowsWhatsApp, DateTime? ConsentGivenAt, bool IsActive)
{
    public string Type => IsCompany ? "Kurum" : "Şahıs";
    public string Status => IsActive ? "Aktif" : "Pasif";

    /// <summary>Ticari ileti izni: açık kanallar ve onay tarihi.</summary>
    public string Consent => (AllowsSms, AllowsWhatsApp) switch
    {
        (false, false) => "Onay yok",
        (true, false) => $"SMS ({ConsentGivenAt:dd.MM.yyyy})",
        (false, true) => $"WhatsApp ({ConsentGivenAt:dd.MM.yyyy})",
        _ => $"SMS + WhatsApp ({ConsentGivenAt:dd.MM.yyyy})"
    };
}

/// <summary>Ekleme ve düzenleme bilgileri; türe göre şahıs ya da kurum alanları kullanılır.</summary>
public sealed record CustomerForm
{
    public Guid? Id { get; init; }
    public bool IsCompany { get; init; }

    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? NationalId { get; init; }

    public string? Title { get; init; }
    public string? TaxNo { get; init; }
    public string? TaxOffice { get; init; }
    public string? ContactPerson { get; init; }

    public string Phone { get; init; } = "";
    public string? Email { get; init; }
    public string? Address { get; init; }
    public int DefaultDueDays { get; init; } = 30;
    public string? Note { get; init; }
    public bool AllowsSms { get; init; }
    public bool AllowsWhatsApp { get; init; }
    public byte[]? RowVersion { get; init; }
}
