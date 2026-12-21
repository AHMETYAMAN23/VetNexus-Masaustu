namespace VetNexus.Business.Settings;

/// <summary>Süreler ve eşikler. Yalnız yönetici değiştirir.</summary>
public interface ISettingsService
{
    IReadOnlyList<SettingsForm> Groups();
    Result Save(string group, IReadOnlyDictionary<string, decimal> values, byte[]? rowVersion);
}

internal sealed class SettingsService(ServiceContext context) : ServiceBase(context), ISettingsService
{
    private static readonly IReadOnlyList<SettingGroup> Definitions =
    [
        Field(),
        new SettingGroup<InseminationSettings>("Tohumlama ve azot tankı", "Tohumlama zamanı uyarıları, kızgınlık kontrolü ve azot dolumu hatırlatmaları.")
            .Number("WindowMin", "Tohumlama penceresi, en az (saat)", 0, 72, s => s.WindowMinHours, (s, v) => s.WindowMinHours = (int)v)
            .Number("WindowMax", "Tohumlama penceresi, en çok (saat)", 1, 72, s => s.WindowMaxHours, (s, v) => s.WindowMaxHours = (int)v)
            .Number("Recheck", "Kızgınlık kontrolü (gün)", 14, 30, s => s.EstrusRecheckDay, (s, v) => s.EstrusRecheckDay = (int)v)
            .Number("Refill", "Azot dolum aralığı (gün)", 7, 365, s => s.NitrogenRefillIntervalDays, (s, v) => s.NitrogenRefillIntervalDays = (int)v)
            .Number("RefillWarning", "Dolumdan kaç gün önce uyarılsın", 0, 364, s => s.NitrogenWarningDays, (s, v) => s.NitrogenWarningDays = (int)v)
            .Rule(s => s.WindowMinHours < s.WindowMaxHours, "WindowMax", "Pencerenin sonu başlangıcından büyük olmalıdır.")
            .Rule(s => s.NitrogenWarningDays < s.NitrogenRefillIntervalDays, "RefillWarning", "Uyarı günü dolum aralığından küçük olmalıdır."),
        new SettingGroup<ExoticSettings>("Egzotik takip", "Egzotik takip sayfasındaki uyarılar ve doz hesabı.")
            .Number("Uvb", "UVB lambası değişim aralığı (gün)", 30, 730, s => s.UvbChangeIntervalDays, (s, v) => s.UvbChangeIntervalDays = (int)v)
            .Number("WeightLoss", "Kilo kaybı uyarı eşiği (%)", 0.5m, 50, s => s.WeightLossThresholdPercent, (s, v) => s.WeightLossThresholdPercent = v, 1)
            .Number("SmallVolume", "Küçük hacim eşiği (ml)", 0.01m, 1, s => s.SmallVolumeThresholdMl, (s, v) => s.SmallVolumeThresholdMl = v, 2),
        new SettingGroup<LabSettings>("Laboratuvar uyarıları", "Süt ineklerinde ketozis ve hipokalsemi uyarıları ile anyon açığı denetimi.")
            .Number("Bhb", "BHB eşiği (mmol/L)", 0.1m, 10, s => s.BhbThreshold, (s, v) => s.BhbThreshold = v, 2)
            .Number("Calcium", "Kalsiyum alt eşiği (mmol/L)", 0.1m, 5, s => s.CalciumLowThreshold, (s, v) => s.CalciumLowThreshold = v, 2)
            .Number("AnionGap", "Anyon açığı toleransı (mmol/L)", 0, 20, s => s.AnionGapTolerance, (s, v) => s.AnionGapTolerance = v, 1),
        .. new[] { AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Horse, AnimalKind.Cat, AnimalKind.Dog }.Select(Reproduction)
    ];

