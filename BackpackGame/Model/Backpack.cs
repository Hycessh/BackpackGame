namespace BackpackGame.Model;

public class Backpack(int width = 6, int height = 4)
{
    private readonly List<PlacedItem> items = [];
    public int Width { get; } = width;
    public int Height { get; } = height;
    public IReadOnlyList<PlacedItem> Items => items.AsReadOnly();

    public PlacedItem? At(int x, int y) => items.FirstOrDefault(i =>
        x >= i.X && x < i.X + i.Width && y >= i.Y && y < i.Y + i.Height);

    public bool CanPlace(PlacedItem item, int x, int y, bool rotated = false)
    {
        if (item.Owner != null && item.Owner != this) return false;
        int w = rotated ? item.Data.Height : item.Data.Width;
        int h = rotated ? item.Data.Width : item.Data.Height;
        if (x < 0 || y < 0 || x > Width - w || y > Height - h) return false;

        return !items.Any(i => i != item &&
            x < i.X + i.Width && x + w > i.X && y < i.Y + i.Height && y + h > i.Y);
    }

    public bool TryPlace(PlacedItem item, int x, int y, bool rotated = false)
    {
        if (!CanPlace(item, x, y, rotated)) return false;
        if (item.Owner == null) items.Add(item);
        item.Place(this, x, y, rotated);
        return true;
    }

    public bool Rotate(PlacedItem item) =>
        item.Owner == this && TryPlace(item, item.X, item.Y, !item.Rotated);

    public bool Remove(PlacedItem item)
    {
        if (!items.Remove(item)) return false;
        item.Place(null, 0, 0, item.Rotated);
        return true;
    }

    public IEnumerable<PlacedItem> Neighbors(PlacedItem item)
    {
        if (item.Owner != this) yield break;
        foreach (var other in items)
        {
            int dx = Math.Max(item.X, other.X) - Math.Min(item.X + item.Width, other.X + other.Width);
            int dy = Math.Max(item.Y, other.Y) - Math.Min(item.Y + item.Height, other.Y + other.Height);
            if ((dx == 0 && dy < 0) || (dy == 0 && dx < 0)) yield return other;
        }
    }
}
