using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace VetNexus.Business.Laboratory;

public sealed record IncomingRow(
    Guid Id, string FileName, int RowNo, DateTime ReceivedAt, string? Profile, string? SampleNo, string? Patient, int ValueCount, Guid? AnimalId, string Animal, MatchConfidence Confidence, string? Reason,
    IncomingResultStatus Status, ParsedLabRow Parsed)
{
    public string Unreadable => string.Join(", ", Parsed.Unreadable);
}

public sealed record DeviceProfileForm
{
    public Guid? Id { get; init; }
    public string? Name { get; init; }
    public string? DeviceName { get; init; }
    public char Separator { get; init; } = ';';
    public bool UsesDecimalComma { get; init; } = true;
    public string? SampleNoColumn { get; init; }
    public string? PatientColumn { get; init; }
    public string? DateColumn { get; init; }
    public IReadOnlyList<(string Column, string Code)> Mappings { get; init; } = [];
}

public sealed record DeviceProfileRow(Guid Id, string Name, string? DeviceName, string Columns, DeviceProfileForm Form);

/// <param name="Suggested">Başlığı bir parametrenin koduna ya da adına uyan sütunlar.</param>
public sealed record CsvColumns(char Separator, IReadOnlyList<string> Columns, IReadOnlyList<(string Column, string Code)> Suggested);

public sealed record WatchedFolderRow(Guid Id, string Path, string Profile);

/// <summary>Cihaz CSV'si aktarımı. Okunan satırlar gelen kutusunda bekler; veteriner onaylayınca sonuç olur.</summary>
public interface IDeviceImportService
{
    IReadOnlyList<IncomingRow> Incoming(bool includeClosed = false);

    /// <summary>Kod ve ad listesi; sütun eşleştirmede kullanılır.</summary>
    IReadOnlyList<(string Code, string Name)> Parameters();
    IReadOnlyList<DeviceProfileRow> Profiles();
    Result<CsvColumns> ReadColumns(byte[] content);
    Result<Guid> SaveProfile(DeviceProfileForm form);
    Result DeleteProfile(Guid id);

    /// <param name="fileName">Dosya adı.</param>
    /// <param name="content">Dosyanın içeriği; aynı içerik ikinci kez alınmaz.</param>
    /// <param name="profileId">Boşsa sütunları tutan profil bulunur.</param>
    Result Import(string fileName, byte[] content, Guid? profileId = null);

    /// <summary>Okunan kodları en çok içeren panel.</summary>
    Guid? SuggestPanel(Guid incomingId);
    Result Approve(Guid incomingId, LabResultForm form);
    Result Reject(Guid incomingId);

    IReadOnlyList<WatchedFolderRow> Folders();
    Result<Guid> SaveFolder(string path, Guid? profileId);
    Result DeleteFolder(Guid id);

    /// <summary>İzlenen klasörlerdeki yeni dosyaları alır ve "islenen" alt klasörüne taşır.</summary>
    Result ScanFolders();
}

internal sealed class DeviceImportService(ServiceContext context) : ServiceBase(context), IDeviceImportService
{
    private const string AlreadyImported = "Bu dosya daha önce aktarıldı.";
    private const string ProcessedFolder = "islenen";
    private const int MaxFileBytes = 5_000_000;

    public IReadOnlyList<IncomingRow> Incoming(bool includeClosed) => Read(uow => uow.Query<IncomingResult>().AsNoTracking().Include(r => r.SuggestedAnimal)
        .Where(r => includeClosed || r.Status == IncomingResultStatus.Pending).OrderByDescending(r => r.ReceivedAt).ThenBy(r => r.RowNo).ToList().Select(r =>
        {
            var parsed = JsonSerializer.Deserialize<ParsedLabRow>(r.ParsedJson)!;
            return new IncomingRow(r.Id, r.FileName, r.RowNo, r.ReceivedAt, r.DeviceProfileName, parsed.SampleNo, parsed.Patient, parsed.Values.Count, r.SuggestedAnimalId,
                r.SuggestedAnimal?.Identity ?? "", r.MatchConfidence, r.MatchReason, r.Status, parsed);
        }).ToList());

