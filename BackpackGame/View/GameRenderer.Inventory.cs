using BackpackGame.Model;
using static BackpackGame.View.Layout;

namespace BackpackGame.View;

internal partial class GameRenderer
{
    private void DrawInventory()
    {
        Frame("panel_dark", new(24, 244, 556, 418), 8);
        Label("Рюкзак", 112, 280, 24, Cream);
        Body("4×3", 210, 280, Muted);
        Label("Запас", 514, 280, 16, Muted);
        DrawReserve();
        for (int n = 0; n < game.Hero.Perks.Count; n++)
        {
            var r = PerkIcon(n);
            Frame(r.Contains(mouse) ? "slot_active" : "slot", r);
            Sprite(game.Hero.Perks[n].Icon, Rectangle.Inflate(r, -6, -6));
        }
        DrawBag(game.Hero.Bag, Grid);
        Frame("panel_dark", new(600, 244, 656, 418), 8);
        if (game.Phase == Phase.Prep) DrawShop();
        else
        {
            Label("Рюкзак противника", 928, 280, 24, Cream);
            DrawBag(game.Enemy.Bag, EnemyGrid);
        }
    }

    private static Point Middle(PlacedItem item) =>
        new(Grid.X + item.X * Cell + item.Width * Cell / 2, Grid.Y + item.Y * Cell + item.Height * Cell / 2);

    private void DrawBag(Backpack bag, Point origin)
    {
        for (int x = 0; x < bag.Width; x++)
        for (int y = 0; y < bag.Height; y++)
        {
            int left = origin.X + x * Cell, top = origin.Y + y * Cell;
            if (bag.At(x, y) is not { } item || item == drag?.Item)
                Frame("slot", new(left + 3, top + 3, Cell - 6, Cell - 6));
        }
        foreach (var item in bag.Items)
        {
            if (item == drag?.Item) continue;
            var r = new Rectangle(origin.X + item.X * Cell + 3, origin.Y + item.Y * Cell + 3,
                item.Width * Cell - 6, item.Height * Cell - 6);
            Frame(r.Contains(mouse) && drag == null ? "slot_active" : "slot", r);
            Sprite(item.Data.Id, Rectangle.Inflate(r, -11, -11), item.Rotated);
            if (game.Phase != Phase.Prep && item.Data.Cooldown > 0)
            {
                Frame("bar_frame", new(r.X + 6, r.Bottom - 16, r.Width - 12, 12), 3);
                Frame("bar_fill_hp", new(r.X + 10, r.Bottom - 13, (int)((r.Width - 20) * item.Charge), 6), 2);
            }
        }
    }

    private void DrawReserve()
    {
        for (int n = 0; n < GameModel.TraySize; n++)
        {
            var r = Slot(n);
            Frame(r.Contains(mouse) ? "slot_active" : "slot", r);
            if (n >= game.Tray.Count || game.Tray[n] == drag?.Item) continue;
            var item = game.Tray[n];
            Sprite(item.Data.Id, Rectangle.Inflate(r, -10, -10), item.Rotated);
        }
    }

