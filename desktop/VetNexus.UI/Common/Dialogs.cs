using DevExpress.XtraEditors;

namespace VetNexus.UI.Common;

/// <summary>Standart mesaj kutuları.</summary>
public static class Dialogs
{
    public static void Info(IWin32Window? owner, string message) =>
        XtraMessageBox.Show(owner, message, "VetNexus", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Error(IWin32Window? owner, string message) =>
        XtraMessageBox.Show(owner, message, "VetNexus", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(IWin32Window? owner, string message) =>
        XtraMessageBox.Show(owner, message, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
        == DialogResult.Yes;
}
