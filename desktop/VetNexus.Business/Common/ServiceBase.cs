using Microsoft.Data.SqlClient;
using VetNexus.Business.Producer;

namespace VetNexus.Business.Common;

/// <summary>Bütün servislerin ortak bağımlılıkları.</summary>
public sealed record ServiceContext(IUnitOfWorkFactory Units, ICurrentUser User, IClock Clock);

/// <summary>
/// Servislerin ortak iskeleti: her çağrı kendi iş biriminde çalışır, yazma işlemleri yetki denetiminden geçer ve
/// veritabanı hataları Türkçe <see cref="Result"/> mesajına çevrilir.
/// </summary>
public abstract class ServiceBase(ServiceContext context)
{
    protected const string NotFound = "Kayıt bulunamadı. Listeyi yenileyin.";
    private const string Forbidden = "Bu işlem için yetkiniz yok.";

    protected IUnitOfWorkFactory Units => context.Units;
    protected ICurrentUser User => context.User;
    protected DateTime Now => context.Clock.Now;
    protected DateOnly Today => context.Clock.Today;
    protected Guid? CurrentUserId => context.User.CurrentUser?.Id;

    protected T Read<T>(Func<IUnitOfWork, T> query)
    {
        // Üretici yalnız kendi verisini görür: klinik servislerine ancak üretici servisi, kayıtları süzmek üzere açtığında ulaşır.
        if (User.CurrentUser?.Role is Role.Farmer && !ProducerScope.IsOpen)
            throw new UnauthorizedAccessException("Üretici hesabı klinik kayıtlarını göremez.");
        using var uow = Units.Create();
        return query(uow);
    }

    protected Result Write(Permission permission, Func<IUnitOfWork, Result> action)
    {
        if (!User.Can(permission)) return Result.Fail(Forbidden);
        using var uow = Units.Create();
        try
        {
            var result = action(uow);
            if (result.IsSuccess) uow.SaveChanges();
            return result;
        }
        catch (Exception ex) when (Translate(ex) is { } message)
        {
            return Result.Fail(message);
        }
    }

    protected Result<T> Write<T>(Permission permission, Func<IUnitOfWork, Result<T>> action)
    {
        if (!User.Can(permission)) return Result<T>.Fail(Forbidden);
        using var uow = Units.Create();
        try
        {
            var result = action(uow);
            if (result.IsSuccess) uow.SaveChanges();
            return result;
        }
        catch (Exception ex) when (Translate(ex) is { } message)
        {
            return Result<T>.Fail(message);
        }
    }

    /// <summary>Kullanıcının düzeltebileceği veritabanı hatası için mesaj; beklenmeyen hatada null.</summary>
    private static string? Translate(Exception exception) => exception switch
    {
        DataAccess.Repositories.ConcurrencyException => exception.Message,
        DbUpdateException { InnerException: SqlException sql } => sql.Number switch
        {
            2601 or 2627 => "Aynı bilgilerle kayıtlı başka bir kayıt var.",
            547 => "Kayıt başka kayıtlarla ilişkili olduğu için işlem yapılamadı.",
            _ => null
        },
        _ => null
    };

    protected static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
