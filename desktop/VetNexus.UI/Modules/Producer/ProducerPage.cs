using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.Business.Producer;

namespace VetNexus.UI.Modules.Producer;

/// <summary>
/// Üretici (çiftçi) hesabının tek sayfası: kendi işletmeleri, hayvanları ve sağlık geçmişleri, aşı ve parazit takvimi,
/// arınmadaki hayvanlar, kliniğe borcu ve randevuları. Kayıtlar salt okunurdur; üretici yalnız randevu talebi gönderebilir.
/// </summary>
public sealed class ProducerPage : ModulePage
{
    private readonly IProducerService _service;
    private readonly StatCards _cards = new("Hayvan", "Kliniğe borç", "Geciken bakım", "30 gün içinde", "Arınmada");
    private readonly DataGrid _farms = new(), _animals = new(), _history = new(), _care = new(), _withdrawals = new(), _statement = new(),
        _aging = new(), _appointments = new();
    private readonly SearchControl _search;
    private readonly LabelControl _historyTitle = Theme.Label("Bir hayvan seçin.", Theme.BoldFont, Theme.Primary);
    private readonly SimpleButton _withdraw;

    public ProducerPage(IProducerService service) : base("Çiftliğim")
    {
        _service = service;

        _farms.Column("İşletme", nameof(ProducerFarm.Name), 150).Column("Tür", nameof(ProducerFarm.Type), 80).Column("İşletme no", nameof(ProducerFarm.FarmNo), 90)
            .Column("Yer", nameof(ProducerFarm.Place), 130).Column("Sorumlu veteriner", nameof(ProducerFarm.Veterinarian), 110)
            .Column("Hayvan", nameof(ProducerFarm.AnimalCount), 50, right: true);

        var animalBar = Bar();
        _search = Search("Küpe, ad ya da ırk ara", bar: animalBar, onSearch: LoadAnimals);
        _animals.Column("Kimlik", nameof(AnimalRow.Identity), 95).Column("Tür", nameof(AnimalRow.Kind), 55).Column("Irk", nameof(AnimalRow.Breed), 80)
            .Column("Yaş", nameof(AnimalRow.Age), 55).Column("Durum", nameof(AnimalRow.Reproduction), 100).Column("Uyarı", nameof(AnimalRow.Warning), 130);
        _animals.RowColor = row => row is AnimalRow { Withdrawal.Length: > 0 } ? Theme.ErrorBack : null;
        _animals.SelectionChanged += (_, _) => LoadHistory();
        _history.Time("Tarih", nameof(AnimalEvent.Date)).Column("Tür", nameof(AnimalEvent.Type), 70).Column("Açıklama", nameof(AnimalEvent.Description), 220)
            .Column("Veteriner", nameof(AnimalEvent.Veterinarian), 90).Wrap(nameof(AnimalEvent.Description));
        _historyTitle.Dock = DockStyle.Top;
        _historyTitle.Padding = new Padding(0, 4, 0, 6);
        var historyPanel = new Panel();
        _history.Dock = DockStyle.Fill;
        historyPanel.Controls.Add(_history);
        historyPanel.Controls.Add(_historyTitle);

        _care.Column("Hayvan", nameof(PreventiveRow.Animal), 90).Column("Tür", nameof(PreventiveRow.Kind), 55).Column("Uygulama", nameof(PreventiveRow.Procedure), 150)
            .Column("Grup", nameof(PreventiveRow.Type), 70).Date("Son yapılan", nameof(PreventiveRow.LastDate)).Date("Sıradaki", nameof(PreventiveRow.NextDate))
            .Column("Kalan", nameof(PreventiveRow.Remaining), 70).Column("Ürün", nameof(PreventiveRow.Product), 110);
        _care.RowColor = row => row switch
        {
            PreventiveRow { IsOverdue: true } => Theme.ErrorBack,
            PreventiveRow { DaysLeft: <= 7 } => Theme.WarningBack,
            _ => null
        };

        _withdrawals.Column("Hayvan", nameof(WithdrawalRow.Animal), 95).Column("Tür", nameof(WithdrawalRow.Kind), 50)
            .Column("Süt kullanılamaz", nameof(WithdrawalRow.Milk), 110).Column("Et kullanılamaz", nameof(WithdrawalRow.Meat), 110)
            .Column("Yumurta kullanılamaz", nameof(WithdrawalRow.Egg), 110).Column("İlaç", nameof(WithdrawalRow.Medicines), 150)
            .Column("Tanı", nameof(WithdrawalRow.Diagnoses), 130);
        var footnote = Theme.Label(IWithdrawalService.Footnote, Theme.SmallFont, Theme.MutedText);
        footnote.Dock = DockStyle.Bottom;
        footnote.Padding = new Padding(0, 6, 0, 0);

        var accountBar = Bar();
        ExcelCommand(_statement, accountBar);
        _statement.Time("Tarih", nameof(StatementLine.Date)).Column("Açıklama", nameof(StatementLine.Description), 260)
            .Money("Borç", nameof(StatementLine.Debt)).Money("Ödeme", nameof(StatementLine.Payment)).Money("Bakiye", nameof(StatementLine.Balance));
        _aging.Column("Vade durumu", nameof(AgingBucket.Label), 120).Money("Tutar", nameof(AgingBucket.Amount));

        var appointmentBar = Bar();
        Command("Randevu talebi", RequestAppointment, ButtonKind.Primary, bar: appointmentBar);
        _withdraw = Command("Talebi geri çek", WithdrawRequest, ButtonKind.Danger, bar: appointmentBar);
        var appointmentNote = Theme.Label("Talebiniz klinik onaylayınca kesinleşir. Onaylanmış randevuyu değiştirmek için kliniği arayın.",
            Theme.SmallFont, Theme.MutedText);
        appointmentNote.Margin = new Padding(8, 11, 0, 0);
        appointmentBar.Controls.Add(appointmentNote);
        _appointments.Time("Tarih", nameof(ProducerAppointment.StartsAt)).Column("Hayvan", nameof(ProducerAppointment.Animal), 90)
            .Column("Veteriner", nameof(ProducerAppointment.Veterinarian), 100).Column("Şikayet / istek", nameof(ProducerAppointment.Complaint), 220)
            .Column("Yer", nameof(ProducerAppointment.Place), 50).Column("Durum", nameof(ProducerAppointment.Status), 90)
            .Column("Not", nameof(ProducerAppointment.CancelReason), 140);
        _appointments.RowColor = row => row is ProducerAppointment { IsRequested: true } ? Theme.WarningBack : null;
        _appointments.SelectionChanged += (_, _) => _withdraw.Enabled = _appointments.Selected<ProducerAppointment>() is { IsRequested: true };

        var tabs = Tabs();
        Tab(tabs, "Hayvanlarım ve sağlık geçmişi", Split(_animals, historyPanel, 440), animalBar);
        Tab(tabs, "Aşı ve parazit takvimi", _care);
        Tab(tabs, "Arınmadakiler", _withdrawals, footnote);
        Tab(tabs, "Hesabım", Split(_statement, _aging, 260), accountBar);
        Tab(tabs, "Randevularım", _appointments, appointmentBar);
        Tab(tabs, "İşletmelerim", _farms);
        Body.Controls.Add(tabs);
        Body.Controls.Add(_cards);
    }

