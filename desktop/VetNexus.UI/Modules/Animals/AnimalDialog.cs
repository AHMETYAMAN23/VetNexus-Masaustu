using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

/// <summary>Bütün türler için tek pencere; tür değiştikçe yalnız ilgili alanlar görünür.</summary>
public sealed class AnimalDialog : EditDialog
{
    private readonly IAnimalService _service;
    private readonly AnimalForm _form;
    private readonly Choice<AnimalKind?> _kind;
    private readonly Choice<Guid?> _farm, _owner, _breed, _species;
    private readonly Choice<Sex?> _sex;
    private readonly Choice<CattleUse?> _cattleUse;
    private readonly Choice<HorseUse?> _horseUse;
    private readonly Choice<LivingArea?> _livingArea;
    private readonly Choice<PoultryPurpose?> _purpose;
    private readonly TextEdit _earTag, _name, _microchip, _color, _motherTag, _ring, _cites, _batchNo, _house;
    private readonly DateInput _birthDate, _neuteredOn, _petvetOn, _enteredOn;
    private readonly NumberInput _years, _months, _initialCount, _entryAge;
    private readonly CheckEdit _estimated, _neutered, _petvet, _forFood;
    private readonly MemoEdit _allergies, _behaviour;

    public AnimalDialog(IAnimalService service, IFarmService farms, ICustomerService customers, AnimalForm form)
        : base(form.Id is null ? "Yeni hayvan" : "Hayvanı düzenle", height: 620)
    {
        _service = service;
        _form = form;
        var kinds = Enum.GetValues<AnimalKind>().Where(k => form.Id is null || k.Group() == form.Kind.Group()).ToArray();
        _kind = Add(nameof(form.Kind), "Tür", Choices.OfEnum(null, kinds), true);
        _kind.Value = form.Kind;
        _farm = Lookup(nameof(form.FarmId), "İşletme", farms.Lookup(), "Seçin", form.FarmId, true);
        _owner = Lookup(nameof(form.OwnerCustomerId), "Sahip müşteri", customers.Lookup(), "Seçin", form.OwnerCustomerId, true);

        _earTag = TextField(nameof(form.EarTag), "Küpe no (ör. TR23-0001234)", form.EarTag, form.Id is null, 30);
        _batchNo = TextField(nameof(form.BatchNo), "Parti no", form.BatchNo, true, 50);
        _name = TextField(nameof(form.Name), "Ad", form.Name, true, 100);
        _species = Lookup(nameof(form.SpeciesId), "Egzotik tür", service.ExoticSpecies(), "Seçin", form.SpeciesId, true);
        _breed = Lookup(nameof(form.BreedId), "Irk", service.Breeds(form.Kind), "Belirtilmedi", form.BreedId, false);
        _sex = Add(nameof(form.Sex), "Cinsiyet", new Choice<Sex?>(), true);
        _birthDate = Add(nameof(form.BirthDate), "Doğum tarihi", new DateInput(form.BirthDate, optional: true), true);
        _estimated = CheckField(nameof(form.IsBirthDateEstimated), "Doğum tarihi bilinmiyor, yaş tahmini", form.IsBirthDateEstimated);
        _years = Add(nameof(form.EstimatedYears), "Tahmini yaş (yıl)", new NumberInput(form.EstimatedYears, 0, 100));
        _months = Add(nameof(form.EstimatedMonths), "Tahmini yaş (ay)", new NumberInput(form.EstimatedMonths, 0, 11));
        _microchip = TextField(nameof(form.MicrochipNo), "Mikroçip no (15 hane)", form.MicrochipNo, maxLength: 20);
        _ring = TextField(nameof(form.RingNo), "Halka / bilezik no", form.RingNo, maxLength: 30);
        _color = TextField(nameof(form.Color), "Renk / işaret", form.Color, maxLength: 100);
        _motherTag = TextField(nameof(form.MotherEarTag), "Anne küpe no", form.MotherEarTag, maxLength: 30);
        _cattleUse = Enumeration(nameof(form.CattleUse), "Verim yönü", form.CattleUse);
        _horseUse = Enumeration(nameof(form.HorseUse), "Kullanım", form.HorseUse);

        _livingArea = Enumeration(nameof(form.LivingArea), "Yaşam alanı", form.LivingArea);
        _neutered = CheckField(nameof(form.IsNeutered), "Kısırlaştırıldı", form.IsNeutered);
        _neuteredOn = Add(nameof(form.NeuteredOn), "Kısırlaştırma tarihi", new DateInput(form.NeuteredOn, optional: true));
        _petvet = CheckField(nameof(form.IsPetvetRegistered), "PETVET'e kayıtlı", form.IsPetvetRegistered);
        _petvetOn = Add(nameof(form.PetvetRegisteredOn), "PETVET kayıt tarihi", new DateInput(form.PetvetRegisteredOn, optional: true));
        _cites = TextField(nameof(form.CitesDocumentNo), "CITES belge no", form.CitesDocumentNo, maxLength: 50);
        _forFood = CheckField(nameof(form.IsForFood), "Gıda amaçlı yetiştiriliyor", form.IsForFood);
        _allergies = MemoField(nameof(form.Allergies), "Alerjiler", form.Allergies, maxLength: 300, height: 46);
        _behaviour = MemoField(nameof(form.BehaviourNote), "Davranış notu", form.BehaviourNote, maxLength: 300, height: 46);

        _purpose = Enumeration(nameof(form.Purpose), "Üretim amacı", form.Purpose);
        _enteredOn = Add(nameof(form.EnteredOn), "Giriş tarihi", new DateInput(form.EnteredOn), true);
        _initialCount = Add(nameof(form.InitialCount), "Başlangıç adedi", new NumberInput(form.InitialCount, 1, 1_000_000), true);
        _entryAge = Add(nameof(form.EntryAgeDays), "Girişteki yaş (gün)", new NumberInput(form.EntryAgeDays, 0, 1000), true);
        _house = TextField(nameof(form.House), "Kümes", form.House, true, 50);

        FillSexes();
        _sex.Value = form.Sex;
        ShowKindFields();
        _kind.EditValueChanged += (_, _) =>
        {
            _breed.Refill(_service.Breeds(Kind), "Belirtilmedi");
            FillSexes();
            ShowKindFields();
        };
        foreach (var check in new[] { _estimated, _neutered, _petvet }) check.CheckedChanged += (_, _) => ShowKindFields();
    }

