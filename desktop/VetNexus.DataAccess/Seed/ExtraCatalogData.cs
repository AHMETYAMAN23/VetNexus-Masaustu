namespace VetNexus.DataAccess.Seed;

/// <summary>Egzotik türler, onam metinleri, mesaj şablonları ve tek satırlık ayarların başlangıç değerleri.</summary>
internal static class ExtraCatalogData
{
    public static List<ExoticSpecies> ExoticSpecies()
    {
        const ExoticTracking feather = ExoticTracking.FeatherBeakNail, molt = ExoticTracking.Molting,
            hibernation = ExoticTracking.Hibernation, dental = ExoticTracking.DentalCheck, none = ExoticTracking.None;
        (string Name, ExoticClass Class, bool Cites, bool Petvet, ExoticTracking Tracking, bool Food)[] rows =
        [
            ("Muhabbet kuşu", ExoticClass.Bird, false, false, feather, false),
            ("Sultan papağanı", ExoticClass.Bird, false, false, feather, false),
            ("Afrika gri papağanı", ExoticClass.Bird, true, false, feather, false),
            ("Kanarya", ExoticClass.Bird, false, false, feather, false),
            ("Kara kaplumbağası", ExoticClass.Reptile, true, false, hibernation, false),
            ("Su kaplumbağası", ExoticClass.Reptile, false, false, hibernation, false),
            ("İguana", ExoticClass.Reptile, true, false, molt, false),
            ("Leopar gekko", ExoticClass.Reptile, false, false, molt, false),
            ("Mısır yılanı", ExoticClass.Reptile, false, false, molt, false),
            ("Top piton", ExoticClass.Reptile, true, false, molt, false),
            ("Tavşan", ExoticClass.SmallMammal, false, false, dental, true),
            ("Hamster", ExoticClass.SmallMammal, false, false, none, false),
            ("Kobay", ExoticClass.SmallMammal, false, false, dental, false),
            ("Gelincik", ExoticClass.SmallMammal, false, true, none, false),
            ("Şinşilla", ExoticClass.SmallMammal, false, false, dental, false),
        ];
        return rows.Select((r, i) => new ExoticSpecies
        {
            Name = r.Name, Class = r.Class, IsCitesListed = r.Cites, RequiresPetvet = r.Petvet,
            Tracking = r.Tracking, CanBeFoodAnimal = r.Food, SortOrder = i + 1
        }).ToList();
    }

    public static List<PreventiveProcedure> ExoticProcedures(IReadOnlyDictionary<string, Guid> species)
    {
        PreventiveProcedure P(string name, ProcedureType type, int? interval, ExoticClass? cls = null, string? only = null) => new()
        {
            Name = name, Type = type, TargetKind = AnimalKind.Exotic, RequiredSpecialty = AnimalGroup.Exotic,
            Rule = interval is null ? RuleType.Seasonal : RuleType.Periodic, IntervalDays = interval,
            StartMonth = interval is null ? 9 : null, EndMonth = interval is null ? 10 : null,
            ExoticClassCondition = cls, ExoticSpeciesConditionId = only is null ? null : species[only]
        };
        return
        [
            P("Periyodik sağlık kontrolü (egzotik, örnek)", ProcedureType.Checkup, 365),
            P("Parazit kontrolü (küçük memeli, örnek)", ProcedureType.Parasite, 180, ExoticClass.SmallMammal),
            P("Parazit kontrolü (sürüngen, örnek)", ProcedureType.Parasite, 365, ExoticClass.Reptile),
            P("Tüy, gaga ve tırnak kontrolü (kuş, örnek)", ProcedureType.Checkup, 180, ExoticClass.Bird),
            P("Tavşan RHD aşısı (örnek)", ProcedureType.Vaccine, 365, only: "Tavşan"),
            P("Tavşan miksomatozis aşısı (örnek)", ProcedureType.Vaccine, 180, only: "Tavşan"),
            P("Diş kontrolü (tavşan, örnek)", ProcedureType.Checkup, 180, only: "Tavşan"),
            P("Kış uykusu öncesi kontrol (kara kaplumbağası)", ProcedureType.Checkup, null, only: "Kara kaplumbağası"),
            P("Kış uykusu öncesi kontrol (su kaplumbağası)", ProcedureType.Checkup, null, only: "Su kaplumbağası"),
        ];
    }

