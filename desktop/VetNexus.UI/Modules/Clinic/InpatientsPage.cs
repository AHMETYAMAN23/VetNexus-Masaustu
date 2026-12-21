using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Messaging;
using VetNexus.Business.People;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Operasyonlar, yatan hayvanlar ve taburcu işlemleri.</summary>
public sealed class InpatientsPage : ModulePage
{
    private readonly ISurgeryService _surgeries;
    private readonly IHospitalizationService _stays;
    private readonly IConsentService _consents;
    private readonly IDischargeService _discharges;
    private readonly IMessageService _messages;
    private readonly IAnimalService _animals;
    private readonly IVeterinarianService _veterinarians;
    private readonly Guid? _currentVeterinarianId;
    private readonly DataGrid _surgeryGrid = new(), _surgeryInfo = new(), _activeGrid = new(), _notes = new(), _dischargedGrid = new();
    private readonly DateInput _from, _to;
    private readonly SearchControl _search;
    private readonly SimpleButton _edit, _surgeryConsent, _start, _finish, _delete, _note, _stayConsent, _discharge, _instruction, _deleteStay, _dischargedInstruction, _dischargedConsent;

    public InpatientsPage(ISurgeryService surgeries, IHospitalizationService stays, IConsentService consents, IDischargeService discharges, IMessageService messages, IAnimalService animals,
        IVeterinarianService veterinarians, IReportService reports, ICurrentUser user) : base("Operasyon ve yatış")
    {
        (_surgeries, _stays, _consents, _discharges, _messages, _animals, _veterinarians) = (surgeries, stays, consents, discharges, messages, animals, veterinarians);
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        var canEdit = user.Can(Permission.EditRecords);
        Command("Yeni operasyon", () => Open(new SurgeryDialog(_surgeries, _animals, _veterinarians,
            new SurgeryForm { Date = DateTime.Today.AddHours(DateTime.Now.Hour + 1), VeterinarianId = _currentVeterinarianId })), ButtonKind.Primary, canEdit);
        Command("Yatışa al", () => Open(new AdmissionDialog(_stays, _animals, _veterinarians, _currentVeterinarianId)), visible: canEdit);

        _surgeryGrid.Time("Tarih", nameof(SurgeryRow.Date)).Column("Hayvan", nameof(SurgeryRow.Animal), 90).Column("İşletme / sahip", nameof(SurgeryRow.Owner), 120)
            .Column("Operasyon", nameof(SurgeryRow.Type), 115).Column("Veteriner", nameof(SurgeryRow.Veterinarian), 100).Column("Durum", nameof(SurgeryRow.Status), 80)
            .Column("Onam", nameof(SurgeryRow.Consent), 120);
        _surgeryGrid.RowColor = row => row is SurgeryRow { NeedsConsent: true } ? Theme.WarningBack : null;
        _surgeryGrid.SelectionChanged += (_, _) => ShowSurgery();
        if (canEdit) _surgeryGrid.RowActivated += (_, _) => EditSurgery();
        _surgeryInfo.Column("Bilgi", nameof(DetailLine.Label), 80).Column("Değer", nameof(DetailLine.Value), 180);
        var surgeryBar = Bar();
        _edit = Command("Düzenle", EditSurgery, visible: canEdit, bar: surgeryBar);
        _surgeryConsent = Command("Onam formu", () => WithSelected<SurgeryRow>(_surgeryGrid, s => OpenConsent(ConsentType.Surgery, s.Id)), visible: canEdit, bar: surgeryBar);
        Command("Onamı yazdır", () => WithSelected<SurgeryRow>(_surgeryGrid, s => Print(() => reports.Consent(ConsentType.Surgery, s.Id))), bar: surgeryBar);
        _start = Command("Başlat", StartSurgery, visible: canEdit, bar: surgeryBar);
        _finish = Command("Sonuç kaydet", () => WithSelected<SurgeryRow>(_surgeryGrid, s => Open(new SurgeryResultDialog(_surgeries, s))), visible: canEdit, bar: surgeryBar);
        _delete = Command("Sil", () => WithSelected<SurgeryRow>(_surgeryGrid, s => Execute(() => _surgeries.Delete(s.Id), $"{s.Animal} için planlanan operasyon silinecek. Emin misiniz?")),
            ButtonKind.Danger, canEdit, surgeryBar);
        _search = Search("Hayvan, sahip, veteriner ara", 180, surgeryBar);
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-14))), 115, "Tarih aralığı", surgeryBar);
        _to = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(30))), 115, bar: surgeryBar);

        _activeGrid.Column("Kafes", nameof(HospitalizationRow.CageNo), 55).Column("Hayvan", nameof(HospitalizationRow.Animal), 90).Column("İşletme / sahip", nameof(HospitalizationRow.Owner), 120)
            .Time("Giriş", nameof(HospitalizationRow.AdmittedAt)).Column("Gün", nameof(HospitalizationRow.Days), 45, "N0").Column("Sorumlu", nameof(HospitalizationRow.Veterinarian), 100)
            .Column("Onam", nameof(HospitalizationRow.Consent), 60).Column("Talimat", nameof(HospitalizationRow.InstructionText), 70);
        _activeGrid.SelectionChanged += (_, _) => ShowStay();
        _notes.Time("Zaman", nameof(InpatientNoteRow.Date)).Column("Not", nameof(InpatientNoteRow.Note), 260).Column("Ateş", nameof(InpatientNoteRow.Temperature), 45)
            .Column("Verilen ilaçlar", nameof(InpatientNoteRow.GivenMedicines), 130).Column("Veteriner", nameof(InpatientNoteRow.Veterinarian), 90);
        var stayBar = Bar();
        _note = Command("Takip notu ekle", () => WithSelected<HospitalizationRow>(_activeGrid, s => Open(new InpatientNoteDialog(_stays, _veterinarians, s, _currentVeterinarianId))),
            visible: canEdit, bar: stayBar);
        _stayConsent = Command("Onam formu", () => WithSelected<HospitalizationRow>(_activeGrid, s => OpenConsent(ConsentType.Hospitalization, s.Id)), visible: canEdit, bar: stayBar);
        _instruction = Command("Taburcu talimatı", () => WithSelected<HospitalizationRow>(_activeGrid, OpenInstruction), visible: canEdit, bar: stayBar);
        _discharge = Command("Taburcu et", () => WithSelected<HospitalizationRow>(_activeGrid, s => Open(new DischargeDialog(_stays, s))), ButtonKind.Primary, canEdit, stayBar);
        _deleteStay = Command("Yatışı sil", () => WithSelected<HospitalizationRow>(_activeGrid, s => Execute(() => _stays.Delete(s.Id), $"{s.Animal} için açılan yatış silinecek. Emin misiniz?")),
            ButtonKind.Danger, canEdit, stayBar);
        PrintCommands(_activeGrid, stayBar);

        _dischargedGrid.Column("Hayvan", nameof(HospitalizationRow.Animal), 90).Column("İşletme / sahip", nameof(HospitalizationRow.Owner), 130).Column("Kafes", nameof(HospitalizationRow.CageNo), 55)
            .Time("Giriş", nameof(HospitalizationRow.AdmittedAt)).Time("Çıkış", nameof(HospitalizationRow.DischargedAt)).Column("Gün", nameof(HospitalizationRow.Days), 45, "N0")
            .Column("Veteriner", nameof(HospitalizationRow.Veterinarian), 100).Column("Talimat", nameof(HospitalizationRow.InstructionText), 80);
        var dischargedBar = Bar();
        _dischargedInstruction = Command("Taburcu talimatı", () => WithSelected<HospitalizationRow>(_dischargedGrid, OpenInstruction), visible: canEdit, bar: dischargedBar);
        _dischargedConsent = Command("Onam formu", () => WithSelected<HospitalizationRow>(_dischargedGrid, s => OpenConsent(ConsentType.Hospitalization, s.Id)), visible: canEdit, bar: dischargedBar);
        PrintCommands(_dischargedGrid, dischargedBar);
        _dischargedGrid.SelectionChanged += (_, _) => ShowDischarged();

        void PrintCommands(DataGrid grid, FlowLayoutPanel bar)
        {
            Command("Talimatı yazdır", () => WithSelected<HospitalizationRow>(grid, s => Print(() => reports.Discharge(s.Id))), bar: bar);
            Command("Onamı yazdır", () => WithSelected<HospitalizationRow>(grid, s => Print(() => reports.Consent(ConsentType.Hospitalization, s.Id))), bar: bar);
        }

        var tabs = Tabs();
        Tab(tabs, "Operasyonlar", Split(_surgeryGrid, _surgeryInfo, 330), surgeryBar);
        Tab(tabs, "Yatanlar", Split(_activeGrid, _notes, 230, below: true), stayBar);
        Tab(tabs, "Son 14 günde taburcu olanlar", _dischargedGrid, dischargedBar);
        Body.Controls.Add(tabs);
        ShowSurgery();
        ShowStay();
        ShowDischarged();
    }

    public override void Reload()
    {
        var (from, to, search) = (_from.Required, _to.Required, _search.Text);
        Fetch(() => (Surgeries: _surgeries.List(from, to, search), Stays: _stays.List()), data =>
        {
            _surgeryGrid.SetRows(data.Surgeries);
            _activeGrid.SetRows(data.Stays.Active);
            _dischargedGrid.SetRows(data.Stays.Discharged);
            ShowSurgery();
            ShowStay();
            ShowDischarged();
            Idle($"{data.Surgeries.Count:N0} operasyon · {data.Stays.Active.Count:N0} yatan hayvan. Sarı satır: onamı alınmadan başlamış operasyon.");
        });
    }

    private void ShowSurgery()
    {
        var row = _surgeryGrid.Selected<SurgeryRow>();
        _edit.Enabled = _start.Enabled = row is { Status: SurgeryStatus.Planned };
        _delete.Enabled = row is { Status: SurgeryStatus.Planned, HasConsent: false };
        _finish.Enabled = row is not null && row.Status != SurgeryStatus.Planned;
        _surgeryConsent.Enabled = row is not null;
        _surgeryInfo.SetRows(row is null ? [] : new DetailLine[]
        {
            new("Hayvan", $"{row.Animal} ({row.Kind.Text()})"), new("Operasyon", row.Type.Text()), new("Anestezi", row.AnaesthesiaMethod), new("ASA sınıfı", row.AsaClass.ToString()),
            new("Başlangıç", row.StartedAt?.ToText() ?? ""), new("Süre", row.DurationMinutes > 0 ? $"{row.DurationMinutes} dakika" : ""), new("Acil gerekçesi", row.EmergencyReason ?? ""),
            new("Komplikasyon", row.Complications ?? ""), new("Bakım notu", row.DischargeNote ?? "")
        }.Where(l => l.Value.Length > 0));
    }

    private void ShowStay()
    {
        var row = _activeGrid.Selected<HospitalizationRow>();
        _note.Enabled = _stayConsent.Enabled = _instruction.Enabled = _discharge.Enabled = _deleteStay.Enabled = row is not null;
        _notes.SetRows(row?.Notes ?? []);
    }

    private void ShowDischarged() => _dischargedInstruction.Enabled = _dischargedConsent.Enabled = _dischargedGrid.Selected<HospitalizationRow>() is not null;

    private void EditSurgery() => WithSelected<SurgeryRow>(_surgeryGrid, row =>
    {
        if (row.Status != SurgeryStatus.Planned) return;
        var form = _surgeries.GetForm(row.Id);
        if (form.IsSuccess) Open(new SurgeryDialog(_surgeries, _animals, _veterinarians, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void StartSurgery() => WithSelected<SurgeryRow>(_surgeryGrid, row =>
    {
        if (row.HasConsent) Execute(() => _surgeries.Start(row.Id), $"{row.Animal}: {row.Type.Text().ToLower(Formatting.Turkish)} operasyonu başlatılsın mı?");
        else Open(new EmergencyStartDialog(_surgeries, row));
    });

    private void OpenConsent(ConsentType type, Guid sourceId)
    {
        var view = _consents.Get(type, sourceId);
        if (view.IsSuccess) Open(new ConsentDialog(_consents, view.Value));
        else Dialogs.Error(FindForm(), view.Message);
    }

    private void OpenInstruction(HospitalizationRow stay)
    {
        var view = _discharges.Get(stay.Id);
        if (view is { IsSuccess: true, Value: null }) view = _discharges.CreateDraft(stay.Id);
        if (!view.IsSuccess) Dialogs.Error(FindForm(), view.Message);
        else if (!Open(new DischargeInstructionDialog(_discharges, _messages, view.Value!, _currentVeterinarianId is not null))) Reload();
    }
}
