using VetNexus.UI.Modules.Animals;
using VetNexus.UI.Modules.People;

namespace VetNexus.UI.Common;

/// <param name="Title">Menüde görünen ad.</param>
/// <param name="Page">Açılacak <see cref="ModulePage"/> tipi.</param>
/// <param name="Permission">Boşsa bütün roller görür.</param>
public sealed record MenuEntry(string Title, Type Page, Permission? Permission = null);

public sealed record MenuGroup(string Title, params MenuEntry[] Entries);

/// <summary>Sol menünün tek tanımı. Sıra web uygulamasındaki gibidir.</summary>
public static class Navigation
{
    public static readonly IReadOnlyList<MenuGroup> Groups =
    [
        new("Kayıtlar",
            new MenuEntry("Müşteriler", typeof(CustomersPage)),
            new MenuEntry("İşletmeler", typeof(FarmsPage)),
            new MenuEntry("Hayvanlar", typeof(AnimalsPage))),
        new("Yönetim", new MenuEntry("Veterinerler", typeof(VeterinariansPage)))
    ];
}
