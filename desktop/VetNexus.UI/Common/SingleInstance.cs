using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace VetNexus.UI.Common;

/// <summary>Aynı klasördeki uygulamanın tek kopya çalışması. Kurulu sürüm ile Visual Studio'daki sürüm ayrı sayılır.</summary>
internal static class SingleInstance
{
    private const int Restore = 9;

    public static string MutexName { get; } = @"Local\VetNexus-" + Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant())))[..16];

    /// <summary>Açık kopyanın penceresini (giriş ya da ana pencere) öne getirir.</summary>
    public static void ActivateRunning()
    {
        using var current = Process.GetCurrentProcess();
        var window = Process.GetProcessesByName(current.ProcessName)
            .Where(p => p.Id != current.Id && SamePath(p, current))
            .Select(p => p.MainWindowHandle)
            .FirstOrDefault(h => h != IntPtr.Zero);
        if (window == IntPtr.Zero) return;
        if (IsIconic(window)) ShowWindow(window, Restore);
        SetForegroundWindow(window);
    }

    private static bool SamePath(Process other, Process current)
    {
        try
        {
            return string.Equals(other.MainModule?.FileName, current.MainModule?.FileName, StringComparison.OrdinalIgnoreCase);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);
}
