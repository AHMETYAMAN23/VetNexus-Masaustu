using VetNexus.Business.Common;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;

namespace VetNexus.Tests.Infrastructure;

/// <summary>Servis senaryolarının temeli; varsayılan olarak yönetici oturumuyla çalışır.</summary>
[Collection(DatabaseCollection.Name)]
public abstract class ServiceTest
{
    private readonly TestDatabase _database;

    protected ServiceTest(TestDatabase database)
    {
        _database = database;
        LoginAs(Role.Administrator);
    }

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
    protected T Get<T>() where T : notnull => _database.Get<T>();

    protected void LoginAs(Role role)
    {
        using var uow = Get<IUnitOfWorkFactory>().Create();
        var user = uow.Query<User>().First(u => u.Role == role);
        Get<Session>().Start(new SessionUser(user.Id, user.UserName, user.Role, user.VeterinarianId, user.UserName));
    }

    protected T Db<T>(Func<IUnitOfWork, T> query)
    {
        using var uow = Get<IUnitOfWorkFactory>().Create();
        return query(uow);
    }

    protected static T Ok<T>(Result<T> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value;
    }

    protected static void Ok(Result result) => Assert.True(result.IsSuccess, result.Message);

    protected static void Fails(Result result, string expected)
    {
        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Message);
    }
}