    public IReadOnlyList<(string Code, string Name)> Parameters() => Read(uow =>
        uow.Query<LabParameter>().OrderBy(p => p.Panel.SortOrder).ThenBy(p => p.SortOrder).ToList().DistinctBy(p => p.Code).Select(p => (p.Code, p.Name)).ToList());

    public IReadOnlyList<DeviceProfileRow> Profiles() => Read(uow => uow.Query<DeviceProfile>().AsNoTracking().Include(p => p.Mappings).OrderBy(p => p.Name).ToList()
        .Select(p => new DeviceProfileRow(p.Id, p.Name, p.DeviceName, string.Join(", ", p.Mappings.Select(m => m.Column)), new DeviceProfileForm
        {
            Id = p.Id, Name = p.Name, DeviceName = p.DeviceName, Separator = p.Separator[0], UsesDecimalComma = p.UsesDecimalComma, SampleNoColumn = p.SampleNoColumn, PatientColumn = p.PatientColumn,
            DateColumn = p.DateColumn, Mappings = p.Mappings.Select(m => (m.Column, m.ParameterCode)).ToList()
        })).ToList());

    public Result<CsvColumns> ReadColumns(byte[] content) => Read(uow =>
    {
        var text = Encoding.UTF8.GetString(content);
        var separator = CsvLabParser.GuessSeparator(text);
        var lines = CsvLabParser.Lines(text, separator);
        if (lines.Count < 2) return Result<CsvColumns>.Fail("CSV'de başlık satırı ve en az bir sonuç satırı olmalıdır.");
        var names = uow.Query<LabParameter>().ToList().SelectMany(p => $"{p.Code},{p.Name},{p.Synonyms}".Split(',').Select(n => (Key: n.ToSearchKey(), p.Code))).Where(n => n.Key.Length > 0).ToList();
        var suggested = lines[0].Select(c => (Column: c, Code: names.Find(n => n.Key == c.ToSearchKey()).Code)).Where(s => s.Code is not null).DistinctBy(s => s.Code).ToList();
        return new CsvColumns(separator, lines[0].Where(c => c.Length > 0).Distinct().ToList(), suggested);
    });

