using BackpackGame.Model;

namespace BackpackGame.View;

internal enum Command { Start, Exit, Pause, Resume, Menu, Craft, Fight, Speed, Choose, Undo, Sound }
internal record ControlArea(Rectangle Bounds, string Label, Command Action, bool Gold = false, int Index = 0, bool Enabled = true);

internal static class Layout
{
    public const int Width = 1280, Height = 720, Cell = 100;
    public static readonly Point Grid = new(48, 320);
    public static readonly Point EnemyGrid = new(728, 320);
    public static readonly Rectangle Tray = new(460, 316, 108, 310);
    public static Rectangle Slot(int n) => new(469, 323 + n * 100, 92, 92);
    public static Rectangle Shelf(int n) => new(624 + n % 4 * 154, 302 + n / 4 * 96, 146, 88);
    public static Rectangle PerkIcon(int n) => new(255 + n * 48, 260, 40, 40);

    public static IEnumerable<ControlArea> Controls(GameModel game)
    {
        if (game.Paused)
        {
            yield return new(new(464, 217, 352, 56), "Продолжить", Command.Resume, true);
            int y = 287;
            if (game.Phase == Phase.Prep)
            {
                yield return new(new(464, y, 352, 56), "Сбросить покупки", Command.Undo);
                y += 70;
            }
            yield return new(new(464, y, 352, 56), "Звук", Command.Sound);
            yield return new(new(464, y + 70, 352, 56), "В главное меню", Command.Menu);
            yield return new(new(464, y + 140, 352, 56), "Выйти из игры", Command.Exit);
            yield break;
        }
        switch (game.Phase)
        {
            case Phase.Menu:
                yield return new(new(474, 399, 332, 66), "Начать поход", Command.Start, true);
                yield return new(new(474, 480, 332, 56), "Выход", Command.Exit);
                yield return new(new(1008, 24, 240, 48), "Звук", Command.Sound);
                break;
            case Phase.Prep:
                bool canCraft = CraftSystem.FindPairs(game.Hero.Bag).Any();
                yield return new(new(624, 582, 296, 60), canCraft ? "Скрафтить" : "Скрафтить (0)",
                    Command.Craft, canCraft, Enabled: canCraft);
                yield return new(new(936, 582, 296, 60), "В бой!", Command.Fight, true);
                break;
            case Phase.Battle:
                yield return new(new(912, 10, 184, 44), $"Скорость  ×{game.Speed}", Command.Speed);
                break;
            case Phase.Reward:
                for (int n = 0; n < game.Choices.Count; n++)
                    yield return new(new(66 + n * 388, 266, 372, 350), game.Choices[n].Name, Command.Choose, Index: n);
                break;
            case Phase.Defeat:
            case Phase.Victory:
                yield return new(new(448, 394, 384, 62), "Новый поход", Command.Start, true);
                yield return new(new(448, 472, 384, 56), "В главное меню", Command.Menu);
                break;
        }
        if (game.Phase is Phase.Battle or Phase.Prep or Phase.Reward)
            yield return new(new(1112, 10, 136, 44), "Пауза", Command.Pause);
    }

    public static PlacedItem? UnderMouse(GameModel game, Point mouse)
    {
        if (game.Paused || game.Phase is not (Phase.Prep or Phase.Battle)) return null;
        if (mouse.X >= Grid.X && mouse.Y >= Grid.Y && mouse.X < Grid.X + game.Hero.Bag.Width * Cell)
            return game.Hero.Bag.At((mouse.X - Grid.X) / Cell, (mouse.Y - Grid.Y) / Cell);
        if (game.Phase == Phase.Battle && mouse.X >= EnemyGrid.X && mouse.Y >= EnemyGrid.Y)
            return game.Enemy.Bag.At((mouse.X - EnemyGrid.X) / Cell, (mouse.Y - EnemyGrid.Y) / Cell);
        if (game.Phase != Phase.Prep) return null;
        for (int i = 0; i < game.Offers.Count; i++)
            if (!game.Offers[i].Sold && Shelf(i).Contains(mouse)) return game.Offers[i].Item;
        for (int i = 0; i < game.Tray.Count; i++)
            if (Slot(i).Contains(mouse)) return game.Tray[i];
        return null;
    }
}

internal class Drag(PlacedItem item, Point grab)
{
    public PlacedItem Item { get; } = item;
    public bool Rotated { get; set; } = item.Rotated;
    public int Width => Rotated ? Item.Data.Height : Item.Data.Width;
    public int Height => Rotated ? Item.Data.Width : Item.Data.Height;

    public Point CellAt(Point mouse)
    {
        int x = (int)Math.Floor((mouse.X - Layout.Grid.X) / (double)Layout.Cell);
        int y = (int)Math.Floor((mouse.Y - Layout.Grid.Y) / (double)Layout.Cell);
        return Rotated == Item.Rotated ? new(x - grab.X, y - grab.Y) : new(x - grab.Y, y - grab.X);
    }
}
