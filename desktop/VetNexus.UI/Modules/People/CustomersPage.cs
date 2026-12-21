using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Finance;
using VetNexus.Business.People;
using VetNexus.UI.Modules.Finance;

namespace VetNexus.UI.Modules.People;

/// <summary>Müşteri listesi; altta seçili müşterinin işletmeleri, hayvanları ve hesabı. Değişiklikler yalnız yönetici ve sekretere açıktır.</summary>
public sealed class CustomersPage : ModulePage
{
    private readonly ICustomerService _service;
    private readonly IFarmService _farms;
    private readonly IAnimalService _animals;
    private readonly IAccountService _accounts;
    private readonly IVeterinarianService _veterinarians;
    private readonly DataGrid _grid = new(), _farmGrid = new(), _animalGrid = new(), _accountGrid = new();
    private readonly DevExpress.XtraTab.XtraTabPage _accountTab;
    private readonly SearchControl _search;
    private readonly Choice<bool?> _type;
    private readonly CheckEdit _includeInactive;
    private readonly SimpleButton _edit, _addFarm, _toggle;

    public CustomersPage(ICustomerService service, IFarmService farms, IAnimalService animals, IAccountService accounts, IVeterinarianService veterinarians, ICurrentUser user) : base("Müşteriler")
    {
        _service = service;
        _farms = farms;
        _animals = animals;
        _accounts = accounts;
        _veterinarians = veterinarians;
        var canEdit = user.Can(Permission.EditCustomers);

        Command("Yeni müşteri", () => Open(new CustomerDialog(_service, new CustomerForm())), ButtonKind.Primary, canEdit);
        _edit = Command("Düzenle", Edit, visible: canEdit);
        _addFarm = Command("İşletme ekle", () => WithSelected<CustomerRow>(_grid, AddFarm), visible: user.Can(Permission.EditRecords));
        _toggle = Command("Pasifleştir", ToggleActive, visible: canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Ad, TCKN, vergi no ya da telefon ara", 280, filters);
        _type = Filter(new Choice<bool?>().Fill([(false, "Şahıs"), (true, "Kurum")], "Tümü"), 120, "Tür", filters);
        _includeInactive = Filter(new CheckEdit { Text = "Pasifleri göster" }, bar: filters);

        _grid.Column("Ad / unvan", nameof(CustomerRow.DisplayName), 170)
            .Column("Tür", nameof(CustomerRow.Type), 55)
            .Column("TCKN / vergi no", nameof(CustomerRow.IdentityNo), 90)
            .Column("Telefon", nameof(CustomerRow.Phone), 90)
            .Column("E-posta", nameof(CustomerRow.Email), 130)
            .Column("İşletme", nameof(CustomerRow.FarmCount), 55, "N0")
            .Column("Hayvan", nameof(CustomerRow.AnimalCount), 55, "N0")
            .Column("İletişim izni", nameof(CustomerRow.Consent), 140)
            .Column("Durum", nameof(CustomerRow.Status), 55);
        _grid.RowColor = row => row is CustomerRow { IsActive: false } ? Theme.Line : null;
        _grid.SelectionChanged += (_, _) => UpdateCommands();
        if (canEdit) _grid.RowActivated += (_, _) => Edit();

        _farmGrid.Column("İşletme", nameof(FarmRow.Name), 130).Column("Tür", nameof(FarmRow.Type), 70).Column("İşletme no", nameof(FarmRow.FarmNo), 90)
            .Column("İlçe", nameof(FarmRow.District), 80).Column("Köy / mahalle", nameof(FarmRow.Village), 100)
            .Column("Sorumlu veteriner", nameof(FarmRow.ResponsibleVeterinarian), 110).Column("Hayvan / parti", nameof(FarmRow.AnimalCount), 70, "N0");
        _animalGrid.Column("Kimlik", nameof(AnimalRow.Identity), 110).Column("Tür", nameof(AnimalRow.Kind), 60).Column("Irk / tür", nameof(AnimalRow.Breed), 90)
            .Column("Yaş", nameof(AnimalRow.Age), 80).Column("İşletme / sahip", nameof(AnimalRow.Owner), 130).Column("Uyarı", nameof(AnimalRow.Warning), 100);
        var tabs = Tabs();
        Tab(tabs, "İşletmeleri", _farmGrid);
        Tab(tabs, "Hayvanları", _animalGrid);
        _accountTab = Tab(tabs, "Hesabı", _accountGrid.EntryColumns(withCustomer: false));
        Body.Controls.Add(Split(_grid, tabs, 240, below: true));
        Body.Controls.Add(filters);
    }

    public override void Reload()
    {
        var (search, type, includeInactive) = (_search.Text, _type.Value, _includeInactive.Checked);
        Fetch(() => _service.List(search, type, includeInactive), rows =>
        {
            _grid.SetRows(rows);
            if (rows.Count == 0) UpdateCommands();
            Idle($"{rows.Count} müşteri");
        });
    }

    private void UpdateCommands()
    {
        var row = _grid.Selected<CustomerRow>();
        _edit.Enabled = _addFarm.Enabled = row is { IsActive: true };
        _toggle.Enabled = row is not null;
        _toggle.Text = row is { IsActive: false } ? "Aktifleştir" : "Pasifleştir";
        if (row is null)
        {
            _farmGrid.SetRows<FarmRow>([]);
            _animalGrid.SetRows<AnimalRow>([]);
            _accountGrid.SetRows<EntryRow>([]);
            _accountTab.Text = "Hesabı";
            return;
        }

        Fetch(() => (Farms: _farms.List(customerId: row.Id), Animals: _animals.List(new AnimalFilter { CustomerId = row.Id }), Account: _accounts.GetAccount(row.Id)), details =>
        {
            _farmGrid.SetRows(details.Farms);
            _animalGrid.SetRows(details.Animals);
            if (!details.Account.IsSuccess) return;
            _accountGrid.SetRows(details.Account.Value.Entries);
            _accountTab.Text = $"Hesabı (bakiye {details.Account.Value.Balance.ToMoney()})";
        });
    }

    private void Edit() => WithSelected<CustomerRow>(_grid, row =>
    {
        if (!row.IsActive) return;
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new CustomerDialog(_service, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void AddFarm(CustomerRow row) => Open(new FarmDialog(_farms, _service, _veterinarians, new FarmForm { CustomerId = row.Id }));

    private void ToggleActive() => WithSelected<CustomerRow>(_grid, row =>
    {
        if (row.IsActive)
            Execute(() => _service.Deactivate(row.Id), $"{row.DisplayName} pasifleştirilecek; listelerden kalkar, geçmişi korunur. Emin misiniz?");
        else
            Execute(() => _service.Activate(row.Id));
    });
}
