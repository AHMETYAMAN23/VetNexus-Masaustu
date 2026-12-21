using DevExpress.XtraEditors;
using VetNexus.Business.Identity;

namespace VetNexus.UI.Forms;

public sealed class ChangePasswordDialog : EditDialog
{
    private readonly IAuthService _auth;
    private readonly TextEdit _current, _new, _again;

    public ChangePasswordDialog(IAuthService auth) : base("Parola değiştir", columns: 1)
    {
        _auth = auth;
        _current = TextField("CurrentPassword", "Mevcut parola", required: true);
        _new = TextField("NewPassword", "Yeni parola (en az 6 karakter)", required: true);
        _again = TextField("NewPasswordAgain", "Yeni parola (tekrar)", required: true);
        foreach (var box in new[] { _current, _new, _again }) box.Properties.UseSystemPasswordChar = true;
    }

    protected override Result Save() => _auth.ChangePassword(_current.Text, _new.Text, _again.Text);
}
