using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Preventive;

namespace VetNexus.UI.Modules.Preventive;

/// <summary>Seçilen hayvana koruyucu işlem uygulama. Ürün, veteriner ve ücret bilgisi işleme göre değişir.</summary>
public sealed class PreventiveApplyDialog : EditDialog
{
    private readonly IPreventiveService _service;
    private readonly Guid _animalId;
    private readonly ApplyOptions _options;
    private readonly Guid? _currentVeterinarianId;
    private readonly Choice<Guid?> _procedure, _veterinarian, _product;
    private readonly DateTimeInput _date;
    private readonly NumberInput _amount;
    private readonly TextEdit _dose, _result;
    private readonly MemoEdit _note;
    private readonly LabelControl _stock, _billing, _risk;
    private readonly CheckEdit _acceptsRisk;

    public PreventiveApplyDialog(IPreventiveService service, Guid animalId, ApplyOptions options, Guid? procedureId, Guid? currentVeterinarianId)
        : base($"Koruyucu uygulama: {options.Animal}")
    {
        (_service, _animalId, _options, _currentVeterinarianId) = (service, animalId, options, currentVeterinarianId);
        _procedure = Add(nameof(PreventiveForm.ProcedureId), "Koruyucu işlem", new Choice<Guid?>().Fill(options.Procedures.Select(p => ((Guid?)p.Id, p.Name)), "Seçin"), true, wide: true);
        _procedure.Value = procedureId;
        _date = Add(nameof(PreventiveForm.Date), "Tarih", new DateTimeInput(DateTime.Now), true);
        _veterinarian = Add(nameof(PreventiveForm.VeterinarianId), "Uygulayan veteriner", new Choice<Guid?>(), true);
        _product = Add(nameof(PreventiveForm.ProductId), "Kullanılan ürün", new Choice<Guid?>());
        _amount = Add(nameof(PreventiveForm.Amount), "Stoktan düşülecek miktar", new NumberInput(options.HeadCount, 0, 10_000_000, 2));
        _stock = Note("", Theme.SuccessBack);
        _risk = Note("");
        _acceptsRisk = CheckField(nameof(PreventiveForm.AcceptsPregnancyRisk), "Riski biliyorum, uygulanacak");
        _dose = TextField(nameof(PreventiveForm.Dose), "Doz", new PreventiveForm().Dose, required: true, maxLength: 100);
        _result = TextField(nameof(PreventiveForm.Result), "Sonuç (test ve kontrol için)", maxLength: 500);
        _note = MemoField(nameof(PreventiveForm.Note), "Not");
        _billing = Note("", Theme.SuccessBack);
        _procedure.EditValueChanged += (_, _) => ShowProcedure();
        _product.EditValueChanged += (_, _) => ShowProduct();
        ShowProcedure();
    }

    private void ShowProcedure()
    {
        var procedure = _options.Procedures.FirstOrDefault(p => p.Id == _procedure.Value);
        _veterinarian.Refill(procedure?.Veterinarians ?? [], "Seçin");
        _veterinarian.Value = _currentVeterinarianId;
        var isVaccine = procedure?.Type == ProcedureType.Vaccine;
        _product.Fill(_options.Products.Where(p => p.IsVaccine == isVaccine).Select(p => ((Guid?)p.Id, p.Name)), "Ürün kullanılmadı");
        _product.Value = procedure?.DefaultProductId;
        _billing.Text = procedure?.Billing ?? "";
        ShowProduct();
    }

    private void ShowProduct()
    {
        var product = _options.Products.FirstOrDefault(p => p.Id == _product.Value);
        ShowField(_amount, product is { HasStockItem: true });
        _stock.Text = product?.Stock ?? "";
        _risk.Text = product is { IsRiskyInPregnancy: true } ? $"Dikkat: {_options.Animal} gebe ve {product.Name} gebelikte yasak." : "";
        ShowField(_acceptsRisk, product is { IsRiskyInPregnancy: true });
        _acceptsRisk.Checked = false;
    }

    protected override Result Save() => _service.Apply(new PreventiveForm
    {
        AnimalId = _animalId, ProcedureId = _procedure.Value, VeterinarianId = _veterinarian.Value, Date = _date.Value, ProductId = _product.Value,
        Amount = _amount.Value, Dose = _dose.Text, Result = _result.Text, Note = _note.Text, AcceptsPregnancyRisk = _acceptsRisk.Checked
    });
}

/// <summary>İşlemi hayvan için "uygulanmayacak" diye işaretleme.</summary>
public sealed class SkipDialog : EditDialog
{
    private readonly IPreventiveService _service;
    private readonly PreventiveRow _row;
    private readonly Choice<Guid?> _veterinarian;
    private readonly MemoEdit _reason;

    public SkipDialog(IPreventiveService service, IVeterinarianService veterinarians, PreventiveRow row, Guid? currentVeterinarianId)
        : base($"Uygulanmayacak: {row.Animal}", columns: 1, saveText: "İşaretle")
    {
        (_service, _row) = (service, row);
        Note($"{row.Procedure} bu hayvanın takviminden çıkarılır. Durum süzgecinde \"Uygulanmayacak\" seçilerek görülebilir ve geri alınabilir.");
        _veterinarian = Add("VeterinarianId", "Karar veren veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = currentVeterinarianId;
        _reason = MemoField("Note", "Neden");
    }

    protected override Result Save() => _service.Skip(_row.AnimalId, _row.ProcedureId, _veterinarian.Value, _reason.Text);
}

public sealed class CampaignMonthsDialog : EditDialog
{
    private readonly IPreventiveService _service;
    private readonly Guid _procedureId;
    private readonly Choice<int> _start, _end;

    public CampaignMonthsDialog(IPreventiveService service, CampaignRow campaign) : base($"Kampanya ayları: {campaign.Name}")
    {
        (_service, _procedureId) = (service, campaign.ProcedureId);
        _start = Add("StartMonth", "Başlangıç ayı", Months(campaign.StartMonth), true);
        _end = Add("EndMonth", "Bitiş ayı", Months(campaign.EndMonth), true);
        Note("Bitiş ayı başlangıçtan önceyse dönem ertesi yıla uzar (örneğin Kasım – Ocak).", Theme.SuccessBack);
    }

    private static Choice<int> Months(int selected)
    {
        var choice = new Choice<int>().Fill(Enumerable.Range(1, 12).Select(m => (m, Formatting.Turkish.DateTimeFormat.GetMonthName(m))));
        choice.Value = selected;
        return choice;
    }

    protected override Result Save() => _service.SaveCampaignMonths(_procedureId, _start.Value, _end.Value);
}
