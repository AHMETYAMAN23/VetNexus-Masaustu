using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Laboratory;
using VetNexus.Business.People;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Laboratuvar sonuçları, cihazdan gelenlerin onayı, numuneler ve cihaz tanımları.</summary>
public sealed class LaboratoryPage : ModulePage
{
    private const string CsvFilter = "Cihaz dosyası (*.csv;*.txt)|*.csv;*.txt";

    private readonly ILaboratoryService _service;
    private readonly IDeviceImportService _import;
    private readonly IAnimalService _animals;
    private readonly IVeterinarianService _veterinarians;
    private readonly ICurrentUser _user;
    private readonly bool _canEdit;
    private readonly DateInput _from, _to;
    private readonly SearchControl _search;
    private readonly CheckEdit _onlyCritical, _includeClosed;
    private readonly DataGrid _results = new(), _values = new(), _incoming = new(), _samples = new(), _profiles = new(), _folders = new();
    private readonly TrendChart _trend = new("{V:0.##}");
    private readonly LabelControl _warnings = Theme.Label("", Theme.SmallFont);
    private readonly SimpleButton _acknowledge, _delete, _approve, _reject, _editProfile, _deleteProfile, _deleteFolder;

    public LaboratoryPage(ILaboratoryService service, IDeviceImportService import, IAnimalService animals, IVeterinarianService veterinarians, IReportService reports, ICurrentUser user) : base("Laboratuvar")
    {
        (_service, _import, _animals, _veterinarians, _user) = (service, import, animals, veterinarians, user);
        _canEdit = user.Can(Permission.EditRecords);
        var canManage = user.Can(Permission.ManageSettings);

        var resultBar = Bar();
        Command("Sonuç gir", () => Open(new LabResultDialog(_service, _animals, _veterinarians, _user.CurrentUser?.VeterinarianId)), ButtonKind.Primary, _canEdit, resultBar);
        _acknowledge = Command("Kritik değer görüldü", () => WithSelected<LabResultRow>(_results, r => Execute(() => _service.AcknowledgeCritical(r.Id))), visible: _canEdit, bar: resultBar);
        _delete = Command("Sil", () => WithSelected<LabResultRow>(_results, r => Execute(() => _service.Delete(r.Id), $"{r.Animal}: {r.Panel} sonucu silinecek. Emin misiniz?")), ButtonKind.Danger,
            _canEdit, resultBar);
        Command("Sonucu yazdır", () => WithSelected<LabResultRow>(_results, r => Print(() => reports.LabResult(r))), bar: resultBar);
        var today = DateOnly.FromDateTime(DateTime.Today);
        _from = Filter(new DateInput(today.AddMonths(-3)), 115, "Başlangıç", resultBar);
        _to = Filter(new DateInput(today), 115, "Bitiş", resultBar);
        _onlyCritical = Filter(new CheckEdit { Text = "Görülmemiş kritikler" }, 180, bar: resultBar);
        _search = Search("Hayvan, sahip, numune no…", bar: resultBar);
        _results.Time("Tarih", nameof(LabResultRow.Date)).Column("Hayvan", nameof(LabResultRow.Animal), 110).Column("İşletme / sahip", nameof(LabResultRow.Owner), 130)
            .Column("Panel", nameof(LabResultRow.Panel), 90).Column("Özet", nameof(LabResultRow.Summary), 260).Column("Numune", nameof(LabResultRow.SampleType), 60)
            .Column("Numune no", nameof(LabResultRow.SampleNo), 110).Column("Kaynak", nameof(LabResultRow.Source), 90).Column("Veteriner", nameof(LabResultRow.Veterinarian), 110);
        _results.RowColor = row => row is LabResultRow { HasUnseenCritical: true } ? Theme.ErrorBack : null;
        _results.SelectionChanged += (_, _) => ShowResult();
        _values.Column("Parametre", nameof(LabValueRow.Name), 150).Column("Değer", nameof(LabValueRow.Value), 90, right: true).Column("Referans", nameof(LabValueRow.Reference), 90)
            .Column("Durum", nameof(LabValueRow.Flag), 90).Column("Önceki", nameof(LabValueRow.Previous), 70);
        _values.RowColor = row => (row as LabValueRow)?.Flag switch
        {
            LabFlag.CriticalLow or LabFlag.CriticalHigh => Theme.ErrorBack, LabFlag.Low or LabFlag.High => Theme.WarningBack, _ => null
        };
        _values.SelectionChanged += (_, _) => ShowTrend();
        _warnings.Dock = DockStyle.Bottom;
        _warnings.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _warnings.Padding = new Padding(8, 6, 8, 6);
        _warnings.Appearance.BackColor = Theme.WarningBack;
        _warnings.Appearance.Options.UseBackColor = true;

        var incomingBar = Bar();
        Command("Dosyadan aktar", ImportFile, ButtonKind.Primary, _canEdit, incomingBar);
        _approve = Command("Kontrol et ve onayla", Approve, visible: _canEdit, bar: incomingBar);
        _reject = Command("Reddet", () => WithSelected<IncomingRow>(_incoming, r => Execute(() => _import.Reject(r.Id), $"{r.FileName}, satır {r.RowNo} reddedilecek. Emin misiniz?")),
            ButtonKind.Danger, _canEdit, incomingBar);
        _includeClosed = Filter(new CheckEdit { Text = "İşlenmişleri de göster" }, 190, bar: incomingBar);
        _incoming.Time("Geliş", nameof(IncomingRow.ReceivedAt)).Column("Dosya", nameof(IncomingRow.FileName), 130).Column("Satır", nameof(IncomingRow.RowNo), 45, "N0")
            .Column("Numune no", nameof(IncomingRow.SampleNo), 100).Column("Dosyadaki hasta", nameof(IncomingRow.Patient), 110).Column("Değer", nameof(IncomingRow.ValueCount), 45, "N0")
            .Column("Önerilen hayvan", nameof(IncomingRow.Animal), 130).Column("Güven", nameof(IncomingRow.Confidence), 60).Column("Eşleşme", nameof(IncomingRow.Reason), 150)
            .Column("Durum", nameof(IncomingRow.Status), 70);
        _incoming.RowColor = row => row is IncomingRow { Status: IncomingResultStatus.Pending, Confidence: < MatchConfidence.High } ? Theme.WarningBack : null;
        if (_canEdit) _incoming.RowActivated += (_, _) => Approve();

        var sampleBar = Bar();
        Command("Yeni numune", () => Open(new SampleDialog(_service, _animals, _veterinarians, _user.CurrentUser?.VeterinarianId)), ButtonKind.Primary, _canEdit, sampleBar);
        _samples.Column("Numune no", nameof(SampleRow.SampleNo), 110).Time("Alınış", nameof(SampleRow.CollectedAt)).Column("Hayvan", nameof(SampleRow.Animal), 120)
            .Column("İşletme / sahip", nameof(SampleRow.Owner), 140).Column("Tür", nameof(SampleRow.Type), 80).Column("İstenen panel", nameof(SampleRow.Panel), 110)
            .Column("Veteriner", nameof(SampleRow.Veterinarian), 110).Column("Sonuç geldi", nameof(SampleRow.HasResult), 60);

        var deviceBar = Bar();
        Command("Yeni cihaz profili", NewProfile, ButtonKind.Primary, _canEdit, deviceBar);
        _editProfile = Command("Profili düzenle", EditProfile, visible: _canEdit, bar: deviceBar);
        _deleteProfile = Command("Profili sil", () => WithSelected<DeviceProfileRow>(_profiles, p => Execute(() => _import.DeleteProfile(p.Id), $"{p.Name} profili silinecek. Emin misiniz?")),
            ButtonKind.Danger, _canEdit, deviceBar);
        Command("Klasör izle", () => Open(new WatchedFolderDialog(_import)), visible: canManage, bar: deviceBar);
        _deleteFolder = Command("Klasörü çıkar", () => WithSelected<WatchedFolderRow>(_folders, f => Execute(() => _import.DeleteFolder(f.Id), $"{f.Path} artık izlenmeyecek. Emin misiniz?")),
            ButtonKind.Danger, canManage, deviceBar);
        _profiles.Column("Cihaz profili", nameof(DeviceProfileRow.Name), 150).Column("Cihaz", nameof(DeviceProfileRow.DeviceName), 110).Column("Eşleşen sütunlar", nameof(DeviceProfileRow.Columns), 350);
        if (_canEdit) _profiles.RowActivated += (_, _) => EditProfile();
        _folders.Column("İzlenen klasör", nameof(WatchedFolderRow.Path), 350).Column("Profil", nameof(WatchedFolderRow.Profile), 150);

        var tabs = Tabs();
        var detail = new Panel();
        detail.Controls.Add(Split(_values, _trend, 480));
        detail.Controls.Add(_warnings);
        Tab(tabs, "Sonuçlar", Split(_results, detail, 330, below: true), resultBar);
        Tab(tabs, "Cihazdan gelenler", _incoming, incomingBar);
        Tab(tabs, "Numuneler", _samples, sampleBar);
        Tab(tabs, "Cihazlar", Split(_profiles, _folders, 200, below: true), deviceBar);
        Body.Controls.Add(tabs);
    }

