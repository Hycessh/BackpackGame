using static BackpackGame.Model.ItemCatalog;

namespace BackpackGame.Model;

public record Offer(PlacedItem Item, int Price)
{
    public bool Sold { get; internal set; }
}

public static class Shop
{
    public static IReadOnlyList<Offer> Open() => Array.AsReadOnly<Offer>(
    [
        new(new(Sword), 4), new(new(Dagger), 3), new(new(Shield), 4), new(new(Potion), 2),
        new(new(Whetstone), 3), new(new(Storm), 5), new(new(Mushroom), 4), new(new(Apple), 2)
    ]);
}
