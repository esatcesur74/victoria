using Godot;
using Sim.Integration;
using System.Text.Json;

namespace Victoria.UI;

/// The world map of a new game: every city that can be governed stands on it with its name and its difficulty.
public partial class StartMap : PaintedSheet
{
    /// The city whose page is open; empty until one is pressed.
    public string Chosen = "";
    public Action<string>? Picked;
    public override float MaxZoom => 5.2f;
    protected override Vector2 Center => new(480, 300);

    /// The part of the window that the page on the right leaves free.
    private const float Page = 440;
    private static readonly Vector2 Plate = new(118, 42);
    private readonly List<(string Text, Vector2 At, float Size, float Bend, float Angle, float Length)> names = [];
    private readonly List<(string Id, string Name, int Level, Vector2 At)> cities = [];
    private Rect2[] plates = [];
    public Rect2 PlateOf(string id) => plates[cities.FindIndex(c => c.Id == id)];
    private Image realms = null!;
    private Vector2 pressed;
    private string over = "";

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
        Lay("world.jpg", map, DrawInk, _ => { });
        MouseFilter = MouseFilterEnum.Stop;
        paint.SetShaderParameter("home", 0f);
        // All cities at once, as close as they allow.
        var (from, to) = (cities[0].At, cities[0].At);
        foreach (var c in cities) (from, to) = (from.Min(c.At), to.Max(c.At));
        var free = new Vector2(Size.X - Page, Size.Y);
        Look((from + to) / 2, new(free.X / 2, free.Y * .52f), Math.Min((free.X - 190) / (to.X - from.X), (free.Y - 330) / (to.Y - from.Y)) / Zoom);
    }

    public void Choose(string id)
    {
        Chosen = id;
        ink.QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel) Wheel(wheel.Position, wheel.ButtonIndex == MouseButton.WheelUp);
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
        {
            Drag(b.Pressed);
            if (b.Pressed) pressed = b.Position;
            // A hand that moved the sheet has not chosen anything.
            else if (over != "" && b.Position.DistanceTo(pressed) < 6) { Choose(over); Picked?.Invoke(over); }
        }
        else if (e is InputEventMouseMotion m) Point(m.Position, m.Relative);
    }

    public override void Point(Vector2 at, Vector2 moved)
    {
        Follow(at, moved);
        var now = "";
        for (var i = 0; i < cities.Count && plates.Length == cities.Count; i++)
            if (plates[i].HasPoint(at) || Screen(cities[i].At).DistanceTo(at) < 11) now = cities[i].Id;
        if (now == over) return;
        over = now;
        MouseDefaultCursorShape = over == "" ? CursorShape.Arrow : CursorShape.PointingHand;
        ink.QueueRedraw();
    }

    /// The land the city belongs to lights up with it.
    private float Land(Vector2 at)
    {
        var p = at * realms.GetWidth() / Paper.X;
        return Mathf.Round(realms.GetPixel((int)Mathf.Clamp(p.X, 0, realms.GetWidth() - 1), (int)Mathf.Clamp(p.Y, 0, realms.GetHeight() - 1)).R * 255);
    }

    /// Every plate takes the free place nearest to its city; the crowded cities choose first.
    private void Arrange()
    {
        var dots = cities.Select(c => Screen(c.At)).ToArray();
        var window = new Rect2(Vector2.Zero, Size).Grow(-8);
        plates = new Rect2[dots.Length];
        var taken = new List<Rect2>();
        foreach (var i in Enumerable.Range(0, dots.Length).OrderByDescending(i => dots.Sum(d => 1 / (40 + d.DistanceTo(dots[i])))))
        {
            var (best, cost) = (new Rect2(), float.MaxValue);
            foreach (var way in Places)
            {
                var box = new Rect2((dots[i] + way - Plate / 2).Round(), Plate);
                var toll = way.Length() + taken.Sum(t => t.Grow(5).Intersection(box).Area) * 4 + dots.Count(d => box.Grow(9).HasPoint(d)) * 900
                    // Neighbours part: the northern one of two takes the north.
                    + dots.Where(d => d != dots[i] && d.DistanceTo(dots[i]) < 60).Sum(d => 60 * Mathf.Max(0, (d - dots[i]).Normalized().Dot(way.Normalized())))
                    + (window.HasPoint(dots[i]) && !window.Encloses(box) ? 600 : 0);
                if (toll < cost) (best, cost) = (box, toll);
            }
            plates[i] = best;
            taken.Add(best);
        }
    }

    /// Where a plate may stand, measured from the city: beside, above and below it, and further out.
    private static readonly Vector2[] Places = [.. from far in new[] { 1f, 1.5f, 2.1f, 2.8f } from turn in Enumerable.Range(0, 24)
        let d = Vector2.FromAngle(turn * Mathf.Tau / 24) select d * new Vector2(Plate.X * .5f + 18, Plate.Y * .5f + 16) * far * (1 + .22f * Mathf.Abs(Mathf.Sin(2 * turn * Mathf.Tau / 24)))];

    private void DrawInk(CanvasItem g)
    {
        Arrange();
        paint.SetShaderParameter("hovered", over != "" ? Land(cities.First(c => c.Id == over).At) : 0f);
        paint.SetShaderParameter("home", Chosen != "" ? Land(cities.First(c => c.Id == Chosen).At) : 0f);
        foreach (var n in names)
        {
            var size = Mathf.Clamp(n.Size * Zoom, 0, 54);
            if (size < 10) continue;
            Letters(g, Ui.Font("AB"), n.Text, Screen(n.At), n.Angle, n.Bend / Zoom, n.Length * Zoom, (int)size, new Color("1b0f07", .5f), new Color("f3e4bd", .16f));
        }
        for (var pass = 0; pass < 3; pass++)
            for (var i = 0; i < cities.Count; i++)
            {
                var (id, name, level, at) = cities[i];
                var (dot, box, lit, open) = (Screen(at), plates[i], id == over, id == Chosen);
                var color = CharacterScreen.Hard[level - 1];
                if (pass == 0)
                {
                    var end = dot.Clamp(box.Position, box.End);
                    g.DrawLine(dot, end, new Color("150b06", .8f), 3.4f, true);
                    g.DrawLine(dot, end, open || lit ? Ui.GoldLight : Ui.Gold, Ui.Thin * 1.4f, true);
                    continue;
                }
                if (pass == 2)
                {
                    if (open) for (var k = 3; k > 0; k--) g.DrawCircle(dot, 8 + k * 4, new Color("ffd98a", .1f));
                    g.DrawCircle(dot, 7, new Color("150b06"), true, -1, true);
                    g.DrawCircle(dot, 5.4f, new Color("f2dfb0"), true, -1, true);
                    g.DrawCircle(dot, 3.4f, color, true, -1, true);
                    continue;
                }
                g.DrawRect(new Rect2(box.Position + new Vector2(2, 3), box.Size), new Color(0, 0, 0, .35f));
                g.DrawRect(box, open ? new Color("4a1a1a") : lit ? new Color("33261a") : new Color("17120e", .95f));
                g.DrawRect(new Rect2(box.Position, new(4, box.Size.Y)), color);
                g.DrawRect(box, open || lit ? Ui.GoldLight : Ui.Gold.A(.6f), false, Ui.Hair);
                g.DrawString(Ui.Font("AB"), box.Position + new Vector2(14, 19), name, HorizontalAlignment.Left, box.Size.X - 18, 17, Ui.Cream);
                CharacterScreen.Level(g, box.Position + new Vector2(19, 31), level, 8);
            }
    }
}
