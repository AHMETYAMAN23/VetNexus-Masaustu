namespace VetNexus.Entities;

/// <summary>Hayvan ya da işletme sahibi müşteri. Şahıs ve kurum tek tabloda tutulur.</summary>
public abstract class Customer : BaseEntity, ISoftDelete
{
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public string? Address { get; set; }
    public int DefaultDueDays { get; set; } = 30;
    public Guid? PreferredVeterinarianId { get; set; }
    public Veterinarian? PreferredVeterinarian { get; set; }
    public string? Note { get; set; }

    public bool AllowsSms { get; set; }
    public bool AllowsWhatsApp { get; set; }
    public DateTime? ConsentGivenAt { get; set; }

    /// <summary>Ad soyad ya da unvan. Sorgulanabilsin diye sütunda da saklanır.</summary>
    public abstract string DisplayName { get; protected set; }

    /// <summary>TCKN ya da vergi numarası.</summary>
    public abstract string IdentityNo { get; protected set; }

    public List<Farm> Farms { get; set; } = [];

    /// <summary>İzin değişikliğini işler: yeni açılan kanal onay tarihini yeniler, hepsi kapanınca tarih silinir.</summary>
    public void SetConsent(bool sms, bool whatsApp, DateTime now)
    {
        var opened = (sms && !AllowsSms) || (whatsApp && !AllowsWhatsApp);
        AllowsSms = sms;
        AllowsWhatsApp = whatsApp;
        if (!sms && !whatsApp) ConsentGivenAt = null;
        else if (opened || ConsentGivenAt is null) ConsentGivenAt = now;
    }

    public bool Allows(MessageChannel channel) => channel == MessageChannel.Sms ? AllowsSms : AllowsWhatsApp;
}

public class PersonCustomer : Customer
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string NationalId { get; set; } = "";

    public override string DisplayName { get => $"{FirstName} {LastName}".Trim(); protected set { } }
    public override string IdentityNo { get => NationalId; protected set { } }
}

public class CompanyCustomer : Customer
{
    public string Title { get; set; } = "";
    public string TaxNo { get; set; } = "";
    public string? TaxOffice { get; set; }
    public string? ContactPerson { get; set; }

    public override string DisplayName { get => Title; protected set { } }
    public override string IdentityNo { get => TaxNo; protected set { } }
}
