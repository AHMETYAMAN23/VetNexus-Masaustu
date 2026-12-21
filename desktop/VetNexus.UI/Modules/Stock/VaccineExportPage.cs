using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Stock;

/// <summary>Seçilen aralıktaki aşıları Bakanlık Aşı Takip Sistemi'ne aktarılacak CSV dosyasına yazar.</summary>
public sealed class VaccineExportPage : ModulePage
{
    private readonly IVaccineExportService _service;
    private readonly DataGrid _grid = new();
    private readonly DateInput _from, _to;
    private IReadOnlyList<VaccineExportRow> _rows = [];

    public VaccineExportPage(IVaccineExportService service) : base("ATS dışa aktarım")
    {
        _service = service;
        Command("CSV kaydet", SaveCsv, ButtonKind.Primary);
        var today = DateOnly.FromDateTime(DateTime.Today);
        _from = Filter(new DateInput(today.AddDays(-30)), 120, "Başlangıç");
        _to = Filter(new DateInput(today), 120, "Bitiş");
        _grid.Column("Küpe / parti no", nameof(VaccineExportRow.Animal), 110).Column("Tür", nameof(VaccineExportRow.Kind), 60)
            .Column("Aşı", nameof(VaccineExportRow.Vaccine), 180).Column("Lot no", nameof(VaccineExportRow.LotNo), 80)
            .Date("Uygulama tarihi", nameof(VaccineExportRow.Date)).Column("Veteriner", nameof(VaccineExportRow.Veterinarian), 110);
        Body.Controls.Add(_grid);
    }

    public override void Reload()
    {
        var (from, to) = (_from.Required, _to.Required);
        Fetch(() => _service.List(from, to), result =>
        {
            _rows = result.IsSuccess ? result.Value : [];
            _grid.SetRows(_rows);
            Idle(result.IsSuccess ? $"{_rows.Count} aşı uygulaması. Bakanlık sistemine doğrudan bağlanılmaz; dosyayı siz yüklersiniz." : result.Message);
        });
    }

    private void SaveCsv()
    {
        if (_rows.Count == 0)
        {
            Dialogs.Info(FindForm(), "Bu aralıkta aktarılacak aşı uygulaması yok.");
            return;
        }

        using var dialog = new SaveFileDialog { Filter = "CSV dosyası (*.csv)|*.csv", FileName = $"ats-{_from.Required:yyyyMMdd}-{_to.Required:yyyyMMdd}.csv" };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            File.WriteAllBytes(dialog.FileName, _service.ToCsv(_rows));
            Success($"{_rows.Count} satır dosyaya yazıldı.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dialogs.Error(FindForm(), "Dosya yazılamadı. Başka bir programda açıksa kapatıp yeniden deneyin.");
        }
    }
}
