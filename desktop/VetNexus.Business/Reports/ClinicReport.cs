using VetNexus.Business.Animals;

namespace VetNexus.Business.Reports;

/// <summary>
/// Bütün raporların temeli (şablon yöntem): türeyen sınıf başlığı ve <see cref="Write"/> ile içeriği verir, belge burada kurulur.
/// </summary>
internal abstract class ClinicReport(string title, string subtitle = "")
{
    protected const string None = "—";

    private readonly List<ReportSection> _sections = [];

    protected virtual ReportPaper Paper => ReportPaper.A4;
    protected virtual string Badge => "";
    protected virtual string Footer => "";

    public ReportDocument Build()
    {
        _sections.Clear();
        Write();
        return new ReportDocument(title, subtitle, Badge, Footer, Paper, _sections.ToList());
    }

    /// <summary>Bölümleri sırayla ekler.</summary>
    protected abstract void Write();

    protected void Heading(string text) => _sections.Add(new HeadingSection(text));
    protected void Text(string text) => _sections.Add(new TextSection(text));
    protected void Important(string text) => _sections.Add(new TextSection(text, IsImportant: true));
    protected void Note(string text) => _sections.Add(new TextSection(text, IsNote: true));
    protected void Signatures(params SignatureSlot[] slots) => _sections.Add(new SignatureSection(slots));

    protected void Fields(int columns, params (string Label, string? Value)[] fields) =>
        _sections.Add(new FieldsSection(fields.Select(f => new DetailLine(f.Label, string.IsNullOrWhiteSpace(f.Value) ? None : f.Value)).ToList(), columns));

    /// <summary>Kayıt yoksa tablo yerine açıklama yazılır.</summary>
    /// <param name="total">Toplam satırı; istenmiyorsa verilmez.</param>
    protected void Table<T>(IReadOnlyCollection<T> rows, string empty, IReadOnlyList<ReportColumn> columns, Func<T, string[]> cells, string[]? total = null, Func<T, bool>? isBold = null)
    {
        if (rows.Count == 0)
        {
            Note(empty);
            return;
        }

        var lines = rows.Select(r => new ReportRow(cells(r), isBold?.Invoke(r) ?? false)).ToList();
        if (total is not null) lines.Add(new ReportRow(total, IsBold: true));
        _sections.Add(new TableSection(columns, lines));
    }

    protected static string Date(DateOnly? date) => date?.ToText() ?? None;
}
