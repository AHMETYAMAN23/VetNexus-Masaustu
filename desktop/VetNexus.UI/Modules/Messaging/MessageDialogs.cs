using DevExpress.XtraEditors;
using VetNexus.Business.Messaging;

namespace VetNexus.UI.Modules.Messaging;

/// <summary>Şablondan ya da serbest metinle tek mesaj.</summary>
public sealed class MessageDialog : EditDialog
{
    private readonly IMessageService _service;
    private readonly Choice<Guid?> _customer;
    private readonly Choice<MessageTemplateType?> _template;
    private readonly Choice<MessageChannel> _channel;
    private readonly MemoEdit _text;
    private readonly LabelControl _info;
    private MessageDraft? _draft;

    public string SavedMessage { get; private set; } = "";

    public MessageDialog(IMessageService service, IReadOnlyList<LookupItem> customers) : base("Yeni mesaj", saveText: "Gönder")
    {
        _service = service;
        _customer = Add(nameof(MessageForm.CustomerId), "Müşteri", Choices.OfLookup(customers, "Seçin"), true);
        _template = Add(nameof(MessageForm.TemplateType), "Şablon",
            Choices.OfEnum("Serbest metin", Enum.GetValues<MessageTemplateType>().Where(t => t != MessageTemplateType.DischargeInstruction).ToArray()));
        _channel = Add("Channel", "Kanal", new Choice<MessageChannel>().Fill(Enum.GetValues<MessageChannel>().Select(c => (c, c.Text()))));
        _channel.Value = MessageChannel.Sms;
        _text = MemoField(nameof(MessageForm.Text), "Metin", required: true, maxLength: 1000, height: 150);
        _info = Note("Müşteri seçin.");
        _customer.EditValueChanged += (_, _) => Compose();
        _template.EditValueChanged += (_, _) => Compose();
        _channel.EditValueChanged += (_, _) => ShowInfo();
        _text.EditValueChanged += (_, _) => ShowInfo();
    }

    private void Compose()
    {
        _draft = _customer.Value is { } customer && _service.Compose(customer, _template.Value) is { IsSuccess: true } result ? result.Value : null;
        if (_draft is not null && _template.Value is not null) _text.Text = _draft.Text;
        ShowInfo();
    }

    private void ShowInfo()
    {
        if (_draft is null)
        {
            (_info.Text, _info.BackColor) = ("Müşteri seçin.", Theme.Highlight);
            return;
        }

        var allowed = _draft.Allows(_channel.Value);
        var parts = _channel.Value == MessageChannel.Sms ? $" · {_text.Text.Length} karakter, {MessageText.SmsParts(_text.Text)} SMS" : "";
        _info.Text = allowed ? $"Alıcı: {_draft.Recipient}{parts}. Gönderim simülasyondur, gerçek mesaj gitmez."
            : $"Müşterinin {_channel.Value.Text()} izni yok (KVKK / İYS). Mesaj gönderilmez, giden kutusuna \"İzin yok\" olarak yazılır. İzin müşteri kartından verilir.";
        _info.BackColor = allowed ? Theme.Highlight : Theme.WarningBack;
    }

    protected override Result Save()
    {
        var result = _service.Send(new MessageForm(_customer.Value, _channel.Value, _template.Value, _text.Text));
        if (result.IsSuccess) SavedMessage = result.Message;
        return result;
    }
}

public sealed class TemplateDialog : EditDialog
{
    private readonly IMessageService _service;
    private readonly TemplateRow _row;
    private readonly MemoEdit _text;

    public TemplateDialog(IMessageService service, TemplateRow row) : base($"Şablon: {row.Name}")
    {
        (_service, _row) = (service, row);
        Note($"Gönderirken doldurulan bilgiler: {row.Variables}");
        _text = MemoField(nameof(MessageTemplate.Text), "Metin", row.Text, required: true, maxLength: MessageTemplate.MaxTextLength, height: 150);
    }

    protected override Result Save() => _service.SaveTemplate(_row.Id, _text.Text, _row.RowVersion);
}
