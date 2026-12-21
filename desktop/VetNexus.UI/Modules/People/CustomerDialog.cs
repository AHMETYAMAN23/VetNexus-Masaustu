using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

/// <summary>Şahıs ya da kurum müşterisi ekleme ve düzenleme. Tür yalnız yeni kayıtta seçilir.</summary>
public sealed class CustomerDialog : EditDialog
{
    private readonly ICustomerService _service;
    private readonly CustomerForm _form;
    private readonly Choice<bool> _type;
    private readonly TextEdit _firstName, _lastName, _nationalId, _title, _taxNo, _taxOffice, _contact, _phone, _email;
    private readonly NumberInput _dueDays;
    private readonly MemoEdit _address, _note;
    private readonly CheckEdit _sms, _whatsApp;

    public CustomerDialog(ICustomerService service, CustomerForm form) : base(form.Id is null ? "Yeni müşteri" : "Müşteriyi düzenle")
    {
        _service = service;
        _form = form;
        _type = Add(nameof(form.IsCompany), "Müşteri türü", new Choice<bool>().Fill([(false, "Şahıs"), (true, "Kurum")]), true, wide: true);
        _type.Value = form.IsCompany;
        _type.Enabled = form.Id is null;

        _firstName = TextField(nameof(form.FirstName), "Ad", form.FirstName, true, 100);
        _lastName = TextField(nameof(form.LastName), "Soyad", form.LastName, true, 100);
        _nationalId = TextField(nameof(form.NationalId), "TC kimlik no", form.NationalId, true, 11);
        _title = TextField(nameof(form.Title), "Unvan", form.Title, true, 200, wide: true);
        _taxNo = TextField(nameof(form.TaxNo), "Vergi no", form.TaxNo, true, 10);
        _taxOffice = TextField(nameof(form.TaxOffice), "Vergi dairesi", form.TaxOffice, maxLength: 100);
        _contact = TextField(nameof(form.ContactPerson), "Yetkili kişi", form.ContactPerson, maxLength: 100);

        _phone = TextField(nameof(form.Phone), "Telefon (ör. 05321234567)", form.Phone, true, 20);
        _email = TextField(nameof(form.Email), "E-posta", form.Email, maxLength: 100);
        _dueDays = Add(nameof(form.DefaultDueDays), "Varsayılan vade (gün)", new NumberInput(form.DefaultDueDays, 0, 365), true);
        _address = MemoField(nameof(form.Address), "Adres", form.Address, maxLength: 300, height: 48);
        _note = MemoField(nameof(form.Note), "Not", form.Note, height: 48);
        Section("İletişim izni (ticari elektronik ileti)");
        _sms = CheckField(nameof(form.AllowsSms), "SMS gönderilebilir", form.AllowsSms);
        _whatsApp = CheckField(nameof(form.AllowsWhatsApp), "WhatsApp gönderilebilir", form.AllowsWhatsApp);

        _type.EditValueChanged += (_, _) => ShowTypeFields();
        ShowTypeFields();
    }

    private void ShowTypeFields()
    {
        foreach (var field in new[] { _firstName, _lastName, _nationalId }) ShowField(field, !_type.Value);
        foreach (var field in new[] { _title, _taxNo, _taxOffice, _contact }) ShowField(field, _type.Value);
    }

    protected override Result Save() => _service.Save(_form with
    {
        IsCompany = _type.Value,
        FirstName = _firstName.Text, LastName = _lastName.Text, NationalId = _nationalId.Text,
        Title = _title.Text, TaxNo = _taxNo.Text, TaxOffice = _taxOffice.Text, ContactPerson = _contact.Text,
        Phone = _phone.Text, Email = _email.Text, DefaultDueDays = _dueDays.Integer, Address = _address.Text, Note = _note.Text,
        AllowsSms = _sms.Checked, AllowsWhatsApp = _whatsApp.Checked
    });
}
