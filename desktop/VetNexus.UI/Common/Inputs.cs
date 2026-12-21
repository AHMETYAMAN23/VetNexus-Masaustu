using System.ComponentModel;
using System.Globalization;

namespace VetNexus.UI.Common;

/// <summary>Seçilen değeri tipli veren açılır liste. Boş seçenek eklenirse değer <c>default</c> döner.</summary>
public class Choice<T> : ComboBox
{
    private sealed record Item(T? Value, string Text)
    {
        public override string ToString() => Text;
    }

    public Choice()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.System;
        MaxDropDownItems = 16;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public T? Value
    {
        get => SelectedItem is Item item ? item.Value : default;
        set
        {
            for (var i = 0; i < Items.Count; i++)
            {
                if (!EqualityComparer<T?>.Default.Equals(((Item)Items[i]!).Value, value)) continue;
                SelectedIndex = i;
                return;
            }

            if (Items.Count == 0) SelectedIndex = -1;
        }
    }

    public Choice<T> Fill(IEnumerable<(T? Value, string Text)> items, string? emptyText = null)
    {
        var previous = Value;
        BeginUpdate();
        Items.Clear();
        if (emptyText is not null) Items.Add(new Item(default, emptyText));
        foreach (var (value, text) in items) Items.Add(new Item(value, text));
        EndUpdate();
        if (Items.Count > 0) SelectedIndex = 0;
        Value = previous;

        // Uzun listede yazarak arama
        if (Items.Count > 25)
        {
            DropDownStyle = ComboBoxStyle.DropDown;
            AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            AutoCompleteSource = AutoCompleteSource.ListItems;
        }

        return this;
    }

    protected override void OnValidating(CancelEventArgs e)
    {
        // Yazılan metin listede yoksa seçim belirsiz kalmasın.
        if (DropDownStyle == ComboBoxStyle.DropDown && SelectedItem is null && Items.Count > 0)
        {
            var index = FindString(Text);
            SelectedIndex = index < 0 ? 0 : index;
        }

        base.OnValidating(e);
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

/// <summary>Tarih kutusu; <c>optional</c> ise işareti kaldırılarak boş bırakılabilir.</summary>
public class DateInput : DateTimePicker
{
    public DateInput(DateOnly? value = null, bool optional = false)
    {
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "dd.MM.yyyy";
        ShowCheckBox = optional;
        Width = 150;
        Date = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly? Date
    {
        get => ShowCheckBox && !Checked ? null : DateOnly.FromDateTime(Value);
        set
        {
            if (value is { } date) Value = date.ToDateTime(TimeOnly.MinValue);
            if (ShowCheckBox) Checked = value is not null;
        }
    }

    public DateOnly Required => DateOnly.FromDateTime(Value);
}

/// <summary>Tarih ve saat kutusu.</summary>
public class DateTimeInput : DateTimePicker
{
    public DateTimeInput(DateTime value)
    {
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "dd.MM.yyyy HH:mm";
        Width = 180;
        Value = value;
    }
}

/// <summary>Sayı kutusu.</summary>
public class NumberInput : NumericUpDown
{
    public NumberInput(decimal value, decimal min, decimal max, int decimals = 0)
    {
        Minimum = min;
        Maximum = max;
        DecimalPlaces = decimals;
        ThousandsSeparator = max >= 10000;
        Value = Math.Clamp(value, min, max);
        Width = 140;
        TextAlign = HorizontalAlignment.Right;
    }

    public int Integer => (int)Value;
}

/// <summary>Boş bırakılabilen sayı kutusu.</summary>
public class OptionalNumberInput : TextBox
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public OptionalNumberInput(decimal? value = null)
    {
        Width = 140;
        TextAlign = HorizontalAlignment.Right;
        Number = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? Number
    {
        get => decimal.TryParse(Text.Trim().Replace('.', ','), NumberStyles.Number, Turkish, out var number) ? number : null;
        set => Text = value?.ToString("0.####", Turkish) ?? "";
    }

    public int? Integer => (int?)Number;

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar is not (',' or '.' or '-')) e.Handled = true;
        base.OnKeyPress(e);
    }
}

/// <summary>Bayraklı enum ya da küçük listeler için işaretli kutu listesi.</summary>
public class CheckList<T> : CheckedListBox where T : notnull
{
    private readonly List<T> _values = [];

    public CheckList(IEnumerable<(T Value, string Text)> items, Func<T, bool> isChecked)
    {
        CheckOnClick = true;
        BorderStyle = BorderStyle.FixedSingle;
        IntegralHeight = false;
        foreach (var (value, text) in items)
        {
            _values.Add(value);
            Items.Add(text, isChecked(value));
        }
    }

    public List<T> CheckedValues => CheckedIndices.Cast<int>().Select(i => _values[i]).ToList();
}
