using System.Drawing.Imaging;
using BackpackGame.Model;
using static BackpackGame.View.Layout;

namespace BackpackGame.View;

internal partial class GameRenderer
{
    private record Popup(CombatEvent Event, float Start, int Lane);
    private readonly List<Popup> popups = [];

    public void Update(GameModel model, float dt, CombatEvent[] events)
    {
        if (model.Paused) return;
        clock += dt;
        popups.RemoveAll(p => clock - p.Start > 0.95f || model.Phase == Phase.Menu ||
            (model.Phase == Phase.Prep && p.Event.Kind is not (Effect.Craft or Effect.Buy)));
        foreach (var e in events)
        {
            if (e.Kind == Effect.Death) continue;
            var active = popups.Where(p => p.Event.Target == e.Target).ToList();
            if (active.Count >= 8) popups.Remove(active[0]);
            int lane = 0;
            while (popups.Any(p => p.Event.Target == e.Target && p.Lane == lane)) lane++;
            popups.Add(new(e, clock, lane));
        }
    }

    private void DrawArena()
    {
        Sprite("dungeon", new(0, 0, Width, Height));
        Frame("panel_dark", new(0, 0, Width, 68), 8);
        Sprite("pack", new(22, 10, 48, 48));
        Label($"Комната {game.Wave} из {EnemyFactory.LastWave}", 218, 34, 24, Cream);
        for (int n = 1; n <= EnemyFactory.LastWave; n++)
        {
            int x = 348 + n * 50;
            int color = n < game.Wave ? Mint : n == game.Wave ? Gold : Muted;
            if (n != EnemyFactory.LastWave) Fill(Border, x, 32, 50, 4);
            Frame(n == game.Wave ? "slot_active" : "slot", new(x - 20, 14, 40, 40));
            Label(n.ToString(), x, 34, 16, color);
        }
        bool prep = game.Phase == Phase.Prep;
        int time = Math.Max(0, GameModel.TimeLimit - (int)game.BattleTime);
        Label(prep ? "Подготовка" : $"До конца боя  {time} с", 764, 34, prep ? 24 : 16, Gold, 274);
        DrawStats(game.Hero, 94);
        DrawStats(game.Enemy, 902);
        DrawFighter(game.Hero, 462, -1);
        DrawFighter(game.Enemy, 818, 1);
        DrawInventory();
        DrawEffects();
    }

    private void DrawStats(Fighter fighter, int x)
    {
        Frame("panel_dark", new(x, 80, 284, 136), 8);
        Label(fighter.Name, x + 142, 110, 24, Cream, 254);
        Frame("bar_frame", new(x + 16, 128, 252, 38), 3);
        int width = 240 * fighter.Hp / fighter.MaxHp;
        string fill = fighter == game.Hero ? "bar_fill_hp" : "bar_fill_enemy";
        Frame(fill, new(x + 22, 134, width, 26), 2);
        Label($"{fighter.Hp} / {fighter.MaxHp} ХП", x + 142, 146, 16, Cream);
        Label($"Броня {fighter.Armor}", x + 80, 186, 16, 0x96D8FF);
        Label($"Яд {fighter.Poison}", x + 212, 186, 16, 0xC4EC78);
    }

    private void DrawFighter(Fighter fighter, int x, int direction)
    {
        var hit = popups.LastOrDefault(p => p.Event.Target == fighter &&
            (p.Event.Kind is Effect.Damage or Effect.Lightning or Effect.PoisonDamage ||
             p.Event.Kind == Effect.Armor && p.Event.Amount < 0));
        float age = hit == null ? 1 : clock - hit.Start;
        float force = Math.Max(0, 1 - age * 5);
        float fall = fighter.Dead ? Math.Min(1, game.DeathTime / GameModel.DeathDuration) : 0;
        var attack = popups.LastOrDefault(p => p.Event.Target != fighter && p.Event.Kind == Effect.Damage);
        if (attack != null && !fighter.Dead)
        {
            float swing = Math.Min(1, (clock - attack.Start) / 0.24f);
            x -= direction * (int)(26 * Math.Sin(swing * Math.PI));
        }
        int size = fighter.Id == "dark_knight" ? 162 : 144;
        int bob = (int)(Math.Sin(clock * 4 + direction) * 3);
        x += direction * (int)(force * 14 + fall * 44);
        Fill(Ink, x - 48, 216, 96, 9, 155);
        var r = new Rectangle(x - size / 2, 230 - size + bob, size, size);
        var state = g.Save();
        g.TranslateTransform(x, 220);
        g.RotateTransform(direction * (fall * 84 + force * 6));
        g.TranslateTransform(-x, -220);
        var bitmap = sprites.Get(fighter.Id);
        using var effects = new ImageAttributes();
        float flash = force * force * 0.58f;
        effects.SetColorMatrix(new ColorMatrix
        {
            Matrix40 = flash, Matrix41 = flash, Matrix42 = flash, Matrix33 = 1 - fall
        });
        g.DrawImage(bitmap, r, 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel, effects);
        g.Restore(state);
        if (fall > 0)
        {
            for (int n = 0; n < 14; n++)
                Fill(n % 2 == 0 ? Gold : Red, x + (int)(Math.Cos(n * 7) * fall * 88), 192 - (int)(fall * (62 + n * 5)), 6, 6);
            if (fighter == game.Enemy && game.Phase == Phase.Battle)
                for (int n = 0; n < game.Prize; n++)
                {
                    int dx = (int)((n - (game.Prize - 1) / 2f) * 34 * fall);
                    int dy = (int)(Math.Sin(fall * Math.PI) * (75 + n % 3 * 20));
                    Sprite("coin", new(x + dx - 12, 193 - dy, 24, 24));
                }
        }
    }

