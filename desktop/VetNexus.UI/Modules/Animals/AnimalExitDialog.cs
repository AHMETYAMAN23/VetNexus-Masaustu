using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

public sealed class AnimalExitDialog : EditDialog
{
    private readonly IAnimalExitService _service;
    private readonly AnimalRow _animal;
    private readonly Choice<ExitReason?> _reason;
    private readonly DateInput _date;
    private readonly Choice<Guid?> _farm;
    private readonly MemoEdit _cause;

    public AnimalExitDialog(IAnimalExitService service, IFarmService farms, AnimalRow animal) : base($"Kayıttan çıkar: {animal.Identity}", saveText: "Kayıttan çıkar")
    {
        _service = service;
        _animal = animal;
        Note("Hayvan listelerden kalkar; geçmiş kayıtları korunur.");
        _reason = Add(nameof(AnimalExitForm.Reason), "Çıkış nedeni", Choices.OfEnum(null, service.AllowedReasons(animal.Kind).ToArray()), true);
        _date = Add(nameof(AnimalExitForm.Date), "Çıkış tarihi", new DateInput(), true);
        _farm = Add(nameof(AnimalExitForm.TransferFarmId), "Hedef işletme", Choices.OfLookup(farms.Lookup().Where(f => f.Id != animal.FarmId), "Seçin"), true);
        _cause = MemoField(nameof(AnimalExitForm.DeathCause), "Ölüm nedeni", maxLength: 300);
        _reason.EditValueChanged += (_, _) => ShowReasonFields();
        ShowReasonFields();
    }

    private void ShowReasonFields()
    {
        ShowField(_farm, _reason.Value == ExitReason.Transfer);
        ShowField(_cause, _reason.Value == ExitReason.Death && _animal.Kind != AnimalKind.Chicken);
    }

    protected override Result Save() =>
        _service.Exit(new AnimalExitForm(_animal.Id, _reason.Value ?? ExitReason.Sale, _date.Required, _farm.Value, _cause.Text));
}
