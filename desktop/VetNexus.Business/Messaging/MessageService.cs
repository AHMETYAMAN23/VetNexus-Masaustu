using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Messaging;

public sealed record MessageRow(
    Guid Id, DateTime Date, string Customer, MessageChannel Channel, string Recipient, string Text, MessageStatus Status, MessageTemplateType? TemplateType, bool IsAutomatic,
    DateTime? SentAt, string? FailureReason)
{
    public string Kind => (TemplateType?.Text() ?? "Serbest metin") + (IsAutomatic ? " (otomatik)" : "");
}

public sealed record MessageFilter(MessageStatus? Status = null, MessageChannel? Channel = null, string? Search = null);

/// <summary>Süzülmüş mesajlar ve bütün kutunun durum sayıları.</summary>
public sealed record MessageBox(IReadOnlyList<MessageRow> Rows, int Queued, int Sent, int Failed, int NoConsent);

public sealed record TemplateRow(Guid Id, MessageTemplateType Type, string Name, string Text, byte[] RowVersion)
{
    public string Variables => MessageText.Describe(MessageText.Variables(Type));
}

/// <param name="Text">Şablondan doldurulmuş metin.</param>
public sealed record MessageDraft(string Text, string Recipient, bool AllowsSms, bool AllowsWhatsApp)
{
    public bool Allows(MessageChannel channel) => channel == MessageChannel.Sms ? AllowsSms : AllowsWhatsApp;
}

public sealed record MessageForm(Guid? CustomerId, MessageChannel Channel, MessageTemplateType? TemplateType, string? Text);

/// <summary>Giden mesajlar, şablonlar ve günlük otomatik mesajlar. Müşterinin o kanalda izni yoksa mesaj gönderilmez.</summary>
public interface IMessageService
{
    MessageBox Box(MessageFilter filter);
    IReadOnlyList<TemplateRow> Templates();
    Result SaveTemplate(Guid id, string? text, byte[]? rowVersion);

    /// <summary>Şablonu müşterinin güncel bilgileriyle doldurur; şablon seçilmediyse metin boştur.</summary>
    Result<MessageDraft> Compose(Guid customerId, MessageTemplateType? type);
    Result Send(MessageForm form);

    /// <summary>Onaylı taburcu talimatının hazır olduğunu sahibine SMS ile bildirir.</summary>
    Result SendDischargeNotice(Guid hospitalizationId);
    Result Retry(Guid messageId);

    /// <summary>Günün otomatik mesajlarını üretip gönderir; aynı gün yinelenirse yalnız yeni olayların mesajı yazılır.</summary>
    Result RunDaily();
}

internal sealed class MessageService(ServiceContext context, IMessageSender sender, IWithdrawalService withdrawals) : ServiceBase(context), IMessageService
{
    private const int MaxRows = 1000, MaxTextLength = 1000;
    private const string CustomerNotFound = "Müşteri bulunamadı ya da pasif.";

    public MessageBox Box(MessageFilter filter) => Read(uow =>
    {
        var counts = uow.Query<OutgoingMessage>().GroupBy(m => m.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key, g => g.Count);
        var rows = uow.Query<OutgoingMessage>().IgnoreQueryFilters().AsNoTracking()
            .Where(m => (filter.Status == null || m.Status == filter.Status) && (filter.Channel == null || m.Channel == filter.Channel)).OrderByDescending(m => m.Date)
            .Select(m => new MessageRow(m.Id, m.Date, m.Customer.DisplayName, m.Channel, m.Recipient, m.Text, m.Status, m.TemplateType, m.IsAutomatic, m.SentAt, m.FailureReason))
            .AsEnumerable().Where(r => string.IsNullOrWhiteSpace(filter.Search) || r.Customer.Matches(filter.Search) || r.Text.Matches(filter.Search)).Take(MaxRows).ToList();
        return new MessageBox(rows, counts.GetValueOrDefault(MessageStatus.Queued), counts.GetValueOrDefault(MessageStatus.Sent), counts.GetValueOrDefault(MessageStatus.Failed),
            counts.GetValueOrDefault(MessageStatus.NoConsent));
    });

    // --- Şablonlar ---

    public IReadOnlyList<TemplateRow> Templates() => Read(uow =>
        uow.Query<MessageTemplate>().AsNoTracking().OrderBy(t => t.Type).Select(t => new TemplateRow(t.Id, t.Type, t.Name, t.Text, t.RowVersion)).ToList());

