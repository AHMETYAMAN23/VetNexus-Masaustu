using DevExpress.XtraEditors;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.People;

public sealed class VeterinarianDialog : EditDialog
{
    private readonly IVeterinarianService _service;
    private readonly VeterinarianForm _form;
    private readonly TextEdit _firstName, _lastName, _diplomaNo, _phone, _email;
    private readonly ColorPickEdit _color;
    private readonly CheckList<AnimalGroup> _specialties;
    private readonly CheckEdit _worksInField;

    public VeterinarianDialog(IVeterinarianService service, VeterinarianForm form)
        : base(form.Id is null ? "Yeni veteriner" : "Veterineri düzenle")
    {
        _service = service;
        _form = form;
        _firstName = TextField(nameof(form.FirstName), "Ad", form.FirstName, true, 100);
        _lastName = TextField(nameof(form.LastName), "Soyad", form.LastName, true, 100);
        _diplomaNo = TextField(nameof(form.DiplomaNo), "Diploma no", form.DiplomaNo, true, 50);
        _phone = TextField(nameof(form.Phone), "Telefon (ör. 05321234567)", form.Phone, true, 20);
        _email = TextField(nameof(form.Email), "E-posta", form.Email, maxLength: 100);
        _color = Add(nameof(form.CalendarColor), "Takvim rengi", new ColorPickEdit { Color = ColorTranslator.FromHtml(form.CalendarColor) }, true);
        _specialties = Add(nameof(form.Specialties), "Uzmanlık alanları",
            new CheckList<AnimalGroup>(Enum.GetValues<AnimalGroup>().Select(g => (g, g.Text())), g => form.Specialties.HasFlag(g)) { Height = 150 }, true);
        _worksInField = CheckField(nameof(form.WorksInField), "Sahaya çıkar (saha planında görünür)", form.WorksInField);
    }

    protected override Result Save() => _service.Save(_form with
    {
        FirstName = _firstName.Text, LastName = _lastName.Text, DiplomaNo = _diplomaNo.Text, Phone = _phone.Text, Email = _email.Text,
        CalendarColor = $"#{_color.Color.R:X2}{_color.Color.G:X2}{_color.Color.B:X2}",
        Specialties = _specialties.CheckedValues.Aggregate(default(AnimalGroup), (all, g) => all | g),
        WorksInField = _worksInField.Checked
    });
}
