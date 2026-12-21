using VetNexus.Business.Common;
using VetNexus.Business.Identity;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class AuthServiceTests(TestDatabase database) : ServiceTest(database)
{
    private static readonly string NewPassword = Guid.NewGuid().ToString("N");
    private IAuthService Auth => Get<IAuthService>();

    [Fact]
    public void Admin_can_log_in_and_session_is_filled()
    {
        var user = Ok(Auth.Login("admin", TestDatabase.AdminPassword));
        Assert.Equal(Role.Administrator, user.Role);
        Assert.Equal(user, Get<Session>().CurrentUser);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("yok")]
    public void Wrong_user_or_password_gives_the_same_message(string user) =>
        Fails(Auth.Login(user, "yanlis"), "Kullanıcı adı veya parola hatalı.");

    [Fact]
    public void Password_change_requires_current_password_and_minimum_length()
    {
        Ok(Auth.Login("sekreter", TestDatabase.DemoPassword));
        Fails(Auth.ChangePassword("yanlis", NewPassword, NewPassword), "Mevcut parola hatalı");
        Fails(Auth.ChangePassword(TestDatabase.DemoPassword, "kisa", "kisa"), "en az 6");
        Fails(Auth.ChangePassword(TestDatabase.DemoPassword, NewPassword, NewPassword + "x"), "aynı değil");
        Ok(Auth.ChangePassword(TestDatabase.DemoPassword, NewPassword, NewPassword));
        Fails(Auth.Login("sekreter", TestDatabase.DemoPassword), "hatalı");
        Ok(Auth.Login("sekreter", NewPassword));
        Ok(Auth.ChangePassword(NewPassword, TestDatabase.DemoPassword, TestDatabase.DemoPassword));
    }

    [Theory]
    [InlineData(Role.Administrator, Permission.ManageSettings, true)]
    [InlineData(Role.Veterinarian, Permission.ManageSettings, false)]
    [InlineData(Role.Veterinarian, Permission.ExitAnimals, true)]
    [InlineData(Role.Secretary, Permission.ExitAnimals, false)]
    [InlineData(Role.Secretary, Permission.EditCustomers, true)]
    [InlineData(Role.Veterinarian, Permission.EditCustomers, false)]
    [InlineData(Role.Farmer, Permission.EditRecords, false)]
    public void Role_permissions_match_the_analysis(Role role, Permission permission, bool expected) =>
        Assert.Equal(expected, role.Has(permission));
}
