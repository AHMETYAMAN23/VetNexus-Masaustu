using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business.Identity;

namespace VetNexus.UI.Forms;

/// <summary>Sol menü ve içerik paneli. Menüde yalnız kullanıcının rolüne açık modüller görünür.</summary>
public class MainForm : Form
{
    private readonly IServiceProvider _services;
    private readonly IAuthService _auth;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly FlowLayoutPanel _menu = new()
    {
        Dock = DockStyle.Left, Width = 224, BackColor = Theme.Primary, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoScroll = true, Padding = new Padding(0, 6, 0, 12)
    };
    private Button? _activeButton;

    public MainForm(IServiceProvider services, IAuthService auth, ICurrentUser session)
    {
        _services = services;
        _auth = auth;
        Theme.ApplyTo(this);
        Text = "VetNexus - Veteriner Klinik Otomasyonu";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        Size = new Size(1280, 800);
        MinimumSize = new Size(1024, 640);

        Controls.Add(_content);
        Controls.Add(_menu);
        Controls.Add(BuildHeader(session.CurrentUser!));
        BuildMenu(session);
    }

    /// <summary>Kullanıcı çıkış yaptıysa giriş ekranına dönülür; pencereyi kapattıysa uygulama biter.</summary>
    public bool IsLogout { get; private set; }

    private Panel BuildHeader(SessionUser user)
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Theme.PrimaryDark };
        header.Controls.Add(new Label
        {
            Text = "VetNexus", Font = Theme.TitleFont, ForeColor = Color.White, Dock = DockStyle.Left, Width = 224, TextAlign = ContentAlignment.MiddleCenter
        });
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Padding = new Padding(0, 9, 8, 0) };
        var name = Theme.Label($"{user.DisplayName}  ·  {user.Role.Text()}", color: Color.White);
        name.Margin = new Padding(0, 7, 16, 0);
        right.Controls.Add(name);
        right.Controls.Add(Theme.Button("Parola değiştir", onClick: (_, _) =>
        {
            using var dialog = new ChangePasswordDialog(_auth);
            if (dialog.ShowDialog(this) == DialogResult.OK) Dialogs.Info(this, dialog.SuccessMessage);
        }));
        right.Controls.Add(Theme.Button("Çıkış", onClick: (_, _) =>
        {
            _auth.Logout();
            IsLogout = true;
            Close();
        }));
        header.Controls.Add(right);
        return header;
    }

    private void BuildMenu(ICurrentUser session)
    {
        foreach (var entry in Navigation.Entries)
        {
            if (entry is null)
            {
                _menu.Controls.Add(new Panel { Size = new Size(184, 1), BackColor = Theme.Selection, Margin = new Padding(20, 8, 20, 8) });
                continue;
            }

            if (entry.Permission is { } permission && !session.Can(permission)) continue;
            var button = new Button
            {
                Text = $"{entry.Icon}   {entry.Title}", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(206, 34), Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Theme.Primary, Padding = new Padding(14, 0, 0, 0),
                Cursor = Cursors.Hand, UseMnemonic = false, AccessibleName = entry.Title
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Theme.PrimaryDark;
            button.Click += (_, _) => Show(entry.Page, button);
            _menu.Controls.Add(button);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _menu.Controls.OfType<Button>().FirstOrDefault()?.PerformClick();
    }

    private void Show(Type pageType, Button button)
    {
        if (_activeButton is not null) _activeButton.BackColor = Theme.Primary;
        _activeButton = button;
        button.BackColor = Theme.Accent;
        Navigate(pageType);
    }

    private void Navigate(Type pageType)
    {
        _content.SuspendLayout();
        var previous = _content.Controls.Cast<Control>().ToList();
        _content.Controls.Clear();
        foreach (var control in previous) control.Dispose();
        _content.Controls.Add((ModulePage)_services.GetRequiredService(pageType));
        _content.ResumeLayout();
    }
}
