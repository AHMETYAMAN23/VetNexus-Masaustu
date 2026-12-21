using DevExpress.XtraEditors;
using VetNexus.Business.Reproduction;

namespace VetNexus.UI.Modules.Reproduction;

/// <summary>Boğalar, azot tankları, payetlerin yeri ve tohumlayıcılar.</summary>
public sealed class SemenPage : ModulePage
{
    private readonly ISemenService _service;
    private readonly DataGrid _bulls = new(), _tanks = new(), _straws = new(), _inseminators = new();
    private readonly SimpleButton[] _bullButtons, _tankButtons, _inseminatorButtons;

    public SemenPage(ISemenService service, ICurrentUser user) : base("Boğalar ve azot tankları")
    {
        _service = service;
        var canEdit = user.Can(Permission.EditRecords);

        _bulls.Column("Boğa", nameof(BullRow.Name), 100).Column("Tür", nameof(BullRow.Kind), 60).Column("Irk", nameof(BullRow.BreedName), 90).Column("Kayıt no", nameof(BullRow.RegistryNo), 100)
            .Column("Üretim merkezi", nameof(BullRow.ProductionCentre), 150).Column("Kullanılabilir payet", nameof(BullRow.Straws), 80, "N0")
            .Date("En yakın son kullanma", nameof(BullRow.NextExpiry)).Money("Payet fiyatı", nameof(BullRow.StrawPrice));
        _bulls.RowColor = row => row is BullRow { Straws: 0 } ? Theme.WarningBack : null;
        if (canEdit) _bulls.RowActivated += (_, _) => EditBull();
        var bullBar = Bar();
        Command("Yeni boğa", () => Open(new BullDialog(_service, null)), ButtonKind.Primary, canEdit, bullBar);
        _bullButtons =
        [
            Command("Düzenle", EditBull, visible: canEdit, bar: bullBar),
            Command("Sil", () => WithSelected<BullRow>(_bulls, b => Execute(() => _service.DeleteBull(b.Id), $"{b.Name} ve boş sperma kalemi silinecek. Emin misiniz?")), ButtonKind.Danger,
                canEdit, bullBar)
        ];

        _tanks.Column("Tank", nameof(TankRow.Name), 110).Column("Konum", nameof(TankRow.Location), 130).Column("Kanister", nameof(TankRow.CanisterCount), 60, "N0")
            .Column("Payet", nameof(TankRow.Straws), 60, "N0").Date("Son dolum", nameof(TankRow.LastFilledOn)).Date("Sonraki dolum", nameof(TankRow.NextFill))
            .Column("Kalan gün", nameof(TankRow.DaysLeft), 60, "N0").Column("Durum", nameof(TankRow.Status), 100);
        _tanks.RowColor = row => row is TankRow { DaysLeft: < 0 } ? Theme.ErrorBack : row is TankRow { IsWarning: true } ? Theme.WarningBack : null;
        if (canEdit) _tanks.RowActivated += (_, _) => EditTank();
        _straws.Column("Tank", nameof(StrawRow.Tank), 110).Column("Kanister", nameof(StrawRow.Canister), 60, "N0").Column("Boğa", nameof(StrawRow.Bull), 110)
            .Column("Lot", nameof(StrawRow.LotNo), 90).Column("Payet", nameof(StrawRow.Amount), 60, "N0").Date("Son kullanma", nameof(StrawRow.ExpiresOn));
        var tankBar = Bar();
        Command("Yeni tank", () => Open(new TankDialog(_service, null)), ButtonKind.Primary, canEdit, tankBar);
        _tankButtons =
        [
            Command("Azot dolumu kaydet", () => WithSelected<TankRow>(_tanks, t => Open(new TankFillDialog(_service, t))), visible: canEdit, bar: tankBar),
            Command("Düzenle", EditTank, visible: canEdit, bar: tankBar),
            Command("Sil", () => WithSelected<TankRow>(_tanks, t => Execute(() => _service.DeleteTank(t.Id), $"{t.Name} silinecek. Emin misiniz?")), ButtonKind.Danger, canEdit, tankBar)
        ];

        _inseminators.Column("Ad soyad", nameof(Inseminator.FullName), 150).Column("Sertifika no", nameof(Inseminator.CertificateNo), 110).Column("Telefon", nameof(Inseminator.Phone), 110);
        if (canEdit) _inseminators.RowActivated += (_, _) => EditInseminator();
        var inseminatorBar = Bar();
        Command("Yeni tohumlayıcı", () => Open(new InseminatorDialog(_service, null)), ButtonKind.Primary, canEdit, inseminatorBar);
        _inseminatorButtons =
        [
            Command("Düzenle", EditInseminator, visible: canEdit, bar: inseminatorBar),
            Command("Sil", () => WithSelected<Inseminator>(_inseminators, i => Execute(() => _service.DeleteInseminator(i.Id), $"{i.FullName} silinecek. Emin misiniz?")), ButtonKind.Danger,
                canEdit, inseminatorBar)
        ];

        var tabs = Tabs();
        Tab(tabs, "Boğalar", _bulls, bullBar);
        Tab(tabs, "Azot tankları", Split(_tanks, _straws, 260, below: true), tankBar);
        Tab(tabs, "Tohumlayıcılar", _inseminators, inseminatorBar);
        Body.Controls.Add(tabs);
    }

    public override void Reload() => Fetch(_service.Overview, data =>
    {
        _bulls.SetRows(data.Bulls);
        _tanks.SetRows(data.Tanks);
        _straws.SetRows(data.Straws);
        _inseminators.SetRows(data.Inseminators);
        foreach (var (buttons, count) in new[] { (_bullButtons, data.Bulls.Count), (_tankButtons, data.Tanks.Count), (_inseminatorButtons, data.Inseminators.Count) })
            foreach (var button in buttons) button.Enabled = count > 0;
        var warnings = data.Tanks.Count(t => t.IsWarning);
        Idle($"{data.Bulls.Count} boğa · {data.Straws.Sum(s => s.Amount):N0} payet" + (warnings > 0 ? $" · {warnings} tankın azot dolumu yaklaşıyor ya da gecikti" : ""));
    });

    private void EditBull() => WithSelected<BullRow>(_bulls, row => Open(new BullDialog(_service, row)));
    private void EditTank() => WithSelected<TankRow>(_tanks, row => Open(new TankDialog(_service, row)));
    private void EditInseminator() => WithSelected<Inseminator>(_inseminators, row => Open(new InseminatorDialog(_service, row)));
}