    public override void Reload()
    {
        // Sayfa yalnız son isteğin sonucunu gösterdiği için bütün sekmeler tek istekte yüklenir.
        var search = _search.Text;
        Fetch(() => (Overview: _service.Overview(), Care: _service.CareSchedule(), Withdrawals: _service.Withdrawals(), Account: _service.Account(),
            Appointments: _service.Appointments(), Animals: _service.Animals(search)), data =>
        {
            _animals.SetRows(data.Animals);
            LoadHistory();
            var o = data.Overview;
            _cards.Set(0, o.AnimalCount.ToString("N0"), $"{o.Farms.Count} işletmede");
            _cards.Set(1, o.Balance.ToString("N2") + " ₺", o.Balance > 0 ? "Ödenecek tutar" : "Borç yok", o.Balance > 0);
            _cards.Set(2, o.OverdueCare.ToString("N0"), "Aşı, parazit ve diğer", o.OverdueCare > 0);
            _cards.Set(3, o.UpcomingCare.ToString("N0"), "Yaklaşan uygulama");
            _cards.Set(4, o.InWithdrawal.ToString("N0"), "Sütü ya da eti kullanılamaz", o.InWithdrawal > 0);
            _farms.SetRows(o.Farms);
            _care.SetRows(data.Care);
            _withdrawals.SetRows(data.Withdrawals);
            _statement.SetRows(data.Account.IsSuccess ? data.Account.Value!.Statement : []);
            _aging.SetRows(data.Account.IsSuccess ? data.Account.Value!.Aging : []);
            _appointments.SetRows(data.Appointments);
            _withdraw.Enabled = _appointments.Selected<ProducerAppointment>() is { IsRequested: true };
            Idle($"{o.Customer} · {o.Farms.Count} işletme · {o.AnimalCount:N0} hayvan");
        });
    }

