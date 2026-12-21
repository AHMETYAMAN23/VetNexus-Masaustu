using System.Data;
using DevExpress.Data.Filtering;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;
using VetNexus.Business.Messaging;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Reports;

/// <summary>Rapor içeriğini XtraReports bantlarına çizer. Başlık, renk ve altlık bütün raporlarda buradan gelir.</summary>
public sealed class DocumentReport : XtraReport
{
    private const string FontName = "Segoe UI", BoldColumn = "IsBold";
    private const float RowHeight = 20, PageMargin = 45, BadgeWidth = 170, SignatureHeight = 80;

    private readonly float _width;

    public DocumentReport(ReportDocument document)
    {
        Landscape = document.Paper is ReportPaper.A4Landscape or ReportPaper.A5Landscape;
        PaperKind = document.Paper is ReportPaper.A4 or ReportPaper.A4Landscape ? DXPaperKind.A4 : DXPaperKind.A5;
        Margins = new DXMargins(PageMargin, PageMargin, PageMargin, PageMargin);
        Font = new DXFont(FontName, 9);
        ForeColor = Theme.Text;
        DisplayName = document.FileName;
        _width = PageWidth - 2 * PageMargin;

        Bands.Add(Header(document));
        Bands.Add(new DetailBand { HeightF = 0 });
        foreach (var section in document.Sections)
        {
            var band = section switch
            {
                HeadingSection s => Block(Label(s.Text, 11, Theme.Primary, bold: true), topGap: 8),
                TextSection s => Block(Label(s.Text, s.IsNote ? 8 : 9, s.IsImportant ? Theme.Error : s.IsNote ? Theme.MutedText : Theme.Text, s.IsImportant, s.IsNote)),
                FieldsSection s => Block(FieldTable(s)),
                TableSection s => DataBand(s),
                SignatureSection s => Block(Signatures(s), topGap: 14),
                _ => throw new InvalidOperationException($"Çizilmeyen rapor bölümü: {section.GetType().Name}")
            };
            Bands.Add(band);
        }

        Bands.Add(Footer(document.Footer));
    }

    // --- Başlık ve altlık ---

    private ReportHeaderBand Header(ReportDocument document)
    {
        var textWidth = document.Badge.Length > 0 ? _width - BadgeWidth - 10 : _width;
        var clinic = Label(MessageText.ClinicName, 9, Theme.Accent, bold: true, width: textWidth);
        var title = Label(document.Title, 15, Theme.Primary, bold: true, width: textWidth);
        var subtitle = Label(document.Subtitle, 9, Theme.MutedText, width: textWidth);
        (title.TopF, title.HeightF, subtitle.TopF) = (18, 28, 48);
        var band = new ReportHeaderBand { HeightF = 78, Controls = { clinic, title, subtitle, new XRLine { BoundsF = new RectangleF(0, 70, _width, 4), ForeColor = Theme.Primary } } };
        if (document.Badge.Length == 0) return band;
        var badge = Label(document.Badge, 9, Theme.Primary, bold: true, width: BadgeWidth);
        (badge.LeftF, badge.HeightF, badge.TextAlignment, badge.Borders, badge.BorderColor) = (_width - BadgeWidth, 56, TextAlignment.MiddleCenter, BorderSide.All, Theme.Primary);
        band.Controls.Add(badge);
        return band;
    }

    private PageFooterBand Footer(string text)
    {
        var page = new XRPageInfo
        {
            BoundsF = new RectangleF(_width - 110, 6, 110, 16), PageInfo = PageInfo.NumberOfTotal, TextFormatString = "Sayfa {0} / {1}", TextAlignment = TextAlignment.TopRight,
            Font = new DXFont(FontName, 8), ForeColor = Theme.MutedText
        };
        var note = Label(text, 7.5f, Theme.MutedText, italic: true, width: _width - 120);
        note.TopF = 6;
        return new PageFooterBand { HeightF = 34, Controls = { note, page } };
    }

    // --- Bölümler ---

    private static DetailReportBand Block(XRControl content, float topGap = 0)
    {
        content.TopF = topGap;
        return new DetailReportBand { Bands = { new DetailBand { HeightF = content.BottomF + 2, KeepTogether = true, Controls = { content } } } };
    }

    /// <summary>Metin değişmez ifade olarak bağlanır; kullanıcı metnindeki köşeli ayraç alan adı sanılmasın diye.</summary>
    private static ExpressionBinding Constant(string text) => new("BeforePrint", "Text", new OperandValue(text).ToString());

    private XRLabel Label(string text, float size, Color color, bool bold = false, bool italic = false, float? width = null) => new()
    {
        ExpressionBindings = { Constant(text) }, BoundsF = new RectangleF(0, 0, width ?? _width, RowHeight), Multiline = true, WordWrap = true, ForeColor = color,
        Font = new DXFont(FontName, size, (bold ? DXFontStyle.Bold : DXFontStyle.Regular) | (italic ? DXFontStyle.Italic : DXFontStyle.Regular))
    };

