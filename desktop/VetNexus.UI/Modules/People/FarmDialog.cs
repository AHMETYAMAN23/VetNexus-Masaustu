using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

public sealed class FarmDialog : EditDialog
{
    private readonly IFarmService _service;
    private readonly FarmForm _form;
    private readonly Choice<Guid?> _customer, _veterinarian;
    private readonly TextEdit _name, _farmNo, _province, _village;
    private readonly Choice<FarmType?> _type;
    private readonly ComboBoxEdit _district;
    private readonly OptionalNumberInput _latitude, _longitude;

    public FarmDialog(IFarmService service, ICustomerService customers, IVeterinarianService veterinarians, FarmForm form)
        : base(form.Id is null ? "Yeni işletme" : "İşletmeyi düzenle")
    {
        _service = service;
        _form = form;
        _customer = Add(nameof(form.CustomerId), "Müşteri", Choices.OfLookup(customers.Lookup(), "Seçin"), true, wide: true);
        _customer.Value = form.CustomerId;
        _customer.Enabled = form.Id is null;
        _name = TextField(nameof(form.Name), "İşletme adı", form.Name, true, 100);
        _type = Add(nameof(form.Type), "Tür", Choices.OfEnum<FarmType>(), true);
        _type.Value = form.Type;
        _farmNo = TextField(nameof(form.FarmNo), "İşletme no", form.FarmNo, maxLength: 50);
        _veterinarian = Add(nameof(form.ResponsibleVeterinarianId), "Sorumlu veteriner", Choices.OfLookup(veterinarians.Lookup(), "Yok"));
        _veterinarian.Value = form.ResponsibleVeterinarianId;

        Section("Adres ve konum");
        _province = TextField(nameof(form.Province), "İl", form.Province, true, 50);
        _district = new ComboBoxEdit { Text = form.District };
        _district.Properties.Items.AddRange(DistrictCatalog.All.Select(d => d.Name).ToArray());
        _district.Properties.MaxLength = 50;
        Add(nameof(form.District), "İlçe", _district, true);
        _village = TextField(nameof(form.Village), "Köy / mahalle", form.Village, maxLength: 100, wide: true);
        _latitude = Add(nameof(form.Latitude), "Enlem (ör. 38,67500)", Coordinate(form.Latitude));
        _longitude = Add(nameof(form.Longitude), "Boylam (ör. 39,22300)", Coordinate(form.Longitude));
        ButtonRow(Theme.Button("Konumu ilçe merkezi yap", onClick: (_, _) => UseDistrictCentre()));
    }

    private static OptionalNumberInput Coordinate(double? value)
    {
        var box = new OptionalNumberInput((decimal?)value);
        box.Properties.DisplayFormat.FormatString = "0.######";
        return box;
    }

    private void UseDistrictCentre()
    {
        if (DistrictCatalog.Find(_district.Text) is not { } district)
        {
            Dialogs.Info(this, "Önce listeden bir Elazığ ilçesi seçin.");
            return;
        }

        _latitude.Number = (decimal)district.Latitude;
        _longitude.Number = (decimal)district.Longitude;
    }

    protected override Result Save() => _service.Save(_form with
    {
        CustomerId = _customer.Value, Name = _name.Text, Type = _type.Value ?? FarmType.Cattle, FarmNo = _farmNo.Text,
        ResponsibleVeterinarianId = _veterinarian.Value, Province = _province.Text, District = _district.Text, Village = _village.Text,
        Latitude = (double?)_latitude.Number, Longitude = (double?)_longitude.Number
    });
}
