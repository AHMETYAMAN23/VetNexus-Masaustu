namespace VetNexus.Business.Stock;

/// <summary>
/// Stok düşümü ve iadesi; satış, tedavi, koruyucu ve toplu işlem aynı kuralı kullanır. Son kullanma tarihi en yakın
/// parti önce tükenir (FEFO), tarihi geçmiş parti kullanılmaz. Cari hareket yazmaz ve kaydetmez.
/// </summary>
internal sealed class StockLedger(IUnitOfWork uow, DateTime now, Guid? userId)
{
    private readonly DateOnly _today = DateOnly.FromDateTime(now);

    public static bool IsUsable(StockBatch batch, DateOnly today) => batch.Amount > 0 && batch.ExpiresOn >= today;

    public decimal Available(StockItem item) => Usable(item).Sum(b => b.Amount);

    private List<StockBatch> Usable(StockItem item) =>
        uow.Query<StockBatch>().Where(b => b.StockItemId == item.Id && b.Amount > 0 && b.ExpiresOn >= _today).ToList();

    /// <summary>Ürünün depodaki kalemi; birden çoksa miktarı yeten seçilir. Depoda izlenmiyorsa boş.</summary>
    public StockItem? ItemFor(Guid productId, decimal amount)
    {
        var items = uow.Query<StockItem>().Where(i => i.ProductId == productId).ToList();
        return items.Find(i => Available(i) >= amount) ?? items.FirstOrDefault();
    }

    /// <summary>Miktarın hangi partilerden düşüleceği; hiçbir şeyi değiştirmez. Yetersizse başarısız döner.</summary>
    /// <param name="item">Stok kalemi.</param>
    /// <param name="amount">Kalemin biriminde gereken miktar.</param>
    /// <param name="firstBatchId">Karekodla okunan parti; önce ondan düşülür.</param>
    public Result<List<(StockBatch Batch, decimal Amount)>> Plan(StockItem item, decimal amount, Guid? firstBatchId = null)
    {
        if (amount <= 0) return Result<List<(StockBatch, decimal)>>.Fail("Gereken miktar sıfırdan büyük olmalıdır.");
        var batches = Usable(item);
        var available = batches.Sum(b => b.Amount);
        if (available < amount)
            return Result<List<(StockBatch, decimal)>>.Fail($"{item.Name} stokta yetersiz: gereken {amount.ToAmount(item.Unit)}, mevcut {available.ToAmount(item.Unit)}.");

        var parts = new List<(StockBatch, decimal)>();
        foreach (var batch in batches.OrderByDescending(b => b.Id == firstBatchId).ThenBy(b => b.ExpiresOn).ThenBy(b => b.ReceivedOn).ThenBy(b => b.Id))
        {
            if (amount == 0) break;
            var part = Math.Min(amount, batch.Amount);
            parts.Add((batch, part));
            amount -= part;
        }

        return parts;
    }

    /// <summary>Yetersizse hiçbir partiye dokunmaz. Kullanılan lot numaralarını döner.</summary>
    /// <param name="item">Stok kalemi.</param>
    /// <param name="amount">Kalemin biriminde düşülecek miktar.</param>
    /// <param name="type">Hareket türü.</param>
    /// <param name="sourceType">Düşümü doğuran işlem.</param>
    /// <param name="sourceId">İşlemin kimliği; iade bununla bulunur.</param>
    /// <param name="description">Hareket açıklaması.</param>
    /// <param name="firstBatchId">Karekodla okunan parti; önce ondan düşülür.</param>
    public Result<List<string>> Deduct(
        StockItem item, decimal amount, StockMovementType type, string sourceType, Guid sourceId, string? description = null, Guid? firstBatchId = null)
    {
        var parts = Plan(item, amount, firstBatchId);
        if (!parts.IsSuccess) return Result<List<string>>.Fail(parts.Message);
        foreach (var (batch, part) in parts.Value) Move(batch, type, -part, sourceType, sourceId, description);
        return parts.Value.Select(p => p.Batch.LotNo).ToList();
    }

    /// <summary>İşlemin net çıkışını düşüldüğü partilere geri verir; ikinci kez çağrılırsa bir şey yapmaz.</summary>
    public void Return(string sourceType, Guid sourceId, string description)
    {
        var used = uow.Query<StockMovement>().Include(m => m.StockBatch).Where(m => m.SourceType == sourceType && m.SourceId == sourceId).ToList();
        foreach (var group in used.GroupBy(m => m.StockBatch))
        {
            var net = group.Sum(m => m.Amount);
            if (net < 0) Move(group.Key, StockMovementType.Return, -net, sourceType, sourceId, description);
        }
    }

    /// <summary>Partinin miktarını değiştirir ve hareketini yazar.</summary>
    public void Move(StockBatch batch, StockMovementType type, decimal amount, string? sourceType = null, Guid? sourceId = null, string? description = null)
    {
        batch.Amount += amount;
        uow.Add(new StockMovement
        {
            StockItemId = batch.StockItemId, StockBatchId = batch.Id, Type = type, Amount = amount, Date = now, SourceType = sourceType,
            SourceId = sourceId, UserId = userId, Description = description
        });
    }
}
