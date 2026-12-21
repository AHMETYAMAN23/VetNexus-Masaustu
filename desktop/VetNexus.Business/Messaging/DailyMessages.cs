using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Messaging;

/// <summary>
/// Günün otomatik mesajları: yarınki koruyucu işlemler ve randevular, vadesi geçmiş borçlar, bugün biten arınmalar.
/// Her mesajın kaynak anahtarı vardır; aynı gün ikinci kez çalıştırılınca mesaj yinelenmez.
/// </summary>
internal sealed class DailyMessages
{
    /// <summary>Aynı müşteriye borç hatırlatması en çok bu kadar günde bir gider.</summary>
    public const int DebtReminderDays = 7;

    private readonly IUnitOfWork _uow;
    private readonly DateTime _now;
    private readonly DateOnly _today;
    private readonly Dictionary<MessageTemplateType, string> _templates;
    private readonly Dictionary<Guid, Customer> _customers;
    private readonly HashSet<string> _keys;
    private readonly List<OutgoingMessage> _created = [];

    private DailyMessages(IUnitOfWork uow, DateTime now)
    {
        (_uow, _now, _today) = (uow, now, DateOnly.FromDateTime(now));
        _templates = uow.Query<MessageTemplate>().ToDictionary(t => t.Type, t => t.Text);
        _customers = uow.Query<Customer>().ToDictionary(c => c.Id);
        _keys = uow.Query<OutgoingMessage>().Where(m => m.SourceKey != null).Select(m => m.SourceKey!).ToHashSet();
    }

    public static IReadOnlyList<OutgoingMessage> Create(IUnitOfWork uow, DateTime now, IReadOnlyList<WithdrawalRow> endingToday)
    {
        var daily = new DailyMessages(uow, now);
        var animals = PreventiveCalendar.Animals(uow).Where(a => a.ExitedOn == null).ToList();
        daily.AddPreventive(animals);
        daily.AddAppointments();
        daily.AddDebts();
        daily.AddWithdrawals(animals.ToDictionary(a => a.Id), endingToday);
        return daily._created;
    }

    private void Add(Guid customerId, MessageTemplateType type, string key, Dictionary<string, string> values)
    {
        if (!_customers.TryGetValue(customerId, out var customer) || !_templates.TryGetValue(type, out var template) || !_keys.Add(key)) return;
        values[MessageText.Customer] = customer.DisplayName;
        // WhatsApp izni varsa WhatsApp, yoksa SMS; onun da izni yoksa mesaj "İzin yok" olarak kalır.
        var message = MessageOutbox.Create(customer, customer.AllowsWhatsApp ? MessageChannel.WhatsApp : MessageChannel.Sms, MessageText.Fill(template, values), type, _now);
        (message.SourceKey, message.IsAutomatic) = (key, true);
        _uow.Add(message);
        _created.Add(message);
    }

    private static string Key(string source, Guid id, DateOnly day) => $"{source}:{id:N}:{day:yyyy-MM-dd}";

    /// <summary>Müşteri başına tek mesaj.</summary>
    private void AddPreventive(IEnumerable<RegisteredAnimal> animals)
    {
        var (calendar, tomorrow) = (new PreventiveCalendar(_uow, _today), _today.AddDays(1));
        var due = animals.Where(a => a.PayingCustomer() is not null).SelectMany(a => calendar.RowsFor(a).Where(r => r.NextDate == tomorrow).Select(r => (Animal: a, r.Procedure)));
        foreach (var group in due.GroupBy(d => d.Animal.PayingCustomer()!.Id))
            Add(group.Key, MessageTemplateType.VaccineReminder, Key("koruyucu", group.Key, tomorrow), new()
            {
                [MessageText.Animal] = MessageText.AnimalSummary(group.Select(d => MessageText.NameOf(d.Animal))),
                [MessageText.Procedure] = string.Join(", ", group.Select(d => d.Procedure).Distinct().Order()), [MessageText.Date] = MessageText.DateText(tomorrow)
            });
    }

    private void AddAppointments()
    {
        var (from, to) = (_today.AddDays(1).ToDateTime(TimeOnly.MinValue), _today.AddDays(2).ToDateTime(TimeOnly.MinValue));
        foreach (var a in _uow.Query<Appointment>().AsNoTracking().Include(a => a.Animal).Where(a => a.Status == AppointmentStatus.Planned && a.StartsAt >= from && a.StartsAt < to).ToList())
            Add(a.CustomerId, MessageTemplateType.AppointmentConfirmation, $"randevu:{a.Id:N}:{a.StartsAt:yyyy-MM-dd-HHmm}", new()
            {
                [MessageText.Animal] = a.Animal is null ? "hayvanınız" : MessageText.NameOf(a.Animal), [MessageText.Date] = MessageText.DateText(DateOnly.FromDateTime(a.StartsAt)),
                [MessageText.Time] = a.StartsAt.ToString("HH:mm")
            });
    }

    private void AddDebts()
    {
        var since = _today.AddDays(-DebtReminderDays + 1).ToDateTime(TimeOnly.MinValue);
        var reminded = _uow.Query<OutgoingMessage>().Where(m => m.IsAutomatic && m.TemplateType == MessageTemplateType.DebtReminder && m.Date >= since).Select(m => m.CustomerId).ToHashSet();
        foreach (var customer in _uow.Query<AccountEntry>().AsNoTracking().ToList().GroupBy(e => e.CustomerId).Where(g => !reminded.Contains(g.Key)))
            if (customer.ToList().Overdue(_today) is > 0 and var overdue)
                Add(customer.Key, MessageTemplateType.DebtReminder, Key("borc", customer.Key, _today), new() { [MessageText.Amount] = overdue.ToMoney() });
    }

    private void AddWithdrawals(Dictionary<Guid, RegisteredAnimal> animals, IReadOnlyList<WithdrawalRow> endingToday)
    {
        var rows = endingToday.Where(r => animals.ContainsKey(r.AnimalId)).Select(r => (Row: r, Animal: animals[r.AnimalId])).Where(r => r.Animal.PayingCustomer() is not null);
        foreach (var group in rows.GroupBy(r => r.Animal.PayingCustomer()!.Id))
            // Biten ürünler farklıysa hangi hayvanın hangi ürünü olduğu karışmasın diye ayrı mesaj yazılır.
            foreach (var same in group.GroupBy(r => r.Row.EndedProducts))
                Add(group.Key, MessageTemplateType.WithdrawalEnded, Key("arinma", group.Key, _today) + ":" + same.Key.ToSearchKey(), new()
                {
                    [MessageText.Animal] = MessageText.AnimalSummary(same.Select(r => MessageText.NameOf(r.Animal))), [MessageText.Product] = same.Key,
                    [MessageText.Date] = MessageText.DateText(_today)
                });
    }
}
