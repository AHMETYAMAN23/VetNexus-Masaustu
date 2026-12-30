namespace VetNexus.DataAccess.Seed;

/// <summary>
/// Örnek klinik verisi. Kişi, işletme, ilaç ve lot adları web uygulamasının demo verisinden alınmıştır; tarihler
/// kurulum gününe göre üretilir. Borç, stok ve hareket kayıtları birbirini tutacak biçimde birlikte yazılır.
/// </summary>
internal sealed partial class DemoDataBuilder(
    VetNexusDbContext db, Func<string, string> hashPassword, SeedPasswords passwords, DateOnly today)
{
    private static readonly AnimalKind[] Ruminants = [AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat];

    private readonly Random _random = new(42);
    private readonly Dictionary<string, StockItem> _stock = [];
    private readonly Dictionary<string, StockBatch> _batches = [];
    private Veterinarian _ayse = null!, _mehmet = null!, _can = null!;
    private User _secretary = null!;
    private List<Customer> _customers = [];
    private List<Farm> _farms = [];
    private List<Cattle> _cattle = [];
    private List<Pet> _pets = [];
    private int _receiptNo;

    public void Build()
    {
        AddPeople();
        AddFarms();
        AddStock();
        db.SaveChanges();
        AddHerds();
        AddPets();
        AddExotics();
        db.SaveChanges();
        AddClinic();
        AddTreatments();
        AddInpatients();
        AddReproduction();
        AddLaboratory();
        AddFinance();
        AddMessages();
        db.SaveChanges();
    }

    private DateTime At(int dayOffset, int hour, int minute = 0) =>
        today.AddDays(dayOffset).ToDateTime(new TimeOnly(hour, minute));

    private Guid Breed(string name) => db.Set<Breed>().Local.First(b => b.Name == name).Id;
    private Guid Procedure(string name) => db.Set<PreventiveProcedure>().Local.First(p => p.Name == name).Id;
    private Guid Species(string name) => db.Set<ExoticSpecies>().Local.First(p => p.Name == name).Id;
    private Guid? Product(string? name) => name is null ? null : db.Set<Product>().Local.First(p => p.Name == name).Id;

    private void AddPeople()
    {
        Veterinarian Vet(string first, string last, string diploma, string phone, string mail, string color, bool field,
            AnimalGroup specialties) => new()
        {
            FirstName = first, LastName = last, DiplomaNo = diploma, Phone = phone, Email = mail, CalendarColor = color,
            WorksInField = field, Specialties = specialties,
            WorkingHours = Enum.GetValues<DayOfWeek>().Where(d => d != DayOfWeek.Sunday).Select(d => new VeterinarianWorkingHour
            {
                Day = d, StartsAt = new TimeOnly(8, 0),
                EndsAt = d == DayOfWeek.Saturday ? new TimeOnly(13, 0) : new TimeOnly(18, 0)
            }).ToList()
        };

        _ayse = Vet("Ayşe", "Kaya", "VET-2018-001", "05321111111", "dr.ayse@vetnexus.demo", "#1F3D2E", true,
            AnimalGroup.Cattle | AnimalGroup.SmallRuminant | AnimalGroup.Poultry);
        _mehmet = Vet("Mehmet", "Demir", "VET-2020-047", "05422222222", "dr.mehmet@vetnexus.demo", "#8C6B4A", true,
            AnimalGroup.Horse | AnimalGroup.Pet | AnimalGroup.Exotic);
        _can = Vet("Can", "Yılmaz", "VET-2015-012", "05533333333", "dr.can@vetnexus.demo", "#6E8F6B", false,
            AnimalGroup.Cattle | AnimalGroup.SmallRuminant | AnimalGroup.Horse | AnimalGroup.Pet | AnimalGroup.Poultry);
        _can.Leaves.Add(new VeterinarianLeave { StartsAt = At(10, 0), EndsAt = At(12, 23, 59), Reason = "Konferans - Ankara" });
        db.AddRange(_ayse, _mehmet, _can);

        User Account(string name, string password, Role role, Veterinarian? vet = null) =>
            new() { UserName = name, PasswordHash = hashPassword(password), Role = role, Veterinarian = vet };
        _secretary = Account("sekreter", passwords.Demo, Role.Secretary);
        db.AddRange(Account("admin", passwords.Admin, Role.Administrator), Account("yonetici", passwords.Demo, Role.Administrator),
            Account("dr.ayse", passwords.Demo, Role.Veterinarian, _ayse), Account("dr.mehmet", passwords.Demo, Role.Veterinarian, _mehmet),
            _secretary);

        PersonCustomer Person(string first, string last, string id, string phone, string address, bool sms, bool whatsApp)
        {
            var c = new PersonCustomer { FirstName = first, LastName = last, NationalId = id, Phone = phone, Address = address };
            c.SetConsent(sms, whatsApp, At(-40, 10));
            return c;
        }

        CompanyCustomer Company(string title, string taxNo, string phone, string contact, bool sms = false)
        {
            var c = new CompanyCustomer { Title = title, TaxNo = taxNo, TaxOffice = "Harput", Phone = phone, ContactPerson = contact };
            c.SetConsent(sms, false, At(-40, 10));
            return c;
        }

        _customers =
        [
            Company("Yılmaz Tarım A.Ş.", "1234567890", "04241111111", "Ahmet Yılmaz", true),
            Company("Çelik Çiftlik Ltd.", "9876543210", "04242222222", "Fatma Çelik"),
            Company("Anadolu Süt Koop.", "1111111111", "04243333333", "Kooperatif Yönetimi", true),
            Company("Karadağ At Çiftliği", "2222222222", "04244444444", "Serdar Karadağ"),
            Company("Berk Tavukçuluk Koll.", "3333333333", "04245555555", "Berk Ailesi"),
            Person("Ahmet", "Yılmaz", "11111111111", "05300000001", "Cumhuriyet Mah. Gazi Cd. No:12, Merkez/Elazığ", true, true),
            Person("Fatma", "Çelik", "22222222222", "05300000002", "Yarımca Mah. Okul Sk. No:3, Kovancılar/Elazığ", true, false),
            Person("Mehmet", "Arslan", "33333333333", "05300000003", "Rızaiye Mah. Hürriyet Cd. No:41, Merkez/Elazığ", true, true),
            Person("Zeynep", "Kara", "44444444444", "05300000004", "Hürriyet Mah. No:7, Palu/Elazığ", false, true),
            Person("Hasan", "Öztürk", "55555555555", "05300000005", "Sürsürü Mah. 1453 Sk. No:9, Merkez/Elazığ", false, false),
        ];
        db.AddRange(_customers);
        // Üretici hesabı yalnız bağlı olduğu müşterinin işletmelerini, hayvanlarını ve borcunu görür.
        db.Add(new User { UserName = "uretici", PasswordHash = hashPassword(passwords.Demo), Role = Role.Farmer, Customer = _customers[0] });
    }

    private void AddFarms()
    {
        Farm F(int customer, string name, FarmType type, string no, string district, string village, double lat, double lon, Veterinarian vet) => new()
        {
            Customer = _customers[customer], Name = name, Type = type, FarmNo = no, Province = "Elazığ", District = district,
            Village = village, Latitude = lat, Longitude = lon, ResponsibleVeterinarian = vet
        };
        _farms =
        [
            F(0, "Yılmaz Büyükbaş-1", FarmType.Cattle, "TR230000101", "Merkez", "Yazıkonak", 38.655, 39.300, _ayse),
            F(0, "Yılmaz Karma Çiftlik", FarmType.Mixed, "TR230000102", "Kovancılar", "Çakırkaş", 38.760, 39.900, _ayse),
            F(1, "Çelik Koyun Çiftliği", FarmType.SmallRuminant, "TR230000103", "Karakoçan", "Sarıcan", 38.990, 40.080, _ayse),
            F(1, "Çelik Keçi Çiftliği", FarmType.SmallRuminant, "TR230000104", "Baskil", "Kuşsarayı", 38.600, 38.860, _ayse),
            F(2, "Koop. Merkez Çiftliği", FarmType.Cattle, "TR230000105", "Palu", "Baltaşı", 38.720, 39.970, _ayse),
            F(3, "Karadağ At Çiftliği", FarmType.HorseFarm, "TR230000106", "Merkez", "Hankendi", 38.610, 39.150, _mehmet),
            F(4, "Berk Tavukçuluk A", FarmType.Poultry, "TR230000107", "Sivrice", "Gözeli", 38.430, 39.350, _ayse),
            F(9, "Öztürk Aile İşletmesi", FarmType.Cattle, "TR230000108", "Keban", "Bademli", 38.770, 38.790, _ayse),
        ];
        db.AddRange(_farms);
    }

    private void AddStock()
    {
        StockItem Item(string key, string name, StockType type, StockUnit unit, decimal package, decimal critical, decimal price,
            AnimalKind[] kinds, string? product = null, string? gtin = null)
        {
            var item = new StockItem
            {
                Name = name, Type = type, Unit = unit, AmountPerPackage = package, CriticalLevel = critical, SalePrice = price,
                SuitableKinds = [.. kinds], ProductId = Product(product), Gtin = gtin
            };
            _stock[key] = item;
            db.Add(item);
            return item;
        }

        void Medicine(StockItem item, string ingredient, string? antibioticClass, bool notInLactation,
            params (AnimalKind Kind, int Milk, int Meat, int Egg)[] withdrawal)
        {
            item.ActiveIngredient = ingredient;
            item.IsAntibiotic = antibioticClass is not null;
            item.AntibioticClass = antibioticClass;
            item.ForbiddenInLactation = notInLactation;
            item.WithdrawalPeriods = withdrawal.Select(w => new StockWithdrawalPeriod
                { Kind = w.Kind, MilkDays = w.Milk, MeatDays = w.Meat, EggDays = w.Egg }).ToList();
        }

        (AnimalKind, int, int, int)[] Same(int milk, int meat) => Ruminants.Select(k => (k, milk, meat, 0)).ToArray();

        Item("Şap", "Şap aşısı (FMD)", StockType.Vaccine, StockUnit.Dose, 50, 100, 45, Ruminants, "Şap Aşısı (FMD)");
        Item("Brusella", "Brusella RB51 aşısı", StockType.Vaccine, StockUnit.Dose, 10, 20, 60, Ruminants, "Brusella RB51 Aşısı");
        Item("LSD", "LSD aşısı (nodüler ekzantem)", StockType.Vaccine, StockUnit.Dose, 50, 50, 50, [AnimalKind.Cattle], "LSD Aşısı (Nodüler Ekzantem)");
        Item("Çiçek", "Koyun-keçi çiçek aşısı", StockType.Vaccine, StockUnit.Dose, 100, 100, 15, [AnimalKind.Sheep, AnimalKind.Goat], "Koyun-Keçi Çiçek Aşısı");
        Item("Entero", "Enterotoksemi aşısı", StockType.Vaccine, StockUnit.Dose, 50, 100, 20, [AnimalKind.Sheep, AnimalKind.Goat], "Enterotoksemi Aşısı");
        Item("Kuduz", "Kuduz aşısı (inaktif)", StockType.Vaccine, StockUnit.Dose, 10, 10, 250, [AnimalKind.Cat, AnimalKind.Dog, AnimalKind.Cattle, AnimalKind.Horse], "Kuduz Aşısı (inaktif)");
        Item("DHPPi", "Köpek karma aşısı (DHPPi)", StockType.Vaccine, StockUnit.Dose, 1, 10, 450, [AnimalKind.Dog], "DHPPi Aşısı (köpek)");
        Item("FHV", "Kedi karma aşısı (FHV/FCV/FPV)", StockType.Vaccine, StockUnit.Dose, 1, 10, 400, [AnimalKind.Cat], "Kedi Herpes+Calici+Panleukopeni (FHV/FCV/FPV)");
        Item("Newcastle", "Newcastle aşısı (canlı)", StockType.Vaccine, StockUnit.Dose, 1000, 2000, 0.2m, [AnimalKind.Chicken], "Newcastle Aşısı (canlı)");
        Item("Gumboro", "Gumboro aşısı", StockType.Vaccine, StockUnit.Dose, 1000, 2000, 0.25m, [AnimalKind.Chicken], "Gumboro Aşısı");
        Medicine(Item("Oksi", "Oksitetrasiklin %20 LA", StockType.Medicine, StockUnit.Ml, 100, 300, 4.5m, Ruminants, gtin: "02086990000013"),
            "Oksitetrasiklin", "Tetrasiklin", false, Same(7, 28));
        Medicine(Item("PenStrep", "Penisilin-Streptomisin", StockType.Medicine, StockUnit.Ml, 100, 200, 3.8m, Ruminants, gtin: "02086990000020"),
            "Benzilpenisilin + Dihidrostreptomisin", "Beta-laktam + Aminoglikozit", false, Same(3, 30));
        Medicine(Item("Enro", "Enrofloksasin %10", StockType.Medicine, StockUnit.Ml, 100, 200, 6, [AnimalKind.Cattle, AnimalKind.Chicken, AnimalKind.Exotic], gtin: "02086990000037"),
            "Enrofloksasin", "Florokinolon", true, (AnimalKind.Cattle, 0, 14, 0), (AnimalKind.Chicken, 0, 7, 0), (AnimalKind.Exotic, 0, 10, 0));
        Medicine(Item("İvermektin", "İvermektin %1", StockType.Medicine, StockUnit.Ml, 50, 100, 9, Ruminants, "İvermektin %1", "02086990000044"),
            "İvermektin", null, true, (AnimalKind.Cattle, 0, 49, 0), (AnimalKind.Sheep, 0, 42, 0), (AnimalKind.Goat, 0, 42, 0));
        Medicine(Item("Sefaleksin", "Sefaleksin meme içi tüp", StockType.Medicine, StockUnit.Piece, 24, 48, 35, [AnimalKind.Cattle], gtin: "02086990000051"),
            "Sefaleksin", "Sefalosporin", false, (AnimalKind.Cattle, 4, 4, 0));
        Medicine(Item("Meloksikam", "Meloksikam 20 mg/ml", StockType.Medicine, StockUnit.Ml, 100, 100, 5.5m, Ruminants, gtin: "02086990000068"),
            "Meloksikam", null, false, Same(5, 15));
        Medicine(Item("Doksi", "Doksisiklin %50 suda çözünür toz", StockType.Medicine, StockUnit.Gram, 1000, 1000, 1.2m, [AnimalKind.Chicken], gtin: "02086990000075"),
            "Doksisiklin", "Tetrasiklin", false, (AnimalKind.Chicken, 0, 7, 7));
        Medicine(Item("AmoksiKlav", "Amoksisilin-klavulanat 250 mg tablet", StockType.Medicine, StockUnit.Piece, 10, 20, 12, [AnimalKind.Cat, AnimalKind.Dog], gtin: "02086990000082"),
            "Amoksisilin + Klavulanik asit", "Beta-laktam", false);
        Medicine(Item("KuruDönem", "Kuru dönem tüpü (sefapirin benzatin)", StockType.Medicine, StockUnit.Piece, 24, 48, 45, [AnimalKind.Cattle], gtin: "02086990000099"),
            "Sefapirin benzatin", "Sefalosporin", true, (AnimalKind.Cattle, 35, 21, 0));
        Medicine(Item("GnRH", "Gonadorelin (GnRH) 50 µg/ml", StockType.Medicine, StockUnit.Ml, 20, 20, 18, Ruminants), "Gonadorelin", null, false, Same(0, 0));
        Medicine(Item("PGF", "Kloprostenol (PGF2α) 250 µg/ml", StockType.Medicine, StockUnit.Ml, 20, 20, 22, Ruminants), "Kloprostenol", null, false, Same(0, 1));
        Item("Enjektör", "Enjektör 5 ml", StockType.Consumable, StockUnit.Piece, 100, 200, 3, []);
        Item("Eldiven", "Muayene eldiveni", StockType.Consumable, StockUnit.Piece, 100, 300, 2, []);
        Item("İğne", "İğne 18G", StockType.Consumable, StockUnit.Piece, 100, 200, 1.5m, []);

        var tank = new NitrogenTank { Name = "Azot tankı 1", Location = "Klinik deposu", LastFilledOn = today.AddDays(-80) };
        db.Add(tank);
        Bull[] bulls =
        [
            new() { Name = "Atlas", BreedName = "Simmental", RegistryNo = "SIM-TR-0142", ProductionCentre = "Lalahan Hayvancılık Merkezi" },
            new() { Name = "Bozkır", BreedName = "Holstein", RegistryNo = "HOL-TR-0318", ProductionCentre = "Lalahan Hayvancılık Merkezi" },
            new() { Name = "Çınar", BreedName = "Montofon", RegistryNo = "MON-TR-0077", ProductionCentre = "Lalahan Hayvancılık Merkezi" },
        ];
        db.AddRange(bulls.AsEnumerable());
        foreach (var bull in bulls)
            Item("Sperma " + bull.Name, $"{bull.Name} ({bull.BreedName}) sperma", StockType.Semen, StockUnit.Straw, 1, 5, 350, [AnimalKind.Cattle]).Bull = bull;
        db.AddRange(new Inseminator { FullName = "Hasan Tekin", CertificateNo = "ST-2301", Phone = "05340000011" },
            new Inseminator { FullName = "Emine Koç", CertificateNo = "ST-2302", Phone = "05340000012" });

        const string vetal = "Vetal Ecza Deposu", dirim = "Dirim Veteriner Ecza";
        void Batch(string key, string lot, int expiresIn, int receivedAgo, decimal amount, decimal cost, string supplier, NitrogenTank? tankOf = null, int? canister = null)
        {
            var batch = new StockBatch
            {
                StockItem = _stock[key], LotNo = lot, ExpiresOn = today.AddDays(expiresIn), Amount = amount, PurchasePrice = cost,
                Supplier = supplier, ReceivedOn = today.AddDays(-receivedAgo), NitrogenTank = tankOf, Canister = canister
            };
            _batches[lot] = batch;
            db.Add(batch);
            Move(batch, StockMovementType.Entry, amount, At(-receivedAgo, 10), description: supplier, apply: false);
        }

        Batch("Şap", "SAP-2611", 18, 75, 60, 28, vetal);
        Batch("Şap", "SAP-2702", 210, 6, 400, 30, vetal);
        Batch("Brusella", "BRU-2603", -12, 190, 30, 35, dirim);
        Batch("Brusella", "BRU-2705", 160, 20, 15, 36, dirim);
        Batch("LSD", "LSD-2608", 120, 30, 250, 32, vetal);
        Batch("Çiçek", "CIC-2607", 95, 40, 600, 8, vetal);
        Batch("Entero", "ENT-2609", 75, 25, 350, 12, dirim);
        Batch("Kuduz", "KDZ-2612", 200, 50, 40, 150, vetal);
        Batch("DHPPi", "DHP-2610", 140, 35, 25, 260, dirim);
        Batch("FHV", "FHV-2608", 45, 60, 8, 230, dirim);
        Batch("Newcastle", "NDV-2609", 60, 45, 12000, 0.08m, vetal);
        Batch("Gumboro", "IBD-2610", 90, 45, 8000, 0.1m, vetal);
        Batch("Oksi", "OXY-2701", 300, 60, 1500, 2.2m, dirim);
        Batch("PenStrep", "PST-2612", 240, 60, 900, 1.9m, dirim);
        Batch("Enro", "ENR-2702", 330, 30, 650, 3.1m, vetal);
        Batch("İvermektin", "IVM-2611", 150, 45, 600, 4.5m, vetal);
        Batch("Sefaleksin", "SEF-2703", 150, 40, 96, 18, dirim);
        Batch("Meloksikam", "MLX-2706", 260, 40, 500, 2.6m, dirim);
        Batch("Doksi", "DOX-2705", 200, 40, 3000, 0.55m, vetal);
        Batch("AmoksiKlav", "AMX-2706", 240, 30, 120, 6, dirim);
        Batch("KuruDönem", "KDT-2704", 180, 90, 60, 28, dirim);
        Batch("GnRH", "GNR-2605", 400, 30, 200, 9, dirim);
        Batch("PGF", "PGF-2604", 330, 30, 160, 11, dirim);
        Batch("Enjektör", "ENJ-2801", 700, 90, 850, 1.2m, dirim);
        Batch("Eldiven", "ELD-2801", 700, 90, 1220, 0.8m, dirim);
        Batch("İğne", "IGN-2712", 500, 100, 100, 0.6m, dirim);
        Batch("Sperma Atlas", "ATL-01", 1400, 120, 20, 180, "Lalahan", tank, 1);
        Batch("Sperma Bozkır", "BZK-01", 1400, 120, 20, 180, "Lalahan", tank, 2);
        Batch("Sperma Çınar", "CNR-01", 1400, 120, 4, 180, "Lalahan", tank, 3);

        Move(_batches["OXY-2701"], StockMovementType.Waste, -100, At(-9, 12), description: "Şişe kırıldı");
        Move(_batches["ELD-2801"], StockMovementType.CountAdjustment, -20, At(0, 8), description: "Haftalık sayım");
        Move(_batches["IGN-2712"], StockMovementType.Application, -100, At(-2, 17), description: "Klinik içi kullanım");
    }

    private void Move(StockBatch batch, StockMovementType type, decimal amount, DateTime date, string? sourceType = null,
        Guid? sourceId = null, string? description = null, bool apply = true)
    {
        if (apply) batch.Amount += amount;
        db.Add(new StockMovement
        {
            StockItem = batch.StockItem, StockBatch = batch, Type = type, Amount = amount, Date = date,
            SourceType = sourceType, SourceId = sourceId, User = _secretary, Description = description
        });
    }

    private AccountEntry Debt(Customer customer, decimal amount, DateTime date, string description, string? sourceType,
        Guid? sourceId, Veterinarian? vet)
    {
        var entry = new AccountEntry
        {
            Customer = customer, Date = date, Type = EntryType.Debt, Amount = amount, Description = description,
            DueDate = DateOnly.FromDateTime(date).AddDays(customer.DefaultDueDays), SourceType = sourceType, SourceId = sourceId, Veterinarian = vet
        };
        db.Add(entry);
        return entry;
    }
}
