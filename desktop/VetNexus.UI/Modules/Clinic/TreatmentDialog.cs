using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;
using VetNexus.Business.Stock;
using VetNexus.UI.Modules.Animals;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>İlaçlı tedavi. Alanlar değiştikçe arınma, stok, borç ve engeller altta hesaplanır.</summary>
public sealed class TreatmentDialog : EditDialog
{
    private readonly ITreatmentService _service;
    private readonly IStockService _stock;
    private readonly IExoticService _exotics;
    private readonly SimpleButton _calculate;
    private readonly Dictionary<Guid, AnimalKind> _kinds;
    private readonly Choice<Guid?> _animal, _medicine, _veterinarian;
    private readonly TextEdit _diagnosis, _barcode;
    private readonly NumberInput _dose, _days, _times;
    private readonly Choice<AdministrationRoute?> _route;
    private readonly DateInput _startsOn;
    private readonly MemoEdit _note;
    private readonly LabelControl _errors, _warnings, _summary;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };
    private string _readBarcode = "";

    public TreatmentDialog(ITreatmentService service, IStockService stock, IAnimalService animals, IVeterinarianService veterinarians, IExoticService exotics, TreatmentForm form)
        : base("Yeni tedavi")
    {
        (_service, _stock, _exotics) = (service, stock, exotics);
        var rows = animals.List(new AnimalFilter());
        _kinds = rows.ToDictionary(a => a.Id, a => a.Kind);
        _animal = Add(nameof(TreatmentForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(rows), true, wide: true);
        _animal.Value = form.AnimalId;
        _diagnosis = TextField(nameof(TreatmentForm.Diagnosis), "Tanı", form.Diagnosis, required: true, wide: true);
        _barcode = TextField(nameof(TreatmentForm.Barcode), "Kutudaki karekod (isteğe bağlı; okutun ya da yazın)", maxLength: 300, wide: true);
        _barcode.EnterMoveNextControl = true;
        _barcode.Leave += (_, _) => ReadBarcode();
        _medicine = Add(nameof(TreatmentForm.StockItemId), "İlaç", new Choice<Guid?>(), true, wide: true);
        _dose = Add(nameof(TreatmentForm.Dose), "Doz (bir uygulamada)", new NumberInput(0, 0, 1_000_000, 3), true);
        _route = Add(nameof(TreatmentForm.Route), "Uygulama yolu", Choices.OfEnum<AdministrationRoute>(), true);
        _days = Add(nameof(TreatmentForm.Days), "Gün sayısı", new NumberInput(1, 1, Treatment.MaxDays), true);
        _times = Add(nameof(TreatmentForm.TimesPerDay), "Günlük tekrar", new NumberInput(1, 1, Treatment.MaxTimesPerDay), true);
        _startsOn = Add(nameof(TreatmentForm.StartsOn), "Başlangıç", new DateInput(), true);
        _veterinarian = Add(nameof(TreatmentForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = form.VeterinarianId;
        _errors = Note("", Theme.ErrorBack);
        _warnings = Note("");
        _summary = Note("", Theme.SuccessBack);
        _note = MemoField(nameof(TreatmentForm.Note), "Not", height: 50);
        Note(IWithdrawalService.Footnote, Theme.Surface);

        _calculate = FooterButton("mg/kg ile hesapla", CalculateDose);
        _animal.EditValueChanged += (_, _) => FillMedicines();
        foreach (var control in new BaseEdit[] { _animal, _diagnosis, _medicine, _dose, _days, _times, _startsOn, _veterinarian })
            control.EditValueChanged += (_, _) => Restart();
        _timer.Tick += (_, _) => ShowPreview();
        FillMedicines();
    }

    private void Restart()
    {
        _timer.Stop();
        _timer.Start();
    }

    private void FillMedicines()
    {
        var medicines = _animal.Value is { } id ? _service.Medicines(id) : [];
        _medicine.Fill(medicines.Select(m => ((Guid?)m.Id, m.Text)), "Seçin");
        var isFlock = _animal.Value is { } animal && _kinds[animal] == AnimalKind.Chicken;
        _calculate.Visible = _animal.Value is { } selected && _kinds[selected] == AnimalKind.Exotic;
        _route.Value = isFlock ? AdministrationRoute.DrinkingWater : AdministrationRoute.IM;
    }

    /// <summary>Gram üzerinden hesaplanan hacmi doz alanına yazar.</summary>
    private void CalculateDose()
    {
        using var dialog = new DoseDialog(_exotics, _exotics.LastGrams(_animal.Value!.Value), "Doza yaz");
        if (dialog.ShowDialog(this) == DialogResult.OK) _dose.Value = dialog.Millilitres;
    }

    private void ReadBarcode()
    {
        var text = _barcode.Text.Trim();
        if (text == _readBarcode) return;
        _readBarcode = text;
        if (text.Length > 0 && _stock.ResolveBarcode(text) is { IsSuccess: true, Value.StockItemId: { } item }) _medicine.Value = item;
        Restart();
    }

    private TreatmentForm Form => new()
    {
        AnimalId = _animal.Value, Diagnosis = _diagnosis.Text, StockItemId = _medicine.Value, Barcode = _barcode.Text, Dose = _dose.Value,
        Route = _route.Value ?? AdministrationRoute.IM, Days = _days.Integer, TimesPerDay = _times.Integer, VeterinarianId = _veterinarian.Value,
        StartsOn = _startsOn.Required, Note = _note.Text
    };

    /// <summary>Zorunlu alanlar dolana kadar boş kalır.</summary>
    private void ShowPreview()
    {
        _timer.Stop();
        var result = _service.Preview(Form);
        if (!result.IsSuccess)
        {
            _errors.Text = _warnings.Text = _summary.Text = "";
            return;
        }

        var p = result.Value;
        static string End(DateOnly? day) => day?.ToText() ?? "yok";
        _errors.Text = string.Join(Environment.NewLine, p.Errors);
        _warnings.Text = string.Join(Environment.NewLine, p.Warnings);
        _summary.Text = $"Arınma bitişi (son doz {p.LastDay.ToText()}): süt {End(p.Withdrawal.Milk)}, et {End(p.Withdrawal.Meat)}, yumurta {End(p.Withdrawal.Egg)}"
            + $"{Environment.NewLine}Stoktan düşülecek: {p.TotalAmount.ToAmount(p.Unit)}{(p.Lots.Count == 0 ? "" : $" (lot {string.Join(", ", p.Lots)})")}. "
            + (p.Charge > 0 ? $"Hesaba yazılacak borç: {p.Charge.ToMoney()}." : "Borç yazılmaz.");
    }

    protected override Result Save()
    {
        ReadBarcode();
        return _service.Save(Form);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
