using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Cari hareket türü.</summary>
public enum EntryType
{
    [Description("Borç")] Debt,
    [Description("Ödeme")] Payment,
    [Description("İptal")] Reversal,
}

/// <summary>Ödeme yöntemi.</summary>
public enum PaymentMethod
{
    [Description("Nakit")] Cash,
    [Description("Kart")] Card,
    [Description("Havale")] Transfer,
    [Description("Çek")] Cheque,
    [Description("Senet")] PromissoryNote,
}

/// <summary>Çek ve senet durumu.</summary>
public enum ChequeStatus
{
    [Description("Portföyde")] InPortfolio,
    [Description("Tahsil edildi")] Collected,
    [Description("Karşılıksız")] Bounced,
}

/// <summary>Gider kategorisi.</summary>
public enum ExpenseCategory
{
    [Description("İlaç ve aşı alımı")] Medicine,
    [Description("Yakıt")] Fuel,
    [Description("Kira")] Rent,
    [Description("Personel")] Staff,
    [Description("Diğer")] Other,
}

/// <summary>Ücretli hizmet türü.</summary>
public enum ServiceType
{
    [Description("Muayene")] Examination,
    [Description("Koruyucu işlem")] Preventive,
    [Description("Aşı")] Vaccine,
    [Description("Parazit")] Parasite,
    [Description("Tahlil")] LabTest,
    [Description("Operasyon")] Surgery,
    [Description("Yatış")] Hospitalization,
    [Description("Diğer")] Other,
    [Description("Tohumlama")] Insemination,
}
