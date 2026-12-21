namespace VetNexus.Business.Laboratory;

/// <summary>Cihazdan gelen sonucun hayvanını bulur. Tek ve güvenilir aday varsa önerir; kararı veteriner verir.</summary>
internal static class PatientMatcher
{
    public static (Guid? AnimalId, MatchConfidence Confidence, string Reason) Match(ParsedLabRow row, IReadOnlyList<RegisteredAnimal> animals, IReadOnlyList<Sample> samples)
    {
        static string Compact(string? text) => new((text ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        static string Digits(string? text) => new((text ?? "").Where(char.IsDigit).ToArray());

        var sampleNo = Compact(row.SampleNo);
        if (sampleNo.Length > 0 && samples.FirstOrDefault(s => Compact(s.SampleNo) == sampleNo) is { } sample) return (sample.AnimalId, MatchConfidence.Exact, "Numune no eşleşti");

        var (patient, digits, name) = (Compact(row.Patient), Digits(row.Patient), row.Patient.ToSearchKey());
        if (patient.Length == 0) return (null, MatchConfidence.None, "Dosyada hasta bilgisi yok");
        var tagged = animals.OfType<Animal>();
        (Func<Animal, bool> Test, MatchConfidence Confidence, string Reason)[] tests =
        [
            (a => digits.Length >= 9 && Digits(a.MicrochipNo) == digits, MatchConfidence.High, "Mikroçip no"),
            (a => Compact(a.EarTag) == patient, MatchConfidence.High, "Küpe no"),
            (a => digits.Length >= 6 && Digits(a.EarTag).EndsWith(digits, StringComparison.Ordinal), MatchConfidence.Medium, "Küpe no son haneleri"),
            (a => a.Name is not null && a.Name.ToSearchKey() == name, MatchConfidence.Low, "Hayvan adı")
        ];
        foreach (var (test, confidence, reason) in tests)
        {
            var found = tagged.Where(test).Take(2).ToList();
            if (found.Count == 0) continue;
            return found.Count == 1 ? (found[0].Id, confidence, reason) : (null, MatchConfidence.Low, $"{reason}: birden çok hayvan uyuyor");
        }

        return (null, MatchConfidence.None, "Eşleşen hayvan bulunamadı");
    }
}
