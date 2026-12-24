using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace VetNexus.UI.Common;

/// <summary>Günlere göre tek çizgi: süt verimi ve laboratuvar eğilimi kullanır.</summary>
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

    /// <param name="title">Grafik başlığı.</param>
    /// <param name="points">Gün ve değer çiftleri.</param>
    /// <param name="low">Referans alt sınırı; kesikli çizgiyle gösterilir.</param>
    /// <param name="high">Referans üst sınırı.</param>
    public void SetPoints(string title, IEnumerable<(DateOnly Day, decimal Value)> points, decimal? low = null, decimal? high = null)
    {
        _title.Text = title;
        // Seri hiç gizlenmez: gizlenirse DevExpress diyagramı kaldırır ve sonraki çağrıda Diagram null olur.
        // Nokta yoksa grafik EmptyChartText'i kendisi gösterir.
        _series.Points.BeginUpdate();
        _series.Points.Clear();
        foreach (var (day, value) in points) _series.Points.Add(new SeriesPoint(day.ToDateTime(TimeOnly.MinValue), (double)value));
        _series.Points.EndUpdate();

        if (Diagram is not XYDiagram diagram) return;
        var axis = diagram.AxisY;
        axis.ConstantLines.Clear();
        foreach (var (limit, name) in new[] { (low, "Alt sınır"), (high, "Üst sınır") })
        {
            if (limit is null) continue;
            var line = new ConstantLine(name, (double)limit) { Color = Theme.Accent };
            line.LineStyle.DashStyle = DashStyle.Dash;
            line.Title.TextColor = Theme.MutedText;
            axis.ConstantLines.Add(line);
        }
    }
}
