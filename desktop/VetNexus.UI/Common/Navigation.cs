namespace VetNexus.UI.Common;

/// <param name="Permission">Boşsa bütün roller görür.</param>
public sealed record MenuEntry(string Title, string Icon, Type Page, Permission? Permission = null);

/// <summary>Sol menünün tek tanımı. Sıra ve gruplama web uygulamasındaki gibidir; null ayırıcıdır.</summary>
public static class Navigation
{
    public static readonly IReadOnlyList<MenuEntry?> Entries =
    [
    ];
}
