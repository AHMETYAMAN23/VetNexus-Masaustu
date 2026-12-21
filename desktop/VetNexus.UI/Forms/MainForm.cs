using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business.Identity;

namespace VetNexus.UI.Forms;

/// <summary>Sol menü ve içerik paneli. Menüde yalnız kullanıcının rolüne açık modüller görünür.</summary>
public class MainForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly IAuthService _auth;
    private readonly Navigator _navigator;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 240, ScrollBarMode = ScrollBarMode.Auto };

    public MainForm(IServiceProvider services, IAuthService auth, ICurrentUser session, Navigator navigator)
    {
        _services = services;
        _auth = auth;
        _navigator = navigator;
        _navigator.Requested += SelectPage;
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
        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Theme.PrimaryDark };
        header.Controls.Add(new Label
        {
            Text = "VetNexus", Font = Theme.TitleFont, ForeColor = Color.White, Dock = DockStyle.Left, Width = 180, TextAlign = ContentAlignment.MiddleLeft
        });
        header.Controls.Add(new PictureBox { Image = Theme.LightLogo, SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Left, Width = 60, Padding = new Padding(10, 8, 6, 8) });
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, Padding = new Padding(0, 9, 8, 0) };
        var name = Theme.Label($"{user.DisplayName}  ·  {user.Role.Text()}", color: Color.White);
        name.Margin = new Padding(0, 9, 16, 0);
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
        _menu.AllowItemSelection = true;
        _menu.BeginUpdate();
        foreach (var group in Navigation.Groups)
        {
            var items = group.Entries.Where(e => e.Permission is not { } p || session.Can(p))
                .Select(e => new AccordionControlElement(ElementStyle.Item) { Text = e.Title, Tag = e.Page }).ToArray();
            if (items.Length == 0) continue;
            var element = new AccordionControlElement(ElementStyle.Group) { Text = group.Title, Expanded = true };
            element.Elements.AddRange(items);
            _menu.Elements.Add(element);
        }

        _menu.EndUpdate();
        _menu.SelectedElementChanged += (_, e) =>
        {
            if (e.Element?.Tag is Type page) Navigate(page);
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_menu.Elements.FirstOrDefault()?.Elements.FirstOrDefault() is { } first) _menu.SelectedElement = first;
    }

    /// <summary>Sayfayı menüden seçer; kullanıcının menüsünde yoksa bir şey yapmaz.</summary>
    private void SelectPage(Type page)
    {
        if (_menu.Elements.SelectMany(g => g.Elements).FirstOrDefault(e => (Type?)e.Tag == page) is { } element) _menu.SelectedElement = element;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _navigator.Requested -= SelectPage;
        base.Dispose(disposing);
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
