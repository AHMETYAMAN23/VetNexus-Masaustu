namespace VetNexus.Business.Finance;

/// <summary>
/// Cari hesabın ortak kuralları. Özet, müşteri listesi, ekstre, yaşlandırma ve kasa aynı hesabı buradan alır;
/// ekranlar bu yüzden birbiriyle çelişmez.
/// </summary>
internal static class AccountRules
{
    public static DateOnly Day(this AccountEntry entry) => DateOnly.FromDateTime(entry.Date);
    public static DateOnly Due(this AccountEntry entry) => entry.DueDate ?? entry.Day();

    public static HashSet<Guid> CancelledIds(this IEnumerable<AccountEntry> entries) =>
        entries.Where(e => e.Type == EntryType.Reversal).Select(e => e.ReversedEntryId).OfType<Guid>().ToHashSet();

    /// <summary>Ters kayıtlar ve iptal ettikleri hareketler çıkarılmış liste.</summary>
    public static List<AccountEntry> Valid(this IReadOnlyCollection<AccountEntry> entries)
    {
        var cancelled = entries.CancelledIds();
        return entries.Where(e => e.Type != EntryType.Reversal && !cancelled.Contains(e.Id)).ToList();
    }

    /// <summary>Artı bakiye müşterinin borcudur.</summary>
    public static decimal Balance(this IReadOnlyCollection<AccountEntry> entries) =>
        entries.Valid().Sum(e => e.Type == EntryType.Debt ? e.Amount : -e.Amount);

    /// <summary>Ödemeler vadesi en eski borçtan başlayarak düşülür (FIFO); açık kalan borçlar ve tutarları döner.</summary>
    public static List<(AccountEntry Debt, decimal Open)> OpenDebts(this IReadOnlyCollection<AccountEntry> entries)
    {
        var valid = entries.Valid();
        var paid = valid.Where(e => e.Type == EntryType.Payment).Sum(e => e.Amount);
        var open = new List<(AccountEntry, decimal)>();
        foreach (var debt in valid.Where(e => e.Type == EntryType.Debt).OrderBy(Due).ThenBy(e => e.Date))
        {
            var covered = Math.Min(paid, debt.Amount);
            paid -= covered;
            if (debt.Amount > covered) open.Add((debt, debt.Amount - covered));
        }

        return open;
    }

    /// <summary>Vadesi geçmiş açık borç toplamı.</summary>
    public static decimal Overdue(this IReadOnlyCollection<AccountEntry> entries, DateOnly today) => entries.OpenDebts().Where(d => d.Debt.Due() < today).Sum(d => d.Open);

    /// <summary>Açık borçların, vadesinin üzerinden geçen güne göre dağılımı.</summary>
    public static IReadOnlyList<AgingBucket> Aging(this IReadOnlyCollection<AccountEntry> entries, DateOnly today)
    {
        var open = entries.OpenDebts().Select(o => (Days: today.DayNumber - o.Debt.Due().DayNumber, o.Open)).ToList();
        AgingBucket Bucket(string label, int min, int max) => new(label, open.Where(o => o.Days >= min && o.Days <= max).Sum(o => o.Open));
        return
        [
            Bucket("Vadesi gelmemiş", int.MinValue, -1), Bucket("0-30 gün", 0, 30), Bucket("31-60 gün", 31, 60),
            Bucket("61-90 gün", 61, 90), Bucket("90 günden eski", 91, int.MaxValue)
        ];
    }

    public static AccountEntryKind Kind(this AccountEntry entry) => entry.Type switch
    {
        EntryType.Payment => AccountEntryKind.Payment,
        EntryType.Reversal => AccountEntryKind.Cancellation,
        _ => entry.SourceType switch
        {
            SourceTypes.Examination => AccountEntryKind.Examination,
            SourceTypes.Preventive or SourceTypes.BulkApplication => AccountEntryKind.Preventive,
            SourceTypes.Surgery => AccountEntryKind.Surgery,
            SourceTypes.Hospitalization => AccountEntryKind.Hospitalization,
            SourceTypes.Treatment => AccountEntryKind.Treatment,
            SourceTypes.ProductSale => AccountEntryKind.ProductSale,
            _ => AccountEntryKind.Other
        }
    };

    /// <summary>Hareket silinmez; ters kaydı eklenir.</summary>
    public static AccountEntry Reverse(this AccountEntry entry, DateTime now, string? reason = null) => new()
    {
        CustomerId = entry.CustomerId, Date = now, Type = EntryType.Reversal, Amount = entry.Amount, ReversedEntryId = entry.Id,
        PaymentMethod = entry.PaymentMethod, SourceType = entry.SourceType, SourceId = entry.SourceId, VeterinarianId = entry.VeterinarianId,
        Description = (reason is null ? $"İptal: {entry.Description}" : $"İptal ({reason}): {entry.Description}").Truncate(500)
    };

    private static string Truncate(this string text, int length) => text.Length <= length ? text : text[..length];

    /// <summary>Hazır dönemin gün aralığı; hafta pazartesi başlar.</summary>
    public static (DateOnly From, DateOnly To) Range(this Period period, DateOnly today, DateOnly? from = null, DateOnly? to = null) => period switch
    {
        Period.Today => (today, today),
        Period.ThisWeek => (today.AddDays(-(((int)today.DayOfWeek + 6) % 7)), today),
        Period.ThisMonth => (new DateOnly(today.Year, today.Month, 1), today),
        _ => (from ?? to ?? today, to ?? today)
    };
}
