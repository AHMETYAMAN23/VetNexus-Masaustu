namespace VetNexus.Business.Common;

/// <summary>Bir iş işleminin sonucu. İş hataları exception yerine bu tiple döner.</summary>
public class Result
{
    private static readonly IReadOnlyDictionary<string, string> NoErrors = new Dictionary<string, string>();

    protected Result(bool isSuccess, string message, IReadOnlyDictionary<string, string>? fieldErrors)
    {
        IsSuccess = isSuccess;
        Message = message;
        FieldErrors = fieldErrors ?? NoErrors;
    }

    public bool IsSuccess { get; }
    public string Message { get; }

    /// <summary>Alan adı → hata mesajı. Dialoglar ilgili kontrolün yanında gösterir.</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; }

    public static Result Ok(string message = "") => new(true, message, null);
    public static Result Fail(string message) => new(false, message, null);
    public static Result Invalid(IReadOnlyDictionary<string, string> errors) =>
        new(false, string.Join(Environment.NewLine, errors.Values.Distinct()), errors);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(bool ok, string message, T? value, IReadOnlyDictionary<string, string>? errors)
        : base(ok, message, errors) => _value = value;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Başarısız sonucun değeri okunamaz: " + Message);

    public static Result<T> Ok(T value, string message = "") => new(true, message, value, null);
    public static new Result<T> Fail(string message) => new(false, message, default, null);
    public static new Result<T> Invalid(IReadOnlyDictionary<string, string> errors) =>
        new(false, string.Join(Environment.NewLine, errors.Values.Distinct()), default, errors);

    public static implicit operator Result<T>(T value) => Ok(value);
}
