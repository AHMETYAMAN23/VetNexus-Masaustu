namespace VetNexus.Business.Messaging;

/// <summary>Mesajın yaşam döngüsü: izin yoksa gönderilmez; izin kuyruktayken geri çekildiyse gönderimden hemen önce yine durur.</summary>
internal static class MessageOutbox
{
    public static OutgoingMessage Create(Customer customer, MessageChannel channel, string text, MessageTemplateType? type, DateTime now)
    {
        var message = new OutgoingMessage { CustomerId = customer.Id, Channel = channel, Recipient = customer.Phone, Text = text, TemplateType = type, Date = now, Status = MessageStatus.Queued };
        if (!customer.Allows(channel)) Refuse(message);
        return message;
    }

    /// <param name="message">Kuyruktaki mesaj; <c>Customer</c> yüklenmiş olmalı.</param>
    /// <param name="sender">Sağlayıcı.</param>
    /// <param name="now">Gönderim zamanı.</param>
    public static void Deliver(OutgoingMessage message, IMessageSender sender, DateTime now)
    {
        if (message.Status != MessageStatus.Queued) return;
        if (message.Customer.IsDeleted || !message.Customer.Allows(message.Channel))
        {
            Refuse(message);
            return;
        }

        var result = sender.Send(message.Channel, message.Recipient, message.Text);
        (message.Status, message.SentAt, message.FailureReason) = result.IsSuccess ? (MessageStatus.Sent, now, null) : (MessageStatus.Failed, (DateTime?)null, result.Message);
    }

    private static void Refuse(OutgoingMessage message) =>
        (message.Status, message.FailureReason) = (MessageStatus.NoConsent, $"Müşterinin {message.Channel.Text()} izni yok");
}
