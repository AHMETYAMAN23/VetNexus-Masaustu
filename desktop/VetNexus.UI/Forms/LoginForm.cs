using DevExpress.XtraEditors;
using VetNexus.Business.Identity;

namespace VetNexus.UI.Forms;

/// <summary>Uygulamanın giriş ekranı.</summary>
public class LoginForm : XtraForm
{
    private readonly IAuthService _auth;
    private readonly TextEdit _userName = new() { Width = 300, AccessibleName = "Kullanıcı adı", TabIndex = 0 };
    private readonly TextEdit _password = new() { Width = 300, AccessibleName = "Parola", TabIndex = 1 };
    private readonly LabelControl _error = Theme.Label("", Theme.SmallFont, Theme.Error);

    public LoginForm(IAuthService auth)
    {
        _auth = auth;
        Theme.ApplyTo(this);
        Text = "VetNexus - Giriş";
        ClientSize = new Size(400, 430);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var header = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Theme.Primary };
        header.Controls.Add(HeaderText("VetNexus", new Font("Segoe UI Semibold", 24F), Color.White, DockStyle.Fill));
        header.Controls.Add(HeaderText("Veteriner Klinik Otomasyonu", Theme.Font, Theme.Selection, DockStyle.Bottom));

        _userName.Properties.MaxLength = 50;
        _password.Properties.MaxLength = 100;
        _password.Properties.UseSystemPasswordChar = true;
        var show = new CheckEdit { Text = "Parolayı göster", Width = 300, TabIndex = 2 };
        show.CheckedChanged += (_, _) => _password.Properties.UseSystemPasswordChar = !show.Checked;
        var login = Theme.Button("Giriş yap", ButtonKind.Primary, (_, _) => Login());
        login.AutoSize = false;
        login.Size = new Size(300, 40);
        login.TabIndex = 3;
        AcceptButton = login;

        Place(Theme.Label("Kullanıcı adı"), 134);
        Place(_userName, 156);
        Place(Theme.Label("Parola"), 200);
        Place(_password, 222);
        Place(show, 260);
        _error.AutoSizeMode = LabelAutoSizeMode.None;
        _error.Size = new Size(300, 40);
        Place(_error, 292);
        Place(login, 338);
        Controls.Add(header);
    }

    private static Label HeaderText(string text, Font font, Color color, DockStyle dock) => new()
    {
        Text = text, Font = font, ForeColor = color, Dock = dock, Height = 34,
        TextAlign = dock == DockStyle.Fill ? ContentAlignment.MiddleCenter : ContentAlignment.TopCenter
    };

    private void Place(Control control, int top)
    {
        control.Location = new Point(50, top);
        Controls.Add(control);
    }

    private void Login()
    {
        _error.Text = "";
        Cursor.Current = Cursors.WaitCursor;
        var result = _auth.Login(_userName.Text, _password.Text);
        if (result.IsSuccess)
        {
            DialogResult = DialogResult.OK;
            return;
        }

        _error.Text = result.Message;
        _password.SelectAll();
        (_userName.Text.Length == 0 ? _userName : _password).Focus();
    }
}
