namespace VetNexus.Business.Laboratory;

/// <summary>Referans seçimi, işaretleme, anyon açığı ve klinik uyarılar.</summary>
public static class LabRules
{
    public const string AnionGapCode = "AG", BhbCode = "BHB", CalciumCode = "CA";

    /// <summary>Hayvanın türüne ve yaş grubuna ait aralık. Yaş grubuna özel aralık yoksa genel aralık; başka türün aralığı kullanılmaz.</summary>
    public static LabReferenceRange? RangeFor(LabParameter parameter, RegisteredAnimal animal, DateOnly today)
    {
        var ranges = parameter.ReferenceRanges.Where(r => r.Kind == animal.Kind).ToList();
        var group = animal is Animal a ? a.BirthDate.AddYears(1) > today ? LabAgeGroup.Young : LabAgeGroup.Adult : (LabAgeGroup?)null;
        return ranges.Find(r => r.AgeGroup == group) ?? ranges.Find(r => r.AgeGroup is null);
    }

    public static LabFlag Flag(decimal value, LabReferenceRange? range) =>
        range is null ? LabFlag.NoReference
        : value <= range.CriticalLow ? LabFlag.CriticalLow
        : value >= range.CriticalHigh ? LabFlag.CriticalHigh
        : value < range.Low ? LabFlag.Low
        : value > range.High ? LabFlag.High
        : LabFlag.Normal;

    public static bool IsCritical(this LabFlag flag) => flag is LabFlag.CriticalLow or LabFlag.CriticalHigh;

    /// <summary>Anyon açığı = Na − (Cl + HCO3).</summary>
    public static decimal? AnionGap(decimal? sodium, decimal? chloride, decimal? bicarbonate) => sodium - (chloride + bicarbonate);

    /// <summary>Ondalık ayırıcısı atlanmış olabilecek değer: referans üst sınırının 10 katından büyük ya da alt sınırının 1/10'undan küçük.</summary>
    public static bool IsScaleSuspicious(decimal value, decimal? low, decimal? high) => high > 0 && value > high * 10 || low > 0 && value > 0 && value < low / 10;

    /// <summary>Süt ineğinde yüksek BHB ve düşük kalsiyum uyarıları.</summary>
    public static IEnumerable<string> ClinicalWarnings(IReadOnlyDictionary<string, decimal> values, bool isDairyCow, LabSettings settings)
    {
        if (isDairyCow && values.TryGetValue(BhbCode, out var bhb) && bhb >= settings.BhbThreshold)
            yield return $"Subklinik ketozis şüphesi (BHB {bhb.ToAmount()}, eşik {settings.BhbThreshold.ToAmount()} mmol/L)";
        if (values.TryGetValue(CalciumCode, out var calcium) && calcium < settings.CalciumLowThreshold)
            yield return $"Hipokalsemi şüphesi (kalsiyum {calcium.ToAmount()}, alt eşik {settings.CalciumLowThreshold.ToAmount()} mmol/L)";
    }

    /// <summary>Risk hesabına 0–1 katkı: eşikte 0,5; BHB eşiğin iki katında ya da kalsiyum eşiğin %75'inde 1.</summary>
    public static double RiskSignal(IReadOnlyDictionary<string, decimal> values, bool isDairyCow, LabSettings settings)
    {
        var (ketosis, hypocalcemia) = (0d, 0d);
        if (isDairyCow && values.TryGetValue(BhbCode, out var bhb) && bhb >= settings.BhbThreshold)
            ketosis = 0.5 + 0.5 * Math.Min(1, (double)((bhb - settings.BhbThreshold) / settings.BhbThreshold));
        if (values.TryGetValue(CalciumCode, out var calcium) && calcium < settings.CalciumLowThreshold)
            hypocalcemia = 0.5 + 0.5 * Math.Min(1, (double)((settings.CalciumLowThreshold - calcium) / (settings.CalciumLowThreshold * 0.25m)));
        return Math.Max(ketosis, hypocalcemia);
    }

    public static bool IsDairyCow(RegisteredAnimal animal, DateOnly today) => animal is Cattle cow && cow.GetMilkStatus(today) is not null;

    /// <summary>Kayıtlı ya da önizlenen değerlerin uyarıları.</summary>
    public static List<string> Warnings(IReadOnlyCollection<LabValue> values, RegisteredAnimal animal, LabSettings settings, DateOnly today)
    {
        var byCode = values.ToDictionary(v => v.Code, v => v.Value);
        decimal? Get(string code) => byCode.TryGetValue(code, out var value) ? value : null;
        var warnings = ClinicalWarnings(byCode, IsDairyCow(animal, today), settings).ToList();
        if (values.FirstOrDefault(v => v.Code == AnionGapCode) is { IsCalculated: false } gap && AnionGap(Get("NA"), Get("CL"), Get("HCO3")) is { } calculated
            && Math.Abs(gap.Value - calculated) > settings.AnionGapTolerance)
            warnings.Add($"Girilen anyon açığı ({gap.Value.ToAmount()}) hesaplananla ({calculated.ToAmount()}) çelişiyor; Na, Cl ve HCO3 değerlerini kontrol edin.");
        warnings.AddRange(values.Where(v => v.Flag.IsCritical()).Select(v => $"Kritik değer: {v.ParameterName} {Text(v)}"));
        warnings.AddRange(values.Where(v => !v.IsCalculated && IsScaleSuspicious(v.Value, v.RefLow, v.RefHigh))
            .Select(v => $"{v.ParameterName} {Text(v)} referanstan çok uzak; ondalık yazımını kontrol edin."));
        return warnings;
    }

    public static string Text(LabValue value) => $"{value.Value.ToString("N" + value.Decimals, Formatting.Turkish)} {value.Unit}".TrimEnd();
}
