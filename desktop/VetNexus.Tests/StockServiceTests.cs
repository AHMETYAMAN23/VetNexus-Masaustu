using System.Text;
using VetNexus.Business.Stock;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class StockServiceTests(TestDatabase database) : ServiceTest(database)
{
    private IStockService Service => Get<IStockService>();
    private static string NewName() => "Deneme " + Guid.NewGuid().ToString("N");
    private static StockItemForm Medicine() => new() { Name = NewName(), Type = StockType.Medicine, Unit = StockUnit.Ml, AmountPerPackage = 100, CriticalLevel = 50 };
    private ReceiveForm Entry(Guid item, string lot = "L1", int expiresIn = 200) => new() { StockItemId = item, LotNo = lot, ExpiresOn = Today.AddDays(expiresIn), Packages = 1 };
    private StockItemRow Row(Guid id) => Service.List().Single(i => i.Id == id);
    private StockBatchRow Batch(Guid item, string lot = "L1") => Ok(Service.GetDetails(item)).Batches.Single(b => b.LotNo == lot);

    /// <summary>Geçerli kontrol haneli, daha önce kullanılmamış ürün numarası.</summary>
    private static string NewGtin()
    {
        var body = "0999" + Random.Shared.NextInt64(1_000_000_000).ToString("D9");
        return Enumerable.Range(0, 10).Select(d => body + d).Single(Gs1Barcode.IsValidGtin);
    }

    [Fact]
    public void Status_follows_amount_and_expiry()
    {
        var id = Ok(Service.Save(Medicine()));
        Assert.Equal(StockStatus.OutOfStock, Row(id).Status);
        Ok(Service.Receive(Entry(id) with { Packages = null, Amount = 50 }));
        Assert.Equal((StockStatus.Critical, 50m), (Row(id).Status, Row(id).Available));
        Ok(Service.Receive(Entry(id)));
        Assert.Equal((StockStatus.Normal, 150m), (Row(id).Status, Row(id).Available));
        Ok(Service.Receive(Entry(id, "L2", 30)));
        Assert.Equal((StockStatus.ExpiringSoon, Today.AddDays(30)), (Row(id).Status, Row(id).NearestExpiry));
        Assert.Equal(["L2", "L1"], Ok(Service.GetDetails(id)).Batches.Select(b => b.LotNo));
        Fails(Service.Receive(Entry(id, "L2", 31)), "farklı bir son kullanma tarihiyle");
        Assert.Contains(Service.List(status: StockStatus.ExpiringSoon), i => i.Id == id);
    }

    [Fact]
    public void Item_form_round_trips_and_validates()
    {
        var form = Medicine() with
        {
            ActiveIngredient = "Etken", IsAntibiotic = true, AntibioticClass = "Penisilin", ForbiddenInLactation = true, SalePrice = 3.5m,
            SuitableKinds = [AnimalKind.Cattle, AnimalKind.Sheep], WithdrawalPeriods = [new(AnimalKind.Cattle, 4, 14, 0), new(AnimalKind.Sheep, 3, 10, 0)]
        };
        var id = Ok(Service.Save(form));
        var opened = Ok(Service.GetForm(id));
        Assert.Equal((100m, 50m, 3.5m), (opened.AmountPerPackage, opened.CriticalLevel, opened.SalePrice));
        // Veritabanı 100 yerine 100,0000 döndürür; değerler yukarıda karşılaştırıldı.
        Assert.Equivalent(form with
        {
            Id = id, RowVersion = opened.RowVersion, AmountPerPackage = opened.AmountPerPackage, CriticalLevel = opened.CriticalLevel, SalePrice = opened.SalePrice
        }, opened, strict: true);
        Ok(Service.Save(opened with { WithdrawalPeriods = [new(AnimalKind.Cattle, 5, 15, 0), new(AnimalKind.Goat, 0, 7, 0), new(AnimalKind.Chicken, 0, 0, 0)] }));
        Assert.Equal([(AnimalKind.Cattle, 5), (AnimalKind.Goat, 0)], Ok(Service.GetForm(id)).WithdrawalPeriods.OrderBy(w => w.Kind).Select(w => (w.Kind, w.MilkDays)));
        Fails(Service.Save(opened with { SalePrice = 9 }), "başka bir kullanıcı tarafından değiştirildi");

        // İlaç dışındaki türde ilaç bilgisi saklanmaz.
        Ok(Service.Save(Ok(Service.GetForm(id)) with { Type = StockType.Consumable }));
        var consumable = Ok(Service.GetForm(id));
        Assert.Equal((null, false, 0), (consumable.ActiveIngredient, consumable.IsAntibiotic, consumable.WithdrawalPeriods.Count));

        Assert.Equal(["AmountPerPackage", "AntibioticClass", "CriticalLevel", "Name"], Service.Save(new StockItemForm
            { Type = StockType.Medicine, AmountPerPackage = 0, CriticalLevel = -1, IsAntibiotic = true }).FieldErrors.Keys.Order());
        Fails(Service.Save(Medicine() with { Type = StockType.Semen }), "Sperma kalemi boğayla");
        var product = Db(uow => uow.Repository<StockItem>().Query().First(i => i.ProductId != null).ProductId);
        Fails(Service.Save(Medicine() with { ProductId = product }), "zaten bir depo kalemi var");
    }

    [Fact]
    public void Withdraw_dispose_and_count_write_movements()
    {
        var id = Ok(Service.Save(Medicine()));
        var batch = Ok(Service.Receive(Entry(id) with { Supplier = "Vetal" }));
        Fails(Service.Withdraw(batch, StockMovementType.Waste, 101, "Kırıldı"), "daha fazlası çıkarılamaz");
        Fails(Service.Withdraw(batch, StockMovementType.Sale, 1, "x"), "fire ya da imha");
        Fails(Service.Withdraw(batch, StockMovementType.Waste, 1, " "), "Gerekçe zorunludur");
        Ok(Service.Withdraw(batch, StockMovementType.Waste, 10, "Kırıldı"));
        Fails(Service.DisposeExpired(batch, "x"), "henüz geçmedi");
        Ok(Service.Count(batch, 85.5m, null));
        Ok(Service.Count(batch, 85.5m, null));
        Assert.Equal(85.5m, Batch(id).Amount);

        var movements = Ok(Service.Movements(new MovementFilter(Today, Today, id)));
        Assert.Equal([(StockMovementType.CountAdjustment, "-4,5 ml"), (StockMovementType.Waste, "-10 ml"), (StockMovementType.Entry, "+100 ml")],
            movements.Select(m => (m.Type, m.AmountText)));
        Fails(Service.Deactivate(id), "deposunda mal var");
        Ok(Service.Count(batch, 0, "Bitti"));
        Ok(Service.Deactivate(id));
        Assert.DoesNotContain(Service.List(), i => i.Id == id);
        Assert.Equal(4, Ok(Service.Movements(new MovementFilter(Today, Today, id))).Count);
    }

    [Fact]
    public void Expired_batch_is_not_available_and_is_disposed_whole()
    {
        var expired = Service.List().First(i => i.ExpiredAmount > 0);
        var batch = Ok(Service.GetDetails(expired.Id)).Batches.First(b => b.IsExpired);
        Fails(Service.DisposeExpired(batch.Id, ""), "Gerekçe zorunludur");
        Ok(Service.DisposeExpired(batch.Id, "Tutanakla"));
        Assert.Equal((expired.Available, expired.ExpiredAmount - batch.Amount), (Row(expired.Id).Available, Row(expired.Id).ExpiredAmount));
        Fails(Service.DisposeExpired(batch.Id, "x"), "imha edilecek miktar yok");
        Fails(Service.Receive(Entry(expired.Id, "ESKİ", -1)), "geçmiş parti girilemez");
    }

    [Fact]
    public void Semen_needs_a_nitrogen_tank()
    {
        var semen = Service.ReceivableItems().First(i => i.Type == StockType.Semen).Id;
        var tank = Service.NitrogenTanks()[0].Id;
        var lot = Guid.NewGuid().ToString("N");
        Fails(Service.Receive(Entry(semen, lot)), "azot tankı seçilmelidir");
        Fails(Service.Receive(Entry(semen, lot) with { NitrogenTankId = tank, Canister = 99 }), "kanister 1 ile");
        Ok(Service.Receive(Entry(semen, lot) with { NitrogenTankId = tank, Canister = 2 }));
        Assert.EndsWith("kanister 2", Batch(semen, lot).Tank);
        Fails(Service.Receive(Entry(Ok(Service.Save(Medicine()))) with { NitrogenTankId = tank }), "yalnız sperma");
    }

    [Fact]
    public void Barcode_is_bound_on_first_entry_and_then_recognised()
    {
        var (id, other) = (Ok(Service.Save(Medicine())), Ok(Service.Save(Medicine())));
        var gtin = NewGtin();
        var expiry = Today.AddDays(400);
        var text = $"(01){gtin}(17){expiry:yyMMdd}(10)AB12";
        var match = Ok(Service.ResolveBarcode(text));
        Assert.Equal((null, "AB12", expiry, null), (match.StockItemId, match.Barcode.LotNo, match.Barcode.ExpiresOn, match.BlockingError));
        Assert.Contains("henüz bir depo kalemine bağlı değil", Assert.Single(match.Warnings));

        var entry = Entry(id, "AB12", 400) with { Gtin = gtin };
        Ok(Service.Receive(entry));
        Assert.Equal((id, 0), (Ok(Service.ResolveBarcode(text)).StockItemId, Ok(Service.ResolveBarcode(text)).Warnings.Count));
        Fails(Service.Receive(entry with { StockItemId = other }), "kalemine bağlı");
        Fails(Service.Receive(entry with { Gtin = NewGtin() }), "kalemine ait değil");
        Assert.Contains("girilemez", Ok(Service.ResolveBarcode($"(01){gtin}(17)200101(10)X")).BlockingError);
    }

    [Theory]
    [InlineData("]d2010869900000001517271200\u001d10LOT-5\u001d21S1", "08699000000015", "2027-12-31", "LOT-5")]
    [InlineData("01086990000000151727123110LOT5<GS>21S1", "08699000000015", "2027-12-31", "LOT5")]
    [InlineData("8699000000015", "08699000000015", null, null)]
    public void Barcode_formats_are_parsed(string raw, string gtin, string? expiresOn, string? lot)
    {
        var code = Ok(Gs1Barcode.Parse(raw));
        Assert.Equal(new Gs1Barcode(gtin, expiresOn is null ? null : DateOnly.Parse(expiresOn), lot), code);
    }

    [Theory]
    [InlineData("", "boş")]
    [InlineData("8699000000014", "kontrol hanesi")]
    [InlineData("(17)271231(10)A", "ürün numarası")]
    [InlineData("(01)08699000000015(17)271331", "okunamadı")]
    [InlineData("010869900000001517", "eksik")]
    [InlineData("0108699000000015101234567890123456789012345", "çok uzun")]
    [InlineData("merhaba", "tanınmayan alan")]
    public void Broken_barcode_gives_a_reason(string raw, string expected) => Fails(Gs1Barcode.Parse(raw), expected);

    [Fact]
    public void Seeded_barcodes_are_valid() =>
        Assert.All(Db(uow => uow.Repository<StockItem>().Query().Where(i => i.Gtin != null).Select(i => i.Gtin).ToList()), g => Assert.True(Gs1Barcode.IsValidGtin(g)));

    [Fact]
    public void Vaccine_export_lists_applied_vaccines_only()
    {
        var service = Get<IVaccineExportService>();
        var rows = Ok(service.List(Today.AddYears(-2), Today));
        var expected = Db(uow => uow.Repository<PreventiveApplication>().Query().Count(a => a.Procedure.Type == ProcedureType.Vaccine && !a.IsSkipped));
        Assert.True(expected > 0);
        Assert.Equal(expected, rows.Count);
        Fails(service.List(Today, Today.AddDays(-1)), "Bitiş tarihi");

        var csv = service.ToCsv([new("TR23-0001", "Sığır", "Şap; \"FMD\"", null, new DateOnly(2026, 3, 5), "Ayşe")]);
        Assert.Equal([0xEF, 0xBB, 0xBF], csv.Take(3));
        Assert.EndsWith("TR23-0001;Sığır;\"Şap; \"\"FMD\"\"\";;05.03.2026;Ayşe\r\n", Encoding.UTF8.GetString(csv));
    }
}
