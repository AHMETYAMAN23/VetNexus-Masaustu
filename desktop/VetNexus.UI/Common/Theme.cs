using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace VetNexus.UI.Common;

public enum ButtonKind { Primary, Secondary, Danger }

/// <summary>Bütün formların ortak DevExpress teması, renkleri ve yazı tipleri. Palet web uygulamasından alınmıştır.</summary>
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

    /// <summary>Elle atılan imzanın mürekkebi.</summary>
    public static readonly Color Ink = Color.FromArgb(25, 35, 90);

    public static readonly Font Font = new("Segoe UI", 10F);
    public static readonly Font BoldFont = new("Segoe UI", 10F, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 9F);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 16F);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 11F);
    public static readonly Font NumberFont = new("Segoe UI Semibold", 20F);
    public static readonly Font BrandFont = new("Segoe UI Semibold", 24F);

    public static readonly Icon AppIcon = new(Resource("vetnexus.ico"));

    /// <summary>Koyu zemin üzerinde kullanılan logo.</summary>
    public static readonly Image LightLogo = Image.FromStream(Resource("logo-light.png"));

    private static Stream Resource(string name) => typeof(Theme).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"Gömülü dosya yok: {name}");

    /// <summary>Uygulama açılırken bir kez çağrılır.</summary>
    public static void Initialize()
    {
        WindowsFormsSettings.DefaultFont = Font;
        WindowsFormsSettings.DefaultMenuFont = Font;
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        TurkishLocalizer.Register();
    }

    public static void ApplyTo(XtraForm form)
    {
        form.Appearance.BackColor = Background;
        form.Appearance.ForeColor = Text;
        form.Appearance.Options.UseBackColor = form.Appearance.Options.UseForeColor = true;
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.IconOptions.Icon = AppIcon;
    }

    public static SimpleButton Button(string text, ButtonKind kind = ButtonKind.Secondary, EventHandler? onClick = null)
    {
        var button = new SimpleButton
        {
            Text = text, AutoSize = true, MinimumSize = new Size(90, 34), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand, AllowHtmlDraw = DefaultBoolean.False
        };
        if (kind != ButtonKind.Secondary)
        {
            button.Appearance.BackColor = kind == ButtonKind.Danger ? Error : Primary;
            button.Appearance.ForeColor = Color.White;
            button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = true;
            // Kapalı düğme renkli kalırsa yazısı okunmaz ve basılabilir sanılır.
            button.EnabledChanged += (_, _) => button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = button.Enabled;
        }

        if (onClick is not null) button.Click += onClick;
        return button;
    }

    public static LabelControl Label(string text, Font? font = null, Color? color = null)
    {
        var label = new LabelControl { Text = text, UseMnemonic = false, AllowHtmlString = false };
        label.Appearance.Font = font ?? Font;
        label.Appearance.ForeColor = color ?? Text;
        label.Appearance.Options.UseFont = label.Appearance.Options.UseForeColor = true;
        return label;
    }
}
