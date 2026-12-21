using VetNexus.Business.Clinic;
using VetNexus.Business.Reports;
using VetNexus.Business.Reproduction;
using VetNexus.UI.Modules.Animals;
using VetNexus.UI.Modules.Clinic;
using VetNexus.UI.Modules.Field;
using VetNexus.UI.Modules.Finance;
using VetNexus.UI.Modules.Laboratory;
using VetNexus.UI.Modules.Reproduction;
using VetNexus.UI.Modules.Stock;

namespace VetNexus.UI.Modules.Dashboard;

/// <summary>Açılış ekranı: günün ajandası, ilgilenilmesi gerekenler ve kliniğin özeti. Satıra çift tıklanınca ilgili sayfa açılır.</summary>
public sealed class DashboardPage : ModulePage
{
    private static readonly Dictionary<AlertTopic, Type> Pages = new()
    {
        [AlertTopic.Laboratory] = typeof(LaboratoryPage), [AlertTopic.Stock] = typeof(StockPage), [AlertTopic.Nitrogen] = typeof(SemenPage), [AlertTopic.Cheque] = typeof(ChequesPage),
        [AlertTopic.Consent] = typeof(InpatientsPage), [AlertTopic.Feast] = typeof(WithdrawalsPage), [AlertTopic.Risk] = typeof(RegionalRiskPage), [AlertTopic.FieldPlan] = typeof(FieldPlanPage)
    };

    private readonly IDashboardService _service;
    private readonly StatCards _cards = new("Bugünkü randevu", "Gecikmiş koruyucu işlem", "Yatan hayvan", "Arınmadaki hayvan", "Azalan stok", "Açık alacak");
    private readonly DataGrid _agenda = new(), _alerts = new(), _groups = new(), _reproduction = new();
    private readonly BarChart _aging = new("{V:N0} TL");

    public DashboardPage(IDashboardService service, Navigator navigator) : base("Gösterge paneli")
    {
        _service = service;
        Command("Yenile", Reload);

        _agenda.Column("Saat", nameof(AppointmentRow.StartsAt), 45, "HH:mm").Column("Müşteri", nameof(AppointmentRow.Customer), 100).Column("Veteriner", nameof(AppointmentRow.Veterinarian), 95)
            .Column("Şikayet", nameof(AppointmentRow.Complaint), 130).Wrap(nameof(AppointmentRow.Complaint));
        _agenda.RowColor = row => row is AppointmentRow { Urgency: Entities.Urgency.Emergency } ? Theme.ErrorBack : null;
        _agenda.RowActivated += (_, _) => navigator.Open<AppointmentsPage>();
        _alerts.Column("Konu", nameof(DashboardAlert.Topic), 85).Column("Uyarı", nameof(DashboardAlert.Text), 330).AtLeast(nameof(DashboardAlert.Topic), 105).Wrap(nameof(DashboardAlert.Text));
        _alerts.RowColor = row => row is DashboardAlert { IsUrgent: true } ? Theme.ErrorBack : null;
        _alerts.RowActivated += (_, _) => WithSelected<DashboardAlert>(_alerts, a => navigator.Open(Pages[a.Topic]));
        _groups.Column("Grup", nameof(GroupSummary.Group), 80).Column("Kayıt", nameof(GroupSummary.Animals), 50, "N0").Column("Gecikmiş", nameof(GroupSummary.Overdue), 60, "N0")
            .Column("Doğum", nameof(GroupSummary.Births), 55, "N0");
        _groups.RowActivated += (_, _) => navigator.Open<AnimalsPage>();
        _reproduction.Date("Tarih", nameof(ReproductionTask.Date)).Column("İş", nameof(ReproductionTask.Type), 100).Column("Hayvan", nameof(ReproductionTask.Animal), 95);
        _reproduction.RowActivated += (_, _) => navigator.Open<ReproductionPage>();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
        foreach (var width in new[] { 34F, 36F, 30F }) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        for (var i = 0; i < 2; i++) layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.Controls.Add(Section("Bugünün ajandası", _agenda), 0, 0);
        layout.Controls.Add(Section("Üreme: gecikenler ve önümüzdeki 7 gün", _reproduction), 0, 1);
        var alerts = Section("İlgilenilmesi gerekenler", _alerts);
        layout.Controls.Add(alerts, 1, 0);
        layout.SetRowSpan(alerts, 2);
        layout.Controls.Add(Section("Hayvan varlığı (doğum: 7 gün içinde)", _groups), 2, 0);
        layout.Controls.Add(Section("Alacak yaşlandırma", _aging), 2, 1);
        Body.Controls.Add(layout);
        Body.Controls.Add(_cards);
    }

    private static Panel Section(string title, Control content)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 8) };
        var caption = Theme.Label(title, Theme.SectionFont, Theme.Primary);
        caption.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        (caption.Dock, caption.Height) = (DockStyle.Top, 28);
        content.Dock = DockStyle.Fill;
        panel.Controls.Add(content);
        panel.Controls.Add(caption);
        return panel;
    }

    public override void Reload() => Fetch(_service.Get, data =>
    {
        var account = data.Account;
        _cards.Set(0, data.Agenda.Count.ToString("N0"), $"{data.Agenda.Count(a => a.IsPlanned)} randevu bekliyor");
        _cards.Set(1, data.OverdueProcedures.ToString("N0"), $"Bu hafta {data.ProceduresThisWeek:N0} işlem", data.OverdueProcedures > 0);
        _cards.Set(2, data.Inpatients.ToString("N0"), "Klinikte");
        _cards.Set(3, data.InWithdrawal.ToString("N0"), "Süt, et ya da yumurta yasaklı");
        _cards.Set(4, data.LowStock.ToString("N0"), "Azalan ya da SKT'si yaklaşan", data.LowStock > 0);
        _cards.Set(5, account.OpenReceivables.ToMoney(), $"Vadesi geçen {account.Overdue.ToMoney()}", account.Overdue > 0);
        _agenda.SetRows(data.Agenda);
        _alerts.SetRows(data.Alerts);
        _groups.SetRows(data.Groups);
        _reproduction.SetRows(data.Reproduction);
        _aging.SetBars(data.Aging.Select(b => (b.Label, b.Amount)));
        Idle($"{DateTime.Now.ToText()} itibarıyla. Ayrıntı için satıra çift tıklayın.");
    });
}
