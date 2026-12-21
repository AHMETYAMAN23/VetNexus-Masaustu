using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace VetNexus.UI.Common;

/// <summary>
/// Seçilen değeri tipli veren, yazarak aranabilen açılır liste. Boş seçenek eklenirse değer <c>default</c> döner.
/// </summary>
public class Choice<T> : LookUpEdit
{
    private sealed record Item(T? Value, string Text);

    private List<Item> _items = [];

    public Choice()
    {
        Properties.DisplayMember = nameof(Item.Text);
        Properties.KeyMember = nameof(Item.Text);
        Properties.Columns.Add(new LookUpColumnInfo(nameof(Item.Text)));
        Properties.ShowHeader = Properties.ShowFooter = false;
        Properties.NullText = "";
        Properties.SearchMode = SearchMode.AutoSearch;
        Properties.PopupFilterMode = PopupFilterMode.Contains;
        Properties.UseDropDownRowsAsMaxCount = true;
        Properties.DropDownRows = 14;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public T? Value
    {
        // Liste satırı kendisi değer olarak tutulur; böylece "Tümü" gibi boş değerli satır da seçili görünebilir.
        get => EditValue is Item item ? item.Value : default;
        set
        {
            if (_items.Find(i => EqualityComparer<T?>.Default.Equals(i.Value, value)) is { } item) EditValue = item;
        }
    }

    public Choice<T> Fill(IEnumerable<(T? Value, string Text)> items, string? emptyText = null)
    {
        var previous = Value;
        _items = items.Select(i => new Item(i.Value, i.Text)).ToList();
        if (emptyText is not null) _items.Insert(0, new Item(default, emptyText));
        Properties.DataSource = _items;
        EditValue = _items.Find(i => EqualityComparer<T?>.Default.Equals(i.Value, previous)) ?? _items.FirstOrDefault();
        return this;
    }
}

public static class Choices
{
    /// <summary>Enum'un bütün değerleri Türkçe adlarıyla.</summary>
    public static Choice<T?> OfEnum<T>(string? emptyText = null, params T[] only) where T : struct, Enum =>
        new Choice<T?>().Fill((only.Length > 0 ? only : Enum.GetValues<T>()).Select(v => ((T?)v, v.Text())), emptyText);

    public static Choice<Guid?> OfLookup(IEnumerable<LookupItem> items, string? emptyText = null) =>
        new Choice<Guid?>().Fill(items.Select(i => ((Guid?)i.Id, i.Text)), emptyText);

    public static void Refill(this Choice<Guid?> choice, IEnumerable<LookupItem> items, string? emptyText = null) =>
        choice.Fill(items.Select(i => ((Guid?)i.Id, i.Text)), emptyText);
}

/// <summary>Tarih kutusu; <c>optional</c> ise boş bırakılabilir.</summary>
public class DateInput : DateEdit
{
    public DateInput(DateOnly? value = null, bool optional = false)
    {
        Properties.DisplayFormat.FormatType = Properties.EditFormat.FormatType = FormatType.DateTime;
        Properties.DisplayFormat.FormatString = Properties.EditFormat.FormatString = Properties.MaskSettings.MaskExpression = "dd.MM.yyyy";
        Properties.AllowNullInput = optional ? DefaultBoolean.True : DefaultBoolean.False;
        Properties.ShowClear = optional;
        Width = 150;
        Date = value ?? (optional ? null : DateOnly.FromDateTime(System.DateTime.Today));
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly? Date
    {
        get => EditValue is DateTime value ? DateOnly.FromDateTime(value) : null;
        set => EditValue = value?.ToDateTime(TimeOnly.MinValue);
    }

    /// <summary>Boş bırakılamayan kutunun değeri.</summary>
    public DateOnly Required => Date ?? DateOnly.FromDateTime(System.DateTime.Today);
}

/// <summary>Tarih ve saat kutusu.</summary>
public class DateTimeInput : DateEdit
{
    public DateTimeInput(DateTime value)
    {
        Properties.CalendarTimeEditing = DefaultBoolean.True;
        Properties.DisplayFormat.FormatType = Properties.EditFormat.FormatType = FormatType.DateTime;
        Properties.DisplayFormat.FormatString = Properties.EditFormat.FormatString = Properties.MaskSettings.MaskExpression = "dd.MM.yyyy HH:mm";
        Properties.AllowNullInput = DefaultBoolean.False;
        Width = 180;
        Value = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Value
    {
        get => base.DateTime;
        set => base.DateTime = value;
    }
}

/// <summary>Saat ve dakika.</summary>
public class TimeInput : TimeEdit
{
    public TimeInput(TimeOnly value)
    {
        Properties.MaskSettings.MaskExpression = "HH:mm";
        Properties.UseMaskAsDisplayFormat = true;
        Width = 90;
        Value = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeOnly Value
    {
        get => TimeOnly.FromDateTime(Time);
        set => Time = DateTime.Today + value.ToTimeSpan();
    }
}

/// <summary>Sayı kutusu.</summary>
public class NumberInput : SpinEdit
{
    public NumberInput(decimal value, decimal min, decimal max, int decimals = 0)
    {
        Properties.MinValue = min;
        Properties.MaxValue = max;
        Properties.IsFloatValue = decimals > 0;
        Properties.MaskSettings.MaskExpression = (max >= 10000 ? "N" : "F") + decimals;
        Properties.UseMaskAsDisplayFormat = true;
        Properties.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        Width = 140;
        Value = Math.Clamp(value, min, max);
    }

    public int Integer => (int)Value;
}

/// <summary>Boş bırakılabilen sayı kutusu.</summary>
public class OptionalNumberInput : SpinEdit
{
    public OptionalNumberInput(decimal? value = null)
    {
        Properties.AllowNullInput = DefaultBoolean.True;
        Properties.DisplayFormat.FormatType = FormatType.Numeric;
        Properties.DisplayFormat.FormatString = "0.####";
        Properties.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        Width = 140;
        Number = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? Number
    {
        get => EditValue is null or DBNull or "" ? null : Convert.ToDecimal(EditValue, Formatting.Turkish);
        set => EditValue = value;
    }

    public int? Integer => (int?)Number;
}

/// <summary>Bayraklı enum ya da küçük listeler için işaretli kutu listesi.</summary>
public class CheckList<T> : CheckedListBoxControl where T : notnull
{
    public CheckList(IEnumerable<(T Value, string Text)> items, Func<T, bool> isChecked)
    {
        CheckOnClick = true;
        foreach (var (value, text) in items) Items.Add(value, text, isChecked(value) ? CheckState.Checked : CheckState.Unchecked, true);
    }

    public List<T> CheckedValues => Items.Cast<CheckedListBoxItem>().Where(i => i.CheckState == CheckState.Checked).Select(i => (T)i.Value).ToList();
}
