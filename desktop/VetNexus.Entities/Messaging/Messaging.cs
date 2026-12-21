namespace VetNexus.Entities;

public class MessageTemplate : BaseEntity
{
    public const int MaxTextLength = 480;
    public MessageTemplateType Type { get; set; }
    public string Name { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>Giden kutusundaki mesaj. Gönderim web'deki gibi simülasyondur.</summary>
public class OutgoingMessage : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public MessageChannel Channel { get; set; }
    public string Recipient { get; set; } = "";
    public string Text { get; set; } = "";
    public MessageStatus Status { get; set; }
    public MessageTemplateType? TemplateType { get; set; }
    public DateTime Date { get; set; }
    public DateTime? SentAt { get; set; }
    public string? FailureReason { get; set; }
    /// <summary>Aynı olay için ikinci otomatik mesajı engelleyen benzersiz anahtar.</summary>
    public string? SourceKey { get; set; }
    public bool IsAutomatic { get; set; }
}
