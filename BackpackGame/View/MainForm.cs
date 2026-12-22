using System.Diagnostics;
using ScreenLayout = BackpackGame.View.Layout;
using BackpackGame.Model;

namespace BackpackGame.View;

public class MainForm : Form
{
    private readonly GameModel game = new();
    private readonly GameSounds sounds = new();
    private readonly GameRenderer renderer = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private Point mouse = new(-1, -1);
    private Drag? drag;
    private ControlArea? pressed;
    private int focus = -1;
    private float ScaleFactor => Math.Min((float)ClientSize.Width / ScreenLayout.Width, (float)ClientSize.Height / ScreenLayout.Height);
    private float LeftEdge => (ClientSize.Width - ScreenLayout.Width * ScaleFactor) / 2;
    private float TopEdge => (ClientSize.Height - ScreenLayout.Height * ScaleFactor) / 2;

    public MainForm()
    {
        Text = "Рюкзак Героя";
        DoubleBuffered = true;
        ResizeRedraw = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        MinimumSize = new Size(800, 490);
        var area = Screen.PrimaryScreen!.WorkingArea;
        int width = Math.Min(ScreenLayout.Width, Math.Min(area.Width - 48, (area.Height - 84) * 16 / 9));
        ClientSize = new Size(width, width * 9 / 16);
        timer.Tick += (_, _) => TickFrame();
        timer.Start();
    }

    private void TickFrame()
    {
        float dt = Math.Min(0.1f, (float)clock.Elapsed.TotalSeconds);
        clock.Restart();
        var before = game.Phase;
        game.Update(dt);
        if (game.Phase != before) ClearInput();
        var events = game.ReadEvents().ToArray();
        sounds.Update(game, events, dt);
        renderer.Update(game, dt, events);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.FromArgb(12, 10, 25));
        if (ScaleFactor <= 0) return;
        g.TranslateTransform(LeftEdge, TopEdge);
        g.ScaleTransform(ScaleFactor, ScaleFactor);
        g.SetClip(new Rectangle(0, 0, ScreenLayout.Width, ScreenLayout.Height));
        renderer.Draw(g, game, mouse, drag, focus, sounds.Enabled, pressed);
    }

    private void UpdatePointer(MouseEventArgs e)
    {
        focus = -1;
        mouse = new Point((int)((e.X - LeftEdge) / ScaleFactor), (int)((e.Y - TopEdge) / ScaleFactor));
        bool active = ScreenLayout.Controls(game).Any(c => c.Enabled && c.Bounds.Contains(mouse)) ||
            ScreenLayout.UnderMouse(game, mouse) != null;
        Cursor = active || drag != null ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseMove(MouseEventArgs e) => UpdatePointer(e);
    protected override void OnMouseLeave(EventArgs e) => mouse = new(-1, -1);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        UpdatePointer(e);
        if (e.Button == MouseButtons.Right) Rotate();
        if (e.Button != MouseButtons.Left) return;
        pressed = ScreenLayout.Controls(game).FirstOrDefault(c => c.Enabled && c.Bounds.Contains(mouse));
        if (game.Phase != Phase.Prep || ScreenLayout.UnderMouse(game, mouse) is not { } item) return;
        var grab = Point.Empty;
        if (game.Hero.Bag.Items.Contains(item))
            grab = new((mouse.X - ScreenLayout.Grid.X) / ScreenLayout.Cell - item.X,
                (mouse.Y - ScreenLayout.Grid.Y) / ScreenLayout.Cell - item.Y);
        drag = new Drag(item, grab);
        Capture = true;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        UpdatePointer(e);
        if (drag != null)
        {
            var cell = drag.CellAt(mouse);
            var offer = game.FindOffer(drag.Item);
            if (offer != null && ScreenLayout.UnderMouse(game, mouse) == drag.Item) game.Buy(offer);
            else if (ScreenLayout.Tray.Contains(mouse)) game.ReturnToTray(drag.Item);
            else game.Drop(drag.Item, cell.X, cell.Y, drag.Rotated);
        }
        else if (pressed != null && pressed.Bounds.Contains(mouse))
        {
            Execute(pressed);
            return;
        }
        ClearInput();
    }

    private void Rotate()
    {
        if (drag != null) drag.Rotated = !drag.Rotated;
        else if (ScreenLayout.UnderMouse(game, mouse) is { } item) game.Rotate(item);
    }

    private void ClearInput()
    {
        drag = null;
        pressed = null;
        focus = -1;
        Capture = false;
    }

    protected override void OnDeactivate(EventArgs e)
    {
        ClearInput();
        if (!game.Paused && game.Phase == Phase.Battle) game.TogglePause();
        base.OnDeactivate(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var buttons = ScreenLayout.Controls(game).ToArray();
        switch (keyData)
        {
            case Keys.Escape:
                ClearInput();
                game.TogglePause();
                break;
            case Keys.M:
                sounds.Toggle();
                break;
            case Keys.R:
                Rotate();
                break;
            case Keys.Tab:
            case Keys.Right:
            case Keys.Down:
                do focus = (focus + 1) % buttons.Length;
                while (!buttons[focus].Enabled);
                break;
            case Keys.Up:
            case Keys.Left:
                do focus = (Math.Max(0, focus) + buttons.Length - 1) % buttons.Length;
                while (!buttons[focus].Enabled);
                break;
            case Keys.Enter when drag == null:
                Execute(focus < 0 ? buttons.First(b => b.Enabled) : buttons[focus]);
                break;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
        return true;
    }

    private void Execute(ControlArea control)
    {
        ClearInput();
        if (!control.Enabled) return;
        switch (control.Action)
        {
            case Command.Start: game.Start(); break;
            case Command.Exit: Close(); return;
            case Command.Pause:
            case Command.Resume: game.TogglePause(); break;
            case Command.Sound: sounds.Toggle(); break;
            case Command.Undo: game.UndoPurchases(); break;
            case Command.Menu: game.Menu(); break;
            case Command.Craft: game.Craft(); break;
            case Command.Fight: game.Fight(); break;
            case Command.Speed: game.ToggleSpeed(); break;
            case Command.Choose: game.Choose(game.Choices[control.Index]); break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            renderer.Dispose();
            sounds.Dispose();
        }
        base.Dispose(disposing);
    }
}
