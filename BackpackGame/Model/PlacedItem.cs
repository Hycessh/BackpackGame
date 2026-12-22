namespace BackpackGame.Model;

public class PlacedItem(ItemData data)
{
    public ItemData Data { get; } = data;
    public int X { get; private set; }
    public int Y { get; private set; }
    public bool Rotated { get; private set; }
    public int Width => Rotated ? Data.Height : Data.Width;
    public int Height => Rotated ? Data.Width : Data.Height;
    public float Charge { get; internal set; }
    internal Backpack? Owner { get; private set; }

    internal void Place(Backpack? bag, int x, int y, bool rotated)
    {
        Owner = bag;
        X = x;
        Y = y;
        Rotated = rotated;
    }
}
