namespace VetNexus.DataAccess.Seed;

internal sealed partial class DemoDataBuilder
{
    private int _earTag = 100001;

    private string NextTag() => $"TR23-{_earTag++}";

    private void AddHerds()
    {
        void Herd(int farm, int count, CattleUse use, string breed, int minAge, int step)
        {
            for (var i = 0; i < count; i++)
            {
                var age = minAge + i * step;
                _cattle.Add(new Cattle
                {
                    Farm = _farms[farm], EarTag = NextTag(), Sex = i % 5 == 4 ? Sex.Male : Sex.Female, Use = use, BreedId = Breed(breed),
                    BirthDate = today.AddDays(-age), RegisteredOn = today.AddDays(-Math.Min(age, 400)),
                    LactationNo = i % 5 != 4 && age > 800 ? Math.Min(4, (age - 500) / 400) : 0
                });
            }
        }

        Herd(0, 15, CattleUse.Dairy, "Holstein", 700, 110);
        Herd(1, 6, CattleUse.Combined, "Simmental", 420, 160);
        Herd(4, 10, CattleUse.Dairy, "Simmental", 800, 120);
        Herd(7, 6, CattleUse.Beef, "Angus", 300, 90);
        db.AddRange(_cattle);

        var smallRuminants = new List<SmallRuminant>();
        for (var i = 0; i < 24; i++)
        {
            var sheep = i < 14;
            smallRuminants.Add(new SmallRuminant
            {
                Kind = sheep ? AnimalKind.Sheep : AnimalKind.Goat, Farm = _farms[sheep ? 2 : 3], EarTag = NextTag(),
                Sex = i % 6 == 5 ? Sex.Male : Sex.Female, BirthDate = today.AddDays(-(200 + i * 45)), RegisteredOn = today.AddDays(-190),
                BreedId = Breed(sheep ? (i % 2 == 0 ? "Akkaraman" : "Merinos") : (i % 2 == 0 ? "Saanen" : "Kıl Keçisi"))
            });
        }

        db.AddRange(smallRuminants);

        string[] horses = ["Rüzgar", "Fırtına", "Şimşek", "Poyraz"];
        db.AddRange(horses.Select((name, i) => new Horse
        {
            Farm = _farms[5], Name = name, Sex = i < 2 ? Sex.Female : Sex.Male, Use = i == 1 ? HorseUse.Racing : HorseUse.Riding,
            BirthDate = today.AddDays(-(365 * 4 + i * 160)), RegisteredOn = today.AddDays(-400), BreedId = Breed("Arap"),
            MicrochipNo = $"79200000000010{i}", PassportNo = $"TR-AT-{220 + i}"
        }));

        PoultryFlock Flock(string no, string house, int initial, int dead, int enteredAgo, PoultryPurpose purpose) => new()
        {
            Farm = _farms[6], BatchNo = no, House = house, InitialCount = initial, CurrentCount = initial - dead, Purpose = purpose,
            EnteredOn = today.AddDays(-enteredAgo), RegisteredOn = today.AddDays(-enteredAgo), EntryAgeDays = 1, BreedId = Breed(purpose == PoultryPurpose.Meat ? "Ross 308" : "Atak-S")
        };
        var broiler = Flock("ET-2612", "Kümes 1", 3000, 42, 16, PoultryPurpose.Meat);
        var layer = Flock("YUM-2605", "Kümes 2", 1500, 35, 210, PoultryPurpose.Egg);
        db.AddRange(broiler, layer);
        db.AddRange(new PoultryDeath { Flock = broiler, Date = today.AddDays(-9), Count = 30 },
            new PoultryDeath { Flock = broiler, Date = today.AddDays(-3), Count = 12 },
            new PoultryDeath { Flock = layer, Date = today.AddDays(-60), Count = 35 });

        // Koruyucu geçmiş: bir kısmı güncel, bir kısmı gecikmiş görünsün.
        void Applied(RegisteredAnimal animal, string procedure, int daysAgo, string stockKey, string lot)
        {
            var application = new PreventiveApplication
            {
                ProcedureId = Procedure(procedure), Animal = animal, Veterinarian = _ayse, Date = At(-daysAgo, 11),
                Dose = "1 doz", ProductId = _stock[stockKey].ProductId, LotNo = lot
            };
            db.Add(application);
        }

        foreach (var (animal, i) in _cattle.Select((c, i) => (c, i)))
        {
            Applied(animal, "Şap Aşısı (Büyükbaş)", 60 + i * 5, "Şap", "SAP-2511");
            Applied(animal, "Dış Parazit Tedavisi (Büyükbaş)", 40 + i * 3, "İvermektin", "IVM-2508");
            if (i % 2 == 0) Applied(animal, "BVD-IBR-PI3 Aşısı", 100 + i * 4, "Şap", "BVD-2506");
        }

        foreach (var (animal, i) in smallRuminants.Select((c, i) => (c, i)))
        {
            var suffix = animal.Kind == AnimalKind.Sheep ? "(Koyun)" : "(Keçi)";
            Applied(animal, "Şap Aşısı " + suffix, 90 + i * 6, "Şap", "SAP-2511");
            Applied(animal, "Enterotoksemi Aşısı " + suffix, 120 + i * 4, "Entero", "ENT-2503");
        }
    }

