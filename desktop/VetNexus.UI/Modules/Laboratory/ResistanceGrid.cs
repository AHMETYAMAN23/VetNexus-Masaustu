using System.Data;
using DevExpress.Utils;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using VetNexus.Business.Laboratory;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Etken satırları ile antibiyotik sütunlarının kesişiminde direnç oranını renkle gösterir.</summary>
public sealed class ResistanceGrid : GridControl
{
    public const string Legend = "Hücre: direnç oranı (izolat sayısı). Renk koyulaştıkça direnç artar; 3'ten az izolatta oran yazılmaz.";

    private const string PathogenColumn = "Etken";
    private static readonly (int Below, Color Back)[] Shades =
    [
        (10, ColorTranslator.FromHtml("#E4EBDB")), (30, ColorTranslator.FromHtml("#F6E8C6")), (50, ColorTranslator.FromHtml("#EFCB9C")), (70, ColorTranslator.FromHtml("#DE9470")),
        (101, ColorTranslator.FromHtml("#B9503C"))
    ];

    private readonly GridView _view;
    private Dictionary<(string Pathogen, string Antibiotic), ResistanceCell> _cells = [];

    public ResistanceGrid()
    {
        Dock = DockStyle.Fill;
        _view = new GridView(this);
        MainView = _view;
        ViewCollection.Add(_view);
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = _view.OptionsView.ShowIndicator = false;
        _view.OptionsView.ColumnHeaderAutoHeight = DefaultBoolean.True;
        _view.OptionsSelection.EnableAppearanceFocusedRow = _view.OptionsSelection.EnableAppearanceFocusedCell = false;
        _view.FocusRectStyle = DrawFocusRectStyle.None;
        _view.OptionsCustomization.AllowSort = _view.OptionsCustomization.AllowFilter = false;
        _view.RowHeight = 34;
        _view.Appearance.HeaderPanel.TextOptions.WordWrap = WordWrap.Wrap;
        _view.Appearance.HeaderPanel.Font = Theme.BoldFont;
        _view.Appearance.HeaderPanel.Options.UseFont = _view.Appearance.HeaderPanel.Options.UseTextOptions = true;
        _view.RowCellStyle += (_, e) =>
        {
            if (_view.GetRowCellValue(e.RowHandle, PathogenColumn) is not string pathogen || !_cells.TryGetValue((pathogen, e.Column.FieldName), out var cell) || !cell.IsReliable) return;
            e.Appearance.BackColor = Shades.First(s => cell.Percent < s.Below).Back;
            e.Appearance.ForeColor = cell.Percent >= 70 ? Color.White : Theme.Text;
        };
    }

    public void SetTable(ResistanceTable data)
    {
        _cells = data.Cells.ToDictionary(c => (c.Pathogen, c.Antibiotic));
        var table = new DataTable();
        table.Columns.Add(PathogenColumn);
        foreach (var antibiotic in data.Antibiotics) table.Columns.Add(antibiotic);
        foreach (var pathogen in data.Pathogens)
            table.Rows.Add([pathogen.Pathogen, .. data.Antibiotics.Select(a => _cells.TryGetValue((pathogen.Pathogen, a), out var c) ? c.IsReliable ? $"%{c.Percent} ({c.Total})" : $"({c.Total})" : "")]);

        _view.Columns.Clear();
        DataSource = table;
        _view.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn column in _view.Columns)
        {
            column.Caption = column.FieldName;
            column.Width = column.FieldName == PathogenColumn ? 170 : 100;
            if (column.FieldName == PathogenColumn) continue;
            column.AppearanceCell.TextOptions.HAlignment = column.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Center;
            column.AppearanceCell.Options.UseTextOptions = true;
        }
    }
}