    private AnimalKind Kind => _kind.Value ?? AnimalKind.Cattle;

    private Choice<Guid?> Lookup(string key, string label, IEnumerable<LookupItem> items, string emptyText, Guid? value, bool required)
    {
        var box = Add(key, label, Choices.OfLookup(items, emptyText), required);
        box.Value = value;
        return box;
    }

    private Choice<T?> Enumeration<T>(string key, string label, T value) where T : struct, Enum
    {
        var box = Add(key, label, Choices.OfEnum<T>());
        box.Value = value;
        return box;
    }

    private void FillSexes() =>
        _sex.Fill(Enum.GetValues<Sex>().Where(s => s != Sex.Unknown || Kind == AnimalKind.Exotic).Select(s => ((Sex?)s, s.Text())));

    private void ShowKindFields()
    {
        var kind = Kind;
        var isFlock = kind == AnimalKind.Chicken;
        var isExotic = kind == AnimalKind.Exotic;
        var isEstimated = isExotic && _estimated.Checked;

        ShowField(_farm, !kind.HasOwner());
        ShowField(_owner, kind.HasOwner());
        ShowField(_breed, !isExotic);
        ShowField(_species, isExotic);
        foreach (var field in new Control[] { _earTag, _motherTag }) ShowField(field, kind.HasEarTag());
        foreach (var field in new Control[] { _name, _microchip }) ShowField(field, !kind.HasEarTag() && !isFlock);
        foreach (var field in new Control[] { _sex, _color }) ShowField(field, !isFlock);
        ShowField(_birthDate, !isFlock && !isEstimated);
        ShowField(_estimated, isExotic);
        foreach (var field in new Control[] { _years, _months }) ShowField(field, isEstimated);
        ShowField(_cattleUse, kind == AnimalKind.Cattle);
        ShowField(_horseUse, kind == AnimalKind.Horse);
        foreach (var field in new Control[] { _livingArea, _neutered, _allergies, _behaviour }) ShowField(field, kind.IsPet());
        ShowField(_neuteredOn, kind.IsPet() && _neutered.Checked);
        ShowField(_petvet, kind.HasOwner());
        ShowField(_petvetOn, kind.HasOwner() && _petvet.Checked);
        foreach (var field in new Control[] { _ring, _cites, _forFood }) ShowField(field, isExotic);
        foreach (var field in new Control[] { _batchNo, _purpose, _enteredOn, _initialCount, _entryAge, _house }) ShowField(field, isFlock);
    }

    protected override Result Save() => _service.Save(_form with
    {
        Kind = Kind, FarmId = _farm.Value, OwnerCustomerId = _owner.Value, BreedId = _breed.Value, SpeciesId = _species.Value,
        EarTag = _earTag.Text, Name = _name.Text, MicrochipNo = _microchip.Text, Sex = _sex.Value ?? Sex.Female, BirthDate = _birthDate.Date,
        Color = _color.Text, MotherEarTag = _motherTag.Text, CattleUse = _cattleUse.Value ?? default, HorseUse = _horseUse.Value ?? default,
        LivingArea = _livingArea.Value ?? default, IsNeutered = _neutered.Checked, NeuteredOn = _neuteredOn.Date,
        IsPetvetRegistered = _petvet.Checked, PetvetRegisteredOn = _petvetOn.Date, Allergies = _allergies.Text, BehaviourNote = _behaviour.Text,
        RingNo = _ring.Text, CitesDocumentNo = _cites.Text, IsForFood = Kind == AnimalKind.Exotic && _forFood.Checked,
        IsBirthDateEstimated = _estimated.Checked, EstimatedYears = _years.Integer, EstimatedMonths = _months.Integer,
        BatchNo = _batchNo.Text, Purpose = _purpose.Value ?? default, EnteredOn = _enteredOn.Date, InitialCount = _initialCount.Integer,
        EntryAgeDays = _entryAge.Integer, House = _house.Text
    });
}
