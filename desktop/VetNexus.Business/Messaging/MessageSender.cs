namespace VetNexus.Business.Messaging;

/// <summary>Mesaj sağlayıcısı. Gerçek bir SMS ya da WhatsApp servisi bu arayüzü uygulayarak eklenir.</summary>
public interface IMessageSender
{
    /// <summary>Mesajı iletir; olmadıysa nedeniyle döner.</summary>
    Result Send(MessageChannel channel, string recipient, string text);
}

/// <summary>Gerçek gönderim yapmaz: Türk cep telefonu numarasını kabul eder, diğerlerinde hata döner.</summary>
internal sealed class SimulatedMessageSender : IMessageSender
{
    public Result Send(MessageChannel channel, string recipient, string text)
    {
        var digits = new string(recipient.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("90", StringComparison.Ordinal)) digits = digits[2..];
        return digits.TrimStart('0') is { Length: 10 } number && number[0] == '5' ? Result.Ok() : Result.Fail("Geçersiz cep telefonu numarası.");
    }
}