    private XRTable NewTable(params XRTableRow[] rows)
    {
        var table = new XRTable { BoundsF = new RectangleF(0, 0, _width, RowHeight * rows.Length) };
        table.BeginInit();
        table.Rows.AddRange(rows);
        table.EndInit();
        return table;
    }

    private static XRTableCell Cell(double weight, ExpressionBinding text, bool isNumber = false) => new()
    {
        Weight = weight, ExpressionBindings = { text }, Multiline = true, Padding = new PaddingInfo(4, 4, 3, 3), TextAlignment = isNumber ? TextAlignment.TopRight : TextAlignment.TopLeft
    };

    private XRTable FieldTable(FieldsSection section)
    {
        const double labelWeight = 1;
        // Etiket genişliği sayfaya göre değil içeriğe göre sabit kalsın diye değer sütunu kalan alanı alır.
        var valueWeight = section.Columns == 1 ? 4.5 : 2.2;
        var rows = section.Fields.Chunk(section.Columns).Select(fields =>
        {
            var row = new XRTableRow { HeightF = RowHeight };
            for (var i = 0; i < section.Columns; i++)
            {
                var label = Cell(labelWeight, Constant(i < fields.Length ? fields[i].Label : ""));
                label.ForeColor = Theme.MutedText;
                var value = Cell(valueWeight, Constant(i < fields.Length ? fields[i].Value : ""));
                value.Font = new DXFont(FontName, 9, DXFontStyle.Bold);
                row.Cells.AddRange([label, value]);
            }

            return row;
        });
        return NewTable(rows.ToArray());
    }

    /// <summary>Satırlar veri kaynağına bağlanır; uzun tablo sayfalara bölünür ve başlık yinelenir.</summary>
    private DetailReportBand DataBand(TableSection section)
    {
        var data = new DataTable();
        for (var i = 0; i < section.Columns.Count; i++) data.Columns.Add($"C{i}", typeof(string));
        data.Columns.Add(BoldColumn, typeof(bool));
        foreach (var row in section.Rows) data.Rows.Add([.. row.Cells, row.IsBold]);

        var header = new XRTableRow { HeightF = RowHeight + 2, BackColor = Theme.Highlight, ForeColor = Theme.Primary, Font = new DXFont(FontName, 8.5f, DXFontStyle.Bold) };
        var line = new XRTableRow { HeightF = RowHeight, Borders = BorderSide.Bottom, BorderColor = Theme.Line, Font = new DXFont(FontName, 8.5f) };
        foreach (var (column, i) in section.Columns.Select((c, i) => (c, i)))
        {
            header.Cells.Add(Cell(column.Weight, Constant(column.Title), column.IsNumber));
            var cell = Cell(column.Weight, new ExpressionBinding("BeforePrint", "Text", $"[C{i}]"), column.IsNumber);
            cell.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Font.Bold", $"[{BoldColumn}]"));
            line.Cells.Add(cell);
        }

        var (headerTable, lineTable) = (NewTable(header), NewTable(line));
        return new DetailReportBand
        {
            DataSource = data,
            Bands =
            {
                new GroupHeaderBand { RepeatEveryPage = true, HeightF = headerTable.HeightF, Controls = { headerTable } },
                new DetailBand { HeightF = lineTable.HeightF, KeepTogether = true, Controls = { lineTable } },
                new GroupFooterBand { HeightF = 6 }
            }
        };
    }

    private XRPanel Signatures(SignatureSection section)
    {
        var panel = new XRPanel { BoundsF = new RectangleF(0, 0, _width, SignatureHeight + 40) };
        var width = _width / Math.Max(2, section.Slots.Count);
        foreach (var (slot, i) in section.Slots.Select((s, i) => (s, i)))
        {
            // Tek imza sağda, iki imza yan yana durur.
            var left = section.Slots.Count == 1 ? _width - width : i * width;
            var title = Label(slot.Title, 8, Theme.MutedText, width: width - 16);
            var name = Label(slot.Name, 9, Theme.Text, bold: true, width: width - 16);
            (title.LeftF, name.LeftF, name.TopF) = (left, left, 16);
            panel.Controls.AddRange([title, name]);
            if (slot.Image is { } image)
                panel.Controls.Add(new XRPictureBox
                {
                    BoundsF = new RectangleF(left, 38, width - 16, SignatureHeight), ImageSource = new ImageSource("img", Convert.ToBase64String(image)), Sizing = ImageSizeMode.ZoomImage,
                    Borders = BorderSide.All, BorderColor = Theme.Line
                });
            else panel.Controls.Add(new XRLine { BoundsF = new RectangleF(left, 74, width - 40, 4), ForeColor = Theme.MutedText });
        }

        return panel;
    }
}
