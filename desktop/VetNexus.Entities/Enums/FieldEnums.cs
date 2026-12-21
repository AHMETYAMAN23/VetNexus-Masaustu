using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Saha görevi türü.</summary>
public enum FieldTaskType
{
    [Description("Koruyucu")] Preventive,
    [Description("Üreme")] Reproduction,
    [Description("Randevu")] Appointment,
    [Description("Tahsilat")] Collection,
    [Description("Gözetim")] Surveillance,
}

/// <summary>Saha görevi durumu.</summary>
public enum FieldTaskStatus
{
    [Description("Bekliyor")] Pending,
    [Description("Tamamlandı")] Completed,
    [Description("Ertelendi")] Postponed,
}

/// <summary>Biyogüvenlik sınıfı; rota temizden şüpheliye doğru gider.</summary>
public enum BiosecurityClass
{
    [Description("Temiz")] Clean = 0,
    [Description("İzlemede")] Monitored = 1,
    [Description("Şüpheli")] Suspicious = 2,
}
