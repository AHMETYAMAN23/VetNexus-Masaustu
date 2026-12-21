using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;

namespace VetNexus.UI.Common;

/// <summary>
/// Ekle/düzenle pencerelerinin temeli. Alanlar anahtarla eklenir; servis alan hatası dönerse aynı anahtarlı
/// kontrolün yanında gösterilir. Enter kaydeder, Esc kapatır.
/// </summary>
public abstract class EditDialog : XtraForm
{
    private const int FieldWidth = 300;

    private readonly FlowLayoutPanel _fields = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 14, 8, 8), BackColor = Theme.Background, TabIndex = 0
    };
    private readonly Dictionary<string, Control> _controls = [];
    private readonly DXErrorProvider _errors = new();
    private readonly FlowLayoutPanel _buttons = new()
    {
        Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12, 10, 12, 10), BackColor = Theme.Surface, TabIndex = 1
    };
    private readonly int _columns;
    private readonly bool _autoHeight;
    private int _nextTab;

    /// <param name="title">Pencere başlığı.</param>
    /// <param name="columns">Yan yana alan sayısı.</param>
    /// <param name="height">Sabit yükseklik; 0 ise içeriğe göre.</param>
    /// <param name="saveText">Onay düğmesinin metni.</param>
    /// <param name="canCancel">Yalnız bilgi gösteren pencerede "Vazgeç" düğmesi gereksizdir.</param>
    protected EditDialog(string title, int columns = 2, int height = 0, string saveText = "Kaydet", bool canCancel = true)
    {
        Theme.ApplyTo(this);
        Text = title;
        _columns = columns;
        _autoHeight = height == 0;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        ClientSize = new Size(columns * (FieldWidth + 34) + 46, Math.Max(height, 200));
        _errors.ContainerControl = this;

        var save = Theme.Button(saveText, ButtonKind.Primary, (_, _) => Submit());
        var cancel = Theme.Button("Vazgeç");
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Visible = canCancel;
        _buttons.Controls.Add(save);
        _buttons.Controls.Add(cancel);
        AcceptButton = save;
        // Gizli düğme Esc ile basılamaz; yalnız bilgi gösteren pencereyi Esc de onay düğmesiyle kapatır.
        CancelButton = canCancel ? cancel : save;
        Controls.Add(_fields);
        Controls.Add(_buttons);
    }

    private int FullWidth => _columns * (FieldWidth + 34) - 24;

    /// <summary>Kayıt başarılı olunca sayfada gösterilecek mesaj.</summary>
    public string SuccessMessage { get; private set; } = "";

    /// <summary>Alanları okuyup servise gönderir.</summary>
    protected abstract Result Save();

    protected TextEdit TextField(string key, string label, string? value = null, bool required = false, int maxLength = 200, bool wide = false)
    {
        var box = new TextEdit { Text = value ?? "" };
        box.Properties.MaxLength = maxLength;
        return Add(key, label, box, required, wide);
    }

    protected MemoEdit MemoField(string key, string label, string? value = null, bool required = false, int maxLength = 500, int height = 70, bool wide = true)
    {
        var box = new MemoEdit { Text = value ?? "", Height = height };
        box.Properties.MaxLength = maxLength;
        return Add(key, label, box, required, wide);
    }

    protected CheckEdit CheckField(string key, string text, bool value = false) =>
        Add(key, "", new CheckEdit { Text = text, Checked = value, Height = 28 }, wide: TextRenderer.MeasureText(text, Theme.Font).Width + 30 > FieldWidth);

    /// <summary>Etiketi üstte olan bir alan ekler.</summary>
    protected T Add<T>(string key, string label, T control, bool required = false, bool wide = false) where T : Control
    {
        var width = wide ? _columns * FieldWidth + (_columns - 1) * 34 : FieldWidth;
        if (control is not (DateEdit or SpinEdit)) control.Width = width;
        control.TabIndex = 0;
        control.Location = new Point(0, 22);
        control.AccessibleName = label.Length > 0 ? label : control.Text;
        var block = new Panel { Width = width + 24, Height = control.Height + 32, Margin = new Padding(0, 0, 10, 2), TabIndex = _nextTab++ };
        block.Controls.Add(control);
        if (label.Length > 0)
        {
            var caption = Theme.Label(label + (required ? " *" : ""), Theme.SmallFont, Theme.MutedText);
            caption.Location = new Point(1, 2);
            block.Controls.Add(caption);
        }

        _fields.Controls.Add(block);
        _controls[key] = control;
        return control;
    }

    /// <summary>Tam genişlikte bölüm başlığı.</summary>
    protected LabelControl Section(string text)
    {
        var label = Theme.Label(text, Theme.SectionFont, Theme.Primary);
        label.AutoSizeMode = LabelAutoSizeMode.None;
        label.Size = new Size(FullWidth, 28);
        label.Margin = new Padding(0, 6, 0, 4);
        _fields.Controls.Add(label);
        return label;
    }

    /// <summary>Tam genişlikte açıklama ya da uyarı kutusu; boş metinde gizlenir.</summary>
    protected LabelControl Note(string text, Color? back = null)
    {
        var label = Theme.Label(text, Theme.SmallFont);
        label.AutoSizeMode = LabelAutoSizeMode.None;
        label.Width = FullWidth;
        label.Padding = new Padding(8, 6, 8, 6);
        label.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        label.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        label.Appearance.Options.UseTextOptions = true;
        label.Margin = new Padding(0, 2, 0, 8);
        label.Appearance.BackColor = back ?? Theme.WarningBack;
        label.Appearance.Options.UseBackColor = true;
        label.TextChanged += (_, _) => FitNote(label);
        FitNote(label);
        _fields.Controls.Add(label);
        return label;
    }

    private static void FitNote(LabelControl label)
    {
        var size = TextRenderer.MeasureText(label.Text, Theme.SmallFont, new Size(label.Width - 24, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        label.Height = size.Height + 16;
        label.Visible = label.Text.Length > 0;
    }

    /// <summary>Liste gibi tam genişlikte bir kontrolü verilen yükseklikle ekler.</summary>
    protected T Host<T>(T control, int height, string key = "") where T : Control
    {
        control.Dock = DockStyle.None;
        control.Size = new Size(FullWidth, height);
        control.Margin = new Padding(0, 2, 0, 8);
        control.TabIndex = _nextTab++;
        _fields.Controls.Add(control);
        if (key.Length > 0) _controls[key] = control;
        return control;
    }

    /// <summary>Alan altında yan yana küçük düğmeler.</summary>
    protected FlowLayoutPanel ButtonRow(params SimpleButton[] buttons)
    {
        var row = new FlowLayoutPanel { Size = new Size(FullWidth, 42), Margin = new Padding(0, 0, 0, 4), TabIndex = _nextTab++ };
        row.Controls.AddRange(buttons);
        _fields.Controls.Add(row);
        return row;
    }

    protected SimpleButton FooterButton(string text, Action onClick)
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
        if (!_autoHeight) return;
        var bottom = _fields.Controls.Cast<Control>().Where(c => c.Visible).Select(c => c.Bottom).DefaultIfEmpty(0).Max();
        var limit = Screen.FromControl(this).WorkingArea.Height - 90;
        ClientSize = new Size(ClientSize.Width, Math.Min(bottom + _buttons.Height + 24, limit));
        CenterToParent();
    }

    private void Submit()
    {
        _errors.ClearErrors();
        Cursor.Current = Cursors.WaitCursor;
        Result result;
        try
        {
            result = Save();
        }
        finally
        {
            Cursor.Current = Cursors.Default;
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

        // Yalnız BaseEdit hata simgesini kendi gösterir; liste gibi kontrollerin hatası mesajla bildirilir.
        unmatched.AddRange(result.FieldErrors.Where(p => _controls.TryGetValue(p.Key, out var c) && c.Visible && c is not BaseEdit).Select(p => p.Value));
        if (result.FieldErrors.Count == 0) Dialogs.Error(this, result.Message);
        else if (unmatched.Count > 0) Dialogs.Error(this, string.Join(Environment.NewLine, unmatched));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _errors.Dispose();
        base.Dispose(disposing);
    }
}