    public override void Reload()
    {
        var (from, to, search, onlyCritical, includeClosed) = (_from.Required, _to.Required, _search.Text, _onlyCritical.Checked, _includeClosed.Checked);
        Fetch(() =>
        {
            var folders = _import.Folders();
            var scan = _canEdit && folders.Count > 0 ? _import.ScanFolders() : Result.Ok();
            return (Scan: scan, Folders: folders, Results: _service.List(from, to, search, onlyCritical), Incoming: _import.Incoming(includeClosed), Samples: _service.Samples(), Profiles: _import.Profiles());
        }, data =>
        {
            _results.SetRows(data.Results);
            _incoming.SetRows(data.Incoming);
            _samples.SetRows(data.Samples);
            _profiles.SetRows(data.Profiles);
            _folders.SetRows(data.Folders);
            ShowResult();
            (_delete.Enabled, _acknowledge.Enabled) = (data.Results.Count > 0, data.Results.Any(r => r.HasUnseenCritical));
            _approve.Enabled = _reject.Enabled = data.Incoming.Any(r => r.Status == IncomingResultStatus.Pending);
            (_editProfile.Enabled, _deleteProfile.Enabled, _deleteFolder.Enabled) = (data.Profiles.Count > 0, data.Profiles.Count > 0, data.Folders.Count > 0);
            Idle(!data.Scan.IsSuccess ? "İzlenen klasör: " + data.Scan.Message.ReplaceLineEndings(" · ")
                : $"{data.Results.Count} sonuç · {data.Results.Count(r => r.HasUnseenCritical)} görülmemiş kritik · {data.Incoming.Count(r => r.Status == IncomingResultStatus.Pending)} onay bekleyen");
        });
    }

