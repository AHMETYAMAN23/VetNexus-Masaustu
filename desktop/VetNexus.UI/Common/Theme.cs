namespace VetNexus.UI.Common;

public enum ButtonKind { Primary, Secondary, Danger }

/// <summary>Bütün formların ortak renkleri, yazı tipi ve kontrol stilleri. Palet web uygulamasından alınmıştır.</summary>
public static class Theme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#1F3D2E");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#162D21");
    public static readonly Color Accent = ColorTranslator.FromHtml("#C56A4A");
    public static readonly Color Background = ColorTranslator.FromHtml("#F6F2E8");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FBF8F2");
    public static readonly Color Highlight = ColorTranslator.FromHtml("#DCE3D2");
    public static readonly Color Selection = ColorTranslator.FromHtml("#A8B9A2");
    public static readonly Color Line = ColorTranslator.FromHtml("#D5D3CA");
    public static readonly Color Text = ColorTranslator.FromHtml("#22201C");
    public static readonly Color MutedText = ColorTranslator.FromHtml("#5F625C");
    public static readonly Color Error = ColorTranslator.FromHtml("#8A1F17");
    public static readonly Color ErrorBack = ColorTranslator.FromHtml("#F2D3C4");
    public static readonly Color WarningBack = ColorTranslator.FromHtml("#F1E4C3");
    public static readonly Color SuccessBack = ColorTranslator.FromHtml("#DCE3D2");

    public static readonly Font Font = new("Segoe UI", 10F);
    public static readonly Font BoldFont = new("Segoe UI", 10F, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 9F);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 16F);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 11F);
    public static readonly Font NumberFont = new("Segoe UI Semibold", 20F);

    public static void ApplyTo(Form form)
    {
        form.Font = Font;
        form.BackColor = Background;
        form.ForeColor = Text;
        form.AutoScaleMode = AutoScaleMode.Dpi;
    }

    public static Button Button(string text, ButtonKind kind = ButtonKind.Secondary, EventHandler? onClick = null)
    {
        var button = new Button
        {
            Text = text, AutoSize = true, MinimumSize = new Size(90, 34), Padding = new Padding(8, 2, 8, 2), Margin = new Padding(0, 0, 8, 0),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseVisualStyleBackColor = false,
            BackColor = kind switch { ButtonKind.Primary => Primary, ButtonKind.Danger => Error, _ => Surface },
            ForeColor = kind == ButtonKind.Secondary ? Text : Color.White
        };
        button.FlatAppearance.BorderColor = kind == ButtonKind.Secondary ? Line : button.BackColor;
        button.FlatAppearance.MouseOverBackColor = kind == ButtonKind.Secondary ? Highlight : PrimaryDark;
        button.EnabledChanged += (_, _) => button.BackColor = !button.Enabled ? Line
            : kind switch { ButtonKind.Primary => Primary, ButtonKind.Danger => Error, _ => Surface };
        if (onClick is not null) button.Click += onClick;
        return button;
    }

    public static Label Label(string text, Font? font = null, Color? color = null) =>
        new() { Text = text, AutoSize = true, Font = font ?? Font, ForeColor = color ?? Text, UseMnemonic = false };
}
