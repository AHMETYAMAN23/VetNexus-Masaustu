using DevExpress.XtraEditors;

namespace VetNexus.UI.Common;

/// <summary>Sayfa üstündeki özet kartları: başlık, büyük değer ve kısa açıklama.</summary>
public sealed class StatCards : FlowLayoutPanel
{
    private readonly List<(LabelControl Value, LabelControl Note)> _cards = [];

    public StatCards(params string[] titles)
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(0, 0, 0, 6);
        foreach (var title in titles)
        {
            var card = new Panel { Size = new Size(222, 92), Margin = new Padding(0, 0, 10, 6), BackColor = Theme.Surface };
            var value = Theme.Label("", Theme.NumberFont, Theme.Primary);
            var note = Theme.Label("", Theme.SmallFont, Theme.MutedText);
            Place(card, Theme.Label(title, Theme.SmallFont, Theme.MutedText), 8, 18);
            Place(card, value, 26, 36);
            Place(card, note, 66, 18);
            Controls.Add(card);
            _cards.Add((value, note));
        }
    }

    private static void Place(Panel card, LabelControl label, int top, int height)
    {
        label.AutoSizeMode = LabelAutoSizeMode.None;
        label.AutoEllipsis = true;
        label.Bounds = new Rectangle(12, top, card.Width - 20, height);
        label.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        card.Controls.Add(label);
    }

    public void Set(int index, string value, string note = "", bool alert = false)
    {
        var card = _cards[index];
        card.Value.Text = value;
        card.Value.Appearance.ForeColor = alert ? Theme.Error : Theme.Primary;
        card.Note.Text = card.Note.ToolTip = note;
    }
}
