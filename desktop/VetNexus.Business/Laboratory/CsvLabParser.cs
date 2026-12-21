using System.Globalization;
using System.Text;

namespace VetNexus.Business.Laboratory;

/// <summary>Cihaz dosyasının bir satırından okunanlar. Gelen kutusunda JSON olarak saklanır.</summary>
/// <param name="Unreadable">Sayıya çevrilemeyen hücreler.</param>
public sealed record ParsedLabRow(string? SampleNo, string? Patient, DateOnly? Date, IReadOnlyList<LabInput> Values, IReadOnlyList<string> Unreadable);

/// <summary>Laboratuvar cihazlarının CSV çıktısını okur.</summary>
public static class CsvLabParser
{
    private static readonly string[] DateFormats =
        ["dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "yyyy-MM-dd", "dd.MM.yyyy HH:mm", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss", "dd/MM/yyyy HH:mm"];

    /// <summary>İlk satırda en çok geçen ayırıcı.</summary>
    public static char GuessSeparator(string text)
    {
        var first = text.Split('\n').FirstOrDefault(l => l.Trim().Length > 0) ?? "";
        return new[] { ';', '\t', ',' }.MaxBy(c => first.Count(x => x == c));
    }

    /// <summary>Boş satırlar atlanır; tırnak içindeki ayırıcı alanı bölmez.</summary>
    public static List<string[]> Lines(string text, char separator)
    {
        var lines = new List<string[]>();
        foreach (var line in text.TrimStart('\uFEFF').Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0))
        {
            var (fields, field, isQuoted) = (new List<string>(), new StringBuilder(), false);
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] == '"' && isQuoted && i + 1 < line.Length && line[i + 1] == '"') field.Append(line[++i]);
                else if (line[i] == '"') isQuoted = !isQuoted;
                else if (line[i] == separator && !isQuoted)
                {
                    fields.Add(field.ToString().Trim());
                    field.Clear();
                }
                else field.Append(line[i]);
            }

            lines.Add([.. fields, field.ToString().Trim()]);
        }

        return lines;
    }

    public static List<ParsedLabRow> Parse(string text, DeviceProfile profile)
    {
        var lines = Lines(text, profile.Separator[0]);
        if (lines.Count < 2) return [];
        int Index(string? column) => string.IsNullOrEmpty(column) ? -1 : Array.FindIndex(lines[0], h => string.Equals(h, column, StringComparison.OrdinalIgnoreCase));
        var columns = profile.Mappings.Select(m => (Index: Index(m.Column), m.Column, m.ParameterCode)).Where(c => c.Index >= 0).ToList();
        var (sample, patient, date) = (Index(profile.SampleNoColumn), Index(profile.PatientColumn), Index(profile.DateColumn));
        return lines.Skip(1).Select(line =>
        {
            string? Cell(int index) => index >= 0 && index < line.Length && line[index].Length > 0 ? line[index] : null;
            var (values, unreadable) = (new List<LabInput>(), new List<string>());
            foreach (var (index, column, code) in columns)
            {
                if (Cell(index) is not { } raw) continue;
                if (ParseNumber(raw, profile.UsesDecimalComma) is { } value) values.Add(new LabInput(code, value));
                else unreadable.Add($"{column}={raw}");
            }

            return new ParsedLabRow(Cell(sample), Cell(patient), ParseDate(Cell(date)), values, unreadable);
        }).ToList();
    }

    /// <summary>Ondalık virgüllü dosyada nokta binlik ayırıcıdır; o dosyada virgül hiç yoksa nokta ondalık sayılır.</summary>
    public static decimal? ParseNumber(string raw, bool usesDecimalComma)
    {
        var text = raw.Trim().TrimStart('<', '>', '=').Trim();
        text = !usesDecimalComma ? text.Replace(",", "") : text.Contains(',') ? text.Replace(".", "").Replace(',', '.') : text;
        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static DateOnly? ParseDate(string? raw) =>
        DateTime.TryParseExact(raw, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? DateOnly.FromDateTime(date) : null;
}
