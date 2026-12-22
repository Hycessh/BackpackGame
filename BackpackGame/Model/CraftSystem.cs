using static BackpackGame.Model.ItemCatalog;

namespace BackpackGame.Model;

public record Recipe(ItemData First, ItemData Second, ItemData Result);
public record CraftPair(PlacedItem First, PlacedItem Second, ItemData Result);

public static class CraftSystem
{
    public static IReadOnlyList<Recipe> Recipes { get; } = Array.AsReadOnly<Recipe>(
    [
        new(Sword, Whetstone, Iron),
        new(Iron, Storm, Blade),
        new(Dagger, Mushroom, PoisonDagger),
        new(Shield, Whetstone, Spiked),
        new(Potion, Apple, BigPotion)
    ]);

    public static IEnumerable<CraftPair> FindPairs(Backpack bag)
    {
        foreach (var recipe in Recipes)
        foreach (var a in bag.Items.Where(i => i.Data == recipe.First))
        foreach (var b in bag.Neighbors(a))
            if (b.Data == recipe.Second)
                yield return new CraftPair(a, b, recipe.Result);
    }

    public static bool TryCraft(Backpack bag, PlacedItem a, PlacedItem b)
    {
        var pair = FindPairs(bag).FirstOrDefault(p =>
            (p.First == a && p.Second == b) || (p.First == b && p.Second == a));
        if (pair == null) return false;

        // Сначала проверяем место на копии сетки. При отказе даже порядок предметов сохранится.
        var free = new Backpack(bag.Width, bag.Height);
        foreach (var item in bag.Items)
            if (item != a && item != b)
                free.TryPlace(new PlacedItem(item.Data), item.X, item.Y, item.Rotated);

        var result = new PlacedItem(pair.Result);
        var anchor = pair.First.Data == Potion ? pair.Second : pair.First;
        var positions = from y in Enumerable.Range(0, bag.Height)
                        from x in Enumerable.Range(0, bag.Width)
                        orderby Math.Abs(x - anchor.X) + Math.Abs(y - anchor.Y)
                        select (x, y);
        foreach (bool rotated in new[] { anchor.Rotated, !anchor.Rotated })
        foreach (var (x, y) in positions)
        {
            if (!free.CanPlace(result, x, y, rotated)) continue;
            bag.Remove(a);
            bag.Remove(b);
            return bag.TryPlace(result, x, y, rotated);
        }
        return false;
    }
}
