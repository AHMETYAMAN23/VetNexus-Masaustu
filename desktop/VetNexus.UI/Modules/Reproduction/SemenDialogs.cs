using DevExpress.XtraEditors;
using VetNexus.Business.Reproduction;

namespace VetNexus.UI.Modules.Reproduction;

public sealed class BullDialog : EditDialog
{
    private readonly ISemenService _service;
    private readonly BullRow? _row;
    private readonly TextEdit _name, _breed, _registryNo, _centre;
    private readonly Choice<AnimalKind?> _kind;
    private readonly NumberInput _price;
    private readonly MemoEdit _note;

    public BullDialog(ISemenService service, BullRow? row) : base(row is null ? "Yeni boğa" : "Boğayı düzenle")
    {
        (_service, _row) = (service, row);
        _name = TextField(nameof(BullForm.Name), "Ad", row?.Name, required: true, maxLength: 100);
        _registryNo = TextField(nameof(BullForm.RegistryNo), "Kayıt no", row?.RegistryNo, required: true, maxLength: 50);
        _kind = Add(nameof(BullForm.Kind), "Tür", Choices.OfEnum(null, AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Horse), true);
        _kind.Value = row?.Kind ?? AnimalKind.Cattle;
        _breed = TextField(nameof(BullForm.BreedName), "Irk", row?.BreedName, maxLength: 100);
        _centre = TextField(nameof(BullForm.ProductionCentre), "Sperma üretim merkezi", row?.ProductionCentre, maxLength: 150);
        _price = Add(nameof(BullForm.StrawPrice), "Payet satış fiyatı (TL)", new NumberInput(row?.StrawPrice ?? 0, 0, 1_000_000, 2));
        _note = MemoField(nameof(BullForm.Note), "Not", row?.Note, height: 50);
        Note("Kaydedince boğanın \"Sperma\" depo kalemi de hazırlanır; payetler Depo › Stok girişi'nden eklenir.", Theme.Surface);
    }

    protected override Result Save() => _service.SaveBull(new BullForm
    {
        Id = _row?.Id, Name = _name.Text, RegistryNo = _registryNo.Text, Kind = _kind.Value ?? AnimalKind.Cattle, BreedName = _breed.Text, ProductionCentre = _centre.Text,
        StrawPrice = _price.Value, Note = _note.Text, RowVersion = _row?.RowVersion
    });
}

public sealed class TankDialog : EditDialog
{
    private readonly ISemenService _service;
    private readonly TankRow? _row;
    private readonly TextEdit _name, _location;
    private readonly NumberInput _canisters;
    private readonly DateInput _filled;

    public TankDialog(ISemenService service, TankRow? row) : base(row is null ? "Yeni azot tankı" : "Azot tankını düzenle")
    {
        (_service, _row) = (service, row);
        _name = TextField(nameof(TankForm.Name), "Tank adı", row?.Name, required: true, maxLength: 100);
        _location = TextField(nameof(TankForm.Location), "Konum", row?.Location, maxLength: 150);
        _canisters = Add(nameof(TankForm.CanisterCount), "Kanister sayısı", new NumberInput(row?.CanisterCount ?? 6, 1, 50), true);
        _filled = Add(nameof(TankForm.LastFilledOn), "Son azot dolumu", new DateInput(row?.LastFilledOn), true);
    }

    protected override Result Save() => _service.SaveTank(new TankForm(_row?.Id, _name.Text, _location.Text, _canisters.Integer, _filled.Required));
}

public sealed class TankFillDialog : EditDialog
{
    private readonly ISemenService _service;
    private readonly TankRow _tank;
    private readonly DateInput _date;

    public TankFillDialog(ISemenService service, TankRow tank) : base($"Azot dolumu: {tank.Name}")
    {
        (_service, _tank) = (service, tank);
        Note($"Son dolum {tank.LastFilledOn.ToText()}, planlanan dolum {tank.NextFill.ToText()}.", Theme.Surface);
        _date = Add("Date", "Dolum tarihi", new DateInput(), true);
    }

    protected override Result Save() => _service.RecordFill(_tank.Id, _date.Required);
}

public sealed class InseminatorDialog : EditDialog
{
    private readonly ISemenService _service;
    private readonly Inseminator? _row;
    private readonly TextEdit _name, _certificate, _phone;

    public InseminatorDialog(ISemenService service, Inseminator? row) : base(row is null ? "Yeni tohumlayıcı" : "Tohumlayıcıyı düzenle")
    {
        (_service, _row) = (service, row);
        _name = TextField(nameof(InseminatorForm.FullName), "Ad soyad", row?.FullName, required: true, maxLength: 100);
        _certificate = TextField(nameof(InseminatorForm.CertificateNo), "Sertifika no", row?.CertificateNo, maxLength: 50);
        _phone = TextField(nameof(InseminatorForm.Phone), "Telefon", row?.Phone, maxLength: 11);
    }

    protected override Result Save() => _service.SaveInseminator(new InseminatorForm(_row?.Id, _name.Text, _certificate.Text, _phone.Text));
}
