using VetNexus.Business.Identity;

namespace VetNexus.UI.Forms;

/// <summary>Uygulamanın giriş ekranı.</summary>
public class LoginForm : Form
{
    private readonly IAuthService _auth;
    private readonly TextBox _userName = new() { Width = 300, MaxLength = 50, AccessibleName = "Kullanıcı adı", TabIndex = 0 };
    private readonly TextBox _password = new() { Width = 300, MaxLength = 100, UseSystemPasswordChar = true, AccessibleName = "Parola", TabIndex = 1 };
    private readonly Label _error = Theme.Label("", Theme.SmallFont, Theme.Error);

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
        header.Controls.Add(new Label
        {
            Text = "VetNexus", Font = new Font("Segoe UI Semibold", 24F), ForeColor = Color.White, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
        });
        header.Controls.Add(new Label
        {
            Text = "Veteriner Klinik Otomasyonu", Font = Theme.Font, ForeColor = Theme.Selection, Dock = DockStyle.Bottom, Height = 34, TextAlign = ContentAlignment.TopCenter
        });

        var show = new CheckBox { Text = "Parolayı göster", AutoSize = true, TabIndex = 2 };
        show.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !show.Checked;
        var login = Theme.Button("Giriş yap", ButtonKind.Primary, (_, _) => Login());
        login.AutoSize = false;
        login.Size = new Size(300, 40);
        login.TabIndex = 3;
        AcceptButton = login;

        Place(Theme.Label("Kullanıcı adı"), 134);
        Place(_userName, 158);
        Place(Theme.Label("Parola"), 200);
        Place(_password, 224);
        Place(show, 258);
        _error.AutoSize = false;
        _error.Size = new Size(300, 40);
        Place(_error, 292);
        Place(login, 338);
        Controls.Add(header);
    }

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
