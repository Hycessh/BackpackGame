namespace BackpackGame.View;

internal class SpriteStore : IDisposable
{
    private readonly Dictionary<string, Bitmap> images = [];

    public Bitmap Get(string id)
    {
        if (images.TryGetValue(id, out var image)) return image;
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", id + ".png");
        image = File.Exists(path) ? new Bitmap(path) : Placeholder(id);
        images.Add(id, image);
        return image;
    }

    private static Bitmap Placeholder(string id)
    {
        var image = new Bitmap(16, 16);
        using var g = Graphics.FromImage(image);
        if (id is "citadel" or "dungeon")
        {
            g.Clear(Color.MidnightBlue);
            return image;
        }
        g.FillRectangle(Brushes.Black, 2, 3, 12, 11);
        g.FillRectangle(Brushes.Goldenrod, 3, 4, 10, 9);
        g.FillRectangle(Brushes.SaddleBrown, 4, 5, 8, 7);
        g.FillRectangle(Brushes.Gold, 3, 7, 10, 2);
        g.FillRectangle(Brushes.White, 7, 7, 2, 3);
        return image;
    }

    public void Dispose()
    {
        foreach (var image in images.Values) image.Dispose();
    }
}
