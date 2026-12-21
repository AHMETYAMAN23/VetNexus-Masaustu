using System.ComponentModel;

namespace VetNexus.UI.Common;

/// <summary>Salt okunur, tam satır seçimli, başlığa tıklayınca sıralanan liste.</summary>
public class DataGrid : DataGridView
{
    private IReadOnlyList<object> _rows = [];
    private DataGridViewColumn? _sortColumn;
    private bool _descending;

    public DataGrid()
    {
        Dock = DockStyle.Fill;
        ReadOnly = true;
        AutoGenerateColumns = false;
        AllowUserToAddRows = AllowUserToDeleteRows = AllowUserToResizeRows = false;
        MultiSelect = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        RowHeadersVisible = false;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        BackgroundColor = Theme.Surface;
        BorderStyle = BorderStyle.None;
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        GridColor = Theme.Line;
        EnableHeadersVisualStyles = false;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        ColumnHeadersHeight = 36;
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Highlight, ForeColor = Theme.Text, SelectionBackColor = Theme.Highlight, SelectionForeColor = Theme.Text,
            Font = Theme.BoldFont, WrapMode = DataGridViewTriState.False
        };
        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface, ForeColor = Theme.Text, SelectionBackColor = Theme.Selection, SelectionForeColor = Theme.Text, Font = Theme.Font
        };
        RowTemplate.Height = 32;
        DoubleBuffered = true;
    }

    /// <summary>Satırın zemin rengi; null dönerse varsayılan.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, Color?>? RowColor { get; set; }

    /// <param name="property">Satır nesnesinin özelliği.</param>
    /// <param name="weight">Genişlik payı.</param>
    public DataGrid Column(string header, string property, float weight = 100, string? format = null, bool right = false)
    {
        var column = new DataGridViewTextBoxColumn
        {
            HeaderText = header, DataPropertyName = property, Name = property, FillWeight = weight, MinimumWidth = 50,
            SortMode = DataGridViewColumnSortMode.Programmatic
        };
        if (format is not null) column.DefaultCellStyle.Format = format;
        if (right || format is "N2" or "N0") column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        if (column.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight)
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        Columns.Add(column);
        return this;
    }

    public DataGrid Date(string header, string property, float weight = 70) => Column(header, property, weight, "dd.MM.yyyy");
    public DataGrid Time(string header, string property, float weight = 95) => Column(header, property, weight, "dd.MM.yyyy HH:mm");
    public DataGrid Money(string header, string property, float weight = 75) => Column(header, property, weight, "N2");

    public void SetRows<T>(IEnumerable<T> rows) where T : class
    {
        var selected = CurrentRow?.Index ?? 0;
        _rows = rows.ToList<object>();
        Bind();
        if (Rows.Count > 0 && Columns.Count > 0) CurrentCell = Rows[Math.Clamp(selected, 0, Rows.Count - 1)].Cells[0];
    }

    public T? Selected<T>() where T : class => CurrentRow?.DataBoundItem as T;

    private void Bind()
    {
        IEnumerable<object> ordered = _rows;
        if (_sortColumn is { } column && _rows.Count > 0 && _rows[0].GetType().GetProperty(column.DataPropertyName) is { } property)
        {
            var comparer = Comparer<object?>.Create(Compare);
            ordered = _descending
                ? _rows.OrderByDescending(r => property.GetValue(r), comparer)
                : _rows.OrderBy(r => property.GetValue(r), comparer);
        }

        DataSource = ordered.ToList();
    }

    private static int Compare(object? a, object? b) => (a, b) switch
    {
        (null, null) => 0,
        (null, _) => -1,
        (_, null) => 1,
        (string x, string y) => string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase),
        (IComparable x, _) => x.CompareTo(b),
        _ => string.Compare(a.ToString(), b.ToString(), StringComparison.CurrentCulture)
    };

    protected override void OnColumnHeaderMouseClick(DataGridViewCellMouseEventArgs e)
    {
        base.OnColumnHeaderMouseClick(e);
        var column = Columns[e.ColumnIndex];
        _descending = _sortColumn == column && !_descending;
        _sortColumn = column;
        Bind();
        foreach (DataGridViewColumn c in Columns)
            c.HeaderCell.SortGlyphDirection = c != column ? SortOrder.None : _descending ? SortOrder.Descending : SortOrder.Ascending;
    }

    protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex >= 0 && Rows[e.RowIndex].DataBoundItem is { } item)
        {
            e.Value = e.Value switch
            {
                Enum value => value.Text(),
                bool flag => flag ? "Evet" : "Hayır",
                _ => e.Value
            };
            if (RowColor?.Invoke(item) is { } color && e.CellStyle is { } style) style.BackColor = color;
        }

        base.OnCellFormatting(e);
    }
}
