using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Laboratory;
using VetNexus.Business.People;
using VetNexus.UI.Modules.Clinic;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Alınan numuneye numara verir.</summary>
public sealed class SampleDialog : EditDialog
{
    private readonly ILaboratoryService _service;
    private readonly Choice<Guid?> _animal, _veterinarian, _panel;
    private readonly Choice<SampleType?> _type;

    public SampleDialog(ILaboratoryService service, IAnimalService animals, IVeterinarianService veterinarians, Guid? veterinarianId) : base("Yeni numune")
    {
        _service = service;
        _animal = Add(nameof(SampleForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter())), true, wide: true);
        _type = Add(nameof(SampleForm.Type), "Numune türü", Choices.OfEnum<SampleType>("Seçin"), true);
        _panel = Add(nameof(SampleForm.PanelId), "İstenen panel", Choices.OfLookup(service.Panels(), "Belirtilmedi"));
        _veterinarian = Add(nameof(SampleForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        Note("Verilen numune numarası cihaza da girilirse, cihazın dosyasındaki sonuç bu hayvanla kesin eşleşir.", Theme.Surface);
    }

    protected override Result Save() => _service.CreateSample(new SampleForm(_animal.Value, _veterinarian.Value, _type.Value, _panel.Value));
}

/// <summary>Cihaz dosyasının sütunlarını numune no, hasta, tarih ya da bir parametreyle eşleştirir.</summary>
public sealed class DeviceProfileDialog : EditDialog
{
    private const string SampleNo = "#numune", Patient = "#hasta", Date = "#tarih";

    private readonly IDeviceImportService _service;
    private readonly DeviceProfileForm _form;
    private readonly TextEdit _name, _device;
    private readonly CheckEdit _comma;
    private readonly List<(string Column, Choice<string?> Use)> _columns = [];

    /// <param name="service">Aktarım servisi.</param>
    /// <param name="form">Düzenlenecek profil ya da örnek dosyadan önerilen eşleştirme.</param>
    /// <param name="columns">Örnek dosyanın bütün sütunları; düzenlemede yalnız eşleşmiş sütunlar bilinir.</param>
    public DeviceProfileDialog(IDeviceImportService service, DeviceProfileForm form, IReadOnlyList<string>? columns = null) : base(form.Id is null ? "Yeni cihaz profili" : "Cihaz profilini düzenle")
    {
        (_service, _form) = (service, form);
        _name = TextField(nameof(DeviceProfileForm.Name), "Profil adı", form.Name, required: true, maxLength: 100);
        _device = TextField(nameof(DeviceProfileForm.DeviceName), "Cihaz adı", form.DeviceName, maxLength: 100);
        _comma = CheckField(nameof(DeviceProfileForm.UsesDecimalComma), "Ondalık ayırıcı virgül (12,5)", form.UsesDecimalComma);
        Section("Dosyadaki sütunlar");
        Note($"Alan ayırıcı: {(form.Separator == '\t' ? "sekme" : form.Separator)}. Kullanılmayacak sütunları boş bırakın.", Theme.Surface);
        var uses = new[] { (SampleNo, "Numune no"), (Patient, "Hasta (küpe, mikroçip ya da ad)"), (Date, "Tarih") }.Concat(service.Parameters().Select(p => (p.Code, $"{p.Name} ({p.Code})")))
            .Select(p => ((string?)p.Item1, p.Item2)).ToList();
        columns ??= new[] { form.SampleNoColumn, form.PatientColumn, form.DateColumn }.OfType<string>().Concat(form.Mappings.Select(m => m.Column)).ToList();
        foreach (var column in columns)
        {
            var use = Add("", column, new Choice<string?>().Fill(uses, "Kullanılmıyor"));
            use.Value = column == form.SampleNoColumn ? SampleNo : column == form.PatientColumn ? Patient : column == form.DateColumn ? Date : form.Mappings.FirstOrDefault(m => m.Column == column).Code;
            _columns.Add((column, use));
        }
    }

    protected override Result Save()
    {
        string? ColumnOf(string use) => _columns.Find(c => c.Use.Value == use).Column;
        if (new[] { SampleNo, Patient, Date }.Any(u => _columns.Count(c => c.Use.Value == u) > 1)) return Result.Fail("Numune no, hasta ve tarih yalnız birer sütuna bağlanabilir.");
        return _service.SaveProfile(_form with
        {
            Name = _name.Text, DeviceName = _device.Text, UsesDecimalComma = _comma.Checked, SampleNoColumn = ColumnOf(SampleNo), PatientColumn = ColumnOf(Patient), DateColumn = ColumnOf(Date),
            Mappings = _columns.Where(c => c.Use.Value is { } use && use[0] != '#').Select(c => (c.Column, c.Use.Value!)).ToList()
        });
    }
}

/// <summary>Cihazın dosya bıraktığı klasörü ekler.</summary>
public sealed class WatchedFolderDialog : EditDialog
{
    private readonly IDeviceImportService _service;
    private readonly ButtonEdit _path = new();
    private readonly Choice<Guid?> _profile;

    public WatchedFolderDialog(IDeviceImportService service) : base("İzlenecek klasör")
    {
        _service = service;
        _path.Properties.MaxLength = 260;
        _path.ButtonClick += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Cihazın sonuç dosyalarını bıraktığı klasör", UseDescriptionForTitle = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) _path.Text = dialog.SelectedPath;
        };
        Add("Path", "Klasör", _path, true, wide: true);
        _profile = Add("Profile", "Cihaz profili", Choices.OfLookup(service.Profiles().Select(p => new LookupItem(p.Id, p.Name)), "Sütunlara göre bulunur"));
        Note("Laboratuvar sayfası açıldığında ve yenilendiğinde klasördeki yeni CSV dosyaları alınır, ardından \"islenen\" alt klasörüne taşınır.", Theme.Surface);
    }

    protected override Result Save() => _service.SaveFolder(_path.Text, _profile.Value);
}