    public Result<Guid> SaveProfile(DeviceProfileForm form) => Write(Permission.EditRecords, uow =>
    {
        var codes = uow.Query<LabParameter>().Select(p => p.Code).ToHashSet();
        var validator = new Validator().Required(form.Name, nameof(form.Name), "Profil adı", 100).MaxLength(form.DeviceName, nameof(form.DeviceName), "Cihaz adı", 100)
            .Check(form.Mappings.Count > 0, nameof(form.Mappings), "En az bir sütunu bir parametreyle eşleştirin.")
            .Check(form.Mappings.All(m => codes.Contains(m.Code)), nameof(form.Mappings), "Tanımsız parametre seçilmiş.")
            .Check(form.Mappings.Select(m => m.Code).Distinct().Count() == form.Mappings.Count, nameof(form.Mappings), "Aynı parametre iki sütuna bağlanamaz.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var profile = form.Id is null ? new DeviceProfile() : uow.Query<DeviceProfile>().Include(p => p.Mappings).FirstOrDefault(p => p.Id == form.Id);
        if (profile is null) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(profile);
        (profile.Name, profile.DeviceName, profile.Separator, profile.UsesDecimalComma) = (form.Name!.Trim(), Clean(form.DeviceName), form.Separator.ToString(), form.UsesDecimalComma);
        (profile.SampleNoColumn, profile.PatientColumn, profile.DateColumn) = (Clean(form.SampleNoColumn), Clean(form.PatientColumn), Clean(form.DateColumn));
        uow.Repository<DeviceColumnMapping>().RemoveRange(profile.Mappings.ToList());
        foreach (var (column, code) in form.Mappings) uow.Add(new DeviceColumnMapping { ProfileId = profile.Id, Column = column, ParameterCode = code });
        return Result<Guid>.Ok(profile.Id, $"{profile.Name} profili kaydedildi.");
    });

    public Result DeleteProfile(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<DeviceProfile>(id) is not { } profile) return Result.Fail(NotFound);
        if (uow.Query<WatchedFolder>().Any(f => f.DeviceProfileId == id)) return Result.Fail("Profil izlenen bir klasörde kullanılıyor; silinemez.");
        uow.Remove(profile);
        return Result.Ok($"{profile.Name} profili silindi.");
    });

    public Result Import(string fileName, byte[] content, Guid? profileId) => Write(Permission.EditRecords, uow =>
    {
        if (content.Length is 0 or > MaxFileBytes) return Result.Fail(content.Length == 0 ? "Dosya boş." : "Dosya 5 MB'tan büyük olamaz.");
        var hash = Convert.ToHexString(SHA256.HashData(content));
        if (uow.Query<LabFile>().Any(f => f.ContentHash == hash)) return Result.Fail(AlreadyImported);
        var text = Encoding.UTF8.GetString(content);
        var profile = uow.Query<DeviceProfile>().Include(p => p.Mappings).ToList().Where(p => profileId is null || p.Id == profileId)
            .Where(p => profileId is not null || CsvLabParser.Lines(text, p.Separator[0]).FirstOrDefault() is { } header
                && p.Mappings.All(m => header.Contains(m.Column, StringComparer.OrdinalIgnoreCase))).MaxBy(p => p.Mappings.Count);
        if (profile is null) return Result.Fail("Bu dosyanın sütunlarına uyan cihaz profili yok. \"Yeni cihaz profili\" ile sütunları eşleştirin.");
        var rows = CsvLabParser.Parse(text, profile);
        if (rows.All(r => r.Values.Count == 0)) return Result.Fail("Dosyada okunabilen sonuç satırı yok.");

        var animals = uow.Query<RegisteredAnimal>().AsNoTracking().Where(a => a.ExitedOn == null).ToList();
        var samples = uow.Query<Sample>().AsNoTracking().ToList();
        var file = new LabFile { Name = Path.GetFileName(fileName), ContentType = "text/csv", Content = content, ContentHash = hash, UploadedAt = Now };
        uow.Add(file);
        var matched = 0;
        foreach (var (row, no) in rows.Select((r, i) => (r, i + 1)).Where(r => r.r.Values.Count > 0))
        {
            var (animalId, confidence, reason) = PatientMatcher.Match(row, animals, samples);
            if (animalId is not null) matched++;
            uow.Add(new IncomingResult
            {
                LabFile = file, FileName = file.Name, RowNo = no, ReceivedAt = Now, ParsedJson = JsonSerializer.Serialize(row), DeviceProfileName = profile.Name, SuggestedAnimalId = animalId,
                MatchConfidence = confidence, MatchReason = reason
            });
        }

        return Result.Ok($"{file.Name}: {rows.Count(r => r.Values.Count > 0)} sonuç alındı, {matched} hayvanla eşleşti. Onay bekliyor.");
    });

    public Guid? SuggestPanel(Guid incomingId) => Read(uow =>
    {
        if (uow.Find<IncomingResult>(incomingId) is not { } incoming) return null;
        var codes = JsonSerializer.Deserialize<ParsedLabRow>(incoming.ParsedJson)!.Values.Select(v => v.Code).ToList();
        return uow.Query<LabParameter>().Where(p => codes.Contains(p.Code)).GroupBy(p => p.PanelId).OrderByDescending(g => g.Count()).Select(g => (Guid?)g.Key).FirstOrDefault();
    });

    public Result Approve(Guid incomingId, LabResultForm form) => Write(Permission.EditRecords, uow =>
    {
        var incoming = uow.Query<IncomingResult>().Include(r => r.LabFile).FirstOrDefault(r => r.Id == incomingId);
        if (incoming is null) return Result.Fail(NotFound);
        if (incoming.Status != IncomingResultStatus.Pending) return Result.Fail("Bu sonuç zaten işlenmiş.");
        var result = new LabResultWriter(uow, Now).Add(form with { Source = LabSource.InHouseDevice }, incoming.LabFile);
        if (!result.IsSuccess) return result.FieldErrors.Count > 0 ? Result.Invalid(result.FieldErrors) : Result.Fail(result.Message);
        (incoming.Status, incoming.TestResultId) = (IncomingResultStatus.Approved, result.Value.Id);
        return Result.Ok(result.Message);
    });

    public Result Reject(Guid incomingId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<IncomingResult>(incomingId) is not { Status: IncomingResultStatus.Pending } incoming) return Result.Fail("Bu sonuç zaten işlenmiş.");
        incoming.Status = IncomingResultStatus.Rejected;
        return Result.Ok("Gelen sonuç reddedildi.");
    });

    public IReadOnlyList<WatchedFolderRow> Folders() => Read(uow => uow.Query<WatchedFolder>().Include(f => f.DeviceProfile).OrderBy(f => f.Path).ToList()
        .Select(f => new WatchedFolderRow(f.Id, f.Path, f.DeviceProfile?.Name ?? "Sütunlara göre bulunur")).ToList());

    public Result<Guid> SaveFolder(string path, Guid? profileId) => Write(Permission.ManageSettings, uow =>
    {
        path = path.Trim();
        var validator = new Validator().Required(path, "Path", "Klasör", 260).Check(path.Length == 0 || Directory.Exists(path), "Path", "Klasör bulunamadı.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        if (uow.Query<WatchedFolder>().Any(f => f.Path == path)) return Result<Guid>.Fail("Bu klasör zaten izleniyor.");
        var folder = new WatchedFolder { Path = path, DeviceProfileId = profileId };
        uow.Add(folder);
        return Result<Guid>.Ok(folder.Id, "Klasör izlenmeye başlandı.");
    });

    public Result DeleteFolder(Guid id) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<WatchedFolder>(id) is not { } folder) return Result.Fail(NotFound);
        uow.Remove(folder);
        return Result.Ok("Klasör artık izlenmiyor.");
    });

    public Result ScanFolders()
    {
        var folders = Read(uow => uow.Query<WatchedFolder>().ToList());
        var (count, problems) = (0, new List<string>());
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder.Path))
            {
                problems.Add($"Klasör yok: {folder.Path}");
                continue;
            }

            foreach (var path in Directory.GetFiles(folder.Path).Where(p => Path.GetExtension(p).ToLowerInvariant() is ".csv" or ".txt").Order())
            {
                try
                {
                    var result = Import(path, File.ReadAllBytes(path), folder.DeviceProfileId);
                    if (result.IsSuccess) count++;
                    if (result.IsSuccess || result.Message == AlreadyImported) MoveToProcessed(path);
                    else problems.Add($"{Path.GetFileName(path)}: {result.Message}");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    problems.Add($"{Path.GetFileName(path)}: dosya okunamadı ya da taşınamadı; sonraki taramada denenecek.");
                }
            }
        }

        return problems.Count > 0 ? Result.Fail(string.Join(Environment.NewLine, problems.Prepend($"{count} dosya aktarıldı."))) : Result.Ok(count == 0 ? "Yeni dosya yok." : $"{count} dosya aktarıldı.");
    }

    private void MoveToProcessed(string path)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(path)!, ProcessedFolder)).FullName;
        var target = Path.Combine(folder, Path.GetFileName(path));
        if (File.Exists(target)) target = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(path)}-{Now:yyyyMMddHHmmss}{Path.GetExtension(path)}");
        File.Move(path, target);
    }
}
