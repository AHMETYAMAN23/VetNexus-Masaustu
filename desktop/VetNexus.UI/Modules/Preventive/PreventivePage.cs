using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Preventive;

namespace VetNexus.UI.Modules.Preventive;

/// <summary>Koruyucu hekimlik takvimi, yapılan uygulamalar ve kampanya kapsamı.</summary>
public sealed class PreventivePage : ModulePage
{
    private readonly IPreventiveService _service;
    private readonly IVeterinarianService _veterinarians;
    private readonly Guid? _currentVeterinarianId;
    private readonly StatCards _cards = new("Gecikmiş", "Bu hafta", "Bu ay", "Uygulanmayacak");
    private readonly DataGrid _grid = new(), _history = new(), _campaigns = new(), _missing = new();
    private readonly SearchControl _search;
    private readonly Choice<PreventiveStatus?> _status;
    private readonly Choice<ProcedureType?> _type;
    private readonly Choice<Guid?> _veterinarian, _farm, _customer;
    private readonly DateInput _from, _to;
    private readonly SimpleButton _apply, _skip, _undoSkip;

    public PreventivePage(IPreventiveService service, IVeterinarianService veterinarians, IFarmService farms, ICustomerService customers, ICurrentUser user)
        : base("Koruyucu hekimlik")
    {
        (_service, _veterinarians, _currentVeterinarianId) = (service, veterinarians, user.CurrentUser?.VeterinarianId);
        var canEdit = user.Can(Permission.EditRecords);
        _apply = Command("Uygula", Apply, ButtonKind.Primary, canEdit);
        _skip = Command("Uygulanmayacak", () => WithSelected<PreventiveRow>(_grid, r => Open(new SkipDialog(_service, _veterinarians, r, _currentVeterinarianId))), visible: canEdit);
        _undoSkip = Command("Takvime geri al", () => WithSelected<PreventiveRow>(_grid, r =>
            Execute(() => _service.UndoSkip(r.SkipId!.Value), $"{r.Animal} için {r.Procedure} yeniden takvime alınsın mı?")), visible: canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Hayvan, işlem ya da işletme ara", 220, filters);
        _status = Filter(Choices.OfEnum<PreventiveStatus>("Geciken ve 30 gün"), 150, "Durum", filters);
        _type = Filter(Choices.OfEnum<ProcedureType>("Tümü"), 120, "İşlem", filters);
        _veterinarian = Filter(Choices.OfLookup(veterinarians.Lookup(), "Tümü"), 150, "Veteriner", filters);
        _veterinarian.Value = _currentVeterinarianId;
        _farm = Filter(Choices.OfLookup(farms.Lookup(), "Tümü"), 180, "İşletme", filters);
        _customer = Filter(Choices.OfLookup(customers.Lookup(), "Tümü"), 170, "Müşteri", filters);

        ScheduleColumns(_grid, withAnimal: true);
        _grid.SelectionChanged += (_, _) => UpdateCommands();
        if (canEdit) _grid.RowActivated += (_, _) => Apply();

        _history.Time("Tarih", nameof(ApplicationRow.Date)).Column("Hayvan", nameof(ApplicationRow.Animal), 85).Column("İşletme / sahip", nameof(ApplicationRow.Owner), 120)
            .Column("İşlem", nameof(ApplicationRow.Procedure), 170).Column("Doz", nameof(ApplicationRow.Dose), 50).Column("Ürün", nameof(ApplicationRow.Product), 120)
            .Column("Lot", nameof(ApplicationRow.LotNo), 65).Column("Veteriner", nameof(ApplicationRow.Veterinarian), 90)
            .Column("Sonuç", nameof(ApplicationRow.Result), 80).Column("Not", nameof(ApplicationRow.Note), 90);
        var historyBar = Bar();
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-30))), 115, "Tarih aralığı", historyBar);
        _to = Filter(new DateInput(), 115, bar: historyBar);
        Command("Uygulamayı iptal et", () => WithSelected<ApplicationRow>(_history, a => Execute(() => _service.Cancel(a.Id),
            $"{a.Animal} için {a.Procedure} kaydı iptal edilecek; kullanılan ürün depoya döner, borcu ters kayıtla kapanır. Emin misiniz?")), ButtonKind.Danger, canEdit, historyBar);

        _campaigns.Column("Kampanya", nameof(CampaignRow.Name), 200).Column("Tür", nameof(CampaignRow.Kind), 55).Column("Dönem", nameof(CampaignRow.Period), 170)
            .Column("Kapsam", nameof(CampaignRow.Coverage), 130);
        _campaigns.RowColor = row => row is CampaignRow { IsOpen: true, Percent: < 100, Target: > 0 } ? Theme.WarningBack : null;
        _campaigns.SelectionChanged += (_, _) => _missing.SetRows(_campaigns.Selected<CampaignRow>()?.Missing ?? []);
        _missing.Column("Eksik işletme", nameof(CampaignFarm.Farm), 150).Column("Aşısız", nameof(CampaignFarm.Missing), 55, "N0").Column("Hedef", nameof(CampaignFarm.Target), 55, "N0");
        var campaignBar = Bar();
        Command("Ayları değiştir", () => WithSelected<CampaignRow>(_campaigns, c => Open(new CampaignMonthsDialog(_service, c))), visible: user.Can(Permission.ManageSettings), bar: campaignBar);
        var campaignNote = Theme.Label("Kaçırılan kampanya gecikmiş listesine düşmez; vade bir sonraki dönemdir.", Theme.SmallFont, Theme.MutedText);
        campaignNote.Margin = new Padding(4, 11, 0, 0);
        campaignBar.Controls.Add(campaignNote);

        var tabs = Tabs();
        Tab(tabs, "Takvim", _grid);
        Tab(tabs, "Yapılanlar", _history, historyBar);
        Tab(tabs, "Kampanyalar", Split(_campaigns, _missing, 360), campaignBar);
        tabs.SelectedPageChanged += (_, _) => UpdateCommands(tabs.SelectedTabPageIndex == 0);
        Body.Controls.Add(tabs);
        Body.Controls.Add(filters);
        Body.Controls.Add(_cards);
        UpdateCommands();
    }

    /// <summary>Takvim satırlarının sütunları; Hayvanlar ekranı da kullanır.</summary>
    public static void ScheduleColumns(DataGrid grid, bool withAnimal)
    {
        if (withAnimal)
            grid.Column("Hayvan", nameof(PreventiveRow.Animal), 90).Column("Tür", nameof(PreventiveRow.Kind), 50).Column("İşletme / sahip", nameof(PreventiveRow.Owner), 130);
        grid.Column("İşlem", nameof(PreventiveRow.Procedure), 180);
        if (withAnimal) grid.Column("Türü", nameof(PreventiveRow.Type), 60).Column("Varsayılan ürün", nameof(PreventiveRow.Product), 120);
        grid.Date("Son", nameof(PreventiveRow.LastDate)).Date("Sıradaki", nameof(PreventiveRow.NextDate)).Column("Kalan", nameof(PreventiveRow.Remaining), 75);
        if (withAnimal) grid.Column("Uyarı", nameof(PreventiveRow.Warning), 90);
        grid.RowColor = row => row switch
        {
            PreventiveRow { IsSkipped: true } => Theme.Line,
            PreventiveRow { IsOverdue: true } => Theme.ErrorBack,
            PreventiveRow { DaysLeft: <= 7 } => Theme.WarningBack,
            _ => null
        };
    }

    public override void Reload()
    {
        var filter = new PreventiveFilter
        {
            Search = _search.Text, Status = _status.Value, Type = _type.Value, VeterinarianId = _veterinarian.Value, FarmId = _farm.Value, CustomerId = _customer.Value
        };
        var (from, to) = (_from.Required, _to.Required);
        Fetch(() => (List: _service.List(filter), History: _service.Applications(from, to, filter.Search, filter.VeterinarianId), Campaigns: _service.Campaigns()), data =>
        {
            _cards.Set(0, data.List.Overdue.ToString("N0"), "Sırası geçmiş işlem", data.List.Overdue > 0);
            _cards.Set(1, data.List.ThisWeek.ToString("N0"), "Önümüzdeki 7 gün");
            _cards.Set(2, data.List.ThisMonth.ToString("N0"), "Önümüzdeki 30 gün");
            _cards.Set(3, data.List.Skipped.ToString("N0"), "Takvimden çıkarılmış");
            _grid.SetRows(data.List.Rows);
            _history.SetRows(data.History);
            _campaigns.SetRows(data.Campaigns);
            _missing.SetRows(_campaigns.Selected<CampaignRow>()?.Missing ?? []);
            UpdateCommands();
            Idle($"Takvimde {data.List.Rows.Count:N0} satır · {data.History.Count:N0} uygulama");
        });
    }

    private void UpdateCommands(bool onSchedule = true)
    {
        var row = onSchedule ? _grid.Selected<PreventiveRow>() : null;
        _apply.Enabled = row is not null;
        _skip.Enabled = row is { IsSkipped: false };
        _undoSkip.Enabled = row is { IsSkipped: true };
    }

    private void Apply() => WithSelected<PreventiveRow>(_grid, row =>
    {
        var options = _service.GetApplyOptions(row.AnimalId);
        if (options.IsSuccess) Open(new PreventiveApplyDialog(_service, row.AnimalId, options.Value, row.ProcedureId, _currentVeterinarianId));
        else Dialogs.Error(FindForm(), options.Message);
    });
}
