using DevExpress.XtraEditors;
using VetNexus.Business.Messaging;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Messaging;

/// <summary>Giden kutusu, günlük otomatik mesajlar ve şablonlar.</summary>
public sealed class MessagesPage : ModulePage
{
    private readonly IMessageService _service;
    private readonly ICustomerService _customers;
    private readonly DataGrid _grid = new(), _templates = new();
    private readonly StatCards _cards = new("Kuyrukta", "Gönderildi", "Hata", "İzin yok");
    private readonly Choice<MessageStatus?> _status;
    private readonly Choice<MessageChannel?> _channel;
    private readonly SearchControl _search;
    private readonly SimpleButton _retry;
    private readonly MemoEdit _preview = new() { ReadOnly = true, Dock = DockStyle.Fill };

    public MessagesPage(IMessageService service, ICustomerService customers, ICurrentUser user) : base("Mesajlar")
    {
        (_service, _customers) = (service, customers);
        var canEdit = user.Can(Permission.EditRecords);
        var bar = Bar();
        Command("Yeni mesaj", NewMessage, ButtonKind.Primary, canEdit, bar);
        Command("Günlük mesajları gönder", () => Execute(_service.RunDaily,
            "Yarınki koruyucu işlem ve randevular, vadesi geçmiş borçlar (haftada bir) ve bugün biten arınmalar için mesaj yazılacak. Devam edilsin mi?"), visible: canEdit, bar: bar);
        _retry = Command("Yeniden dene", () => WithSelected<MessageRow>(_grid, m => Execute(() => _service.Retry(m.Id))), visible: canEdit, bar: bar);
        ExcelCommand(_grid, bar);
        _search = Search("Müşteri ya da metin ara", 200, bar);
        _status = Filter(Choices.OfEnum<MessageStatus>("Tümü"), 115, "Durum", bar);
        _channel = Filter(Choices.OfEnum<MessageChannel>("Tümü"), 105, "Kanal", bar);

        _grid.Time("Tarih", nameof(MessageRow.Date)).Column("Müşteri", nameof(MessageRow.Customer), 130).Column("Kanal", nameof(MessageRow.Channel), 65)
            .Column("Alıcı", nameof(MessageRow.Recipient), 85).Column("Tür", nameof(MessageRow.Kind), 130).Column("Durum", nameof(MessageRow.Status), 70)
            .Column("Açıklama", nameof(MessageRow.FailureReason), 160);
        _grid.RowColor = row => row switch
        {
            MessageRow { Status: MessageStatus.Failed } => Theme.ErrorBack, MessageRow { Status: MessageStatus.NoConsent } => Theme.WarningBack, _ => null
        };
        _grid.SelectionChanged += (_, _) => ShowMessage();

        var templateBar = Bar();
        Command("Düzenle", EditTemplate, ButtonKind.Primary, canEdit, templateBar);
        _templates.Column("Şablon", nameof(TemplateRow.Name), 130).Column("Metin", nameof(TemplateRow.Text), 480).Column("Doldurulan bilgiler", nameof(TemplateRow.Variables), 260);
        if (canEdit) _templates.RowActivated += (_, _) => EditTemplate();

        var tabs = Tabs();
        Tab(tabs, "Giden kutusu", Split(_grid, _preview, 330), _cards, bar);
        Tab(tabs, "Şablonlar", _templates, templateBar);
        Body.Controls.Add(tabs);
    }

    public override void Reload()
    {
        var filter = new MessageFilter(_status.Value, _channel.Value, _search.Text);
        Fetch(() => (Box: _service.Box(filter), Templates: _service.Templates()), data =>
        {
            _grid.SetRows(data.Box.Rows);
            _templates.SetRows(data.Templates);
            _cards.Set(0, data.Box.Queued.ToString());
            _cards.Set(1, data.Box.Sent.ToString());
            _cards.Set(2, data.Box.Failed.ToString(), alert: data.Box.Failed > 0);
            _cards.Set(3, data.Box.NoConsent.ToString());
            ShowMessage();
            Idle($"{data.Box.Rows.Count} mesaj. Gönderim simülasyondur, gerçek mesaj gitmez.");
        });
    }

    private void ShowMessage()
    {
        var row = _grid.Selected<MessageRow>();
        _retry.Enabled = row is { Status: MessageStatus.Failed or MessageStatus.NoConsent };
        _preview.Text = row is null ? "" : $"{row.Text}{(row.SentAt is { } at ? $"{Environment.NewLine}{Environment.NewLine}Gönderildi: {at.ToText()}" : "")}";
    }

    private void NewMessage()
    {
        var dialog = new MessageDialog(_service, _customers.Lookup());
        if (Open(dialog)) Success(dialog.SavedMessage);
    }

    private void EditTemplate() => WithSelected<TemplateRow>(_templates, row => Open(new TemplateDialog(_service, row)));
}
