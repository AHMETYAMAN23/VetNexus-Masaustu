namespace VetNexus.Entities;

/// <summary>Uygulamaya giriş yapan kullanıcı.</summary>
public class User : BaseEntity, ISoftDelete
{
    public string UserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public Role Role { get; set; }
    public Guid? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