    private void ShowResult()
    {
        var row = _results.Selected<LabResultRow>();
        _warnings.Text = string.Join(Environment.NewLine, row?.Warnings ?? []);
        _warnings.Visible = _warnings.Text.Length > 0;
        _values.SetRows(row?.Values ?? []);
        ShowTrend();
    }

    private void ShowTrend()
    {
        if (_results.Selected<LabResultRow>() is not { } result || _values.Selected<LabValueRow>() is not { } value)
        {
            _trend.SetPoints("", []);
            return;
        }

        var trend = _service.Trend(result.AnimalId, value.Code);
        _trend.SetPoints(trend.Title, trend.Points, trend.Low, trend.High);
    }

    private byte[]? PickFile(out string name)
    {
        name = "";
        using var dialog = new OpenFileDialog { Filter = CsvFilter };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return null;
        name = dialog.FileName;
        try
        {
            return File.ReadAllBytes(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dialogs.Error(FindForm(), "Dosya okunamadı. Başka bir programda açıksa kapatıp yeniden deneyin.");
            return null;
        }
    }

    private void ImportFile()
    {
        if (PickFile(out var name) is { } content) Execute(() => _import.Import(name, content));
    }

    private void Approve() => WithSelected<IncomingRow>(_incoming, row =>
    {
        if (row.Status != IncomingResultStatus.Pending) Dialogs.Info(FindForm(), "Bu sonuç zaten işlenmiş.");
        else Open(new LabResultDialog(_service, _animals, _veterinarians, _user.CurrentUser?.VeterinarianId, row, _import));
    });

    private void NewProfile()
    {
        Dialogs.Info(FindForm(), "Cihazın ürettiği örnek bir CSV dosyası seçin; sütunları bu dosyadan okunacak.");
        if (PickFile(out var name) is not { } content) return;
        var read = _import.ReadColumns(content);
        if (!read.IsSuccess)
        {
            Dialogs.Error(FindForm(), read.Message);
            return;
        }

        var form = new DeviceProfileForm { Name = Path.GetFileNameWithoutExtension(name), Separator = read.Value.Separator, UsesDecimalComma = read.Value.Separator != ',', Mappings = read.Value.Suggested };
        Open(new DeviceProfileDialog(_import, form, read.Value.Columns));
    }

    private void EditProfile() => WithSelected<DeviceProfileRow>(_profiles, p => Open(new DeviceProfileDialog(_import, p.Form)));
}
