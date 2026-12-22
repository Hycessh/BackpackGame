using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BackpackGame.Model;
using static BackpackGame.View.Layout;

namespace BackpackGame.View;

internal partial class GameRenderer : IDisposable
{
    private const int Ink = 0x100F21, Border = 0x66618A, Gold = 0xFFD474;
    private const int Cream = 0xFFF3DA, Muted = 0xC5C1DB, Mint = 0x71E5BA, Red = 0xFF786D;
    private readonly SpriteStore sprites = new();
    private Graphics g = null!;
    private GameModel game = null!;
    private Point mouse;
    private Drag? drag;
    private float clock;

    public void Draw(Graphics graphics, GameModel model, Point pointer, Drag? held, int focus, bool sound, ControlArea? pressed = null)
    {
        g = graphics;
        game = model;
        mouse = pointer;
        drag = held;
        g.SmoothingMode = SmoothingMode.None;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
        if (game.Phase == Phase.Menu) DrawTitle();
        else
        {
            DrawArena();
            if (game.Phase is Phase.Reward or Phase.Defeat or Phase.Victory) DrawResult();
            if (game.Paused)
            {
                Shade();
                Frame("panel_ornate", new(318, 106, 644, 524), 8);
                Label("Пауза", 640, 162, 32, Gold);
                if (game.Phase == Phase.Prep)
                    Body("Сброс вернёт вещи и монеты к началу комнаты.", 640, 590, Muted);
            }
        }
        int index = 0;
        foreach (var button in Controls(game))
        {
            bool hot = drag == null && (focus == index || (focus < 0 && button.Bounds.Contains(mouse)));
            bool down = pressed == button && button.Bounds.Contains(mouse);
            DrawButton(button, hot && button.Enabled, down, sound);
            index++;
        }
        if (game.Paused) return;
        if (drag != null) DrawDrag(drag);
        else DrawTooltip();
    }

    private void Fill(int color, int x, int y, int width, int height, int alpha = 255)
    {
        using var brush = new SolidBrush(Color.FromArgb(alpha, Color.FromArgb(color)));
        g.FillRectangle(brush, x, y, width, height);
    }

    private void Shade() => Fill(0x09091B, 0, 0, Width, Height, 196);

    private void Sprite(string id, Rectangle bounds, bool rotated = false)
    {
        var bitmap = sprites.Get(id);
        var state = g.Save();
        g.TranslateTransform(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        if (rotated) g.RotateTransform(90);
        float scale = Math.Min((float)(rotated ? bounds.Height : bounds.Width) / bitmap.Width,
            (float)(rotated ? bounds.Width : bounds.Height) / bitmap.Height);
        int w = (int)(bitmap.Width * scale), h = (int)(bitmap.Height * scale);
        g.DrawImage(bitmap, -w / 2, -h / 2, w, h);
        g.Restore(state);
    }

    private void DrawButton(ControlArea control, bool hot, bool down, bool sound)
    {
        var r = control.Bounds;
        int x = r.X + r.Width / 2;
        int shift = down ? 2 : 0;
        if (control.Action == Command.Choose)
        {
            var perk = game.Choices[control.Index];
            Frame(hot ? "panel_ornate_hover" : "panel_ornate", r, 8);
            Frame(hot ? "slot_active" : "slot", new(x - 58, r.Y + 28, 116, 116));
            Sprite(perk.Icon, new(x - 46, r.Y + 40 + shift, 92, 92));
            Label(perk.Name, x, r.Y + 180 + shift, 24, Gold, r.Width - 40);
            Body(perk.Description, x, r.Y + 262 + shift, Cream, r.Width - 54, 126);
            return;
        }

        bool exit = control.Action == Command.Exit;
        string skin = exit ? "red" : control.Gold ? "gold" : "slate";
        if (!control.Enabled) skin = "disabled";
        else if (down && !exit) skin += "_pressed";
        else if (hot) skin += "_hover";
        Frame("btn_" + skin, r);
        string text = control.Action == Command.Sound
            ? (sound ? "Звук вкл. [M]" : "Звук выкл. [M]") : control.Label;
        int color = !control.Enabled ? 0x7C7694 : control.Gold ? 0x2B1B2E : Cream;
        int? shadow = control.Gold || !control.Enabled ? null : exit ? 0x4A1620 : Ink;
        Label(text, x, r.Y + r.Height / 2 - 2 + shift, r.Height < 50 ? 16 : 24,
            color, r.Width - 24, shadow: shadow);
    }

    private void DrawTitle()
    {
        Sprite("citadel", new(0, 0, Width, Height));
        Sprite("hero", new(148, 382, 216, 216));
        Sprite("dark_knight", new(916, 346, 252, 252));
        Frame("panel_ornate", new(354, 136, 572, 438), 8);
        Sprite("pack", new(568, 30 + (int)(4 * Math.Sin(clock * 2)), 144, 144));
        Label("РЮКЗАК ГЕРОЯ", 640, 218, 32, Gold);
        Body("Купите вещи и соедините их в рюкзаке.", 640, 298, Cream);
        Body("Пройдите пять комнат и победите рыцаря.", 640, 336, Gold);
    }

    private void DrawResult()
    {
        Shade();
        if (game.Phase == Phase.Reward)
        {
            Label($"Комната {game.Wave} пройдена", 640, 116, 32, Gold);
            Label("Выберите одно умение", 640, 176, 24, Cream);
            Sprite("coin", new(396, 208, 34, 34));
            Body($"+{game.Prize} мон.   •   В кошельке {game.Coins}   •   +8 макс. ХП", 660, 226, Gold);
            return;
        }
        bool win = game.Phase == Phase.Victory;
        Frame("panel_ornate", new(300, 128, 680, 446), 8);
        Sprite(win ? "pack" : game.Enemy.Id, new(586, 152, 108, 108));
        Label(win ? "Победа!" : game.TimedOut ? "Время вышло" : "Поражение", 640, 294, 32, win ? Gold : Red);
        Body(win ? "Рыцарь пал. Поход завершён." :
            "Поход окончен. Начать новый с первой комнаты?", 640, 350, Cream, 628);
    }

    public void Dispose()
    {
        sprites.Dispose();
        center.Dispose();
        foreach (var font in fonts.Values) font.Dispose();
        collection.Dispose();
    }
}
