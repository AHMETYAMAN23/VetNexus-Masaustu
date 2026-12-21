namespace VetNexus.UI.Forms;

public class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill };
    private readonly Panel _menu = new() { Dock = DockStyle.Left, Width = 230 };

    public MainForm()
    {
        Text = "VetNexus";
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(_content);
        Controls.Add(_menu);
    }
}
