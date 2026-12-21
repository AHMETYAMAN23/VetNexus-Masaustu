using System.Text;

namespace VetNexus.Business.Stock;

public sealed record VaccineExportRow(string Animal, string Kind, string Vaccine, string? LotNo, DateOnly Date, string Veterinarian);

/// <summary>
/// Bakanlık Aşı Takip Sistemi'ne (ATS) elle aktarılacak aşı uygulamaları. Sisteme doğrudan bağlanmaz, yalnız dosya hazırlar.
/// </summary>
public interface IVaccineExportService
{
    Result<IReadOnlyList<VaccineExportRow>> List(DateOnly from, DateOnly to);

    /// <summary>Excel Türkçe karakterleri doğru açsın diye UTF-8 BOM'lu ve noktalı virgülle ayrılmış.</summary>
    byte[] ToCsv(IEnumerable<VaccineExportRow> rows);
}

internal sealed class VaccineExportService(ServiceContext context) : ServiceBase(context), IVaccineExportService
{
    public Result<IReadOnlyList<VaccineExportRow>> List(DateOnly from, DateOnly to)
    {
        if (to < from) return Result<IReadOnlyList<VaccineExportRow>>.Fail("Bitiş tarihi başlangıçtan önce olamaz.");
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return Result<IReadOnlyList<VaccineExportRow>>.Ok(Read(uow => uow.Query<PreventiveApplication>().AsNoTracking()
            .Include(a => a.Animal).Include(a => a.Product).Include(a => a.Procedure.DefaultProduct).Include(a => a.Veterinarian)
            .Where(a => a.Procedure.Type == ProcedureType.Vaccine && !a.IsSkipped && a.Date >= start && a.Date < end).OrderBy(a => a.Date).ToList()
            .Select(a => new VaccineExportRow(a.Animal.Identity, a.Animal.Kind.Text(), (a.Product ?? a.Procedure.DefaultProduct)?.Name ?? a.Procedure.Name,
                a.LotNo, DateOnly.FromDateTime(a.Date), a.Veterinarian.FullName)).ToList()));
    }

    public byte[] ToCsv(IEnumerable<VaccineExportRow> rows)
    {
        static string Field(string? value) => value?.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value ?? "";
        var text = new StringBuilder("Küpe/Parti No;Tür;Aşı;Lot No;Uygulama Tarihi;Veteriner\r\n");
        foreach (var r in rows)
            text.AppendJoin(';', Field(r.Animal), Field(r.Kind), Field(r.Vaccine), Field(r.LotNo), r.Date.ToText(), Field(r.Veterinarian)).Append("\r\n");
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }
}
