namespace VetNexus.UI.Common;

/// <summary>Yakalanmamış hataları günlüğe yazar ve kullanıcıya anlaşılır bir mesaj gösterir.</summary>
public static class GlobalExceptionHandler
{
    private static readonly string LogDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VetNexus", "logs");

    public static void Register()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Handle(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Handle(e.ExceptionObject as Exception);
    }

    public static void Handle(Exception? exception)
    {
        var path = Log(exception);
        DevExpress.XtraEditors.XtraMessageBox.Show(Describe(exception) + (path is null ? "" : $"\n\nAyrıntılar: {path}"),
            "Beklenmeyen hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static string Describe(Exception? exception)
    {
        for (var ex = exception; ex is not null; ex = ex.InnerException)
        {
            if (ex.GetType().Name == "SqlException")
                return "Veritabanına ulaşılamadı ya da işlem tamamlanamadı. SQL Server LocalDB'nin kurulu ve çalışır olduğunu kontrol edin.";
        }

        return "İşlem sırasında beklenmeyen bir hata oluştu. Yaptığınız son değişiklik kaydedilmemiş olabilir.";
    }

    private static string? Log(Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var path = Path.Combine(LogDirectory, $"vetnexus-{DateTime.Now:yyyyMMdd}.log");
            File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}");
            return path;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null; // Günlük yazılamıyorsa kullanıcı yine de hatayı görmeli.
        }
    }
}
