using System.Linq.Expressions;

namespace VetNexus.Business.Settings;

/// <param name="IsTime">Değer gece yarısından beri dakikadır ve saat olarak gösterilir.</param>
public sealed record SettingField(string Key, string Label, decimal Value, decimal Min, decimal Max, int Decimals, bool IsTime)
{
    public string ValueText => Text(Value);
    public string RangeText => $"{Text(Min)} – {Text(Max)}";

    private string Text(decimal value) => IsTime ? TimeOnly.MinValue.AddMinutes((double)value).ToString("HH:mm") : value.ToAmount();
}

/// <summary>Birlikte kaydedilen ayarlar, örneğin saha planı süreleri.</summary>
public sealed record SettingsForm(string Group, string Note, IReadOnlyList<SettingField> Fields, byte[]? RowVersion);

/// <summary>Sayısal ayar grubu: alanların sınırları ve kuralları tek yerde tanımlanır; ekran ve doğrulama buradan üretilir.</summary>
internal abstract class SettingGroup(string title, string note)
{
    public string Title => title;
    protected string Note => note;

    public abstract SettingsForm Load(IUnitOfWork uow);

    /// <summary>Değerleri denetleyip kayda yazar; hata varsa hiçbir şey kaydedilmez.</summary>
    public abstract Result Save(IUnitOfWork uow, IReadOnlyDictionary<string, decimal> values, byte[]? rowVersion);
}

/// <param name="title">Grubun adı.</param>
/// <param name="note">Ayarların nerede kullanıldığı.</param>
/// <param name="filter">Tabloda birden çok satır varsa bu grubun satırı; tek satırlık ayarlarda boş.</param>
internal sealed class SettingGroup<T>(string title, string note, Expression<Func<T, bool>>? filter = null) : SettingGroup(title, note) where T : BaseEntity, new()
{
    private sealed record Definition(string Key, string Label, decimal Min, decimal Max, int Decimals, bool IsTime, Func<T, decimal> Get, Action<T, decimal> Set);

    private readonly List<Definition> _fields = [];
    private readonly List<(Func<T, bool> IsValid, string Field, string Message)> _rules = [];

    public SettingGroup<T> Number(string key, string label, decimal min, decimal max, Func<T, decimal> get, Action<T, decimal> set, int decimals = 0)
    {
        _fields.Add(new Definition(key, label, min, max, decimals, false, get, set));
        return this;
    }

    public SettingGroup<T> Time(string key, string label, Func<T, TimeOnly> get, Action<T, TimeOnly> set)
    {
        _fields.Add(new Definition(key, label, 0, 24 * 60 - 1, 0, true, e => (decimal)get(e).ToTimeSpan().TotalMinutes, (e, v) => set(e, TimeOnly.MinValue.AddMinutes((double)v))));
        return this;
    }

    /// <summary>Birden çok alanı ilgilendiren kural; hata verilen alanın yanında görünür.</summary>
    public SettingGroup<T> Rule(Func<T, bool> isValid, string field, string message)
    {
        _rules.Add((isValid, field, message));
        return this;
    }

    private T? Find(IUnitOfWork uow) => filter is null ? uow.Query<T>().FirstOrDefault() : uow.Query<T>().FirstOrDefault(filter);

    public override SettingsForm Load(IUnitOfWork uow)
    {
        var found = Find(uow);
        var entity = found ?? new T();
        return new SettingsForm(Title, Note, _fields.Select(f => new SettingField(f.Key, f.Label, f.Get(entity), f.Min, f.Max, f.Decimals, f.IsTime)).ToList(), found?.RowVersion);
    }

    public override Result Save(IUnitOfWork uow, IReadOnlyDictionary<string, decimal> values, byte[]? rowVersion)
    {
        var entity = Find(uow);
        if (entity is null)
        {
            if (filter is not null) return Result.Fail($"{Title} kaydı bulunamadı.");
            uow.Add(entity = new T());
        }
        else uow.ExpectVersion(entity, rowVersion);

        var validator = new Validator();
        foreach (var field in _fields)
        {
            var value = Math.Round(values.TryGetValue(field.Key, out var given) ? given : field.Get(entity), field.Decimals);
            validator.Range(value, field.Min, field.Max, field.Key, field.Label);
            if (value >= field.Min && value <= field.Max) field.Set(entity, value);
        }

        if (validator.IsValid)
            foreach (var (isValid, field, message) in _rules) validator.Check(isValid(entity), field, message);
        return validator.IsValid ? Result.Ok($"{Title} ayarları kaydedildi.") : validator.Fail();
    }
}