    private void AddPets()
    {
        Pet P(int owner, string name, AnimalKind kind, string breed, int age, Sex sex, LivingArea area, bool neutered, bool petvet, string? chip) => new()
        {
            OwnerCustomer = _customers[owner], Name = name, Kind = kind, BreedId = Breed(breed), BirthDate = today.AddDays(-age), Sex = sex,
            LivingArea = area, IsNeutered = neutered, NeuteredOn = neutered ? today.AddDays(-age + 240) : null,
            IsPetvetRegistered = petvet, PetvetRegisteredOn = petvet ? today.AddDays(-100) : null, MicrochipNo = chip, RegisteredOn = today.AddDays(-120)
        };
        _pets =
        [
            P(5, "Karabaş", AnimalKind.Dog, "Kangal", 1500, Sex.Male, LivingArea.Garden, false, true, "900000000000001"),
            P(5, "Pamuk", AnimalKind.Cat, "Van Kedisi", 900, Sex.Female, LivingArea.Indoor, true, true, "900000000000002"),
            P(6, "Boncuk", AnimalKind.Cat, "Tekir (Sokak Kedisi)", 70, Sex.Female, LivingArea.OutdoorContact, false, false, null),
            P(7, "Max", AnimalKind.Dog, "Labrador Retriever", 2700, Sex.Male, LivingArea.Indoor, true, true, "900000000000004"),
            P(8, "Limon", AnimalKind.Cat, "British Shorthair", 1200, Sex.Male, LivingArea.Indoor, true, false, "900000000000005"),
            P(8, "Zeytin", AnimalKind.Dog, "Golden Retriever", 300, Sex.Female, LivingArea.Garden, false, false, "900000000000006"),
        ];
        _pets[3].Allergies = "Penisilin";
        _pets[3].ChronicDiseases = "Kalça displazisi";
        db.AddRange(_pets);

        foreach (var (pet, kg) in _pets.Zip([52m, 4.1m, 0.9m, 34.5m, 5.2m, 24m]))
        {
            db.Add(new WeightMeasurement { Animal = pet, Date = today.AddDays(-90), Kilograms = kg * 0.96m, Veterinarian = _mehmet });
            db.Add(new WeightMeasurement { Animal = pet, Date = today.AddDays(-15), Kilograms = kg, Veterinarian = _mehmet });
        }

        void Applied(Pet pet, string procedure, int daysAgo, string stockKey, string lot) => db.Add(new PreventiveApplication
        {
            ProcedureId = Procedure(procedure), Animal = pet, Veterinarian = _mehmet, Date = At(-daysAgo, 15), Dose = "1 doz",
            ProductId = _stock[stockKey].ProductId, LotNo = lot
        });
        Applied(_pets[0], "Kuduz Aşısı Yıllık (Köpek)", 358, "Kuduz", "KDZ-2511");
        Applied(_pets[0], "DHPPi Yıllık Hatırlatma (Köpek)", 200, "DHPPi", "DHP-2506");
        Applied(_pets[1], "Kuduz Aşısı Yıllık (Kedi)", 120, "Kuduz", "KDZ-2511");
        Applied(_pets[1], "FHV/FCV/FPV Yıllık Hatırlatma", 380, "FHV", "FHV-2511");
        Applied(_pets[3], "Kuduz Aşısı Yıllık (Köpek)", 390, "Kuduz", "KDZ-2511");
        Applied(_pets[4], "Kuduz Aşısı Yıllık (Kedi)", 30, "Kuduz", "KDZ-2612");
    }

    private void AddExotics()
    {
        ExoticAnimal E(int owner, string name, string species, ExoticClass cls, int age, Sex sex, string? ring, string? cites) => new()
        {
            OwnerCustomer = _customers[owner], Name = name, SpeciesId = Species(species), Class = cls, BirthDate = today.AddDays(-age),
            IsBirthDateEstimated = true, Sex = sex, RingNo = ring, CitesDocumentNo = cites, RegisteredOn = today.AddDays(-200)
        };
        var parrot = E(7, "Paşa", "Afrika gri papağanı", ExoticClass.Bird, 1900, Sex.Unknown, "TR-2021-884", null);
        var iguana = E(6, "Yeşil", "İguana", ExoticClass.Reptile, 1100, Sex.Male, null, "TR-CITES-2024-0117");
        var rabbit = E(8, "Pofuduk", "Tavşan", ExoticClass.SmallMammal, 500, Sex.Female, null, null);
        db.AddRange(parrot, iguana, rabbit);
        db.AddRange(
            new WeightMeasurement { Animal = parrot, Date = today.AddDays(-60), Kilograms = 0.452m, Veterinarian = _mehmet },
            new WeightMeasurement { Animal = parrot, Date = today.AddDays(-5), Kilograms = 0.396m, Veterinarian = _mehmet },
            new WeightMeasurement { Animal = rabbit, Date = today.AddDays(-20), Kilograms = 2.35m, Veterinarian = _mehmet },
            new CareCondition
            {
                Animal = iguana, Date = today.AddDays(-30), EnclosureSize = "180×80×180 cm", HotZoneCelsius = 36, CoolZoneCelsius = 26,
                HumidityPercent = 70, HasUvbLamp = true, UvbChangedOn = today.AddDays(-215), Diet = "Yapraklı yeşillik, kabak", Substrate = "Kağıt havlu"
            },
            new MoltRecord { Animal = iguana, Date = today.AddDays(-12), Result = MoltResult.Partial, Note = "Kuyruk ucunda kalıntı var" },
            new ExoticAssessment
            {
                Animal = parrot, Veterinarian = _mehmet, Date = today.AddDays(-5), PassedItems = "Barınak boyutu yeterli;Hijyen yeterli",
                FailedItems = "Oyuncak / uğraş var", FeatherCondition = "Göğüste tüy yolma", BeakCondition = "Normal", NailCondition = "Uzamış"
            });
    }
}
