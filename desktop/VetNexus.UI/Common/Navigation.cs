using VetNexus.UI.Modules.Animals;
using VetNexus.UI.Modules.Assistant;
using VetNexus.UI.Modules.Clinic;
using VetNexus.UI.Modules.Dashboard;
using VetNexus.UI.Modules.Field;
using VetNexus.UI.Modules.Finance;
using VetNexus.UI.Modules.Laboratory;
using VetNexus.UI.Modules.Messaging;
using VetNexus.UI.Modules.People;
using VetNexus.UI.Modules.Producer;
using VetNexus.UI.Modules.Preventive;
using VetNexus.UI.Modules.Reports;
using VetNexus.UI.Modules.Reproduction;
using VetNexus.UI.Modules.Settings;
using VetNexus.UI.Modules.Stock;

namespace VetNexus.UI.Common;

/// <param name="Title">Menüde görünen ad.</param>
/// <param name="Page">Açılacak <see cref="ModulePage"/> tipi.</param>
/// <param name="Permission">Boşsa kliniğin kullanıcıları (üretici dışındaki roller) görür.</param>
public sealed record MenuEntry(string Title, Type Page, Permission? Permission = null);

public sealed record MenuGroup(string Title, params MenuEntry[] Entries);

/// <summary>Sol menünün tek tanımı. Sıra web uygulamasındaki gibidir.</summary>
public static class Navigation
{
    /// <summary>Üretici yalnız kendi sayfasını, klinik kullanıcıları yalnız klinik sayfalarını görür.</summary>
    public static bool CanSee(this MenuEntry entry, ICurrentUser user) => user.Can(entry.Permission ?? Permission.ViewClinic);

    public static readonly IReadOnlyList<MenuGroup> Groups =
    [
        new("Üretici",
            new MenuEntry("Çiftliğim", typeof(ProducerPage), Permission.ViewOwnFarm)),
        new("Genel",
            new MenuEntry("Gösterge paneli", typeof(DashboardPage)),
            new MenuEntry("Raporlar", typeof(ReportsPage))),
        new("Kayıtlar",
            new MenuEntry("Müşteriler", typeof(CustomersPage)),
            new MenuEntry("İşletmeler", typeof(FarmsPage)),
            new MenuEntry("Hayvanlar", typeof(AnimalsPage))),
        new("Klinik",
            new MenuEntry("Randevular", typeof(AppointmentsPage)),
            new MenuEntry("Muayene ve tedavi", typeof(ExaminationsPage)),
            new MenuEntry("Arınma takvimi", typeof(WithdrawalsPage)),
            new MenuEntry("Koruyucu hekimlik", typeof(PreventivePage)),
            new MenuEntry("Toplu işlem", typeof(BulkApplicationPage)),
            new MenuEntry("Operasyon ve yatış", typeof(InpatientsPage)),
            new MenuEntry("Üreme ve tohumlama", typeof(ReproductionPage)),
            new MenuEntry("Süt verimi", typeof(MilkPage)),
            new MenuEntry("Antibiyogram ve direnç", typeof(AntibiogramPage)),
            new MenuEntry("Laboratuvar", typeof(LaboratoryPage)),
            new MenuEntry("Egzotik takip", typeof(ExoticPage))),
        new("Saha",
            new MenuEntry("Saha planı", typeof(FieldPlanPage)),
            new MenuEntry("Bölgesel risk", typeof(RegionalRiskPage))),
        new("Finans",
            new MenuEntry("Cari hesap", typeof(AccountsPage)),
            new MenuEntry("Hesap hareketleri", typeof(AccountEntriesPage)),
            new MenuEntry("Çek ve senetler", typeof(ChequesPage)),
            new MenuEntry("Kasa ve giderler", typeof(CashPage))),
        new("Depo",
            new MenuEntry("Depo", typeof(StockPage)),
            new MenuEntry("Stok hareketleri", typeof(StockMovementsPage)),
            new MenuEntry("Boğalar ve azot tankları", typeof(SemenPage)),
            new MenuEntry("ATS dışa aktarım", typeof(VaccineExportPage))),
        new("Yönetim",
            new MenuEntry("Klinik asistanı", typeof(AssistantPage)),
            new MenuEntry("Mesajlar", typeof(MessagesPage)),
            new MenuEntry("Veterinerler", typeof(VeterinariansPage)),
            new MenuEntry("Hizmet fiyatları", typeof(ServicePricesPage), Permission.ManageSettings),
            new MenuEntry("Ayarlar", typeof(SettingsPage), Permission.ManageSettings))
    ];
}
