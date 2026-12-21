using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace VetNexus.UI.Common;

/// <summary>Fare, kalem ya da dokunmayla imza atılan alan.</summary>
public sealed class SignaturePad : Control
{
    private readonly List<List<Point>> _strokes = [];
    private Image? _image;

    public SignaturePad()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        Cursor = Cursors.Cross;
    }

    public bool IsEmpty => _strokes.All(s => s.Count < 2);

    public void Clear()
    {
        _strokes.Clear();
        Invalidate();
    }

    /// <summary>Kayıtlı imzayı salt okunur gösterir.</summary>
    public void Show(byte[] png)
    {
        using var stream = new MemoryStream(png);
        using var source = Image.FromStream(stream);
        _image = new Bitmap(source);
        Enabled = false;
        Invalidate();
    }

    /// <summary>İmzanın PNG hâli; imza atılmamışsa boş.</summary>
    public byte[]? ToPng()
    {
        if (IsEmpty) return null;
        using var bitmap = new Bitmap(Width, Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            DrawStrokes(graphics);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) _strokes.Add([e.Location]);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button != MouseButtons.Left || _strokes.Count == 0) return;
        _strokes[^1].Add(e.Location);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var border = new Pen(Theme.Line);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        if (_image is not null)
        {
            var scale = Math.Min((Width - 8f) / _image.Width, (Height - 8f) / _image.Height);
            e.Graphics.DrawImage(_image, 4, 4, _image.Width * scale, _image.Height * scale);
            return;
        }

        if (IsEmpty) TextRenderer.DrawText(e.Graphics, "Buraya imza atın", Theme.SmallFont, ClientRectangle, Theme.MutedText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        DrawStrokes(e.Graphics);
    }

    private void DrawStrokes(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(25, 35, 90), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        foreach (var stroke in _strokes.Where(s => s.Count > 1)) graphics.DrawLines(pen, stroke.ToArray());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _image?.Dispose();
        base.Dispose(disposing);
    }
}
