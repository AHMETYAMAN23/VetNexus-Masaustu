using System.ComponentModel;

namespace VetNexus.Business.Preventive;

public enum PreventiveStatus
{
    [Description("Gecikmiş")] Overdue,
    [Description("Bu hafta")] ThisWeek,
    [Description("Bu ay")] ThisMonth,
    [Description("Uygulanmayacak")] Skipped,
}

public sealed record PreventiveFilter
{
    public string? Search { get; init; }

    /// <summary>Sorumlu olduğu işletmelerdeki ve işletmesi olmayıp uzmanlığına giren hayvanlar.</summary>
    public Guid? VeterinarianId { get; init; }
    public Guid? FarmId { get; init; }
    public Guid? CustomerId { get; init; }
    public ProcedureType? Type { get; init; }

    /// <summary>Boşsa gecikenler ve önümüzdeki 30 gün.</summary>
    public PreventiveStatus? Status { get; init; }
}

/// <param name="AnimalId">Hayvan ya da kanatlı partisi.</param>
/// <param name="ProcedureId">Koruyucu işlem.</param>
/// <param name="Animal">Kimlik (küpe, ad ya da parti no).</param>
/// <param name="Kind">Hayvan türü.</param>
/// <param name="Owner">İşletme ya da sahip.</param>
/// <param name="Procedure">İşlemin adı.</param>
/// <param name="Type">İşlemin türü.</param>
/// <param name="LastDate">Son uygulama.</param>
/// <param name="NextDate">Sıradaki tarih; uygulanmayacaksa boş.</param>
/// <param name="DaysLeft">Kalan gün; eksiyse gecikme.</param>
/// <param name="Product">Varsayılan ürün.</param>
/// <param name="IsRiskyInPregnancy">Ürün gebelikte yasak ve hayvan gebe.</param>
/// <param name="SkipId">"Uygulanmayacak" kaydı; geri almak için.</param>
public sealed record PreventiveRow(
    Guid AnimalId, Guid ProcedureId, string Animal, AnimalKind Kind, string Owner, string Procedure, ProcedureType Type,
    DateOnly? LastDate, DateOnly? NextDate, int DaysLeft, string? Product, bool IsRiskyInPregnancy, Guid? SkipId)
{
    public bool IsSkipped => SkipId is not null;
    public bool IsOverdue => !IsSkipped && DaysLeft < 0;
    public string Warning => IsRiskyInPregnancy ? "Gebelikte yasak ürün" : "";
    public string Remaining => IsSkipped ? "Uygulanmayacak" : DaysLeft switch
    {
        < 0 => $"{-DaysLeft} gün geç",
        0 => "Bugün",
        1 => "Yarın",
        _ => $"{DaysLeft} gün"
    };
}

/// <summary>Süzülmüş liste ve aynı kapsamın, durum süzgecinden bağımsız sayıları.</summary>
public sealed record PreventiveList(IReadOnlyList<PreventiveRow> Rows, int Overdue, int ThisWeek, int ThisMonth, int Skipped);

public sealed record PreventiveForm
{
    public Guid AnimalId { get; init; }
    public Guid? ProcedureId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateTime Date { get; init; }

    /// <summary>Boşsa ürün kullanılmamıştır; stok düşülmez.</summary>
    public Guid? ProductId { get; init; }

    /// <summary>Ürün depoda izleniyorsa düşülecek miktar; boşsa hayvan (kanatlıda adet) başına bir birim.</summary>
    public decimal? Amount { get; init; }
    public string Dose { get; init; } = "1. doz";
    public string? Result { get; init; }
    public string? Note { get; init; }

    /// <summary>Gebelikte yasak ürün için kullanıcının açık onayı.</summary>
    public bool AcceptsPregnancyRisk { get; init; }
}

/// <summary>Uygulama penceresinin seçenekleri.</summary>
public sealed record ApplyOptions(string Animal, int HeadCount, IReadOnlyList<ProcedureOption> Procedures, IReadOnlyList<ProductOption> Products);

/// <param name="Id">İşlem.</param>
/// <param name="Name">İşlemin adı.</param>
/// <param name="Type">İşlemin türü.</param>
/// <param name="DefaultProductId">Varsayılan ürün.</param>
/// <param name="Billing">Kaydedilince yazılacak borcun açıklaması.</param>
/// <param name="Veterinarians">Gerekli uzmanlığı olan veterinerler.</param>
public sealed record ProcedureOption(Guid Id, string Name, ProcedureType Type, Guid? DefaultProductId, string Billing, IReadOnlyList<LookupItem> Veterinarians);

public sealed record ProductOption(Guid Id, string Name, bool IsVaccine, bool IsRiskyInPregnancy, bool HasStockItem, string Stock);

/// <summary>Yapılmış uygulama.</summary>
public sealed record ApplicationRow(
    Guid Id, DateTime Date, string Animal, AnimalKind Kind, string Owner, string Procedure, ProcedureType Type, string Dose, string? Product,
    string? LotNo, string Veterinarian, string? Result, string? Note);

public sealed record CampaignRow(
    Guid ProcedureId, string Name, AnimalKind Kind, int StartMonth, int EndMonth, DateOnly StartsOn, DateOnly EndsOn, bool IsOpen, int Target, int Covered,
    IReadOnlyList<CampaignFarm> Missing)
{
    public string Period => $"{StartsOn.Year} dönemi {StartsOn:dd.MM} – {EndsOn:dd.MM}{(IsOpen ? " (sürüyor)" : "")}";
    public int Percent => Target == 0 ? 0 : (int)Math.Round(100.0 * Covered / Target);
    public string Coverage => Target == 0 ? "Hedef hayvan yok" : $"{Covered} / {Target} aşılandı · %{Percent}";
}

public sealed record CampaignFarm(string Farm, int Missing, int Target);
