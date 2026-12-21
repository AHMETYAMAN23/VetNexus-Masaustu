namespace VetNexus.UI.Common;

/// <summary>Ana formun içerik paneline yüklenen modül sayfası: başlık, araç çubuğu, gövde ve durum satırı.</summary>
public abstract class ModulePage : UserControl
{
    private readonly Label _status = new()
    {
        Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0),
        ForeColor = Theme.MutedText, Font = Theme.SmallFont, UseMnemonic = false
    };
    private readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 6000 };
    private int _loadVersion;

    protected ModulePage(string title)
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Font;
        Padding = new Padding(20, 12, 20, 4);
        var heading = Theme.Label(title, Theme.TitleFont, Theme.Primary);
        heading.AutoSize = false;
        heading.Dock = DockStyle.Top;
        heading.Height = 44;

        Controls.Add(Body);
        Controls.Add(Toolbar);
        Controls.Add(heading);
        Controls.Add(_status);
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            SetStatus(_idleStatus, Color.Transparent);
        };
    }

    private string _idleStatus = "";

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
        if (!DesignMode) Reload();
    }

    // --- Araç çubuğu ---

    protected Button Command(string text, Action onClick, ButtonKind kind = ButtonKind.Secondary, bool visible = true, FlowLayoutPanel? bar = null)
    {
        var button = Theme.Button(text, kind, (_, _) => onClick());
        button.Visible = visible;
        (bar ?? Toolbar).Controls.Add(button);
        return button;
    }

    /// <summary>Yazma bitince (300 ms) listeyi yenileyen arama kutusu.</summary>
    protected TextBox Search(string placeholder, int width = 220, FlowLayoutPanel? bar = null, Action? onSearch = null)
    {
        var box = new TextBox { Width = width, PlaceholderText = placeholder, Margin = new Padding(0, 4, 8, 0), AccessibleName = placeholder };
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
    protected T Filter<T>(T control, int width = 170, string? label = null, FlowLayoutPanel? bar = null, Action? onChange = null) where T : Control
    {
        var target = bar ?? Toolbar;
        if (label is not null)
        {
            var caption = Theme.Label(label, Theme.SmallFont, Theme.MutedText);
            caption.Margin = new Padding(0, 9, 4, 0);
            target.Controls.Add(caption);
        }

        var changed = onChange ?? Reload;
        control.Margin = new Padding(0, 4, 8, 0);
        if (control is not CheckBox) control.Width = width;
        else control.AutoSize = true;
        switch (control)
        {
            case ComboBox combo: combo.SelectedIndexChanged += (_, _) => Changed(); break;
            case CheckBox check: check.CheckedChanged += (_, _) => Changed(); break;
            case DateTimePicker picker: picker.ValueChanged += (_, _) => Changed(); break;
        }

        target.Controls.Add(control);
        return control;

        void Changed()
        {
            if (IsHandleCreated) changed();
        }
    }

    protected static FlowLayoutPanel Bar() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 8, 0, 8), MinimumSize = new Size(0, 48)
    };

    protected static TabControl Tabs() => new() { Dock = DockStyle.Fill, Padding = new Point(14, 6) };

    protected static TabPage Tab(TabControl tabs, string title, params Control[] fillFirst)
    {
        var page = new TabPage(title) { BackColor = Theme.Background, Padding = new Padding(8) };
        page.Controls.AddRange(fillFirst);
        tabs.TabPages.Add(page);
        return page;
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

    /// <summary>Uzun süren işi arka planda yapar, bitene kadar sayfayı kilitler.</summary>
    protected async void RunAsync<T>(Func<T> work, Action<T> done)
    {
        Enabled = false;
        UseWaitCursor = true;
        try
        {
            var result = await Task.Run(work);
            if (!IsDisposed) done(result);
        }
        catch (Exception ex)
        {
            GlobalExceptionHandler.Handle(ex);
        }
        finally
        {
            if (!IsDisposed)
            {
                UseWaitCursor = false;
                Enabled = true;
            }
        }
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

    /// <summary>Seçili satır yoksa uyarır.</summary>
    protected void WithSelected<T>(DataGrid grid, Action<T> action) where T : class
    {
        if (grid.Selected<T>() is { } row) action(row);
        else Dialogs.Info(FindForm(), "Önce listeden bir kayıt seçin.");
    }

    protected void Success(string message)
    {
        if (message.Length == 0) return;
        SetStatus("✔ " + message, Theme.SuccessBack);
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    /// <summary>Kayıt sayısı gibi kalıcı durum metni.</summary>
    protected void Idle(string text)
    {
        _idleStatus = text;
        if (!_statusTimer.Enabled) SetStatus(text, Color.Transparent);
    }

    private void SetStatus(string text, Color back)
    {
        _status.Text = text;
        _status.BackColor = back == Color.Transparent ? Theme.Background : back;
        _status.ForeColor = back == Color.Transparent ? Theme.MutedText : Theme.Primary;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _statusTimer.Dispose();
        base.Dispose(disposing);
    }
}
