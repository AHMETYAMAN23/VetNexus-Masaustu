using VetNexus.Business.Clinic;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Messaging;

namespace VetNexus.Business.Reports;

internal sealed class PrescriptionReport(Treatment treatment, string owner) : ClinicReport("Reçete / tedavi talimatı", $"{treatment.Animal.Identity} · {treatment.StartsOn.ToText()}")
{
    protected override ReportPaper Paper => ReportPaper.A5;
    protected override string Footer => "Bu belge resmî e-reçete değildir; resmî kayıt Bakanlık E-Reçete sistemine yapılmalıdır. " + IWithdrawalService.Footnote;

    protected override void Write()
    {
        var (item, ends) = (treatment.StockItem, treatment.Withdrawal());
        Fields(1, ("Hayvan", treatment.Animal.Identity), ("İşletme", treatment.Animal.Farm?.Name), ("Hayvan sahibi", owner), ("Tanı", treatment.Diagnosis));
        Heading("Rx");
        Fields(1, ("İlaç", item.ActiveIngredient is { Length: > 0 } active ? $"{item.Name} ({active})" : item.Name), ("Lot no", treatment.LotNo),
            ("Doz", $"{treatment.Dose.ToAmount(treatment.DoseUnit)}, {treatment.Route.Text().ToLower(Formatting.Turkish)}"),
            ("Kullanım", $"Günde {treatment.TimesPerDay} kez, {treatment.Days} gün ({treatment.StartsOn.ToText()} – {treatment.LastDay.ToText()})"), ("Not", treatment.Note));
        if (item.IsAntibiotic) Important("Antibiyotiktir: tedavi süresi kısaltılmamalı, doz atlanmamalıdır.");
        if (treatment.Animal.IsFoodAnimal)
        {
            static string End(DateOnly? end) => end is null ? "Arınma yok" : $"{end.Value.ToText()} tarihinden itibaren kullanılabilir";
            Heading("Arınma süreleri");
            if (treatment.Animal.Kind == AnimalKind.Chicken) Fields(1, ("Et", End(ends.Meat)), ("Yumurta", End(ends.Egg)));
            else Fields(1, ("Süt", End(ends.Milk)), ("Et", End(ends.Meat)));
        }

        Signatures(new SignatureSlot("Veteriner hekim (imza / kaşe)", treatment.Veterinarian.FullName));
    }
}

internal sealed class ConsentReport(ConsentView view) : ClinicReport($"{view.Type.Text()} onam formu", view.Animal)
{
    protected override string Footer => $"Ekranda elektronik imza ile alınmıştır · {view.SignedAt?.ToText()}";

    protected override void Write()
    {
        Fields(2, ("Hayvan", view.Animal), ("İşlem", view.ProcedureName), ("Sahip", view.Customer), ("Veteriner hekim", view.Veterinarian));
        Heading("Olası riskler");
        Text(view.RiskText);
        Heading("Ücret ve onay");
        Fields(1, ("Tahmini ücret aralığı", $"{view.FeeMin.ToMoney()} – {view.FeeMax.ToMoney()} (komplikasyon ve ek işlemler ücreti değiştirebilir)"));
        if (view.RequiresAnaesthesia)
            Fields(1, ("Anestezi onayı", view.AnaesthesiaApproved ? "Anestezi uygulanmasını ve risklerini kabul ediyorum." : "Verilmedi"));
        Text("Yukarıdaki işlem, olası riskleri ve tahmini ücret bana açıklandı; sorularım yanıtlandı. İşlemin yapılmasına kendi isteğimle onay veriyorum.");
        Signatures(new SignatureSlot("İmzalayan", $"{view.SignedBy}, {view.SignedAt?.ToText()}", view.Signature));
    }
}

/// <summary>Yalnız veterinerin onayladığı talimat basılır; kuralı <see cref="ReportService"/> denetler.</summary>
internal sealed class DischargeReport(DischargeInstructionView view, Hospitalization stay) : ClinicReport("Taburcu talimatı", view.Animal)
{
    protected override string Badge => $"Veteriner onaylı\n{view.ApprovedBy}\n{view.ApprovedAt?.ToText()}";
    protected override string Footer => "Bu talimat veteriner hekim tarafından onaylanmıştır. Sorunuz olursa kliniği arayın.";

    protected override void Write()
    {
        Fields(2, ("Hayvan", view.Animal), ("Sahip", view.Customer), ("Yatış", $"{stay.AdmittedAt.ToText()} – {stay.DischargedAt?.ToText() ?? None}"),
            ("Kafes", stay.CageNo), ("Kontrol", Date(view.CheckupDate)));
        foreach (var line in view.Text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            if (line == line.ToUpper(Formatting.Turkish) && line.Any(char.IsLetter) && !line.StartsWith('•')) Heading(line);
            else Text(line);
        }

        Signatures(new SignatureSlot("Veteriner hekim", view.ApprovedBy ?? ""), new SignatureSlot("Teslim alan", view.Customer));
    }
}

internal sealed class VaccinationCardReport(RegisteredAnimal animal, string? breed, string owner, IReadOnlyList<PreventiveApplication> applications, DateOnly today)
    : ClinicReport("Aşı ve koruyucu uygulama karnesi", $"{animal.Identity} · {today.ToText()}")
{
    protected override ReportPaper Paper => ReportPaper.A5;
    protected override string Footer => MessageText.ClinicName + " kayıtlarından üretilmiştir.";

    protected override void Write()
    {
        Fields(2, ("Hayvan", animal.Identity), ("Tür", animal.Kind.Text()), ("Irk / tür", breed), ("Yaş", animal.AgeInDays(today).ToAgeText()), ("Sahip", owner));
        Table(applications, "Kayıtlı uygulama yok.", [new("Tarih", 1.2), new("İşlem", 2.6), new("Ürün", 1.8), new("Lot", 1), new("Veteriner", 1.6)],
            a => [DateOnly.FromDateTime(a.Date).ToText(), a.Procedure.Name, a.Product?.Name ?? None, a.LotNo ?? None, a.Veterinarian.FullName]);
    }
}

internal sealed class LabReport(LabResultRow row) : ClinicReport("Laboratuvar sonuç raporu", $"{row.Animal} · {row.Date.ToText()}")
{
    protected override string Footer => "Sonuçlar klinik bulgularla birlikte değerlendirilmelidir.";

    protected override void Write()
    {
        Fields(2, ("Hayvan", $"{row.Animal} ({row.Kind.Text()})"), ("Sahip", row.Owner), ("Panel", row.Panel), ("Tarih", row.Date.ToText()),
            ("Numune", string.Join(" · ", new[] { row.SampleNo, row.SampleType?.Text() }.OfType<string>())), ("Cihaz", row.DeviceName), ("Veteriner hekim", row.Veterinarian));
        if (row.Values.Count == 0) Text(row.Summary);
        else
            Table(row.Values, "", [new("Parametre", 2.4), new("Sonuç", 1.3, true), new("Referans", 1.6), new("Durum", 1.3), new("Önceki", 1.4)],
                v => [v.IsCalculated ? $"{v.Name} (hesaplanan)" : v.Name, v.Value, v.Reference, v.Flag is LabFlag.Normal ? "" : v.Flag.Text(), v.Previous],
                isBold: v => v.Flag is not (LabFlag.Normal or LabFlag.NoReference));
        foreach (var warning in row.Warnings) Important(warning);
        Signatures(new SignatureSlot("Veteriner hekim", row.Veterinarian));
    }
}
