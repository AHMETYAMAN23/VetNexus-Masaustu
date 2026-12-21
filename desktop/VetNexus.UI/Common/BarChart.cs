using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace VetNexus.UI.Common;

/// <summary>Tek renkli yatay çubuklar; değer çubuğun ucunda yazar.</summary>
public sealed class BarChart : ChartControl
{
    private readonly Series _series = new("Değer", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative, LabelsVisibility = DefaultBoolean.True };

    /// <param name="valueFormat">Değer etiketi, ör. "{V:N0} TL".</param>
    public BarChart(string valueFormat)
    {
        Dock = DockStyle.Fill;
        BorderOptions.Visibility = DefaultBoolean.False;
        Legend.Visibility = DefaultBoolean.False;
        BackColor = Theme.Background;
        Series.Add(_series);
        _series.Label.TextPattern = valueFormat;
        _series.Label.TextColor = Theme.Text;
        _series.Label.BackColor = Color.Transparent;
        _series.Label.Border.Visibility = DefaultBoolean.False;
        _series.CrosshairLabelPattern = "{A}: " + valueFormat;
        ((SideBySideBarSeriesLabel)_series.Label).Position = BarSeriesLabelPosition.Top;
        var view = (SideBySideBarSeriesView)_series.View;
        view.Color = Theme.Primary;
        view.FillStyle.FillMode = FillMode.Solid;
        view.Border.Visibility = DefaultBoolean.False;
        view.BarWidth = 0.55;
        var diagram = (XYDiagram)Diagram;
        diagram.Rotated = true;
        diagram.AxisX.Reverse = true;
        diagram.AxisX.Tickmarks.Visible = diagram.AxisX.Tickmarks.MinorVisible = false;
        diagram.AxisY.Visibility = DefaultBoolean.False;
        diagram.AxisY.GridLines.Visible = false;
        diagram.DefaultPane.BorderVisible = false;
        diagram.DefaultPane.BackColor = Theme.Background;
        EmptyChartText.Text = "Gösterilecek kayıt yok.";
    }

    public void SetBars(IEnumerable<(string Label, decimal Value)> bars)
    {
        _series.Points.BeginUpdate();
        _series.Points.Clear();
        foreach (var (label, value) in bars) _series.Points.Add(new SeriesPoint(label, (double)value));
        _series.Points.EndUpdate();
    }
}
