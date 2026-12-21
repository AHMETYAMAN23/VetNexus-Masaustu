namespace VetNexus.UI.Common;

/// <summary>
/// Ekle/düzenle pencerelerinin temeli. Alanlar anahtarla eklenir; servis alan hatası dönerse aynı anahtarlı
/// kontrolün yanında gösterilir. Enter kaydeder, Esc kapatır.
/// </summary>
public abstract class EditDialog : Form
{
    private const int FieldWidth = 300;

    private readonly FlowLayoutPanel _fields = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 14, 8, 8), BackColor = Theme.Background
    };
    private readonly Dictionary<string, Control> _controls = [];
    private readonly ErrorProvider _errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly FlowLayoutPanel _buttons = new()
    {
        Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12, 10, 12, 10), BackColor = Theme.Surface
    };
    private readonly int _columns;
    private int _nextTab;

    /// <param name="columns">Yan yana alan sayısı.</param>
    protected EditDialog(string title, int columns = 2, int height = 0, string saveText = "Kaydet")
    {
        Theme.ApplyTo(this);
        Text = title;
        _columns = columns;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ClientSize = new Size(columns * (FieldWidth + 34) + 46, Math.Max(height, 200));
        _errors.ContainerControl = this;

        var save = Theme.Button(saveText, ButtonKind.Primary, (_, _) => Submit());
        var cancel = Theme.Button("Vazgeç", onClick: (_, _) => Close());
        cancel.DialogResult = DialogResult.Cancel;
        _buttons.Controls.Add(save);
        _buttons.Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(_fields);
        Controls.Add(_buttons);
        AutoHeight = height == 0;
    }

    private bool AutoHeight { get; }

    /// <summary>Kayıt başarılı olunca sayfada gösterilecek mesaj.</summary>
    public string SuccessMessage { get; private set; } = "";

    /// <summary>Alanları okuyup servise gönderir.</summary>
    protected abstract Result Save();

    protected TextBox TextField(string key, string label, string? value = null, bool required = false, int maxLength = 200, bool wide = false) =>
        Add(key, label, new TextBox { Text = value ?? "", MaxLength = maxLength }, required, wide);

    protected TextBox MemoField(string key, string label, string? value = null, bool required = false, int maxLength = 500, int height = 70, bool wide = true) =>
        Add(key, label, new TextBox
        {
            Text = value ?? "", MaxLength = maxLength, Multiline = true, Height = height, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical
        }, required, wide);

    protected CheckBox CheckField(string key, string text, bool value = false)
    {
        var box = new CheckBox { Text = text, Checked = value, AutoSize = false, Height = 28 };
        return Add(key, "", box);
    }

    /// <summary>Etiketi üstte olan bir alan ekler.</summary>
    protected T Add<T>(string key, string label, T control, bool required = false, bool wide = false) where T : Control
    {
        var width = wide ? _columns * FieldWidth + (_columns - 1) * 34 : FieldWidth;
        if (control is not (DateTimePicker or NumericUpDown or OptionalNumberInput)) control.Width = width;
        control.TabIndex = 0;
        control.Location = new Point(0, 22);
        control.AccessibleName = label.Length > 0 ? label : control.Text;
        var block = new Panel { Width = width + 24, Height = control.Height + 32, Margin = new Padding(0, 0, 10, 2), TabIndex = _nextTab++ };
        block.Controls.Add(control);
        if (label.Length > 0)
        {
            var caption = Theme.Label(label + (required ? " *" : ""), Theme.SmallFont, Theme.MutedText);
            caption.Location = new Point(-2, 1);
            block.Controls.Add(caption);
        }

        _fields.Controls.Add(block);
        _errors.SetIconPadding(control, 3);
        _controls[key] = control;
        return control;
    }

    /// <summary>Tam genişlikte bölüm başlığı.</summary>
    protected Label Section(string text)
    {
        var label = Theme.Label(text, Theme.SectionFont, Theme.Primary);
        label.AutoSize = false;
        label.Size = new Size(_columns * (FieldWidth + 34) - 10, 30);
        label.TextAlign = ContentAlignment.BottomLeft;
        label.Margin = new Padding(0, 4, 0, 4);
        _fields.Controls.Add(label);
        return label;
    }

    /// <summary>Tam genişlikte açıklama ya da uyarı kutusu; boş metinde gizlenir.</summary>
    protected Label Note(string text, Color? back = null)
    {
        var label = Theme.Label(text, Theme.SmallFont);
        label.AutoSize = true;
        label.MaximumSize = new Size(_columns * (FieldWidth + 34) - 24, 0);
        label.MinimumSize = new Size(_columns * (FieldWidth + 34) - 24, 0);
        label.Padding = new Padding(8, 6, 8, 6);
        label.Margin = new Padding(0, 2, 0, 8);
        label.BackColor = back ?? Theme.WarningBack;
        label.Visible = text.Length > 0;
        label.TextChanged += (_, _) => label.Visible = label.Text.Length > 0;
        _fields.Controls.Add(label);
        return label;
    }

    /// <summary>Liste gibi tam genişlikte bir kontrolü verilen yükseklikle ekler.</summary>
    protected T Host<T>(T control, int height, string key = "") where T : Control
    {
        control.Dock = DockStyle.None;
        control.Size = new Size(_columns * (FieldWidth + 34) - 24, height);
        control.Margin = new Padding(0, 2, 0, 8);
        control.TabIndex = _nextTab++;
        _fields.Controls.Add(control);
        if (key.Length > 0) _controls[key] = control;
        return control;
    }

    /// <summary>Alan altında yan yana küçük düğmeler.</summary>
    protected FlowLayoutPanel ButtonRow(params Button[] buttons)
    {
        var row = new FlowLayoutPanel { Size = new Size(_columns * (FieldWidth + 34) - 24, 42), Margin = new Padding(0, 0, 0, 4), TabIndex = _nextTab++ };
        row.Controls.AddRange(buttons);
        _fields.Controls.Add(row);
        return row;
    }

    protected Button FooterButton(string text, Action onClick)
    {
        var button = Theme.Button(text, onClick: (_, _) => onClick());
        _buttons.Controls.Add(button);
        return button;
    }

    /// <summary>Alanı bloğuyla birlikte gösterir ya da gizler.</summary>
    protected static void ShowField(Control control, bool visible)
    {
        if (control.Parent is Panel block) block.Visible = visible;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!AutoHeight) return;
        var bottom = _fields.Controls.Cast<Control>().Where(c => c.Visible).Select(c => c.Bottom).DefaultIfEmpty(0).Max();
        var limit = Screen.FromControl(this).WorkingArea.Height - 90;
        ClientSize = new Size(ClientSize.Width, Math.Min(bottom + _buttons.Height + 24, limit));
        CenterToParent();
    }

    private void Submit()
    {
        _errors.Clear();
        UseWaitCursor = true;
        Cursor.Current = Cursors.WaitCursor;
        Result result;
        try
        {
            result = Save();
        }
        finally
        {
            UseWaitCursor = false;
        }

        if (result.IsSuccess)
        {
            SuccessMessage = result.Message;
            DialogResult = DialogResult.OK;
            return;
        }

        ShowErrors(result);
    }

    private void ShowErrors(Result result)
    {
        Control? first = null;
        var unmatched = new List<string>();
        foreach (var (field, message) in result.FieldErrors)
        {
            if (_controls.TryGetValue(field, out var control) && control.Visible)
            {
                _errors.SetError(control, message);
                first ??= control;
            }
            else
            {
                unmatched.Add(message);
            }
        }

        if (first is not null)
        {
            _fields.ScrollControlIntoView(first);
            first.Focus();
        }

        if (result.FieldErrors.Count == 0) Dialogs.Error(this, result.Message);
        else if (unmatched.Count > 0) Dialogs.Error(this, string.Join(Environment.NewLine, unmatched));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _errors.Dispose();
        base.Dispose(disposing);
    }
}
