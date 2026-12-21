using VetNexus.Business.Finance;

namespace VetNexus.UI.Modules.Finance;

/// <summary>Muayene, aşı gibi hizmetlerin kendiliğinden borç yazılırken kullanılan fiyatları.</summary>
public sealed class ServicePricesPage : ModulePage
{
    private readonly IServicePriceService _service;
    private readonly DataGrid _grid = new();

    public ServicePricesPage(IServicePriceService service) : base("Hizmet fiyatları")
    {
        _service = service;
        Command("Yeni fiyat", () => Open(new ServicePriceDialog(_service, new ServicePriceForm())), ButtonKind.Primary);
        Command("Düzenle", Edit);
        Command("Sil", () => WithSelected<ServicePriceRow>(_grid, p =>
            Execute(() => _service.Delete(p.Id), $"{p.Service.Text()} ({p.Group}) fiyatı silinsin mi?")), ButtonKind.Danger);
        ExcelCommand(_grid);
        _grid.Column("Hizmet", nameof(ServicePriceRow.Service), 150).Column("Hayvan grubu", nameof(ServicePriceRow.Group), 130)
            .Money("Birim fiyat (TL)", nameof(ServicePriceRow.UnitPrice)).Date("Geçerlilik başlangıcı", nameof(ServicePriceRow.ValidFrom), 100);
        _grid.RowActivated += (_, _) => Edit();
        Body.Controls.Add(_grid);
    }

    public override void Reload() => Fetch(_service.List, rows =>
    {
        _grid.SetRows(rows);
        Idle($"{rows.Count} fiyat. Değişiklik yalnız bundan sonraki borçları etkiler.");
    });

    private void Edit() => WithSelected<ServicePriceRow>(_grid, row =>
    {
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new ServicePriceDialog(_service, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });
}
