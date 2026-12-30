namespace VetNexus.Business.Common;

/// <summary>Oturumdaki kullanıcının servislerin ve ekranların bildiği bilgisi.</summary>
/// <param name="CustomerId">Üretici hesabında hesabın bağlı olduğu müşteri; diğer rollerde boş.</param>
public sealed record SessionUser(Guid Id, string UserName, Role Role, Guid? VeterinarianId, string DisplayName, Guid? CustomerId = null);

public interface ICurrentUser
{
    SessionUser? CurrentUser { get; }
    bool Can(Permission permission);
}

/// <summary>Uygulama tek kullanıcılı çalıştığı için oturum bellekte tek nesnede tutulur.</summary>
public sealed class Session : ICurrentUser
{
    public SessionUser? CurrentUser { get; private set; }
    public bool Can(Permission permission) => CurrentUser?.Role.Has(permission) ?? false;
    public void Start(SessionUser user) => CurrentUser = user;
    public void End() => CurrentUser = null;
}
