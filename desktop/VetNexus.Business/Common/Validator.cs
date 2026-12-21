using System.Text.RegularExpressions;

namespace VetNexus.Business.Common;

/// <summary>Alan bazlı doğrulama hatalarını toplar. Her alanın yalnız ilk hatası tutulur.</summary>
public sealed partial class Validator
{
    private readonly Dictionary<string, string> _errors = [];

    public bool IsValid => _errors.Count == 0;

    public Validator Check(bool condition, string field, string message)
    {
        if (!condition) _errors.TryAdd(field, message);
        return this;
    }

    public Validator Required(string? value, string field, string label, int maxLength = int.MaxValue) =>
        Check(!string.IsNullOrWhiteSpace(value), field, $"{label} zorunludur.").MaxLength(value, field, label, maxLength);

    public Validator Required(Guid? value, string field, string label) =>
        Check(value is { } id && id != Guid.Empty, field, $"{label} seçilmelidir.");

    public Validator MaxLength(string? value, string field, string label, int maxLength) =>
        Check((value?.Trim().Length ?? 0) <= maxLength, field, $"{label} en fazla {maxLength} karakter olabilir.");

    public Validator Range(decimal value, decimal min, decimal max, string field, string label) =>
        Check(value >= min && value <= max, field, $"{label} {min:0.##} ile {max:0.##} arasında olmalıdır.");

    /// <summary>0 ile başlayan 11 haneli telefon.</summary>
    public Validator Phone(string? value, string field, bool required = true) =>
        !required && string.IsNullOrWhiteSpace(value) ? this
            : Check(PhonePattern().IsMatch(value ?? ""), field, "Telefon 0 ile başlayan 11 haneli olmalıdır.");

    public Validator Email(string? value, string field) =>
        Check(string.IsNullOrWhiteSpace(value) || EmailPattern().IsMatch(value.Trim()), field, "Geçerli bir e-posta adresi girin.");

    public Result ToResult() => IsValid ? Result.Ok() : Result.Invalid(_errors);
    public Result<T> Fail<T>() => Result<T>.Invalid(_errors);
    public Result Fail() => Result.Invalid(_errors);

    [GeneratedRegex(@"^0\d{10}$")] private static partial Regex PhonePattern();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")] private static partial Regex EmailPattern();
}
