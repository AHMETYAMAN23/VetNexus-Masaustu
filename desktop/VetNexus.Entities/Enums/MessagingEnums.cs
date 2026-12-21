using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Mesaj kanalı.</summary>
public enum MessageChannel
{
    [Description("SMS")] Sms,
    [Description("WhatsApp")] WhatsApp,
}

/// <summary>Giden mesaj durumu.</summary>
public enum MessageStatus
{
    [Description("Kuyrukta")] Queued,
    [Description("Gönderildi")] Sent,
    [Description("Hata")] Failed,
    [Description("İzin yok")] NoConsent,
}

/// <summary>Mesaj şablonu türü.</summary>
public enum MessageTemplateType
{
    [Description("Aşı hatırlatma")] VaccineReminder,
    [Description("Randevu teyidi")] AppointmentConfirmation,
    [Description("Borç hatırlatma")] DebtReminder,
    [Description("Arınma bitti")] WithdrawalEnded,
    [Description("Tahlil sonucu hazır")] TestResultReady,
    [Description("Taburcu talimatı")] DischargeInstruction,
}
