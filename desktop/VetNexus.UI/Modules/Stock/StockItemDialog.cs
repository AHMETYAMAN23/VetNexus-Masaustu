using DevExpress.XtraEditors;
using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Stock;

public sealed class StockItemDialog : EditDialog
{
    private static readonly AnimalKind[] WithdrawalKinds = [AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Chicken];

    private readonly IStockService _service;
    private readonly StockItemForm _form;
    private readonly TextEdit _name, _ingredient, _antibioticClass;
    private readonly Choice<StockType?> _type;
    private readonly Choice<StockUnit?> _unit;
    private readonly Choice<Guid?> _product;
    private readonly NumberInput _perPackage, _critical, _price;
    private readonly CheckEdit _antibiotic, _forbidden;
    private readonly CheckList<AnimalKind> _kinds;
    private readonly LabelControl _periodTitle;
    private readonly TableLayoutPanel _periodTable;
    private readonly Dictionary<AnimalKind, NumberInput[]> _periods = [];

    public StockItemDialog(IStockService service, StockItemForm form) : base(form.Id is null ? "Yeni depo kalemi" : "Depo kalemini düzenle", height: 640)
    {
        _service = service;
        _form = form;
        _name = TextField(nameof(form.Name), "Kalem adı", form.Name, true, 150, wide: true);
        // Sperma kalemi boğa kaydıyla oluşur, burada seçilemez.
        var types = form.Type == StockType.Semen ? [StockType.Semen] : new[] { StockType.Vaccine, StockType.Medicine, StockType.Consumable };
        _type = Add(nameof(form.Type), "Tür", Choices.OfEnum(null, types), true);
        _type.Value = form.Type;
        _unit = Add(nameof(form.Unit), "Birim", Choices.OfEnum<StockUnit>(), true);
        _unit.Value = form.Unit;
        _perPackage = Add(nameof(form.AmountPerPackage), "Kutu / şişe başına miktar", new NumberInput(form.AmountPerPackage, 0, 1_000_000, 2), true);
        _critical = Add(nameof(form.CriticalLevel), "Kritik seviye", new NumberInput(form.CriticalLevel, 0, 100_000_000, 2));
        _price = Add(nameof(form.SalePrice), "Birim satış fiyatı (TL)", new NumberInput(form.SalePrice, 0, 1_000_000, 2));
        _product = Add(nameof(form.ProductId), "Bağlı ürün (aşı / koruyucu)", Choices.OfLookup(service.Products(), "Yok"));
        _product.Value = form.ProductId;

        _ingredient = TextField(nameof(form.ActiveIngredient), "Etken madde", form.ActiveIngredient, maxLength: 150);
        _forbidden = CheckField(nameof(form.ForbiddenInLactation), "Süt veren hayvanda kullanılmaz", form.ForbiddenInLactation);
        _antibiotic = CheckField(nameof(form.IsAntibiotic), "Antibiyotik", form.IsAntibiotic);
        _antibioticClass = TextField(nameof(form.AntibioticClass), "Antibiyotik sınıfı", form.AntibioticClass, true, 100);
        _periodTitle = Section("Arınma süreleri (gün)");
        _periodTable = Host(PeriodTable(), 190, nameof(form.WithdrawalPeriods));

        Section("Uygun hayvan türleri (hiçbiri seçilmezse tümü)");
        _kinds = Host(new CheckList<AnimalKind>(Enum.GetValues<AnimalKind>().Select(k => (k, k.Text())), form.SuitableKinds.Contains), 120);
        _kinds.MultiColumn = true;
        _type.EditValueChanged += (_, _) => ShowMedicineFields();
        _antibiotic.CheckedChanged += (_, _) => ShowMedicineFields();
        ShowMedicineFields();
    }

    private TableLayoutPanel PeriodTable()
    {
        var table = new TableLayoutPanel { ColumnCount = 4, RowCount = WithdrawalKinds.Length + 1 };
        foreach (var header in new[] { "", "Süt", "Et", "Yumurta" }) table.Controls.Add(Theme.Label(header, Theme.SmallFont, Theme.MutedText));
        foreach (var kind in WithdrawalKinds)
        {
            var period = _form.WithdrawalPeriods.FirstOrDefault(w => w.Kind == kind);
            var boxes = new[] { period?.MilkDays, period?.MeatDays, period?.EggDays }.Select(d => new NumberInput(d ?? 0, 0, 365)).ToArray();
            boxes[0].Enabled = kind != AnimalKind.Chicken;
            boxes[2].Enabled = kind == AnimalKind.Chicken;
            _periods[kind] = boxes;
            table.Controls.Add(Theme.Label(kind.Text()));
            table.Controls.AddRange(boxes);
        }

        return table;
    }

    private void ShowMedicineFields()
    {
        var isMedicine = _type.Value == StockType.Medicine;
        foreach (var field in new Control[] { _ingredient, _forbidden, _antibiotic }) ShowField(field, isMedicine);
        ShowField(_antibioticClass, isMedicine && _antibiotic.Checked);
        _periodTitle.Visible = _periodTable.Visible = isMedicine;
    }

    protected override Result Save() => _service.Save(_form with
    {
        Name = _name.Text, Type = _type.Value ?? default, Unit = _unit.Value ?? default, AmountPerPackage = _perPackage.Value, CriticalLevel = _critical.Value,
        SalePrice = _price.Value, ProductId = _product.Value, SuitableKinds = _kinds.CheckedValues, ActiveIngredient = _ingredient.Text,
        IsAntibiotic = _antibiotic.Checked, AntibioticClass = _antibioticClass.Text, ForbiddenInLactation = _forbidden.Checked,
        WithdrawalPeriods = _periods.Select(p => new WithdrawalForm(p.Key, p.Value[0].Integer, p.Value[1].Integer, p.Value[2].Integer)).ToList()
    });
}
