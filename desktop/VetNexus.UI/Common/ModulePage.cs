using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using VetNexus.Business.Reports;
using VetNexus.UI.Reports;

namespace VetNexus.UI.Common;

/// <summary>Ana formun içerik paneline yüklenen modül sayfası: başlık, araç çubuğu, gövde ve durum satırı.</summary>
public abstract class ModulePage : XtraUserControl
{
    private readonly string _title;
    private readonly LabelControl _status = Theme.Label("", Theme.SmallFont, Theme.MutedText);
    private readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 6000 };
    private string _idleStatus = "";
    private int _loadVersion;

    protected ModulePage(string title)
    {
        _title = title;
        Dock = DockStyle.Fill;
        Appearance.BackColor = Theme.Background;
        Appearance.Options.UseBackColor = true;
        Padding = new Padding(20, 12, 20, 4);
        var heading = Theme.Label(title, Theme.TitleFont, Theme.Primary);
        heading.AutoSizeMode = LabelAutoSizeMode.None;
        heading.Dock = DockStyle.Top;
        heading.Height = 44;
        _status.AutoSizeMode = LabelAutoSizeMode.None;
        _status.Dock = DockStyle.Bottom;
        _status.Height = 30;
        _status.Padding = new Padding(10, 0, 0, 0);
        _status.Appearance.Options.UseBackColor = true;

        Controls.Add(Body);
        Controls.Add(Toolbar);
        Controls.Add(heading);
        Controls.Add(_status);
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            SetStatus(_idleStatus, success: false);
        };
    }

    protected FlowLayoutPanel Toolbar { get; } = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 2, 0, 10), MinimumSize = new Size(0, 48)
    };

    protected Panel Body { get; } = new() { Dock = DockStyle.Fill };

    /// <summary>Sayfanın verisini yeniden yükler.</summary>
    public abstract void Reload();

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Toolbar.Visible = Toolbar.Controls.Count > 0;
        PerformLayout();
        OrderTabs(this);
        if (!DesignMode) Reload();
    }

    /// <summary>Tab tuşu ekrandaki sırayı izlesin: üstten alta, soldan sağa. Yaslanan kontroller tersten eklendiği için varsayılan sıra terstir.</summary>
    private static void OrderTabs(Control container)
    {
        var children = container.Controls.Cast<Control>().ToList();
        // Akan düzende sıra eklenme sırasıdır.
        if (container is not FlowLayoutPanel) children = children.OrderBy(c => c.Top).ThenBy(c => c.Left).ToList();
        for (var i = 0; i < children.Count; i++)
        {
            children[i].TabIndex = i;
            if (children[i] is Panel or SplitContainerControl or SplitGroupPanel or XtraTabControl or XtraTabPage) OrderTabs(children[i]);
        }
    }

    // --- Araç çubuğu ---

    protected SimpleButton Command(string text, Action onClick, ButtonKind kind = ButtonKind.Secondary, bool visible = true, FlowLayoutPanel? bar = null)
    {
        var button = Theme.Button(text, kind, (_, _) => onClick());
        button.Visible = visible;
        (bar ?? Toolbar).Controls.Add(button);
        return button;
    }

    /// <summary>Yazma bitince (300 ms) listeyi yenileyen arama kutusu.</summary>
    protected SearchControl Search(string placeholder, int width = 240, FlowLayoutPanel? bar = null, Action? onSearch = null)
    {
        var box = new SearchControl { Width = LogicalToDeviceUnits(width), Margin = new Padding(0, 4, 8, 0), AccessibleName = placeholder };
        box.Properties.NullValuePrompt = placeholder;
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            (onSearch ?? Reload)();
        };
        box.TextChanged += (_, _) =>
        {
            timer.Stop();
            timer.Start();
        };
        box.Disposed += (_, _) => timer.Dispose();
        (bar ?? Toolbar).Controls.Add(box);
        return box;
    }

    /// <summary>Değişince listeyi yenileyen süzgeç kontrolü.</summary>
    protected T Filter<T>(T control, int width = 170, string? label = null, FlowLayoutPanel? bar = null, Action? onChange = null) where T : BaseEdit
    {
        control.Margin = new Padding(0, control is CheckEdit ? 8 : 4, 8, 0);
        if (control is CheckEdit check) check.Properties.AutoWidth = true;
        // Sayfa sonradan eklendiği için Windows ölçeklemesi genişliğe uygulanmaz; %125 gibi ayarlarda kendimiz ölçekleriz.
        else control.Width = LogicalToDeviceUnits(width);
        control.EditValueChanged += (_, _) =>
        {
            if (IsHandleCreated) (onChange ?? Reload)();
        };
        Control item = control;
        if (label is not null)
        {
            // Etiket ile kutusu birlikte alt satıra geçsin diye ayrı bir kapta durur.
            var caption = Theme.Label(label, Theme.SmallFont, Theme.MutedText);
            caption.Margin = new Padding(0, 11, 4, 0);
            item = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            item.Controls.AddRange([caption, control]);
        }

        (bar ?? Toolbar).Controls.Add(item);
        return control;
    }

    /// <summary>Listeyi Excel'e aktaran düğme.</summary>
    protected SimpleButton ExcelCommand(DataGrid grid, FlowLayoutPanel? bar = null) => Command("Excel'e aktar", () =>
    {
        using var dialog = new SaveFileDialog { Filter = "Excel dosyası (*.xlsx)|*.xlsx", FileName = $"{_title} {DateTime.Now:yyyy-MM-dd}.xlsx" };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            grid.ExportExcel(dialog.FileName);
            Success("Liste Excel dosyasına aktarıldı.");
        }
        catch (IOException)
        {
            Dialogs.Error(FindForm(), "Dosya yazılamadı. Excel'de açıksa kapatıp yeniden deneyin.");
        }
    }, bar: bar);

    protected static FlowLayoutPanel Bar() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 8, 0, 8), MinimumSize = new Size(0, 48)
    };

    protected static XtraTabControl Tabs() => new() { Dock = DockStyle.Fill };

    /// <param name="tabs">Sekmelerin ekleneceği kontrol.</param>
    /// <param name="title">Sekme başlığı.</param>
    /// <param name="fillFirst">Sekmenin kontrolleri; alanı dolduran önce verilir.</param>
    protected static XtraTabPage Tab(XtraTabControl tabs, string title, params Control[] fillFirst)
    {
        var page = new XtraTabPage { Text = title, Padding = new Padding(8) };
        page.Controls.AddRange(fillFirst);
        tabs.TabPages.Add(page);
        return page;
    }

    /// <summary>Alanı ayraçla böler; ayrıntı bölümü sağda ya da altta sabit boyutta kalır.</summary>
    protected static SplitContainerControl Split(Control main, Control detail, int detailSize, bool below = false)
    {
        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill, Horizontal = !below, FixedPanel = SplitFixedPanel.Panel2, SplitterPosition = detailSize
        };
        main.Dock = detail.Dock = DockStyle.Fill;
        split.Panel1.Controls.Add(main);
        split.Panel2.Controls.Add(detail);
        return split;
    }

    // --- Veri ve işlemler ---

    /// <summary>Sorguyu arka planda çalıştırır; bu arada gelen daha yeni bir istek varsa eski sonuç gösterilmez.</summary>
    protected async void Fetch<T>(Func<T> query, Action<T> show)
    {
        var version = ++_loadVersion;
        UseWaitCursor = true;
        try
        {
            var data = await Task.Run(query);
            if (version == _loadVersion && !IsDisposed) show(data);
        }
        catch (Exception ex)
        {
            GlobalExceptionHandler.Handle(ex);
        }
        finally
        {
            if (!IsDisposed && version == _loadVersion) UseWaitCursor = false;
        }
    }

    /// <summary>Uzun süren işi arka planda yapar; bitene kadar sayfanın üstünü bekleme katmanıyla örter.</summary>
    protected async void RunAsync<T>(Func<Task<T>> work, Action<T> done)
    {
        var result = await Waiting.RunAsync(this, work);
        if (result.Done) done(result.Value!);
    }

    /// <summary>Dialogu açar; kaydedildiyse mesajı gösterip listeyi yeniler.</summary>
    protected bool Open(EditDialog dialog)
    {
        using (dialog)
        {
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return false;
            Success(dialog.SuccessMessage);
        }

        Reload();
        return true;
    }

    /// <summary>İsteğe bağlı onaydan sonra servis işlemini çalıştırır.</summary>
    protected bool Execute(Func<Result> action, string? confirm = null)
    {
        if (confirm is not null && !Dialogs.Confirm(FindForm(), confirm)) return false;
        Cursor.Current = Cursors.WaitCursor;
        var result = action();
        Cursor.Current = Cursors.Default;
        if (!result.IsSuccess)
        {
            Dialogs.Error(FindForm(), result.Message);
            return false;
        }

        Success(result.Message);
        Reload();
        return true;
    }

    /// <summary>Raporu hazırlayıp önizlemede açar; PDF ve yazıcı çıktısı oradan alınır.</summary>
    protected void Print(Func<Result<ReportDocument>> report)
    {
        Cursor.Current = Cursors.WaitCursor;
        var document = report();
        ReportPreview.Show(FindForm(), document);
    }

    /// <summary>Seçili satır yoksa uyarır.</summary>
    protected void WithSelected<T>(DataGrid grid, Action<T> action) where T : class
    {
        if (grid.Selected<T>() is { } row) action(row);
        else Dialogs.Info(FindForm(), "Önce listeden bir kayıt seçin.");
    }

    protected void Success(string message)
    {
        if (message.Length == 0) return;
        SetStatus("✔ " + message, success: true);
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    /// <summary>Kayıt sayısı gibi kalıcı durum metni.</summary>
    protected void Idle(string text)
    {
        _idleStatus = text;
        if (!_statusTimer.Enabled) SetStatus(text, success: false);
    }

    private void SetStatus(string text, bool success)
    {
        _status.Text = text;
        _status.Appearance.BackColor = success ? Theme.SuccessBack : Theme.Background;
        _status.Appearance.ForeColor = success ? Theme.Primary : Theme.MutedText;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _statusTimer.Dispose();
        base.Dispose(disposing);
    }
}