    private static SettingGroup<FieldSettings> Field() =>
        new SettingGroup<FieldSettings>("Saha planı", "Saha planındaki iş süreleri, yol hesabı ve klinik konumu.")
            .Number("Vaccine", "Aşı, hayvan başına (dk)", 1, 240, s => s.VaccineMinutes, (s, v) => s.VaccineMinutes = (int)v)
            .Number("Parasite", "Parazit uygulaması (dk)", 1, 240, s => s.ParasiteMinutes, (s, v) => s.ParasiteMinutes = (int)v)
            .Number("Screening", "Test ve tarama (dk)", 1, 240, s => s.ScreeningMinutes, (s, v) => s.ScreeningMinutes = (int)v)
            .Number("Care", "Bakım (dk)", 1, 240, s => s.CareMinutes, (s, v) => s.CareMinutes = (int)v)
            .Number("Checkup", "Kontrol (dk)", 1, 240, s => s.CheckupMinutes, (s, v) => s.CheckupMinutes = (int)v)
            .Number("Pregnancy", "Gebelik muayenesi (dk)", 1, 240, s => s.PregnancyCheckMinutes, (s, v) => s.PregnancyCheckMinutes = (int)v)
            .Number("Poultry", "Kanatlı partisi (dk)", 1, 240, s => s.PoultryFlockMinutes, (s, v) => s.PoultryFlockMinutes = (int)v)
            .Number("Collection", "Tahsilat (dk)", 1, 240, s => s.CollectionMinutes, (s, v) => s.CollectionMinutes = (int)v)
            .Number("Surveillance", "Gözetim ziyareti (dk)", 1, 240, s => s.SurveillanceMinutes, (s, v) => s.SurveillanceMinutes = (int)v)
            .Number("Preparation", "İşletmede hazırlık (dk)", 0, 120, s => s.FarmPreparationMinutes, (s, v) => s.FarmPreparationMinutes = (int)v)
            .Number("Biosecurity", "Şüpheli işletmede ek süre (dk)", 0, 120, s => s.BiosecurityExtraMinutes, (s, v) => s.BiosecurityExtraMinutes = (int)v)
            .Time("DayStart", "Güne başlama saati", s => s.DayStart, (s, v) => s.DayStart = v)
            .Number("Speed", "Ortalama hız (km/sa)", 10, 120, s => (decimal)s.AverageSpeedKmh, (s, v) => s.AverageSpeedKmh = (double)v)
            .Number("Curve", "Yol kıvrım katsayısı", 1, 3, s => (decimal)s.RoadCurveFactor, (s, v) => s.RoadCurveFactor = (double)v, 2)
            .Number("Travel", "Yolun günlük süreye oranı, en çok (%)", 10, 90, s => (decimal)s.MaxTravelRatio * 100, (s, v) => s.MaxTravelRatio = (double)v / 100)
            .Number("Latitude", "Klinik enlemi", 35, 43, s => (decimal)s.ClinicLatitude, (s, v) => s.ClinicLatitude = (double)v, 4)
            .Number("Longitude", "Klinik boylamı", 25, 45, s => (decimal)s.ClinicLongitude, (s, v) => s.ClinicLongitude = (double)v, 4);

    private static SettingGroup<ReproductionParameter> Reproduction(AnimalKind kind) =>
        new SettingGroup<ReproductionParameter>($"Üreme süreleri: {kind.Text()}", "Üreme takvimi, gebelik muayenesi, kuruya ayırma ve doğum tarihleri.", p => p.Kind == kind)
            .Number("Cycle", "Kızgınlık döngüsü (gün)", 1, 365, p => p.EstrusCycleDays, (p, v) => p.EstrusCycleDays = (int)v)
            .Number("Gestation", "Gebelik süresi (gün)", 30, 400, p => p.GestationDays, (p, v) => p.GestationDays = (int)v)
            .Number("CheckMin", "Gebelik muayenesi, ilk gün", 7, 120, p => p.CheckMinDays, (p, v) => p.CheckMinDays = (int)v)
            .Number("CheckMax", "Gebelik muayenesi, son gün", 7, 120, p => p.CheckMaxDays, (p, v) => p.CheckMaxDays = (int)v)
            .Number("DryOff", "Kuru dönem, doğumdan önce (gün)", 0, 150, p => p.DryOffDays, (p, v) => p.DryOffDays = (int)v)
            .Number("Postpartum", "Doğum sonrası bekleme (gün)", 0, 365, p => p.PostpartumWaitDays, (p, v) => p.PostpartumWaitDays = (int)v)
            .Rule(p => p.CheckMinDays <= p.CheckMaxDays, "CheckMax", "Son gün ilk günden önce olamaz.")
            .Rule(p => p.CheckMaxDays < p.GestationDays, "CheckMax", "Gebelik muayenesi gebelik süresi içinde olmalıdır.")
            .Rule(p => p.DryOffDays < p.GestationDays, "DryOff", "Kuru dönem gebelik süresinden kısa olmalıdır.");

    public IReadOnlyList<SettingsForm> Groups() => Read(uow => Definitions.Select(d => d.Load(uow)).ToList());

    public Result Save(string group, IReadOnlyDictionary<string, decimal> values, byte[]? rowVersion) => Write(Permission.ManageSettings, uow =>
        Definitions.FirstOrDefault(d => d.Title == group) is { } definition ? definition.Save(uow, values, rowVersion) : Result.Fail(NotFound));
}