    public Result SaveTemplate(Guid id, string? text, byte[]? rowVersion) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<MessageTemplate>(id) is not { } template) return Result.Fail(NotFound);
        var allowed = MessageText.Variables(template.Type);
        var unknown = MessageText.UsedVariables(text ?? "").Except(allowed).ToList();
        var validator = new Validator().Required(text, nameof(MessageTemplate.Text), "Şablon metni", MessageTemplate.MaxTextLength)
            .Check(unknown.Count == 0, nameof(MessageTemplate.Text), $"Bu şablonda kullanılamaz: {MessageText.Describe(unknown)}. Kullanılabilenler: {MessageText.Describe(allowed)}.");
        if (!validator.IsValid) return validator.Fail();
        uow.ExpectVersion(template, rowVersion);
        template.Text = text!.Trim();
        return Result.Ok($"\"{template.Name}\" şablonu kaydedildi.");
    });

    // --- Tek mesaj ---

    public Result<MessageDraft> Compose(Guid customerId, MessageTemplateType? type) => Read(uow =>
    {
        if (uow.Find<Customer>(customerId) is not { } customer) return Result<MessageDraft>.Fail(CustomerNotFound);
        var text = type is null ? "" : uow.Query<MessageTemplate>().FirstOrDefault(t => t.Type == type) is { } template ? MessageText.Fill(template.Text, Values(uow, customer, type.Value)) : "";
        return new MessageDraft(text, customer.Phone, customer.AllowsSms, customer.AllowsWhatsApp);
    });

    private Dictionary<string, string> Values(IUnitOfWork uow, Customer customer, MessageTemplateType type)
    {
        var animals = PreventiveCalendar.Animals(uow).Where(a => a.ExitedOn == null).ToList().Where(a => a.PayingCustomer()?.Id == customer.Id).ToList();
        var values = new Dictionary<string, string>
        {
            [MessageText.Customer] = customer.DisplayName, [MessageText.Animal] = MessageText.AnimalSummary(animals.Select(MessageText.NameOf)), [MessageText.Date] = MessageText.DateText(Today)
        };
        switch (type)
        {
            case MessageTemplateType.VaccineReminder:
                // En yakın işlem ve onu aynı gün bekleyen hayvanlar
                var calendar = new PreventiveCalendar(uow, Today);
                var due = animals.SelectMany(a => calendar.RowsFor(a).Where(r => r.NextDate is not null).Select(r => (Animal: a, Row: r))).OrderBy(d => d.Row.NextDate).ToList();
                if (due.Count == 0) break;
                var first = due[0].Row;
                values[MessageText.Procedure] = first.Procedure;
                values[MessageText.Animal] = MessageText.AnimalSummary(due.Where(d => d.Row.ProcedureId == first.ProcedureId && d.Row.NextDate == first.NextDate).Select(d => MessageText.NameOf(d.Animal)));
                values[MessageText.Date] = MessageText.DateText(first.NextDate < Today ? Today : first.NextDate!.Value);
                break;
            case MessageTemplateType.AppointmentConfirmation:
                values.Remove(MessageText.Date);
                if (uow.Query<Appointment>().Include(a => a.Animal).Where(a => a.CustomerId == customer.Id && a.Status == AppointmentStatus.Planned && a.StartsAt >= Now)
                        .OrderBy(a => a.StartsAt).FirstOrDefault() is not { } appointment) break;
                values[MessageText.Date] = MessageText.DateText(DateOnly.FromDateTime(appointment.StartsAt));
                values[MessageText.Time] = appointment.StartsAt.ToString("HH:mm");
                values[MessageText.Animal] = appointment.Animal is null ? "hayvanınız" : MessageText.NameOf(appointment.Animal);
                break;
            case MessageTemplateType.DebtReminder:
                if (uow.Query<AccountEntry>().Where(e => e.CustomerId == customer.Id).ToList().Overdue(Today) is > 0 and var overdue) values[MessageText.Amount] = overdue.ToMoney();
                break;
        }

        return values;
    }

    public Result Send(MessageForm form)
    {
        var text = Clean(form.Text) ?? "";
        var missing = MessageText.UsedVariables(text);
        var validator = new Validator().Check(form.CustomerId is not null, nameof(form.CustomerId), "Müşteri seçilmelidir.")
            .Required(form.Text, nameof(form.Text), "Mesaj metni", MaxTextLength)
            .Check(missing.Count == 0, nameof(form.Text), $"Doldurulmamış bilgi var: {MessageText.Describe(missing)}. Bu müşteri için kayıt bulunamadı; metni düzenleyin.")
            .Check(form.TemplateType != MessageTemplateType.DischargeInstruction, nameof(form.TemplateType), "Taburcu bildirimi yalnız onaylı talimattan gönderilir.");
        return validator.IsValid ? CreateAndDeliver(_ => Result<MessageForm>.Ok(form with { Text = text })) : validator.Fail();
    }

    public Result SendDischargeNotice(Guid hospitalizationId) => CreateAndDeliver(uow =>
    {
        if (uow.Query<DischargeInstruction>().Include(i => i.Animal).Include(i => i.Customer).FirstOrDefault(i => i.HospitalizationId == hospitalizationId) is not { } instruction)
            return Result<MessageForm>.Fail(NotFound);
        if (instruction.Status != DischargeInstructionStatus.Approved) return Result<MessageForm>.Fail("Onaylanmamış talimat için bildirim gönderilemez.");
        const MessageTemplateType type = MessageTemplateType.DischargeInstruction;
        var text = MessageText.Fill(uow.Query<MessageTemplate>().First(t => t.Type == type).Text, new Dictionary<string, string>
        {
            [MessageText.Customer] = instruction.Customer.DisplayName, [MessageText.Animal] = MessageText.NameOf(instruction.Animal),
            [MessageText.Date] = instruction.CheckupDate is { } day ? MessageText.DateText(day) : "planlanmadı"
        });
        return new MessageForm(instruction.CustomerId, MessageChannel.Sms, type, text);
    });

    /// <summary>Mesaj önce kuyruğa kaydedilir, sonra gönderilir; gönderim yarıda kalırsa kaydı kutuda durur.</summary>
    private Result CreateAndDeliver(Func<IUnitOfWork, Result<MessageForm>> compose)
    {
        var created = Write<Guid>(Permission.EditRecords, uow =>
        {
            var form = compose(uow);
            if (!form.IsSuccess) return Result<Guid>.Fail(form.Message);
            if (uow.Find<Customer>(form.Value.CustomerId) is not { } customer) return Result<Guid>.Fail(CustomerNotFound);
            var message = MessageOutbox.Create(customer, form.Value.Channel, form.Value.Text!, form.Value.TemplateType, Now);
            uow.Add(message);
            return message.Id;
        });
        if (!created.IsSuccess) return created;
        var delivered = Deliver(created.Value);
        return delivered.IsSuccess ? Describe(delivered.Value[0]) : delivered;
    }

    /// <summary>Kuyruktaki mesajları gönderir ve verilen mesajların son durumunu döner.</summary>
    private Result<List<OutgoingMessage>> Deliver(params Guid[] ids) => Write<List<OutgoingMessage>>(Permission.EditRecords, uow =>
    {
        var messages = uow.Query<OutgoingMessage>().IgnoreQueryFilters().Include(m => m.Customer).Where(m => ids.Contains(m.Id) || m.Status == MessageStatus.Queued).OrderBy(m => m.Date).ToList();
        foreach (var message in messages) MessageOutbox.Deliver(message, sender, Now);
        return messages.Where(m => ids.Contains(m.Id)).ToList();
    });

    private static Result Describe(OutgoingMessage message) => message.Status switch
    {
        MessageStatus.Sent => Result.Ok($"{message.Channel.Text()} mesajı gönderildi (simülasyon)."),
        MessageStatus.NoConsent => Result.Ok($"Mesaj gönderilmedi: {message.FailureReason}. Giden kutusuna \"İzin yok\" olarak yazıldı."),
        _ => Result.Ok($"Mesaj gönderilemedi: {message.FailureReason} Giden kutusundan yeniden deneyebilirsiniz.")
    };

    public Result Retry(Guid messageId)
    {
        var queued = Write(Permission.EditRecords, uow =>
        {
            if (uow.Query<OutgoingMessage>().Include(m => m.Customer).FirstOrDefault(m => m.Id == messageId) is not { } message) return Result.Fail(NotFound);
            if (message.Status is not (MessageStatus.Failed or MessageStatus.NoConsent)) return Result.Fail("Yalnız gönderilemeyen mesaj yeniden denenebilir.");
            // Müşterinin numarası düzeltilmiş olabilir.
            (message.Status, message.FailureReason, message.Recipient) = (MessageStatus.Queued, null, message.Customer.Phone);
            return Result.Ok();
        });
        if (!queued.IsSuccess) return queued;
        var delivered = Deliver(messageId);
        return delivered.IsSuccess ? Describe(delivered.Value[0]) : delivered;
    }

    // --- Günlük mesajlar ---

    public Result RunDaily()
    {
        var endingToday = withdrawals.Calendar().EndingToday;
        var created = Write<Guid[]>(Permission.EditRecords, uow => DailyMessages.Create(uow, Now, endingToday).Select(m => m.Id).ToArray());
        if (!created.IsSuccess) return created;
        var delivered = Deliver(created.Value);
        if (!delivered.IsSuccess) return delivered;
        if (delivered.Value.Count == 0) return Result.Ok("Bugün için yeni mesaj yok.");
        string Count<T>(Func<OutgoingMessage, T> key, Func<T, string> name) =>
            string.Join(", ", delivered.Value.GroupBy(key).OrderBy(g => g.Key).Select(g => $"{g.Count()} {name(g.Key).ToLower(Formatting.Turkish)}"));
        return Result.Ok($"{delivered.Value.Count} mesaj yazıldı ({Count(m => m.TemplateType!.Value, t => t.Text())}). Sonuç: {Count(m => m.Status, s => s.Text())}.");
    }
}
