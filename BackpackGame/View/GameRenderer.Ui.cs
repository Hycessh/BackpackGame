using System.Drawing.Text;

namespace BackpackGame.View;

internal partial class GameRenderer
{
    private readonly PrivateFontCollection collection = new();
    private readonly Dictionary<(int Size, bool Bold), Font> fonts = [];
    private readonly StringFormat center = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    public GameRenderer()
    {
        foreach (string file in new[] { "DungeonPixel.ttf", "DungeonPixelBold.ttf" })
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", file);
            if (!File.Exists(path)) path = Path.GetFullPath(Path.Combine("Assets", file));
            if (File.Exists(path)) collection.AddFontFile(path);
        }
        foreach (bool bold in new[] { false, true })
        {
            string name = bold ? "Dungeon Pixel Bold" : "Dungeon Pixel";
            using var family = collection.Families.FirstOrDefault(f => f.Name == name) ?? new FontFamily("Consolas");
            foreach (int size in new[] { 16, 24, 32 })
                fonts[(size, bold)] = new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel);
        }
    }

    private void Label(string text, int x, int y, int size, int color, int width = 1220,
        int height = 0, bool bold = true, int? shadow = Ink)
    {
        var font = fonts[(size, bold)];
        if (size > 16 && g.MeasureString(text, font, int.MaxValue, center).Width > width)
            font = fonts[(16, bold)];
        if (height == 0) height = size * 2;
        var area = new RectangleF(x - width / 2, y - height / 2, width, height);
        if (shadow.HasValue)
        {
            using var dark = new SolidBrush(Color.FromArgb(255, Color.FromArgb(shadow.Value)));
            var offset = area;
            offset.Offset(2, 2);
            g.DrawString(text, font, dark, offset, center);
        }
        using var brush = new SolidBrush(Color.FromArgb(255, Color.FromArgb(color)));
        g.DrawString(text, font, brush, area, center);
    }

    private void Body(string text, int x, int y, int color, int width = 1220, int height = 32) =>
        Label(text, x, y, 16, color, width, height, bold: false);

    private void Frame(string name, Rectangle bounds, int border = 6) =>
        DrawNineSlice(g, sprites.Get("UI/ui_" + name), bounds, border);

    private static void DrawNineSlice(Graphics g, Bitmap sprite, Rectangle dest, int border, int scale = 2)
    {
        if (dest.Width <= 0 || dest.Height <= 0) return;
        int dx = Math.Min(border * scale, dest.Width / 2);
        int dy = Math.Min(border * scale, dest.Height / 2);
        ReadOnlySpan<int> sx = [0, border, sprite.Width - border, sprite.Width];
        ReadOnlySpan<int> sy = [0, border, sprite.Height - border, sprite.Height];
        ReadOnlySpan<int> x = [dest.Left, dest.Left + dx, dest.Right - dx, dest.Right];
        ReadOnlySpan<int> y = [dest.Top, dest.Top + dy, dest.Bottom - dy, dest.Bottom];

        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 3; col++)
        {
            var src = Rectangle.FromLTRB(sx[col], sy[row], sx[col + 1], sy[row + 1]);
            var dst = Rectangle.FromLTRB(x[col], y[row], x[col + 1], y[row + 1]);
            if (dst.Width > 0 && dst.Height > 0 && src.Width > 0 && src.Height > 0)
                g.DrawImage(sprite, dst, src, GraphicsUnit.Pixel);
        }
    }
}
