using Godot;

namespace Victoria.UI;

/// Painted maps: the sanjaks around Izmir, and zoomed out, the Old World in 1600.
public partial class MapScreen : Control
{
    public Sim.Core.SimState State = null!;
    public Action? Closed;
    public Action<bool>? WorldChanged;
    public Action<bool, Action>? Travel;
    public bool World { get; private set; }

    private AegeanSheet provinces = null!;
    private WorldSheet sheet = null!;
    private Ornament ink = null!;
    private PaintedSheet Current => World ? sheet : provinces;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        provinces = this.Add(new AegeanSheet { State = State });
        sheet = this.Add(new WorldSheet { State = State, Visible = false });
        ink = this.Add(new Ornament { Paint = DrawZoom });
        ink.FullRect();
    }

    private void Go(bool world)
    {
        if (Travel != null) Travel(world, () => ShowWorld(world));
        else ShowWorld(world);
    }

    /// The sheet of the sanjaks covers the Aegean only; the other cities go straight to the world.
    private bool Aegean => State.CityId is "izmir_1600" or "bursa_1600" or "selanik_1600" or "istanbul_1600";

    public void ShowWorld(bool world)
    {
        world |= !Aegean;
        if (World == world) return;
        World = world;
        sheet.State = provinces.State = State;
        sheet.Visible = world;
        provinces.Visible = !world;
        Current.Enter();
        WorldChanged?.Invoke(world);
        ink.QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                Turn(b.Position, b.ButtonIndex == MouseButton.WheelUp);
                AcceptEvent();
                return;
            }
            if (b.ButtonIndex == MouseButton.Left)
            {
                if (Current.AtHome(b.Position)) { if (World && Aegean) Go(false); else Closed?.Invoke(); return; }
                if (World && ZoomBar.Grow(6).HasPoint(b.Position)) { sheet.Wheel(new Vector2(Ui.W, Ui.H) / 2, b.Position.Y < ZoomBar.GetCenter().Y); return; }
            }
            Current.Drag(b.ButtonIndex is MouseButton.Left or MouseButton.Middle);
        }
        else if (e is InputEventMouseButton { Pressed: false }) Current.Drag(false);
        else if (e is InputEventMouseMotion m) Current.Point(m.Position, m.Relative);
    }

    /// Past its last step the wheel leads on: from the world to the provinces, from the provinces to the city.
    private void Turn(Vector2 at, bool inward)
    {
        if (!World && !inward && provinces.Whole) Go(true);
        else if (!Current.Wheel(at, inward)) { if (World && Aegean) Go(false); else Closed?.Invoke(); }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key || !Visible) return;
        if (key.Keycode == Key.Escape) { Closed?.Invoke(); GetViewport().SetInputAsHandled(); }
    }

    // The knob follows the sheet while it glides.
    public override void _Process(double delta) { if (World && Visible) ink.QueueRedraw(); }

    private static readonly Rect2 ZoomBar = new(22, 360, 24, 220);

    /// Vertical zoom scale on the left: sanjaks at the top, the Old World at the bottom.
    private void DrawZoom(CanvasItem g)
    {
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (!World) return;
        var x = ZoomBar.Position.X + ZoomBar.Size.X / 2;
        var top = ZoomBar.Position.Y + 28;
        var bottom = ZoomBar.End.Y - 28;
        g.DrawRect(new Rect2(ZoomBar.Position - new Vector2(6, 6), ZoomBar.Size + new Vector2(12, 12)), new Color("17120e", .85f));
        g.DrawRect(new Rect2(ZoomBar.Position - new Vector2(6, 6), ZoomBar.Size + new Vector2(12, 12)), Ui.Gold.A(.45f), false, 1);
        g.DrawLine(new(x, top), new(x, bottom), Ui.Track, 2);
        foreach (var t in new[] { 0f, .33f, .66f, 1f }) g.DrawLine(new(x - 4, Mathf.Lerp(top, bottom, t)), new(x + 4, Mathf.Lerp(top, bottom, t)), Ui.RuleColor.A(.6f), 1);
        var here = Mathf.Lerp(bottom, top, (sheet.Zoom - 1) / (sheet.MaxZoom - 1));
        g.DrawLine(new(x, here), new(x, bottom), Ui.Gold, 2);
        g.DrawDiamond(new(x, here), 11, new("e9d2a0"));
        var font = Ui.Font("AR");
        g.DrawString(font, new(ZoomBar.Position.X, ZoomBar.Position.Y + 16), "+", HorizontalAlignment.Center, ZoomBar.Size.X, 20, Ui.Gold);
        g.DrawString(font, new(ZoomBar.Position.X, ZoomBar.End.Y - 4), "–", HorizontalAlignment.Center, ZoomBar.Size.X, 20, Ui.Gold);
    }
}
