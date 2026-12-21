using Microsoft.EntityFrameworkCore;
using VetNexus.Business.Messaging;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

public class MessageServiceTests(TestDatabase database) : ServiceTest(database)
{
    private Guid AddCustomer(string name, string phone, bool sms, bool whatsApp = false, Action<IUnitOfWork, Customer>? also = null) => Db(uow =>
    {
        var customer = new PersonCustomer { FirstName = name, LastName = "Deneme", NationalId = Random.Shared.NextInt64(10_000_000_000, 99_999_999_999).ToString(), Phone = phone };
        customer.SetConsent(sms, whatsApp, DateTime.Now);
        uow.Add(customer);
        also?.Invoke(uow, customer);
        uow.SaveChanges();
        return customer.Id;
    });

    private List<OutgoingMessage> MessagesOf(Guid customer) => Db(uow => uow.Query<OutgoingMessage>().Where(m => m.CustomerId == customer).ToList());

    [Fact]
    public void Template_is_filled_and_unknown_values_stay()
    {
        var text = MessageText.Fill("Sayın {MusteriAdi}, saat {Saat}. {KlinikAdi}", new Dictionary<string, string> { [MessageText.Customer] = "Ali" });
        Assert.Equal($"Sayın Ali, saat {{Saat}}. {MessageText.ClinicName}", text);
        Assert.Equal(["Saat"], MessageText.UsedVariables(text));
        Assert.Equal("4 hayvanınız (A, B, C…)", MessageText.AnimalSummary(["D", "A", "C", "B"]));
        Assert.Equal([0, 1, 2, 1, 2], new[] { "", new string('a', 160), new string('a', 161), new string('ş', 70), new string('ş', 71) }.Select(MessageText.SmsParts));
    }

    [Fact]
    public void Message_needs_consent_and_valid_number()
    {
        var service = Get<IMessageService>();
        var (allowed, refused, landline) = (AddCustomer("İzinli", "05321112233", true), AddCustomer("İzinsiz", "05321112234", false), AddCustomer("Sabit", "04241112233", true));
        MessageForm Form(Guid customer) => new(customer, MessageChannel.Sms, null, "Merhaba");
        Ok(service.Send(Form(allowed)));
        Ok(service.Send(Form(refused)));
        Ok(service.Send(Form(landline)));
        Assert.Equal([MessageStatus.Sent, MessageStatus.NoConsent, MessageStatus.Failed], new[] { allowed, refused, landline }.Select(c => MessagesOf(c).Single().Status));
        Fails(service.Send(Form(allowed) with { Text = "Borcunuz {Tutar}" }), "{Tutar}");
        Fails(service.Send(Form(allowed) with { CustomerId = null }), "Müşteri");
        Fails(service.Retry(MessagesOf(allowed)[0].Id), "gönderilemeyen");

        Db(uow =>
        {
            uow.Find<Customer>(landline)!.Phone = "05321112235";
            uow.SaveChanges();
            return true;
        });
        Ok(service.Retry(MessagesOf(landline)[0].Id));
        Assert.Equal((MessageStatus.Sent, "05321112235"), (MessagesOf(landline)[0].Status, MessagesOf(landline)[0].Recipient));
    }

    [Fact]
    public void Daily_messages_are_written_once()
    {
        var service = Get<IMessageService>();
        var id = AddCustomer("Günlük", "05321112236", false, true, (uow, customer) =>
        {
            uow.Add(new AccountEntry { CustomerId = customer.Id, Date = DateTime.Now.AddDays(-40), DueDate = Today.AddDays(-10), Type = EntryType.Debt, Amount = 1250, Description = "Muayene" });
            var start = Today.AddDays(1).ToDateTime(new TimeOnly(7, 15));
            uow.Add(new Appointment { CustomerId = customer.Id, VeterinarianId = uow.Query<Veterinarian>().First().Id, StartsAt = start, EndsAt = start.AddMinutes(15), Complaint = "Kontrol" });
        });
        Ok(service.RunDaily());
        var messages = MessagesOf(id);
        Assert.Equal(2, messages.Count);
        Assert.All(messages, m => Assert.Equal((MessageChannel.WhatsApp, MessageStatus.Sent, true), (m.Channel, m.Status, m.IsAutomatic)));
        Assert.Contains(messages, m => m.Text.Contains("1.250,00 TL"));
        Assert.Contains(messages, m => m.Text.Contains("07:15"));
        Ok(service.RunDaily());
        Assert.Equal(2, MessagesOf(id).Count);
    }

    [Fact]
    public void Compose_uses_customer_records()
    {
        var service = Get<IMessageService>();
        var id = AddCustomer("Boş", "05321112237", true);
        Assert.Contains("{Tutar}", Ok(service.Compose(id, MessageTemplateType.DebtReminder)));
        var owner = Db(uow => uow.Query<RegisteredAnimal>().Where(a => a.OwnerCustomerId != null && a.ExitedOn == null).Select(a => a.OwnerCustomerId!.Value).First());
        Assert.DoesNotContain("{HayvanAdi}", Ok(service.Compose(owner, MessageTemplateType.TestResultReady)));
    }

    private static string Ok(VetNexus.Business.Common.Result<MessageDraft> result)
    {
        Assert.True(result.IsSuccess, result.Message);
        return result.Value.Text;
    }

    [Fact]
    public void Template_rejects_foreign_variables()
    {
        var service = Get<IMessageService>();
        var row = service.Templates().First(t => t.Type == MessageTemplateType.DebtReminder);
        Fails(service.SaveTemplate(row.Id, "Sayın {MusteriAdi}, {Saat}", row.RowVersion), "{Saat}");
        Ok(service.SaveTemplate(row.Id, row.Text + " ", row.RowVersion));
        LoginAs(Role.Administrator);
    }

    [Fact]
    public void Discharge_notice_needs_approval()
    {
        var service = Get<IMessageService>();
        var stay = Db(uow =>
        {
            var animal = uow.Query<RegisteredAnimal>().First(a => a.OwnerCustomerId != null);
            var added = new Hospitalization { AnimalId = animal.Id, VeterinarianId = uow.Query<Veterinarian>().First().Id, CageNo = "M-1", AdmittedAt = DateTime.Now.AddDays(-3), DischargedAt = DateTime.Now };
            uow.Add(added);
            uow.Add(new DischargeInstruction { HospitalizationId = added.Id, AnimalId = animal.Id, CustomerId = animal.OwnerCustomerId!.Value, Text = "Dinlendirin." });
            uow.SaveChanges();
            return added.Id;
        });
        Fails(service.SendDischargeNotice(stay), "Onaylanmamış");
        var customer = Db(uow =>
        {
            var instruction = uow.Query<DischargeInstruction>().First(i => i.HospitalizationId == stay);
            instruction.Status = DischargeInstructionStatus.Approved;
            uow.SaveChanges();
            return instruction.CustomerId;
        });
        Ok(service.SendDischargeNotice(stay));
        Assert.Contains(MessagesOf(customer), m => m.TemplateType == MessageTemplateType.DischargeInstruction && !m.Text.Contains('{'));
    }
}
