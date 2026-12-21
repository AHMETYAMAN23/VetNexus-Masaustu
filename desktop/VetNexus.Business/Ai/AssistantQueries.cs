using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.Field;
using VetNexus.Business.Finance;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Ai;

/// <summary>Asistanın yanıtlayabildiği konular.</summary>
public enum AssistantTopic
{
    Help,
    Appointments,
    Preventive,
    Balance,
    Finance,
    Stock,
    Withdrawal,
    Risk,
    Laboratory,
    Animal,
    Inpatients,
    FieldPlan
}

/// <param name="Topic">Yanıtın konusu; ekran ilgili sayfayı açabilsin diye.</param>
/// <param name="Text">Bir iki cümlelik yanıt.</param>
/// <param name="Lines">Dayandığı kayıtlar.</param>
/// <param name="Source">Soruyu yorumlayan model ya da "Kural tabanlı".</param>
public sealed record AssistantAnswer(AssistantTopic Topic, string Text, IReadOnlyList<DetailLine> Lines, string Source = "");

/// <summary>
/// Asistanın bir konusu. Model yalnız konuyu seçer; ad, küpe ve gün sorudan okunur, sayılar uygulamanın kendi servislerinden gelir.
/// Böylece yanıtta uydurma veri olmaz. Yeni konu, bu sınıftan türetmekle eklenir.
/// </summary>
internal abstract class AssistantQuery(AssistantTopic topic, string description, string example, params string[] keywords)
{
    private const int MaxLines = 15;

    public AssistantTopic Topic => topic;
    public string Description => description;
    public string Example => example;

    /// <summary>Soruda geçen anahtar sözcük sayısı.</summary>
    public int Score(string questionKey) => keywords.Count(questionKey.Contains);

    public abstract AssistantAnswer Run(string question, DateOnly today);

    protected AssistantAnswer Answer(string text, IEnumerable<DetailLine>? lines = null) => new(topic, text, (lines ?? []).Take(MaxLines).ToList());

    protected static (DateOnly Day, string Name) DayOf(string question, DateOnly today)
    {
        var key = question.ToSearchKey();
        return key.Contains("yarin") ? (today.AddDays(1), "Yarın") : key.Contains("dun ") ? (today.AddDays(-1), "Dün") : (today, "Bugün");
    }
}

internal sealed class AppointmentQuery(IAppointmentService appointments)
    : AssistantQuery(AssistantTopic.Appointments, "bugünün ya da yarının randevuları, ajanda", "Bugün hangi randevular var?", "randevu", "ajanda", "bugun kim", "yarin kim")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var (day, name) = DayOf(question, today);
        var rows = appointments.Week(day).Appointments.Where(a => DateOnly.FromDateTime(a.StartsAt) == day && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.StartsAt).ToList();
        return Answer(rows.Count == 0 ? $"{name} randevu yok." : $"{name} {rows.Count} randevu var.",
            rows.Select(a => new DetailLine(a.Time, $"{a.Customer}{(a.Animal is null ? "" : $", {a.Animal}")}: {a.Complaint} (Dr. {a.Veterinarian}, {a.Place.ToLower(Formatting.Turkish)})")));
    }
}

internal sealed class PreventiveQuery(IPreventiveService preventive)
    : AssistantQuery(AssistantTopic.Preventive, "hayvanlara yapılması gereken, geciken ya da yaklaşan aşı ve parazit uygulamaları", "Geciken aşılar hangileri?", "gecik", "asi", "parazit", "koruyucu", "yaklasan")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var list = preventive.List(new PreventiveFilter());
        return Answer($"{list.Overdue} işlem gecikmiş, 7 gün içinde {list.ThisWeek} işlem var.",
            list.Rows.Where(r => !r.IsSkipped).OrderBy(r => r.DaysLeft).Select(r => new DetailLine(r.Remaining, $"{r.Animal} ({r.Owner}): {r.Procedure}")));
    }
}

internal sealed class BalanceQuery(IAccountService accounts)
    : AssistantQuery(AssistantTopic.Balance, "bir müşterinin ya da işletmenin borcu; ad yoksa en borçlu müşteriler", "En çok kimin borcu var?", "borc", "bakiye", "alacak", "odemedi")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        static DetailLine Line(CustomerAccountRow r) => new(r.Customer, $"Bakiye {r.Balance.ToMoney()}, vadesi geçen {r.Overdue.ToMoney()}");
        var found = NameMatcher.Find(question, accounts.Customers(AccountListFilter.All), r => $"{r.Customer} {r.Farms}");
        if (found.Count == 0)
        {
            var debtors = accounts.Customers().Where(r => r.Balance > 0).OrderByDescending(r => r.Balance).ToList();
            return Answer(debtors.Count == 0 ? "Borçlu müşteri yok." : $"Borcu olan {debtors.Count} müşteri var; en yüksek borç {debtors[0].Customer} hesabında: {debtors[0].Balance.ToMoney()}.",
                debtors.Select(Line));
        }

        return found is [var one]
            ? Answer(one.Balance > 0 ? $"{one.Customer} hesabının borcu {one.Balance.ToMoney()}." : $"{one.Customer} hesabının borcu yok.",
                [new("Toplam borç", one.TotalDebt.ToMoney()), new("Toplam ödeme", one.TotalPayment.ToMoney()), new("Bakiye", one.Balance.ToMoney()), new("Vadesi geçen", one.Overdue.ToMoney()),
                    new("Son ödeme", one.LastPaymentOn?.ToText() ?? "Yok")])
            : Answer($"Bu ada uyan {found.Count} müşteri var.", found.Select(Line));
    }
}

