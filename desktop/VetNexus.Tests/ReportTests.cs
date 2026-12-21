using VetNexus.Business.Clinic;
using VetNexus.Business.Common;
using VetNexus.Business.Field;
using VetNexus.Business.Finance;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Reports;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class ReportTests(TestDatabase database) : ServiceTest(database)
{
    private IReportService Reports => Get<IReportService>();

    private static string Content(ReportDocument document) => string.Join("\n", document.Sections.Select(s => s switch
    {
        HeadingSection h => h.Text,
        TextSection t => t.Text,
        FieldsSection f => string.Join("\n", f.Fields.Select(x => $"{x.Label}: {x.Value}")),
        TableSection t => string.Join("\n", t.Rows.Select(r => string.Join("|", r.Cells))),
        SignatureSection g => string.Join("\n", g.Slots.Select(x => $"{x.Title}: {x.Name}")),
        _ => ""
    }));

    /// <summary>Hücre sayısı başlıkla uyuşmayan satır basılırken kayar.</summary>
    private static void AssertTables(ReportDocument document) =>
        Assert.All(document.Sections.OfType<TableSection>(), t => Assert.All(t.Rows, r => Assert.Equal(t.Columns.Count, r.Cells.Count)));

    [Fact]
    public void Statement_carries_the_previous_balance()
    {
        var account = Get<IAccountService>().Customers(AccountListFilter.All).Select(c => Ok(Get<IAccountService>().GetAccount(c.CustomerId))).OrderByDescending(a => a.Statement.Count).First();
        var middle = DateOnly.FromDateTime(account.Statement[account.Statement.Count / 2].Date);
        var expected = account.Statement.LastOrDefault(l => DateOnly.FromDateTime(l.Date) < middle)?.Balance ?? 0;
        var report = Ok(Reports.Statement(account.CustomerId, middle, Today));
        AssertTables(report);
        Assert.Contains($"Devreden bakiye: {expected.ToMoney()}", Content(report));
        Assert.Contains(account.Balance.ToMoney(), Content(report));
        Fails(Reports.Statement(account.CustomerId, Today, Today.AddDays(-1)), "önce olamaz");
    }

    [Fact]
    public void Aging_total_equals_open_receivables()
    {
        var report = Ok(Reports.Aging());
        AssertTables(report);
        var total = Assert.Single(report.Sections.OfType<TableSection>()).Rows[^1].Cells[^1];
        Assert.Equal(Get<IAccountService>().Summary().OpenReceivables.ToMoney(), total);
    }

    [Fact]
    public void Receipt_shows_amount_in_words()
    {
        var payment = Db(uow => uow.Query<AccountEntry>().First(e => e.Type == EntryType.Payment && e.ReceiptNo != null));
        var report = Ok(Reports.Receipt(payment.Id));
        AssertTables(report);
        Assert.Contains($"{payment.ReceiptNo:D6}", report.Badge);
        Assert.Contains("Yazıyla: ", Content(report));
        var debt = Db(uow => uow.Query<AccountEntry>().First(e => e.Type == EntryType.Debt));
        Fails(Reports.Receipt(debt.Id), "tahsilat");
    }

    [Fact]
    public void General_reports_are_built()
    {
        foreach (var report in new[] { Reports.DayEnd(Today), Reports.Performance(Today.AddYears(-1), Today), Reports.Stewardship(), Reports.MilkBan(), Reports.Slaughter(Today.AddDays(1)) })
        {
            var document = Ok(report);
            Assert.NotEmpty(document.Sections);
            AssertTables(document);
        }

        Fails(Reports.Performance(Today, Today.AddDays(-1)), "önce olamaz");
    }

    [Fact]
    public void Performance_counts_come_from_records()
    {
        var (from, to) = (Today.AddYears(-3), Today);
        var examinations = Db(uow => uow.Query<Examination>().Count(e => e.Date >= from.ToDateTime(TimeOnly.MinValue) && e.Date < to.AddDays(1).ToDateTime(TimeOnly.MinValue)));
        var total = Assert.Single(Ok(Reports.Performance(from, to)).Sections.OfType<TableSection>()).Rows[^1];
        Assert.Equal(examinations.ToString(), total.Cells[1]);
    }

    [Fact]
    public void Prescription_and_card_describe_the_animal()
    {
        var treatment = Db(uow => uow.Query<Treatment>().Where(t => t.Animal.Kind == AnimalKind.Cattle).Select(t => new { t.Id, t.AnimalId, t.Diagnosis }).First());
        var prescription = Content(Ok(Reports.Prescription(treatment.Id)));
        Assert.Contains($"Tanı: {treatment.Diagnosis}", prescription);
        Assert.Contains("Süt: ", prescription);
        var card = Ok(Reports.VaccinationCard(treatment.AnimalId));
        AssertTables(card);
        var breed = Db(uow => uow.Query<RegisteredAnimal>().Where(a => a.Id == treatment.AnimalId).Select(a => a.Breed!.Name).Single());
        Assert.Contains($"Irk / tür: {breed}", Content(card));
        Fails(Reports.Prescription(Guid.NewGuid()), "bulunamadı");
    }

    [Fact]
    public void Unsigned_consent_and_unapproved_instruction_are_not_printed()
    {
        var animal = Db(uow => uow.Query<RegisteredAnimal>().First(a => a.Kind == AnimalKind.Dog && a.ExitedOn == null).Id);
        var veterinarian = Db(uow => uow.Query<Veterinarian>().ToList().First(v => v.Specialties.HasFlag(AnimalGroup.Pet)).Id);
        var stay = Ok(Get<IHospitalizationService>().Admit(new AdmissionForm { AnimalId = animal, VeterinarianId = veterinarian, CageNo = "RP-1" }));
        Fails(Reports.Consent(ConsentType.Hospitalization, stay), "imzalanmadı");
        Fails(Reports.Discharge(stay), "onaylanmadı");
        Ok(Get<IHospitalizationService>().Delete(stay));
    }

    [Fact]
    public void Field_list_repeats_the_saved_order()
    {
        var plans = Get<IFieldPlanService>();
        var (day, veterinarian) = (Today.AddDays(12), plans.Veterinarians().First(v => plans.Suggest(v.Id, Today.AddDays(12), false, []).IsSuccess).Id);
        var suggestion = Ok(plans.Suggest(veterinarian, day, false, []));
        var plan = Ok(plans.Save(new FieldRequest(veterinarian, day, suggestion.Keys)));
        var report = Ok(Reports.FieldList(plan));
        AssertTables(report);
        var rows = Assert.Single(report.Sections.OfType<TableSection>()).Rows;
        Assert.Equal(suggestion.Route.Main.Stops.Select(s => s.Farm), rows.Select(r => r.Cells[1]));
        Assert.Equal(suggestion.Route.Main.Stops.Select(s => s.Arrival.ToString("HH\\:mm")), rows.Select(r => r.Cells[4]));
        Ok(plans.Delete(plan));
    }

    [Fact]
    public void Field_list_writes_repeated_work_once()
    {
        var text = VetNexus.Business.Field.FieldTaskText.Summarize(["Şap — B-2", "Kontrol ziyareti", "Şap — A-1"]);
        Assert.Equal("Kontrol ziyareti\nŞap (2): A-1, B-2", text);
        Assert.Equal("Kontrol ziyareti, Şap (2)", VetNexus.Business.Field.FieldTaskText.Counts(["Şap — B-2", "Kontrol ziyareti", "Şap — A-1"]));
    }

    [Fact]
    public void Lab_report_marks_abnormal_values()
    {
        var row = Get<ILaboratoryService>().List(Today.AddYears(-3), Today).First(r => r.Values.Any(v => v.Flag is LabFlag.High or LabFlag.Low or LabFlag.CriticalHigh or LabFlag.CriticalLow));
        var table = Assert.Single(Ok(Reports.LabResult(row)).Sections.OfType<TableSection>());
        Assert.Equal(row.Values.Count(v => v.Flag is not (LabFlag.Normal or LabFlag.NoReference)), table.Rows.Count(r => r.IsBold));
    }

    [Fact]
    public void Dashboard_agrees_with_the_modules()
    {
        var data = Get<IDashboardService>().Get();
        Assert.Equal(data.Account.OpenReceivables, data.Aging.Sum(b => b.Amount));
        Assert.Equal(Db(uow => uow.Query<RegisteredAnimal>().Count(a => a.ExitedOn == null)), data.Groups.Sum(g => g.Animals));
        Assert.Contains(data.Alerts, a => a.Topic == AlertTopic.FieldPlan);
        Assert.All(data.Agenda, a => Assert.Equal(Today, DateOnly.FromDateTime(a.StartsAt)));
        Assert.Equal(data.Alerts.Count(a => a.IsUrgent), data.Alerts.TakeWhile(a => a.IsUrgent).Count());
    }

    [Fact]
    public void File_name_has_no_invalid_characters()
    {
        var name = new ReportDocument("Reçete / tedavi", "A:B", "", "", ReportPaper.A4, []).FileName;
        Assert.DoesNotContain('/', name);
    }

    [Fact]
    public void Farm_health_counts_only_the_records_of_that_farm()
    {
        var (from, to) = (Today.AddYears(-1), Today);
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var farm = Db(uow => uow.Query<Farm>().First(f => f.Name == "Yılmaz Büyükbaş-1"));
        var examinations = Db(uow => uow.Query<Examination>().Count(e => e.Animal.FarmId == farm.Id && e.Date >= start && e.Date < end));
        var document = Ok(Reports.FarmHealth(farm.Id, from, to));
        AssertTables(document);
        Assert.True(examinations > 0);
        Assert.Contains($"Muayene: {examinations}\n", Content(document));
        Assert.Contains("Muayene: 0\n", Content(Ok(Reports.FarmHealth(farm.Id, Today.AddYears(-30), Today.AddYears(-29)))));
        Fails(Reports.FarmHealth(farm.Id, to, from), "Bitiş tarihi");
        Assert.False(Reports.FarmHealth(Guid.NewGuid(), from, to).IsSuccess);
    }
}
