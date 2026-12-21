using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace VetNexus.UI.Common;

/// <summary>Salt okunur, tam satır seçimli liste (DevExpress <see cref="GridControl"/>).</summary>
public class DataGrid : GridControl
{
    private const int HeaderPadding = 42;
    private readonly GridView _view;
    private readonly RepositoryItemTextEdit _textCell = new() { AllowHtmlDraw = DefaultBoolean.False };

    public DataGrid()
    {
        Dock = DockStyle.Fill;
        _view = new GridView(this);
        MainView = _view;
        ViewCollection.Add(_view);

        _view.OptionsBehavior.Editable = false;
        _view.OptionsBehavior.AutoPopulateColumns = false;
        _view.OptionsNavigation.UseTabKey = false;
        _view.OptionsSelection.EnableAppearanceFocusedCell = false;
        _view.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ShowIndicator = false;
        _view.OptionsView.ColumnAutoWidth = true;
        _view.OptionsView.EnableAppearanceEvenRow = true;
        _view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        _view.OptionsMenu.EnableFooterMenu = false;
        _view.RowHeight = 30;
        _view.OptionsView.ColumnHeaderAutoHeight = DefaultBoolean.True;
        _view.Appearance.HeaderPanel.TextOptions.WordWrap = WordWrap.Wrap;
        _view.Appearance.HeaderPanel.Options.UseTextOptions = true;
        RepositoryItems.Add(_textCell);
        _view.Appearance.HeaderPanel.Font = Theme.BoldFont;
        _view.Appearance.HeaderPanel.Options.UseFont = true;

        _view.CustomColumnDisplayText += (_, e) => e.DisplayText = e.Value switch
        {
            string { Length: 7 } code when code[0] == '#' => "",
            Enum value => value.Text(),
            bool flag => flag ? "Evet" : "Hayır",
            _ => e.DisplayText
        };
        // Enum değeri sayı sayılıp sağa yaslanmasın.
        _view.RowCellDefaultAlignment += (_, e) => e.HorzAlignment = e.Column.AppearanceHeader.TextOptions.HAlignment;
        _view.OptionsView.HeaderFilterButtonShowMode = DevExpress.XtraEditors.Controls.FilterButtonShowMode.SmartTag;
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _view.GetRow(e.RowHandle) is not { } row || RowColor?.Invoke(row) is not { } color) return;
            e.Appearance.BackColor = color;
            e.Appearance.ForeColor = Theme.Text;
            e.HighPriority = true;
        };
        _view.DoubleClick += (_, e) =>
        {
            if (e is DXMouseEventArgs mouse && _view.CalcHitInfo(mouse.Location).InRow) RowActivated?.Invoke(this, EventArgs.Empty);
        };
        _view.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || _view.FocusedRowHandle < 0) return;
            e.Handled = true;
            RowActivated?.Invoke(this, EventArgs.Empty);
        };
        _view.FocusedRowObjectChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Satıra çift tıklandı ya da satırdayken Enter'a basıldı.</summary>
    public event EventHandler? RowActivated;

    /// <summary>Seçili satır değişti.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Onay kutulu listede seçim değişti.</summary>
    public event EventHandler? CheckedChanged;

    /// <summary>Satırın zemin rengi; null dönerse varsayılan.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, Color?>? RowColor { get; set; }

    public int RowCount => _view.DataRowCount;

    /// <param name="header">Sütun başlığı.</param>
    /// <param name="property">Satır nesnesinin özelliği.</param>
    /// <param name="weight">Genişlik payı.</param>
    /// <param name="format">.NET biçim dizesi.</param>
    /// <param name="right">Sağa yaslı mı.</param>
    public DataGrid Column(string header, string property, int weight = 100, string? format = null, bool right = false)
    {
        var column = new GridColumn { Caption = header, FieldName = property, Width = weight, Visible = true, VisibleIndex = _view.Columns.Count, ColumnEdit = _textCell };
        if (format is not null)
        {
            column.DisplayFormat.FormatType = format[0] is 'd' or 'H' ? FormatType.DateTime : FormatType.Numeric;
            column.DisplayFormat.FormatString = format;
        }

        column.AppearanceHeader.TextOptions.HAlignment = right || format is "N2" or "N0" ? HorzAlignment.Far : HorzAlignment.Near;
        // Başlığın en uzun sözcüğü her zaman okunur; başlık gerekirse alt satıra iner.
        column.MinWidth = header.Split(' ').Max(word => TextRenderer.MeasureText(word, Theme.BoldFont).Width) + HeaderPadding;
        _view.Columns.Add(column);
        return this;
    }

    public DataGrid Date(string header, string property, int weight = 70) => Column(header, property, weight, "dd.MM.yyyy").AtLeast(property, 92);
    public DataGrid Time(string header, string property, int weight = 95) => Column(header, property, weight, "dd.MM.yyyy HH:mm").AtLeast(property, 132);

    /// <summary>Sütun, pencere daralsa da bu genişliğin altına inmez; tarih ve küpe numarası yarım görünmesin diye.</summary>
    public DataGrid AtLeast(string property, int width)
    {
        var column = _view.Columns[property];
        column.MinWidth = Math.Max(column.MinWidth, width);
        return this;
    }

    /// <summary>Uzun metin alt satıra iner; satır yüksekliği metne göre büyür.</summary>
    public DataGrid Wrap(string property)
    {
        var memo = new RepositoryItemMemoEdit { AllowHtmlDraw = DefaultBoolean.False, WordWrap = true };
        RepositoryItems.Add(memo);
        _view.Columns[property].ColumnEdit = memo;
        _view.OptionsView.RowAutoHeight = true;
        return this;
    }

    public DataGrid Money(string header, string property, int weight = 75) => Column(header, property, weight, "N2");

    /// <summary>Hücreye yazılabilen sayı sütunu. Girilenler <see cref="EditedRows{T}"/> ile okunur.</summary>
    /// <param name="header">Sütun başlığı.</param>
    /// <param name="property">Satır nesnesinin yazılabilir özelliği.</param>
    /// <param name="weight">Genişlik payı.</param>
    /// <param name="max">En büyük değer.</param>
    /// <param name="decimals">Ondalık basamak.</param>
    /// <param name="min">En küçük değer.</param>
    public DataGrid Editable(string header, string property, int weight, decimal max, int decimals = 0, decimal min = 0)
    {
        Column(header, property, weight, right: true);
        var editor = new RepositoryItemSpinEdit { MinValue = min, MaxValue = max, AllowNullInput = DefaultBoolean.True, IsFloatValue = decimals > 0 };
        editor.MaskSettings.MaskExpression = "F" + decimals;
        editor.UseMaskAsDisplayFormat = true;
        RepositoryItems.Add(editor);
        _view.OptionsBehavior.Editable = true;
        _view.OptionsBehavior.EditorShowMode = EditorShowMode.MouseDown;
        foreach (GridColumn column in _view.Columns) column.OptionsColumn.AllowEdit = column.FieldName == property;
        _view.Columns[property].ColumnEdit = editor;
        _view.Columns[property].AppearanceCell.BackColor = Theme.Surface;
        return this;
    }

    /// <summary>Yazılmakta olan hücreyi de alarak bütün satırları döner.</summary>
    public List<T> EditedRows<T>() where T : class
    {
        _view.CloseEditor();
        _view.UpdateCurrentRow();
        return ((IEnumerable<T>)DataSource).ToList();
    }

    /// <summary>"#RRGGBB" metnini yazmak yerine hücreyi o renge boyayan sütun.</summary>
    public DataGrid Swatch(string header, string property, int weight = 30)
    {
        Column(header, property, weight);
        var column = _view.Columns[property];
        column.OptionsColumn.AllowSort = DefaultBoolean.False;
        _view.CustomDrawCell += (_, e) =>
        {
            if (e.Column != column || e.CellValue is not string { Length: 7 } code) return;
            e.DefaultDraw();
            var size = Math.Min(e.Bounds.Width, e.Bounds.Height) - 12;
            using var brush = new SolidBrush(ColorTranslator.FromHtml(code));
            e.Cache.FillRectangle(brush, new Rectangle(e.Bounds.X + (e.Bounds.Width - size) / 2, e.Bounds.Y + 6, size, size));
            e.Handled = true;
        };
        return this;
    }

    /// <summary>Başına onay kutusu sütunu ekler; böylece birden çok satır seçilebilir.</summary>
    public DataGrid EnableChecks()
    {
        _view.OptionsSelection.MultiSelect = true;
        _view.OptionsSelection.MultiSelectMode = GridMultiSelectMode.CheckBoxRowSelect;
        _view.OptionsSelection.ShowCheckBoxSelectorInColumnHeader = DefaultBoolean.True;
        _view.OptionsSelection.CheckBoxSelectorColumnWidth = 44;
        _view.SelectionChanged += (_, _) => CheckedChanged?.Invoke(this, EventArgs.Empty);
        return this;
    }

    public List<T> Checked<T>() where T : class => _view.GetSelectedRows().Select(_view.GetRow).OfType<T>().ToList();

    public void SetChecked<T>(Func<T, bool> isChecked) where T : class
    {
        _view.BeginSelection();
        _view.ClearSelection();
        for (var handle = 0; handle < _view.DataRowCount; handle++)
            if (_view.GetRow(handle) is T row && isChecked(row)) _view.SelectRow(handle);
        _view.EndSelection();
    }

    /// <summary>Alt toplam satırında sütunun toplamını gösterir.</summary>
    public DataGrid Total(string property, string format = "{0:N2}")
    {
        _view.OptionsView.ShowFooter = true;
        _view.Columns[property].Summary.Add(DevExpress.Data.SummaryItemType.Sum, property, format);
        return this;
    }

    public void SetRows<T>(IEnumerable<T> rows) where T : class
    {
        var focused = _view.FocusedRowHandle;
        DataSource = new BindingList<T>(rows.ToList());
        if (_view.DataRowCount > 0) _view.FocusedRowHandle = Math.Clamp(focused, 0, _view.DataRowCount - 1);
    }

    public T? Selected<T>() where T : class => _view.FocusedRowHandle < 0 ? null : _view.GetFocusedRow() as T;

    /// <summary>Görünen satır ve sütunları Excel dosyasına yazar.</summary>
    public void ExportExcel(string path) => _view.ExportToXlsx(path);
}
