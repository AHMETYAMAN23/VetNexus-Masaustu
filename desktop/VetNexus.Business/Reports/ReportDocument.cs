using VetNexus.Business.Animals;

namespace VetNexus.Business.Reports;

public enum ReportPaper
{
    A4,
    A4Landscape,
    A5,
    A5Landscape
}

/// <summary>Raporun bir bölümü. Ekran (XtraReports) her bölüm türünü kendi bandına çizer.</summary>
public abstract record ReportSection;

public sealed record HeadingSection(string Text) : ReportSection;

/// <param name="Text">Paragraf metni.</param>
/// <param name="IsImportant">Uyarı gibi öne çıkarılacaksa.</param>
/// <param name="IsNote">Küçük ve eğik açıklama metni.</param>
public sealed record TextSection(string Text, bool IsImportant = false, bool IsNote = false) : ReportSection;

/// <summary>"Hayvan: Karabaş" gibi etiketli bilgiler.</summary>
/// <param name="Fields">Etiket ve değerler.</param>
/// <param name="Columns">Yan yana kaç bilgi yazılacağı.</param>
public sealed record FieldsSection(IReadOnlyList<DetailLine> Fields, int Columns = 1) : ReportSection;

/// <param name="Title">Sütun başlığı.</param>
/// <param name="Weight">Göreli genişlik.</param>
/// <param name="IsNumber">Sağa yaslanır.</param>
public sealed record ReportColumn(string Title, double Weight = 1, bool IsNumber = false);

public sealed record ReportRow(IReadOnlyList<string> Cells, bool IsBold = false);

/// <summary>Başlığı her sayfada yinelenen tablo.</summary>
public sealed record TableSection(IReadOnlyList<ReportColumn> Columns, IReadOnlyList<ReportRow> Rows) : ReportSection;

/// <param name="Title">İmza yerinin adı.</param>
/// <param name="Name">İmzalayan; bilinmiyorsa boş.</param>
/// <param name="Image">Ekranda atılmış imza (PNG); yoksa elle imza için çizgi basılır.</param>
public sealed record SignatureSlot(string Title, string Name = "", byte[]? Image = null);

public sealed record SignatureSection(IReadOnlyList<SignatureSlot> Slots) : ReportSection;

/// <summary>Ekrandan ve yazıcıdan bağımsız rapor içeriği.</summary>
/// <param name="Title">Belgenin başlığı; dosya adı da bundan türer.</param>
/// <param name="Subtitle">Başlığın altındaki dönem, müşteri gibi bilgi.</param>
/// <param name="Badge">Sağ üstte vurgulanan kısa bilgi: makbuz no, onay damgası.</param>
/// <param name="Footer">Her sayfanın altındaki açıklama.</param>
public sealed record ReportDocument(string Title, string Subtitle, string Badge, string Footer, ReportPaper Paper, IReadOnlyList<ReportSection> Sections)
{
    public string FileName => string.Concat($"{Title} {Subtitle}".Split(Path.GetInvalidFileNameChars())).Replace("  ", " ").Trim() is var name && name.Length > MaxFileName ? name[..MaxFileName].Trim() : name;

    private const int MaxFileName = 90;
}