    /// <summary>Arama kutusu değişince yalnız hayvan listesi yenilenir.</summary>
    private void LoadAnimals()
    {
        var search = _search.Text;
        Fetch(() => _service.Animals(search), rows =>
        {
            _animals.SetRows(rows);
            LoadHistory();
        });
    }

    private void LoadHistory()
    {
        if (_animals.Selected<AnimalRow>() is not { } animal)
        {
            _historyTitle.Text = "Bir hayvan seçin.";
            _history.SetRows<AnimalEvent>([]);
            return;
        }

        var details = _service.AnimalHistory(animal.Id);
        _historyTitle.Text = $"{animal.Identity} · sağlık geçmişi";
        _history.SetRows(details.IsSuccess ? details.Value!.History.OrderByDescending(e => e.Date).ToList() : new List<AnimalEvent>());
    }

    private void RequestAppointment()
    {
        var animals = _service.Animals().Select(a => (a.Id, $"{a.Identity} · {a.Kind.Text()}")).ToList();
        Open(new AppointmentRequestDialog(_service, animals, _animals.Selected<AnimalRow>()?.Id));
    }

    private void WithdrawRequest()
    {
        if (_appointments.Selected<ProducerAppointment>() is { IsRequested: true } row)
            Execute(() => _service.WithdrawRequest(row.Id), $"{row.StartsAt.ToText()} tarihli randevu talebiniz geri çekilecek. Emin misiniz?");
    }
}

/// <summary>Üreticinin randevu talebi; veteriner sistem tarafından seçilir, talep klinikte onaylanır.</summary>
public sealed class AppointmentRequestDialog : EditDialog
{
    private readonly IProducerService _service;
    private readonly Choice<Guid?> _animal;
    private readonly DateTimeInput _startsAt;
    private readonly MemoEdit _complaint;
    private readonly CheckEdit _isFieldVisit;

    public AppointmentRequestDialog(IProducerService service, IEnumerable<(Guid Id, string Text)> animals, Guid? animalId)
        : base("Randevu talebi", columns: 1, saveText: "Talebi gönder")
    {
        _service = service;
        Note("Seçtiğiniz saatte işletmenizin sorumlu veterineri, o dolu ise hayvanınıza bakan başka bir veteriner atanır. "
            + "Saat uygun değilse en yakın boş saatler gösterilir.");
        _animal = Add(nameof(AppointmentRequest.AnimalId), "Hayvan (genel ziyaret için boş bırakın)",
            new Choice<Guid?>().Fill(animals.Select(a => ((Guid?)a.Id, a.Text)), "Genel ziyaret / sürü"));
        _animal.Value = animalId;
        var tomorrow = DateTime.Today.AddDays(1).AddHours(10);
        _startsAt = Add(nameof(AppointmentRequest.StartsAt), "Tarih ve saat", new DateTimeInput(tomorrow), true);
        _complaint = MemoField(nameof(AppointmentRequest.Complaint), "Şikayet ya da istek", required: true);
        _isFieldVisit = CheckField(nameof(AppointmentRequest.IsFieldVisit), "Veteriner çiftliğe gelsin (saha ziyareti)");
    }

    protected override Result Save() => _service.RequestAppointment(new AppointmentRequest
    {
        AnimalId = _animal.Value, StartsAt = _startsAt.Value, Complaint = _complaint.Text, IsFieldVisit = _isFieldVisit.Checked
    });
}
