using System.ComponentModel;
using System.Diagnostics;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace VetNexus.DataAccess.Seed;

/// <summary>
/// LocalDB örneğini açılıştan önce sağlam duruma getirir. Uygulama aynı anda birkaç kez açılınca LocalDB örneği ikinci bir
/// sunucu süreci başlatabilir; bu süreç kayıtta görünmez ama veritabanı dosyalarını tutar ve bir süre sonra örnek
/// "durdu" görünüp yeniden başlayamaz. Böyle artık süreçler kapatılır, örnek durmuşsa başlatılır.
/// </summary>
public static partial class LocalDbGuard
{
    private const string Prefix = @"(localdb)\";

    /// <summary>Bağlantı LocalDB'ye ise örnek adı, değilse null.</summary>
    public static string? InstanceName(string connectionString)
    {
        var source = new SqlConnectionStringBuilder(connectionString).DataSource.Trim();
        if (!source.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var name = source[Prefix.Length..].Trim();
        return name.Length > 0 ? name : null;
    }

    /// <summary>Sunucu sürecinin komut satırı bu örneğe ait ama kayıttaki sürece ait değilse artık süreçtir.</summary>
    /// <param name="livePipe">Kayıttaki sürecin adı (LOCALDB#…); örnek durmuşsa null, o zaman örneğin bütün süreçleri artıktır.</param>
    public static bool IsLeftover(string commandLine, string instance, string? livePipe)
    {
        if (commandLine.IndexOf($@"\Instances\{instance}\", StringComparison.OrdinalIgnoreCase) < 0) return false;
        var own = PipeName().Match(commandLine);
        return livePipe is null || !own.Success || !own.Value.Equals(livePipe, StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureRunning(string connectionString)
    {
        if (!OperatingSystem.IsWindows() || InstanceName(connectionString) is not { } instance) return;
        try
        {
            var livePipe = LivePipe(instance);
            var stopped = StopLeftovers(instance, livePipe);
            if (livePipe is null) RunTool("start", instance);
            if (stopped || livePipe is null) SqlConnection.ClearAllPools();
        }
        catch (Exception ex) when (ex is Win32Exception or ManagementException or InvalidOperationException or PlatformNotSupportedException)
        {
            // Araç ya da WMI yoksa sıradan bağlantı denenir; gerçek hata varsa Migrate gösterir.
        }
    }

    /// <summary>Çalışan örneğin süreç adı; örnek durmuşsa null.</summary>
    private static string? LivePipe(string instance)
    {
        var info = RunTool("info", instance);
        var match = PipeName().Match(info);
        return match.Success ? match.Value : null;
    }

    private static bool StopLeftovers(string instance, string? livePipe)
    {
        var stopped = false;
        using var search = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'sqlservr.exe'");
        foreach (var process in search.Get().Cast<ManagementObject>())
        {
            if (process["CommandLine"] is not string line || !IsLeftover(line, instance, livePipe)) continue;
            try
            {
                using var leftover = Process.GetProcessById(Convert.ToInt32(process["ProcessId"]));
                leftover.Kill();
                leftover.WaitForExit(5000);
                stopped = true;
            }
            catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException)
            {
                // Süreç bu arada kapanmış ya da başka kullanıcınınsa dokunulmaz.
            }
        }

        return stopped;
    }

    private static string RunTool(string verb, string instance)
    {
        var start = new ProcessStartInfo("sqllocaldb") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add(verb);
        start.ArgumentList.Add(instance);
        using var tool = Process.Start(start) ?? throw new InvalidOperationException("sqllocaldb başlatılamadı.");
        var output = tool.StandardOutput.ReadToEnd();
        tool.WaitForExit(30000);
        return output;
    }

    [GeneratedRegex(@"LOCALDB#[0-9A-F]+", RegexOptions.IgnoreCase)]
    private static partial Regex PipeName();
}
