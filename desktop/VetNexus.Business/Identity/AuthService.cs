namespace VetNexus.Business.Identity;

public interface IAuthService
{
    /// <summary>Kullanıcıyı doğrular ve oturumu başlatır.</summary>
    Result<SessionUser> Login(string userName, string password);
    void Logout();
    Result ChangePassword(string currentPassword, string newPassword, string newPasswordAgain);
}

internal sealed class AuthService(IUnitOfWorkFactory units, Session session, IClock clock) : IAuthService
{
    private const int MinPasswordLength = 6;
    private const string InvalidLogin = "Kullanıcı adı veya parola hatalı.";

    // Kullanıcı bulunamadığında da aynı süre harcansın; yanıt süresi kullanıcı adının varlığını ele vermesin.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

    public Result<SessionUser> Login(string userName, string password)
    {
        var validator = new Validator().Required(userName, "UserName", "Kullanıcı adı").Required(password, "Password", "Parola");
        if (!validator.IsValid) return validator.Fail<SessionUser>();

        using var uow = units.Create();
        var name = userName.Trim();
        var user = uow.Query<User>().Include(u => u.Veterinarian).Include(u => u.Customer).FirstOrDefault(u => u.UserName == name);
        var matches = BCrypt.Net.BCrypt.Verify(password, user?.PasswordHash ?? DummyHash);
        if (user is null || !matches) return Result<SessionUser>.Fail(InvalidLogin);
        // Müşteriye bağlı olmayan üretici hesabı hiçbir veriyi göremeyeceği için girişe izin verilmez.
        if (user.Role is Role.Farmer && user.CustomerId is null)
            return Result<SessionUser>.Fail("Bu üretici hesabı bir müşteriye bağlı değil. Kliniğe başvurun.");

        user.LastLoginAt = clock.Now;
        uow.SaveChanges();
        var displayName = user.Veterinarian?.FullName ?? (user.Role is Role.Farmer ? user.Customer?.DisplayName : null) ?? user.UserName;
        var sessionUser = new SessionUser(user.Id, user.UserName, user.Role, user.VeterinarianId, displayName, user.Role is Role.Farmer ? user.CustomerId : null);
        session.Start(sessionUser);
        return sessionUser;
    }

    public void Logout() => session.End();

    public Result ChangePassword(string currentPassword, string newPassword, string newPasswordAgain)
    {
        if (session.CurrentUser is not { } current) return Result.Fail("Oturum açık değil.");
        var validator = new Validator()
            .Required(currentPassword, "CurrentPassword", "Mevcut parola")
            .Check(newPassword.Length >= MinPasswordLength, "NewPassword", $"Yeni parola en az {MinPasswordLength} karakter olmalıdır.")
            .Check(newPassword == newPasswordAgain, "NewPasswordAgain", "Parolalar aynı değil.");
        if (!validator.IsValid) return validator.Fail();

        using var uow = units.Create();
        var user = uow.Find<User>(current.Id)!;
        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            return new Validator().Check(false, "CurrentPassword", "Mevcut parola hatalı.").Fail();
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        uow.SaveChanges();
        return Result.Ok("Parola değiştirildi.");
    }
}