    public static List<ConsentTemplate> ConsentTemplates()
    {
        const string anaesthesia = "Anesteziye bağlı solunum ve dolaşım sorunları (nadir, ölümcül olabilir)";
        ConsentTemplate S(SurgeryType type, string text) =>
            new() { Type = ConsentType.Surgery, SurgeryType = type, RiskText = $"{anaesthesia}; {text}" };
        return
        [
            S(SurgeryType.Neutering, "dikiş yerinde kanama, şişlik veya enfeksiyon; dikişlerin açılması; nadiren kilo alma eğilimi ve idrar kaçırma."),
            S(SurgeryType.DentalScaling, "diş eti kanaması ve geçici hassasiyet; işlem sırasında sallanan dişlerin çekilmesi gerekebilir."),
            S(SurgeryType.ToothExtraction, "çekim yerinde kanama ve enfeksiyon; çene kemiğinde hasar (nadir); geçici yeme güçlüğü."),
            S(SurgeryType.SoftTissue, "kanama, enfeksiyon, yara iyileşmesinde gecikme; kitlenin yeniden oluşması; ek işlem gerekebilir."),
            S(SurgeryType.Caesarean, "anne veya yavrularda kayıp; rahim kanaması ve enfeksiyonu; rahmin alınması gerekebilir."),
            S(SurgeryType.ForeignBody, "bağırsak delinmesi ve karın zarı iltihabı; bağırsak bölümünün çıkarılması gerekebilir; uzun yatış."),
            S(SurgeryType.Other, "kanama, enfeksiyon ve yara iyileşmesinde gecikme; işlem sırasında plan değişebilir."),
            new()
            {
                Type = ConsentType.Hospitalization,
                RiskText = "Yatış süresince tedaviye rağmen durum kötüleşebilir; kateter yerinde şişlik veya enfeksiyon; "
                    + "stres kaynaklı iştahsızlık; acil durumda sahibe ulaşılamazsa veteriner hekim gerekli müdahaleyi yapar."
            },
        ];
    }

    public static List<MessageTemplate> MessageTemplates()
    {
        MessageTemplate T(MessageTemplateType type, string name, string text) => new() { Type = type, Name = name, Text = text };
        return
        [
            T(MessageTemplateType.VaccineReminder, "Aşı / koruyucu hatırlatma",
                "Sayın {MusteriAdi}, {HayvanAdi} için {IslemAdi} {Tarih} tarihinde yapılmalıdır. Randevu için bizi arayabilirsiniz. {KlinikAdi}"),
            T(MessageTemplateType.AppointmentConfirmation, "Randevu teyidi",
                "Sayın {MusteriAdi}, {HayvanAdi} için randevunuz {Tarih} saat {Saat}'te. Gelemeyecekseniz lütfen haber veriniz. {KlinikAdi}"),
            T(MessageTemplateType.DebtReminder, "Borç hatırlatma",
                "Sayın {MusteriAdi}, vadesi geçmiş {Tutar} borcunuz bulunmaktadır. Bilginize sunar, iyi günler dileriz. {KlinikAdi}"),
            T(MessageTemplateType.WithdrawalEnded, "Arınma süresi bitti",
                "Sayın {MusteriAdi}, {HayvanAdi} için {Urun} arınma süresi {Tarih} itibarıyla sona ermiştir. {KlinikAdi}"),
            T(MessageTemplateType.TestResultReady, "Tahlil sonucu hazır",
                "Sayın {MusteriAdi}, {HayvanAdi} için tahlil sonucunuz hazırdır. Ayrıntı için kliniğimize ulaşabilirsiniz. {KlinikAdi}"),
            T(MessageTemplateType.DischargeInstruction, "Taburcu talimatı",
                "Sayın {MusteriAdi}, {HayvanAdi} için veteriner onaylı taburcu talimatınız hazırdır. Talimatı kliniğimizden alabilirsiniz. Kontrol: {Tarih}. {KlinikAdi}"),
        ];
    }

    public static List<FeastOfSacrificeDate> FeastDates() =>
        new DateOnly[] { new(2025, 6, 6), new(2026, 5, 27), new(2027, 5, 16), new(2028, 5, 5), new(2029, 4, 24), new(2030, 4, 13) }
            .Select(d => new FeastOfSacrificeDate { Year = d.Year, FirstDay = d }).ToList();

    public static List<CriticalAntibiotic> CriticalAntibiotics() =>
        new[] { "Florokinolon", "Seftiofur", "Sefkinom", "Seftriakson", "Kolistin" }
            .Select(n => new CriticalAntibiotic { Name = n }).ToList();
}