    private void DrawEffects()
    {
        foreach (var p in popups)
        {
            var e = p.Event;
            float age = clock - p.Start;
            int x = e.Target == game.Hero ? 466 : 814;
            if (age < 0.4f) DrawImpact(e, x, age / 0.4f);
            int color = e.Kind switch
            {
                Effect.Armor => 0x8AD9FF,
                Effect.Poison or Effect.PoisonDamage => 0xBDFA80,
                Effect.Heal => Mint,
                Effect.Damage => Red,
                _ => Gold
            };
            string number = e.Kind switch
            {
                Effect.Armor => $"{e.Amount:+0;-0} бр.",
                Effect.Poison => $"+{e.Amount} яд",
                Effect.Heal => $"+{e.Amount}",
                Effect.Craft => e.Message!,
                Effect.Buy => $"{e.Message}   -{e.Amount} мон.",
                _ => $"-{e.Amount}"
            };
            int y = 210 - (int)(age * 12) - p.Lane / 2 * 37;
            x += (e.Target == game.Hero ? 1 : -1) * (72 + p.Lane % 2 * 70);
            if (e.Kind is Effect.Craft or Effect.Buy)
            {
                x = 640;
                y = 212 - p.Lane % 5 * 28 - (int)(age * 10);
            }
            if (e.Kind == Effect.Lightning && e.Amount == 0) continue;
            Label(number, x, y, 16, color);
        }
    }

    private void DrawImpact(CombatEvent e, int x, float t)
    {
        int side = e.Target == game.Hero ? 1 : -1;
        int y = 154;
        if (e.Kind == Effect.Damage)
        {
            int length = e.Amount >= 6 ? 65 : 48;
            for (int i = -length; i <= length; i += 4)
            {
                if (i > length * (t * 6 - 1) || i < length * (t * 3 - 2)) continue;
                int dx = (int)(i * 0.7f * side);
                Fill(Red, x + dx - 5, y + i - 4, 12, 9);
                Fill(Cream, x + dx, y + i, 5, 6);
            }
            for (int i = 0; i < 9; i++)
            {
                double angle = i * 2.4;
                int dx = (int)(Math.Cos(angle) * (14 + t * 70));
                int dy = (int)(Math.Sin(angle) * t * 60 + t * t * 26);
                int size = 8 - (int)(t * 7);
                Fill(i % 2 == 0 ? Gold : Cream, x + dx, y + dy, size, size);
            }
        }
        else if (e.Kind == Effect.Lightning && t < 0.65f)
        {
            int shift = (int)(t * 8) % 2 == 0 ? 13 : -8;
            Point[] bolt = [new(x + 32, 64), new(x + shift, 104), new(x + 22 + shift, 100), new(x - 9, 167)];
            using var glow = new Pen(Color.DeepSkyBlue, 12);
            using var core = new Pen(Color.LightYellow, 5);
            g.DrawLines(glow, bolt);
            g.DrawLines(core, bolt);
            g.DrawLines(core, [bolt[1], new Point(x - 22, 111), new Point(x - 46, 147)]);
        }
        else if (e.Kind == Effect.Armor)
        {
            int offset = x + side * (43 + (int)(t * 20));
            int alpha = (int)(230 * (1 - t));
            for (int n = -4; n <= 4; n++)
            {
                int px = offset - side * n * n;
                Fill(0x49C3FA, px - 7, y + n * 10, 15, 11, alpha);
                Fill(Cream, px, y + n * 10, 5, 11, alpha);
            }
        }
        else if (e.Kind is Effect.Heal or Effect.Poison or Effect.PoisonDamage)
        {
            for (int n = 0; n < 5; n++)
            {
                int px = x - 56 + n * 28;
                int py = 194 - (int)(t * 76) - n % 3 * 15;
                if (e.Kind == Effect.Heal)
                {
                    Fill(Mint, px - 7, py - 2, 15, 5);
                    Fill(Mint, px - 2, py - 7, 5, 15);
                }
                else
                {
                    Fill(0x85CE43, px, py, 10, 10);
                    Fill(0xE2FF91, px + 2, py + 1, 4, 4);
                }
            }
        }
    }
}
