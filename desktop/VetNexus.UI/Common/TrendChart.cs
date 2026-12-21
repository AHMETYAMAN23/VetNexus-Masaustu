using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace VetNexus.UI.Common;

/// <summary>Günlere göre tek çizgi: süt verimi ve gösterge paneli kullanır.</summary>
public sealed class TrendChart : ChartControl
{
    private readonly ChartTitle _title = new() { Font = Theme.SectionFont, TextColor = Theme.Primary, WordWrap = true };
    private readonly Series _series = new("Değer", ViewType.Line) { ArgumentScaleType = ScaleType.DateTime };

    /// <param name="valueFormat">Değer etiketi, ör. "{V:0.#} litre".</param>
    public TrendChart(string valueFormat)
    {
        Dock = DockStyle.Fill;
        BorderOptions.Visibility = DefaultBoolean.False;
        Legend.Visibility = DefaultBoolean.False;
        Titles.Add(_title);
        Series.Add(_series);
        _series.CrosshairLabelPattern = "{A:dd.MM.yyyy}: " + valueFormat;
        var view = (LineSeriesView)_series.View;
        view.Color = Theme.Primary;
        view.LineStyle.Thickness = 2;
        view.MarkerVisibility = DefaultBoolean.True;
        view.LineMarkerOptions.Size = 7;
        var diagram = (XYDiagram)Diagram;
        diagram.AxisX.Label.TextPattern = "{A:dd.MM}";
        diagram.AxisX.DateTimeScaleOptions.MeasureUnit = DateTimeMeasureUnit.Day;
        diagram.AxisY.GridLines.Color = Theme.Line;
        diagram.DefaultPane.BorderVisible = false;
        EmptyChartText.Text = "Gösterilecek ölçüm yok.";
    }

    public void SetPoints(string title, IEnumerable<(DateOnly Day, decimal Value)> points)
    {
        _title.Text = title;
        _series.Points.BeginUpdate();
        _series.Points.Clear();
        foreach (var (day, value) in points) _series.Points.Add(new SeriesPoint(day.ToDateTime(TimeOnly.MinValue), (double)value));
        _series.Points.EndUpdate();
        _series.Visible = _series.Points.Count > 0;
    }
}
