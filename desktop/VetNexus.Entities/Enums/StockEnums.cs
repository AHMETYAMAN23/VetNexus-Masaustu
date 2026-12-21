using System.ComponentModel;

namespace VetNexus.Entities;

/// <summary>Stok kalemi türü.</summary>
public enum StockType
{
    [Description("Aşı")] Vaccine,
    [Description("İlaç")] Medicine,
    [Description("Sarf")] Consumable,
    [Description("Sperma")] Semen,
}

/// <summary>Stok birimi.</summary>
public enum StockUnit
{
    [Description("Doz")] Dose,
    [Description("ml")] Ml,
    [Description("Adet")] Piece,
    [Description("Gram")] Gram,
    [Description("Payet")] Straw,
}

/// <summary>Stok hareketi türü.</summary>
public enum StockMovementType
{
    [Description("Giriş")] Entry,
    [Description("Uygulama")] Application,
    [Description("Satış")] Sale,
    [Description("Fire")] Waste,
    [Description("İmha")] Disposal,
    [Description("Sayım düzeltme")] CountAdjustment,
    [Description("İade")] Return,
}