    private void DrawShop()
    {
        Label("Лавка", 686, 276, 24, Cream);
        Body("По одной вещи каждого вида", 940, 276, Muted);
        Sprite("coin", new(1136, 258, 36, 36));
        Label(game.Coins.ToString(), 1200, 276, 24, Gold);
        for (int n = 0; n < game.Offers.Count; n++)
        {
            var offer = game.Offers[n];
            var r = Shelf(n);
            bool affordable = offer.Price <= game.Coins;
            bool hover = r.Contains(mouse) && !offer.Sold;
            Frame(hover ? "slot_active" : "slot", r);
            if (offer.Sold)
            {
                Body("Куплено", r.X + 73, r.Y + 44, Muted);
                continue;
            }
            Sprite(offer.Item.Data.Id, new(r.X + 14, r.Y + 10, 64, 68), offer.Item.Rotated);
            Sprite("coin", new(r.X + 94, r.Y + 12, 28, 28));
            Label(offer.Price.ToString(), r.X + 108, r.Y + 58, 24, affordable ? Gold : Red);
            if (!affordable && !hover) Fill(Ink, r.X + 10, r.Y + 9, 70, 70, 100);
        }
        var pairs = CraftSystem.FindPairs(game.Hero.Bag).ToList();
        foreach (var pair in pairs)
        {
            if (pair.First == drag?.Item || pair.Second == drag?.Item) continue;
            var a = Middle(pair.First);
            var b = Middle(pair.Second);
            using var shadow = new Pen(Color.FromArgb(120, 71, 33), 8);
            using var pen = new Pen(Color.FromArgb(255, 221, 100), 4);
            g.DrawLine(shadow, a, b);
            g.DrawLine(pen, a, b);
            Fill(Cream, (a.X + b.X) / 2 - 5, (a.Y + b.Y) / 2 - 5, 10, 10);
        }

        if (game.Hint.Length > 0) Body(game.Hint, 928, 534, Red, 612, 70);
        else if (pairs.Count == 0)
        {
            Body("Положите ингредиенты рядом в рюкзаке.", 928, 518, Gold);
            Body("Наведите на предмет, чтобы узнать рецепт.", 928, 548, Muted);
        }
        else
        {
            var recipes = pairs.Select(p => $"{p.First.Data.Name} + {p.Second.Data.Name} → {p.Result.Name}").Distinct().ToList();
            int first = recipes.Count > 3 ? (int)(clock / 3) * 3 % recipes.Count : 0;
            int count = Math.Min(3, recipes.Count);
            for (int n = 0; n < count; n++)
                Body(recipes[(first + n) % recipes.Count], 928, 534 - (count - 1) * 13 + n * 26, Gold, 616);
        }
    }

    private void DrawDrag(Drag held)
    {
        var pos = held.CellAt(mouse);
        var r = new Rectangle(Grid.X + Cell * pos.X, Grid.Y + Cell * pos.Y, held.Width * Cell, held.Height * Cell);
        if (Tray.Contains(mouse) || (mouse.X > 600 && mouse.Y > 260))
        {
            Sprite(held.Item.Data.Id, new(mouse.X - 40, mouse.Y - 40, 80, 80), held.Rotated);
            return;
        }
        int color = game.CanDrop(held.Item, pos.X, pos.Y, held.Rotated) ? 0x39EF99 : 0xFF4850;
        Fill(color, r.X, r.Y, r.Width, r.Height, 135);
        Sprite(held.Item.Data.Id, Rectangle.Inflate(r, -10, -10), held.Rotated);
    }

    private void DrawTooltip()
    {
        if (game.Phase is not (Phase.Prep or Phase.Battle)) return;
        if (Tray.Contains(mouse) && UnderMouse(game, mouse) == null)
        {
            Frame("tooltip", new(320, 168, 628, 58));
            Body("Перетащите вещь в запас. В бою она не сработает.", 634, 196, Cream);
            return;
        }
        int x = mouse.X > 640 ? mouse.X - 636 : mouse.X + 12;
        int y = Math.Clamp(mouse.Y - 90, 12, 500);
        for (int n = 0; n < game.Hero.Perks.Count; n++)
        {
            if (!PerkIcon(n).Contains(mouse)) continue;
            var perk = game.Hero.Perks[n];
            Frame("tooltip", new(x, y, 624, 134));
            Label(perk.Name, x + 312, y + 32, 24, Gold);
            Body(perk.Description, x + 312, y + 84, Cream, 590, 78);
            return;
        }
        var item = UnderMouse(game, mouse);
        if (item == null) return;
        var data = item.Data;
        var owner = game.Enemy.Bag.Items.Contains(item) ? game.Enemy : game.Hero;
        string time = data.Cooldown == 0 ? "Пассивный эффект" :
            $"Перезарядка   {owner.Cooldown(data):0.##} с";
        var lines = CraftSystem.Recipes.Where(r => r.First == data || r.Second == data || r.Result == data)
            .Select(r => $"{r.First.Name} + {r.Second.Name} → {r.Result.Name}").ToList();
        Frame("tooltip", new(x, y, 624, 144 + lines.Count * 28));
        var offer = game.FindOffer(item);
        string title = offer == null ? data.Name : $"{data.Name}   •   Цена {offer.Price}";
        Label(title, x + 312, y + 32, 24, Gold, 588);
        Body($"{item.Width}×{item.Height}      •      {time}", x + 312, y + 66, Muted);
        Body(data.Description, x + 312, y + 103, Cream);
        for (int n = 0; n < lines.Count; n++)
            Body(lines[n], x + 312, y + 142 + n * 28, Mint, 594);
    }
}