internal sealed class FinanceQuery(IAccountService accounts)
    : AssistantQuery(AssistantTopic.Finance, "kliniğin bugünkü, haftalık ve aylık tahsilatı, gideri", "Bu ay ne kadar tahsilat yapıldı?", "tahsilat", "gelir", "gider", "kasa", "kazan", "ciro")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var s = accounts.Summary();
        return Answer($"Bu ay {s.Month.Payment.ToMoney()} tahsil edildi, {s.MonthExpenses.ToMoney()} gider yazıldı.",
        [
            new("Bugünkü tahsilat", s.Today.Payment.ToMoney()), new("Haftalık tahsilat", s.Week.Payment.ToMoney()), new("Aylık borç kaydı", s.Month.Debt.ToMoney()),
            new("Aylık net", s.MonthNet.ToMoney()), new("Açık alacak", s.OpenReceivables.ToMoney()), new("Vadesi geçen alacak", s.Overdue.ToMoney())
        ]);
    }
}

internal sealed class StockQuery(IStockService stock)
    : AssistantQuery(AssistantTopic.Stock, "bir ilaçtan ya da aşıdan elimizde, depoda ne kadar olduğu; ad yoksa azalan ürünler", "Depoda azalan ürünler neler?", "stok", "depo", "kac doz", "kac kutu", "kaldi", "azalan", "tuken")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        static DetailLine Line(StockItemRow r) => new(r.Name, $"{r.AvailableText} · {r.Status.Text()}{(r.NearestExpiry is { } d ? $" · en yakın SKT {d.ToText()}" : "")}");
        var all = stock.List();
        var found = NameMatcher.Find(question, all, r => r.Name);
        if (found is [var one]) return Answer($"{one.Name}: depoda {one.AvailableText} var.", [Line(one)]);
        if (found.Count > 1) return Answer($"Bu ada uyan {found.Count} ürün var.", found.Select(Line));
        var low = all.Where(r => r.Status != StockStatus.Normal).OrderByDescending(r => r.Status).ToList();
        return Answer(low.Count == 0 ? "Azalan ya da süresi yaklaşan ürün yok." : $"{low.Count} ürün azalmış, tükenmiş ya da son kullanma tarihi yaklaşmış.", low.Select(Line));
    }
}

internal sealed class WithdrawalQuery(IWithdrawalService withdrawals)
    : AssistantQuery(AssistantTopic.Withdrawal, "arınma süresindeki hayvanlar, süt ve et yasağı, bir hayvanın kesilip kesilemeyeceği", "Hangi hayvanların sütü kullanılamaz?", "arinma", "sutu", "sut yasa", "eti", "kesil", "yasak")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var rows = withdrawals.Calendar().Active;
        return Answer(rows.Count == 0 ? "Arınma süresinde hayvan yok." : $"Arınma süresinde {rows.Count} hayvan var.",
            rows.Select(r => new DetailLine(r.Animal, $"{r.Owner}: {string.Join(", ", new[] { ("süt", r.Milk), ("et", r.Meat), ("yumurta", r.Egg) }
                .Where(p => p.Item2.Length > 0).Select(p => $"{p.Item1} {p.Item2}"))}")));
    }
}

internal sealed class RiskQuery(IRegionalRiskService risks)
    : AssistantQuery(AssistantTopic.Risk, "ilçelerin hastalık riski", "Riski en yüksek ilçe hangisi?", "risk", "salgin", "ilce")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var regions = risks.Regions(new RiskFilter()) is { IsSuccess: true } result ? result.Value : [];
        static DetailLine Line(RiskRegion r) => new(r.District, $"%{r.Percent} · {r.Level.Text()}{(r.Reasons.Length > 0 ? $" · {r.Reasons}" : "")}");
        if (NameMatcher.Find(question, regions, r => r.District) is [var one]) return Answer($"{one.District} ilçesinin riski: {one.Level.Text().ToLower(Formatting.Turkish)} (%{one.Percent}).", [Line(one)]);
        var known = regions.Where(r => r.Level != RiskLevel.NoData).ToList();
        return Answer(known.Count == 0 ? "Risk hesabı için veri yok." : $"Riski en yüksek ilçe {known[0].District} (%{known[0].Percent}).", known.Select(Line));
    }
}

