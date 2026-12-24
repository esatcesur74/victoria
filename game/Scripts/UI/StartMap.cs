using Godot;
using Sim.Integration;
using System.Text.Json;

namespace Victoria.UI;

/// The world map of a new game: every city that can be governed is a point of light in the colour of its difficulty.
/// Pressing one flies there; leaving it draws back until all of them are in sight again.
public partial class StartMap : PaintedSheet
{
    /// The city whose page is open; empty while the whole map is in sight.
    public string Chosen { get; private set; } = "";
    /// Called with the pressed city, or with nothing when the map is pressed beside the cities.
    public Action<string>? Picked;
    public override float MaxZoom => 4.2f;
    protected override Vector2 Center => new(480, 300);

    /// The part of the window that the page on the right covers.
    private const float Page = 440, Close = 3.3f;
    private readonly List<(string Text, Vector2 At, float Size, float Bend, float Angle, float Length)> names = [];
    private readonly List<(string Id, string Name, int Level, Vector2 At)> cities = [];
    private readonly Dictionary<string, float> glow = [];
    private Image realms = null!;
    private Vector2 pressed;
    private string over = "";
    private bool wide = true;

    public override void _Ready()
    {
        var map = Ui.Tex("Maps/world_realms.png");
        realms = map.GetImage();
        if (realms.IsCompressed()) realms.Decompress();
        foreach (var e in JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/world_names.json")).RootElement.EnumerateArray())
        {
            float N(string key) => e.GetProperty(key).GetSingle();
            names.Add((e.GetProperty("name").GetString()!, new(N("x"), N("y")), N("size"), N("bend"), N("angle"), N("length")));
        }
        foreach (var c in Lexicon.Cities)
            if (RouteMap.Homes.TryGetValue(c.Id, out var at)) cities.Add((c.Id, c.Name, Terms.Of(c.Id).Level, WorldSheet.Place(at[0], at[1])));
        Lay("world.jpg", map, DrawInk, DrawCities);
        MouseFilter = MouseFilterEnum.Stop;
        paint.SetShaderParameter("home", 0f);
        Rise(1.6f);
        Resized += () => { if (wide) Rise(0); };
    }

    /// All cities at once, as close as they allow.
    public void Rise(float seconds = 1.05f)
    {
        (Chosen, wide) = ("", true);
        var (from, to) = (cities[0].At, cities[0].At);
        foreach (var c in cities) (from, to) = (from.Min(c.At), to.Max(c.At));
        var room = to - from;
        Fly((from + to) / 2, Size * new Vector2(.5f, .5f), Math.Min((Size.X - 260) / room.X, (Size.Y - 380) / room.Y), seconds);
        ink.QueueRedraw();
    }

    public void Visit(string id)
    {
        (Chosen, wide) = (id, false);
        var at = cities.First(c => c.Id == id).At;
        var crowded = cities.Any(c => c.Id != id && c.At.DistanceTo(at) < 12);
        Fly(at, new((Size.X - Page) / 2, Size.Y * .52f), crowded ? MaxZoom : Close, 1.25f);
        ink.QueueRedraw();
    }

    public Vector2 DotOf(string id) => Screen(cities.First(c => c.Id == id).At);

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel)
        {
            wide = false;
            Wheel(wheel.Position, wheel.ButtonIndex == MouseButton.WheelUp);
        }
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
        {
            Drag(b.Pressed);
            if (b.Pressed) { pressed = b.Position; return; }
            // A hand that moved the sheet has not chosen anything.
            if (b.Position.DistanceTo(pressed) >= 6) wide = false;
            else if (over != Chosen || over == "") Picked?.Invoke(over);
        }
        else if (e is InputEventMouseMotion m) Point(m.Position, m.Relative);
    }

    public override void Point(Vector2 at, Vector2 moved)
    {
        Follow(at, moved);
        var (id, near) = ("", 22f);
        foreach (var c in cities) if (Screen(c.At).DistanceTo(at) is var far && far < near) (id, near) = (c.Id, far);
        if (id == over) return;
        over = id;
        MouseDefaultCursorShape = over == "" ? CursorShape.Arrow : CursorShape.PointingHand;
        ink.QueueRedraw();
    }

    /// The land the city belongs to lights up with it.
    private float Land(string id)
    {
        if (id == "") return 0;
        var p = cities.First(c => c.Id == id).At * realms.GetWidth() / Paper.X;
        return Mathf.Round(realms.GetPixel((int)Mathf.Clamp(p.X, 0, realms.GetWidth() - 1), (int)Mathf.Clamp(p.Y, 0, realms.GetHeight() - 1)).R * 255);
    }

    private void DrawInk(CanvasItem g)
    {
        paint.SetShaderParameter("hovered", over == Chosen ? 0 : Land(over));
        paint.SetShaderParameter("home", Land(Chosen));
        foreach (var n in names)
        {
            var size = Mathf.Clamp(n.Size * Zoom, 0, 60);
            if (size >= 10) Letters(g, Ui.Font("AB"), n.Text, Screen(n.At), n.Angle, n.Bend / Zoom, n.Length * Zoom, (int)size, new Color("1b0f07", .42f), new Color("f3e4bd", .12f));
        }
    }

    /// Points of light. Only the pointed and the chosen city say their name; close by, all of them do.
    private void DrawCities(CanvasItem g)
    {
        var step = Motion.On ? .14f : 1;
        foreach (var c in cities)
        {
            var (at, open, color) = (Screen(c.At), c.Id == Chosen, CharacterScreen.Hard[c.Level - 1]);
            var warm = glow[c.Id] = Mathf.Lerp(glow.GetValueOrDefault(c.Id), open || c.Id == over ? 1 : 0, step);
            var beat = Motion.On ? .5f + .5f * Mathf.Sin(clock * 2.1f + c.At.X * .07f) : .5f;
            for (var k = 5; k > 0; k--) g.DrawCircle(at, 6 + k * (3f + 1.5f * warm + 1.1f * beat), color.Lightened(.2f).A(.12f + .04f * warm), true, -1, true);
            var r = 5.4f + 2.6f * warm;
            g.DrawCircle(at, r + 3.6f, new Color("120a05", .92f), true, -1, true);
            g.DrawCircle(at, r + 1.9f, new Color("f6e6bd"), true, -1, true);
            g.DrawCircle(at, r, Color.FromHsv(color.H, Math.Min(1, color.S * 1.3f), Math.Min(1, color.V * 1.12f)), true, -1, true);
            g.DrawCircle(at - new Vector2(r, r) * .28f, r * .36f, new Color(1, 1, 1, .55f), true, -1, true);
            if (warm > .02f) g.DrawArc(at, r + 6, 0, Mathf.Tau, 64, Ui.GoldLight.A(warm), 2f, true);
            if (!open) continue;
            // Two rings run outwards from the city whose page is open.
            for (var k = 0; k < 2 && Motion.On; k++)
            {
                var wave = (clock * .45f + k * .5f) % 1;
                g.DrawArc(at, r + 8 + wave * 38, 0, Mathf.Tau, 72, Ui.GoldLight.A((1 - wave) * .85f * warm), 2.2f, true);
            }
        }
        // Names last, so that no point covers one.
        foreach (var c in cities.OrderBy(c => glow[c.Id]))
        {
            var shown = Math.Max(glow[c.Id], Mathf.SmoothStep(2.1f, 2.9f, Zoom) * .85f);
            if (shown < .03f) continue;
            var lit = glow[c.Id];
            var size = (int)Mathf.Lerp(17, 23, lit);
            // Under a close neighbour in the north the name goes below the point.
            var below = cities.Any(o => o.At.Y < c.At.Y && Screen(o.At).DistanceTo(Screen(c.At)) < 46);
            var pen = Screen(c.At) + new Vector2(-150, below ? 28 + 8 * lit : -19 - 5 * lit);
            g.DrawStringOutline(Ui.Font("AB"), pen, c.Name, HorizontalAlignment.Center, 300, size, 7, new Color("120a05", .85f * shown));
            g.DrawString(Ui.Font("AB"), pen, c.Name, HorizontalAlignment.Center, 300, size, Ui.Cream.A(shown));
            if (lit < .3f || c.Id == Chosen) continue;
            var word = Terms.Levels[c.Level - 1];
            pen = Screen(c.At) + new Vector2(-150, below ? 54 : 32);
            g.DrawStringOutline(Ui.Font("AI"), pen, word, HorizontalAlignment.Center, 300, 16, 6, new Color("120a05", .85f * lit));
            g.DrawString(Ui.Font("AI"), pen, word, HorizontalAlignment.Center, 300, 16, CharacterScreen.Hard[c.Level - 1].Lightened(.25f).A(lit));
        }
    }
}
