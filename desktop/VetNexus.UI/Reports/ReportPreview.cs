using DevExpress.XtraEditors;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Preview;
using DevExpress.XtraReports.UI;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Reports;

/// <summary>Raporun önizlemesi; PDF, Excel ve yazıcı çıktısı buradan alınır.</summary>
public sealed class ReportPreview : XtraForm
{
    private readonly DocumentReport _report;
    private readonly string _fileName;

    public ReportPreview(ReportDocument document)
    {
        Theme.ApplyTo(this);
        Text = document.Title;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = MinimizeBox = false;
        Size = new Size(1000, 760);
        MinimumSize = new Size(640, 480);
        KeyPreview = true;
        _fileName = document.FileName;
        _report = new DocumentReport(document);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 8, 12, 0), BackColor = Theme.Surface, WrapContents = false };
        bar.Controls.AddRange(
        [
            Theme.Button("PDF olarak kaydet", ButtonKind.Primary, (_, _) => Export("PDF dosyası (*.pdf)|*.pdf", "pdf", path => _report.ExportToPdf(path))),
            Theme.Button("Excel'e aktar", onClick: (_, _) => Export("Excel dosyası (*.xlsx)|*.xlsx", "xlsx", path => _report.ExportToXlsx(path))),
            Theme.Button("Yazdır", onClick: (_, _) => Print()),
            Theme.Button("Kapat", onClick: (_, _) => Close())
        ]);
        var viewer = new DocumentViewer { Dock = DockStyle.Fill, DocumentSource = _report };
        Controls.Add(viewer);
        Controls.Add(bar);
        _report.CreateDocument();
        Shown += (_, _) => viewer.ExecCommand(PrintingSystemCommand.ZoomToPageWidth);
    }

    public static void Show(IWin32Window? owner, Result<ReportDocument> document)
    {
        if (!document.IsSuccess)
        {
            Dialogs.Info(owner, document.Message);
            return;
        }

        using var preview = new ReportPreview(document.Value);
        preview.ShowDialog(owner);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }

    private void Export(string filter, string extension, Action<string> save)
    {
        using var dialog = new SaveFileDialog { Filter = filter, FileName = $"{_fileName}.{extension}" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            save(dialog.FileName);
            Cursor.Current = Cursors.Default;
            Dialogs.Info(this, $"Rapor kaydedildi:\n{dialog.FileName}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dialogs.Error(this, "Dosya yazılamadı. Dosya başka programda açıksa kapatıp yeniden deneyin.");
        }
    }

    private void Print()
    {
        using var tool = new ReportPrintTool(_report);
        tool.PrintDialog();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _report.Dispose();
    }
}