internal sealed class LaboratoryQuery(ILaboratoryService laboratory)
    : AssistantQuery(AssistantTopic.Laboratory, "laboratuvar ve kan sonuçları, kritik değerler", "Son laboratuvar sonuçları neler?", "lab", "tahlil", "kan sonuc", "kritik deger", "hemogram", "biyokimya")
{
    private const int Days = 90;

    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var rows = laboratory.List(today.AddDays(-Days), today);
        var found = NameMatcher.Find(question, rows, r => r.Animal);
        var shown = found.Count > 0 ? found : rows;
        var critical = shown.Count(r => r.HasUnseenCritical);
        return Answer((shown.Count == 0 ? $"Son {Days} günde sonuç yok." : $"Son {Days} günde {shown.Count} sonuç var.") + (critical > 0 ? $" {critical} sonuçta görülmemiş kritik değer var." : ""),
            shown.OrderByDescending(r => r.Date).Select(r => new DetailLine($"{r.Date:dd.MM.yyyy} · {r.Animal}", r.Summary)));
    }
}

internal sealed class AnimalQuery(IAnimalService animals)
    : AssistantQuery(AssistantTopic.Animal, "küpe numarası ya da adı verilen hayvanın bilgisi ve geçmişi", "Sistemde kaç hayvan kayıtlı?", "hayvan", "kupe", "gecmisi", "kac yasinda", "kayitli")
{
    private const int HistoryLines = 6, MinDigits = 4;

    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var all = animals.List(new AnimalFilter());
        var digits = NameMatcher.Words(question).Select(w => w.Value).Where(w => w.Length >= MinDigits && w.All(char.IsDigit)).ToList();
        var found = digits.Count > 0 ? all.Where(a => digits.Exists(a.Identity.Contains)).ToList() : NameMatcher.Find(question, all, a => a.Identity);
        if (found is [var one] && animals.GetDetails(one.Id) is { IsSuccess: true } details)
            return Answer($"{one.Identity}: {one.Kind.Text().ToLower(Formatting.Turkish)}, {one.Age}, {one.Owner}.",
                details.Value.Info.Where(i => i.Value.Length > 0).Take(MaxInfo).Concat(details.Value.History.Take(HistoryLines).Select(h => new DetailLine($"{h.Date:dd.MM.yyyy} · {h.Type}", h.Description))));
        if (found.Count > 1) return Answer($"Bu ada uyan {found.Count} hayvan var.", found.Select(a => new DetailLine(a.Identity, $"{a.Kind.Text()}, {a.Age}, {a.Owner}")));
        return Answer(digits.Count > 0 ? "Bu numarayla kayıtlı hayvan bulunamadı." : $"Kayıtlı {all.Sum(a => a.HeadCount):N0} hayvan var.",
            all.GroupBy(a => a.Kind).OrderBy(g => g.Key).Select(g => new DetailLine(g.Key.Text(), g.Sum(a => a.HeadCount).ToString("N0", Formatting.Turkish))));
    }

    private const int MaxInfo = 8;
}

internal sealed class InpatientQuery(IHospitalizationService stays)
    : AssistantQuery(AssistantTopic.Inpatients, "klinikte yatan hayvanlar", "Klinikte kimler yatıyor?", "yatan", "yatiyor", "yatis", "kafes", "taburcu")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var rows = stays.List().Active;
        return Answer(rows.Count == 0 ? "Yatan hayvan yok." : $"Klinikte {rows.Count} hayvan yatıyor.",
            rows.Select(r => new DetailLine($"Kafes {r.CageNo}", $"{r.Animal} ({r.Owner}), {r.Days}. gün, Dr. {r.Veterinarian}")));
    }
}

internal sealed class FieldPlanQuery(IFieldPlanService plans)
    : AssistantQuery(AssistantTopic.FieldPlan, "bugünün ya da yarının saha planı, gidilecek işletmeler", "Yarın saha planı var mı?", "saha", "rota", "gidilecek", "ziyaret")
{
    public override AssistantAnswer Run(string question, DateOnly today)
    {
        var (day, name) = DayOf(question, today);
        var rows = plans.Plans(day, day);
        return Answer(rows.Count == 0 ? $"{name} için saha planı yok." : $"{name} {rows.Count} saha planı var.",
            rows.SelectMany(p => plans.Tasks(p.Id).GroupBy(t => t.Farm).Select(f => new DetailLine($"Dr. {p.Veterinarian} · {f.Key}", FieldTaskText.Counts(f.Select(t => t.Task))))));
    }
}
