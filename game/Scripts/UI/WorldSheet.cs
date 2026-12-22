using Godot;
using System.Text.Json;

namespace Victoria.UI;

/// The Old World in 1600: painted relief, realms that answer the pointer, and the trade lanes of Izmir.
/// Sheet units are the 1600x960 of the interface; longitude and latitude fall on them as in tools/maps/bake_world.py.
public partial class WorldSheet : Control
{
    public Sim.Core.SimState State = null!;
    public const float MaxZoom = 4.2f;
    public float Zoom { get; private set; } = 1;
    public string Realm => hovered > 0 && hovered <= names.Count ? names[hovered - 1].Text : "";

    private record Territory(string Text, Vector2 At, float Size, float Bend, float Angle, float Length);
    private record Port(string Id, string Name, float Longitude, float Latitude, Vector2 Shift);

    private static readonly Port[] Ports =
    [
        new("istanbul", "Istanbul", 28.98f, 41.01f, new(9, -4)), new("venice", "Venice", 12.34f, 45.44f, new(-9, -6)),
        new("marseille", "Marseille", 5.37f, 43.3f, new(-9, 10)), new("london", "London", -.13f, 51.51f, new(-9, 0)),
        new("amsterdam", "Amsterdam", 4.9f, 52.37f, new(9, -8)), new("alexandria", "Alexandria", 29.9f, 31.2f, new(-9, 8)),
        new("persia", "Isfahan", 51.67f, 32.65f, new(9, 4)), new("india", "Surat", 72.83f, 21.17f, new(-9, 8)),
        new("china", "Canton", 113.26f, 23.13f, new(9, 8)),
    ];

    // Longitude and latitude pairs from Izmir. Ships keep to the sea, caravans to the old roads. Representative, not surveyed.
    private static readonly Dictionary<string, float[]> Lanes = new()
    {
        ["istanbul"] = [26.2f, 38.7f, 25.7f, 39.6f, 26.2f, 40.05f, 27.6f, 40.75f, 28.9f, 40.95f],
        ["venice"] = [26.1f, 38.4f, 24.6f, 37.7f, 23.2f, 36.2f, 21.2f, 36.6f, 19.2f, 39.2f, 18.4f, 41f, 15.4f, 43.3f, 13f, 45.1f],
        ["marseille"] = [26.1f, 38.4f, 24.6f, 37.6f, 23f, 36.1f, 18f, 36.2f, 14.4f, 36.1f, 11.2f, 37.6f, 8.5f, 40.8f, 6.4f, 42.6f, 5.4f, 43.2f],
        ["london"] = [26.1f, 38.4f, 24.5f, 37.5f, 22.9f, 35.9f, 17f, 35.6f, 11.3f, 37.7f, 4f, 37.6f, -2f, 36.3f, -5.6f, 35.95f, -9.6f, 36.6f, -10.3f, 41f, -9f, 45f, -6f, 48.6f, -1.5f, 50f, 1.3f, 51f, 1.2f, 51.5f],
        ["amsterdam"] = [26.1f, 38.4f, 24.5f, 37.4f, 22.8f, 35.7f, 17f, 35.3f, 11.4f, 37.5f, 4f, 37.3f, -2f, 36f, -5.6f, 35.85f, -10f, 36.4f, -10.8f, 41f, -9.6f, 45f, -6.4f, 48.8f, -1.4f, 50.2f, 1.6f, 51f, 3.4f, 52.4f, 4.7f, 52.6f],
        ["alexandria"] = [26.2f, 38.2f, 26.4f, 37.2f, 27.4f, 36.1f, 28.6f, 34.4f, 29.7f, 31.5f],
        ["persia"] = [29.5f, 38.7f, 32.5f, 39f, 36f, 39.4f, 39.6f, 39.9f, 43.4f, 39.4f, 46.3f, 38.1f, 48.6f, 35.8f, 50.6f, 34f],
        ["india"] = [30.6f, 37.9f, 36.4f, 37.1f, 43f, 36.3f, 44.4f, 33.4f, 51.6f, 32.7f, 57f, 32f, 62f, 32.4f, 65.7f, 31.6f, 70f, 31f, 74.3f, 31.4f, 77.2f, 28.6f, 76f, 25f, 73.4f, 22.4f],
        ["china"] = [29.5f, 39f, 36f, 40f, 43f, 40f, 49f, 37.8f, 54f, 37f, 60f, 37.8f, 66.9f, 39.6f, 73f, 39.8f, 79f, 41f, 88f, 42.8f, 95f, 40.2f, 103f, 36.4f, 109f, 34.2f, 112.6f, 28f],
    };

    private static readonly Vector2 Home = Place(27.14f, 38.42f);
    private readonly List<Territory> names = [];
    private readonly ShaderMaterial paint = new();
    private readonly Dictionary<string, Vector2[]> curves = [];
    private Image realms = null!;
    private TextureRect picture = null!;
    private Ornament ink = null!, traffic = null!;
    private Vector2 offset, aimOffset, mouse;
    private float aim = 1, clock;
    private int hovered;
    private Port? port;
    private bool dragging;

    public static Vector2 Place(float longitude, float latitude) => new(236.863f + 8.15123f * longitude, 563.034f - 7.50625f * latitude);

    public override void _Ready()
    {
        this.FullRect();
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        var map = Ui.Tex("Maps/world_realms.png");
        realms = map.GetImage();
        if (realms.IsCompressed()) realms.Decompress();
        foreach (var e in JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/world_names.json")).RootElement.EnumerateArray())
        {
            float N(string key) => e.GetProperty(key).GetSingle();
            names.Add(new(e.GetProperty("name").GetString()!, new(N("x"), N("y")), N("size"), N("bend"), N("angle"), N("length")));
        }
        paint.Shader = GD.Load<Shader>("res://Art/UI/Maps/world.gdshader");
        paint.SetShaderParameter("realms", map);
        paint.SetShaderParameter("field", map);
        paint.SetShaderParameter("home", names.FindIndex(n => n.Text == "OTTOMAN EMPIRE") + 1f);
        picture = this.Add(new TextureRect { Texture = Ui.Tex("Maps/world.jpg"), Material = paint, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps });
        ink = this.Add(new Ornament { Paint = DrawInk });
        ink.FullRect();
        traffic = this.Add(new Ornament { Paint = DrawTraffic });
        traffic.FullRect();
        foreach (var (id, lane) in Lanes)
        {
            var points = new List<Vector2> { Home };
            for (var i = 0; i < lane.Length; i += 2) points.Add(Place(lane[i], lane[i + 1]));
            var end = Ports.First(p => p.Id == id);
            points.Add(Place(end.Longitude, end.Latitude));
            curves[id] = Smooth(points);
        }
        VisibilityChanged += () => SetProcess(IsVisibleInTree());
        Apply();
    }

    private static Vector2[] Smooth(List<Vector2> p)
    {
        var line = new List<Vector2>();
        for (var i = 1; i < p.Count; i++)
        {
            var n = Math.Max(2, (int)(p[i - 1].DistanceTo(p[i]) / 3));
            for (var k = 0; k < n; k++)
                line.Add(p[i - 1].CubicInterpolate(p[i], p[Math.Max(0, i - 2)], p[Math.Min(p.Count - 1, i + 1)], k / (float)n));
        }
        line.Add(p[^1]);
        return [.. line];
    }

    /// Begins close above Izmir and draws back to the whole sheet.
    public void Enter()
    {
        var near = Motion.On ? 2.6f : 1;
        Zoom = near;
        offset = Fit(new Vector2(Ui.W, Ui.H) / 2 - Home * near, near);
        aim = 1;
        aimOffset = Vector2.Zero;
        Apply();
    }

    private static Vector2 Fit(Vector2 at, float zoom) => at.Clamp(new Vector2(Ui.W, Ui.H) * (1 - zoom), Vector2.Zero);

    /// False once the sheet cannot come any closer.
    public bool Wheel(Vector2 at, bool inward)
    {
        if (inward && aim >= MaxZoom - .01f) return false;
        var before = (at - aimOffset) / aim;
        aim = Mathf.Clamp(aim * (inward ? 1.28f : 1 / 1.28f), 1, MaxZoom);
        aimOffset = Fit(at - before * aim, aim);
        if (!Motion.On) { Zoom = aim; offset = aimOffset; Apply(); }
        return true;
    }

    public bool AtHome(Vector2 at) => at.DistanceTo(Screen(Home)) < 26;
    public void Drag(bool on) => dragging = on;

    public void Point(Vector2 at, Vector2 moved)
    {
        mouse = at;
        if (dragging)
        {
            offset = aimOffset = Fit(offset + moved, Zoom);
            aim = Zoom;
            Apply();
        }
        var p = (at - offset) / Zoom * realms.GetWidth() / Ui.W;
        var under = at.Y is > 62 and < 842 && p.X >= 0 && p.Y >= 0 && p.X < realms.GetWidth() && p.Y < realms.GetHeight()
            ? Mathf.RoundToInt(realms.GetPixel((int)p.X, (int)p.Y).R * 255) : 0;
        var close = Ports.Where(q => Shown(q)).MinBy(q => Screen(Place(q.Longitude, q.Latitude)).DistanceTo(at));
        port = close != null && Screen(Place(close.Longitude, close.Latitude)).DistanceTo(at) < 14 ? close : null;
        if (under != hovered) { hovered = under; paint.SetShaderParameter("hovered", (float)hovered); }
        ink.QueueRedraw();
    }

    private bool Shown(Port p) => State.Routes.Any(r => r.Id == p.Id);
    private Vector2 Screen(Vector2 sheet) => sheet * Zoom + offset;

    public override void _Process(double delta)
    {
        clock += (float)delta;
        if (Zoom != aim || offset != aimOffset)
        {
            var t = 1 - Mathf.Exp(-7 * (float)delta);
            Zoom = Mathf.Lerp(Zoom, aim, t);
            offset = offset.Lerp(aimOffset, t);
            if (Mathf.Abs(Zoom - aim) < .0015f && offset.DistanceTo(aimOffset) < .4f) { Zoom = aim; offset = aimOffset; }
            offset = Fit(offset, Zoom);
            Apply();
        }
        traffic.QueueRedraw();
    }

    private void Apply()
    {
        picture.Position = offset;
        picture.Size = new Vector2(Ui.W, Ui.H) * Zoom;
        paint.SetShaderParameter("zoom", Zoom);
        paint.SetShaderParameter("corner", -offset / Zoom / new Vector2(Ui.W, Ui.H));
        ink.QueueRedraw();
        traffic.QueueRedraw();
    }

    private void DrawInk(CanvasItem g)
    {
        foreach (var route in State.Routes)
        {
            if (!curves.TryGetValue(route.Id, out var lane)) continue;
            var open = Sim.Trade.TradeSystem.IsOpen(State, route);
            var chosen = port?.Id == route.Id;
            var line = lane.Select(Screen).ToArray();
            var width = Mathf.Lerp(1.6f, 3f, (Zoom - 1) / (MaxZoom - 1)) * (chosen ? 1.6f : 1);
            // Lanes to closed harbours stay on the sheet as a faint pencil line.
            Dashes(g, line, width + 1.6f, new Color("150b06", open ? .42f : .15f));
            Dashes(g, line, width, open ? new Color(chosen ? "ffe2a0" : "e8c27a") : new Color("d8cba6", .35f));
        }
        for (var i = 0; i < names.Count; i++) DrawName(g, names[i], i + 1 == hovered);
        DrawCompass(g, Screen(new(1068, 750)), 40 * Mathf.Lerp(1, 1.7f, (Zoom - 1) / (MaxZoom - 1)));
        Sea(g, "INDIAN OCEAN", new(812, 640), 21, 0, 11);
        Sea(g, "ATLANTIC OCEAN", new(118, 500), 17, -1.15f, 7);
        Sea(g, "PACIFIC OCEAN", new(1465, 430), 17, 1.15f, 7);
        Sea(g, "ARABIAN SEA", new(752, 462), 10, -.2f, 4);
        Sea(g, "BAY OF BENGAL", new(957, 462), 8, -.35f, 2);
        Sea(g, "MEDITERRANEAN SEA", new(383, 301), 6.5f, .1f, 1.5f);
        Sea(g, "BLACK SEA", new(514, 240), 5, .1f, 1);
        Sea(g, "CASPIAN SEA", new(652, 243), 4.5f, 1.2f, 1);
        Sea(g, "SOUTH CHINA SEA", new(1170, 470), 7.5f, -.9f, 2);
        Sea(g, "NORTH SEA", new(262, 143), 5.5f, .6f, 1);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        foreach (var p in Ports) if (Shown(p)) DrawPort(g, p);
        DrawHome(g);
        DrawTitle(g);
        if (port != null) DrawCard(g, port);
        else if (Realm != "") DrawRealm(g);
    }

    private static void Dashes(CanvasItem g, Vector2[] line, float width, Color color)
    {
        const float on = 9, off = 5.5f;
        float run = 0;
        for (var i = 1; i < line.Length; i++)
        {
            Vector2 a = line[i - 1], b = line[i];
            var length = a.DistanceTo(b);
            for (float t = 0; t < length;)
            {
                var phase = (run + t) % (on + off);
                var step = Math.Min((phase < on ? on : on + off) - phase + .01f, length - t);
                if (phase < on) g.DrawLine(a.Lerp(b, t / length), a.Lerp(b, (t + step) / length), color, width, true);
                t += step;
            }
            run += length;
        }
    }

    /// Letters follow a shallow arc through the territory.
    private void DrawName(CanvasItem g, Territory n, bool lit)
    {
        var size = n.Size * Zoom;
        var shown = Mathf.SmoothStep(7.6f, 9.4f, size) * (1 - .55f * Mathf.SmoothStep(46, 90, size));
        if (lit) shown = Math.Max(shown, size >= 6 ? 1 : 0);
        if (shown <= 0) return;
        size = Mathf.Clamp(size, 9, 64);
        var center = Screen(n.At);
        if (center.X < -300 || center.X > Ui.W + 300 || center.Y < -80 || center.Y > Ui.H + 80) return;
        var color = lit ? new Color("fff3d2") : new Color("1b0f07", .86f * shown);
        var halo = lit ? new Color("1b0f07", .85f) : new Color("f3e4bd", .30f * shown);
        Letters(g, Ui.Font("AB"), n.Text, center, n.Angle, n.Bend / Zoom, n.Length * Zoom, (int)size, color, halo);
    }

    private void Sea(CanvasItem g, string text, Vector2 at, float size, float angle, float gap)
    {
        size *= Mathf.Lerp(Zoom, 1, .25f);
        var shown = Mathf.SmoothStep(7, 9, size) * .62f;
        if (shown > 0) Letters(g, Ui.Font("AI"), text, Screen(at), angle, 0, 0, (int)size, new Color("e4dcb8", shown), new Color("0c1a20", shown * .5f), gap * Zoom);
    }

    private static void Letters(CanvasItem g, Font font, string text, Vector2 center, float angle, float bend, float span, int size, Color color, Color halo, float gap = 0)
    {
        var widths = text.Select(c => font.GetCharSize(c, size).X).ToArray();
        var solid = widths.Sum();
        // Wide realms spread their letters, but never so far that the word falls apart.
        if (span > 0) gap = Mathf.Clamp((span - solid) / Math.Max(1, text.Length - 1), size * .04f, size * .85f);
        var x = -(solid + gap * (text.Length - 1)) / 2;
        var turn = new Transform2D(angle, center);
        var drop = font.GetAscent(size) * .36f;
        for (var pass = 0; pass < 2; pass++)
        {
            var at = x;
            for (var i = 0; i < text.Length; i++)
            {
                var mid = at + widths[i] / 2;
                g.DrawSetTransformMatrix(turn * new Transform2D(Mathf.Atan(2 * bend * mid), new Vector2(mid, bend * mid * mid)));
                var pen = new Vector2(-widths[i] / 2, drop);
                if (pass == 0) g.DrawCharOutline(font, pen, text[i].ToString(), size, Math.Max(2, size / 6), halo);
                else g.DrawChar(font, pen, text[i].ToString(), size, color);
                at += widths[i] + gap;
            }
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static void DrawCompass(CanvasItem g, Vector2 c, float r)
    {
        var ivory = new Color("e9dcb4", .85f);
        var dark = new Color("0f1c22", .8f);
        g.DrawArc(c, r * .74f, 0, Mathf.Tau, 96, ivory.A(.7f), 1.2f, true);
        g.DrawArc(c, r * .80f, 0, Mathf.Tau, 96, ivory.A(.35f), 1, true);
        for (var i = 0; i < 32; i++)
        {
            var d = Vector2.FromAngle(i * Mathf.Tau / 32);
            g.DrawLine(c + d * r * .74f, c + d * r * (i % 4 == 0 ? .84f : .79f), ivory.A(.6f), 1, true);
        }
        void Point(float angle, float length, float width, Color a, Color b)
        {
            var d = Vector2.FromAngle(angle - Mathf.Pi / 2);
            var side = d.Orthogonal() * width;
            var root = d * width;
            g.DrawColoredPolygon([c, c + root + side, c + d * length], a);
            g.DrawColoredPolygon([c, c + root - side, c + d * length], b);
        }
        for (var i = 0; i < 4; i++) Point(Mathf.Pi / 4 + i * Mathf.Pi / 2, r * .62f, r * .13f, new Color("b8955a", .9f), dark);
        for (var i = 0; i < 4; i++) Point(i * Mathf.Pi / 2, r, r * .15f, i == 0 ? new Color("a5352c") : ivory, i == 0 ? new Color("5a1a16") : dark);
        g.DrawCircle(c, r * .07f, Ui.Gold);
        g.DrawString(Ui.Font("AB"), c + new Vector2(-20, -r - 4), "N", HorizontalAlignment.Center, 40, (int)(r * .36f), ivory);
    }

    private void DrawPort(CanvasItem g, Port p)
    {
        var at = Screen(Place(p.Longitude, p.Latitude));
        var lit = port == p;
        g.DrawCircle(at, lit ? 7.5f : 5.4f, new Color("1b0f07", .9f), true, -1, true);
        g.DrawCircle(at, lit ? 5.6f : 3.8f, lit ? new Color("ffe7ad") : new Color("f2dfb0"), true, -1, true);
        g.DrawCircle(at, 1.7f, new Color("7a1f1c"), true, -1, true);
        var font = Ui.Font("AB");
        var size = (int)Mathf.Lerp(12, 17, (Zoom - 1) / (MaxZoom - 1));
        var width = font.GetStringSize(p.Name, HorizontalAlignment.Left, -1, size).X;
        var pen = at + new Vector2(p.Shift.X > 0 ? p.Shift.X : p.Shift.X - width, p.Shift.Y + size * .32f);
        g.DrawStringOutline(font, pen, p.Name, HorizontalAlignment.Left, -1, size, 5, new Color("120a05", .85f));
        g.DrawString(font, pen, p.Name, HorizontalAlignment.Left, -1, size, new Color("fbeecb"));
    }

    private void DrawHome(CanvasItem g)
    {
        var at = Screen(Home);
        for (var i = 3; i > 0; i--) g.DrawCircle(at, 9 + i * 4, new Color("ffd98a", .07f));
        g.DrawColoredPolygon(Ui.Star(at, 11.5f, 6.4f, 8), new Color("2a0f0b"));
        g.DrawColoredPolygon(Ui.Star(at, 9.5f, 5.4f, 8), new Color("f0cd80"));
        g.DrawCircle(at, 2.6f, new Color("7a1f1c"), true, -1, true);
        var box = new Rect2(at + new Vector2(-76, 7), new(60, 21));
        g.DrawRect(box.Grow(1), new Color("120a05", .7f));
        g.DrawRect(box, new Color("6b1d20"));
        g.DrawRect(box, Ui.Gold, false, 1);
        g.DrawString(Ui.Font("AB"), box.Position + new Vector2(0, 15.5f), "Izmir", HorizontalAlignment.Center, box.Size.X, 14, new Color("f9ebc9"));
    }

    private void DrawTitle(CanvasItem g)
    {
        var fade = 1 - Mathf.SmoothStep(1.05f, 1.5f, Zoom);
        if (fade <= 0) return;
        var at = Screen(new(805, 728));
        g.DrawStringOutline(Ui.Font("AB", 5), at + new Vector2(-200, 0), "ORBIS TERRARUM", HorizontalAlignment.Center, 400, 23, 6, new Color("0c1a20", .55f * fade));
        g.DrawString(Ui.Font("AB", 5), at + new Vector2(-200, 0), "ORBIS TERRARUM", HorizontalAlignment.Center, 400, 23, new Color("efdfb0", .95f * fade));
        g.DrawString(Ui.Font("AI"), at + new Vector2(-200, 32), $"Anno Domini {Roman(State.Year)}", HorizontalAlignment.Center, 400, 15, new Color("e4dcb8", .8f * fade));
        g.DrawDiamondRule(at + new Vector2(0, 12), 90, 6, .7f * fade);
    }

    private static string Roman(int n)
    {
        var text = "";
        foreach (var (value, sign) in new[] { (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
            while (n >= value) { text += sign; n -= value; }
        return text;
    }

    private Vector2 Card(CanvasItem g, Vector2 size)
    {
        var at = (mouse + new Vector2(22, 18)).Clamp(new(10, 74), new Vector2(Ui.W - 70, 836) - size);
        g.DrawRect(new Rect2(at + new Vector2(3, 4), size), new Color(0, 0, 0, .35f));
        g.DrawRect(new Rect2(at, size), new Color("17120e", .95f));
        g.DrawRect(new Rect2(at, size), Ui.Gold.A(.6f), false, 1);
        g.DrawRect(new Rect2(at + new Vector2(4, 4), size - new Vector2(8, 8)), Ui.Gold.A(.18f), false, 1);
        return at;
    }

    private void DrawRealm(CanvasItem g)
    {
        var text = Title(Realm);
        var width = Math.Max(150, Ui.Font("AB").GetStringSize(text, HorizontalAlignment.Left, -1, 18).X + 36);
        var home = Realm == "OTTOMAN EMPIRE";
        var at = Card(g, new(width, home ? 58 : 38));
        g.DrawString(Ui.Font("AB"), at + new Vector2(0, 25), text, HorizontalAlignment.Center, width, 18, Ui.Cream);
        if (home) g.DrawString(Ui.Font("AI"), at + new Vector2(0, 45), "Your sovereign", HorizontalAlignment.Center, width, 14, Ui.Gold);
    }

    private static string Title(string name) => name.Contains('.') && name.Length < 7 ? "Holy Roman Empire" :
        string.Concat(name.Select((c, i) => i > 0 && char.IsLetter(name[i - 1]) ? char.ToLowerInvariant(c) : c)).Replace(" Of ", " of ");

    private void DrawCard(CanvasItem g, Port p)
    {
        var route = State.Routes.First(r => r.Id == p.Id);
        var open = Sim.Trade.TradeSystem.IsOpen(State, route);
        var rows = new List<(string, string, Color)>
        {
            ("Route", open ? "Open" : State.Year < route.OpensYear ? $"Opens in {route.OpensYear}" : "Closed", open ? Ui.Green : Ui.Red),
            ("Travels by", route.Sea ? "Sea" : "Caravan", Ui.Cream),
            ("Capacity", $"{route.Capacity * route.CapacityMultiplier:0}", Ui.Cream),
            ("Freight", $"{route.Freight:P0}", Ui.Cream),
        };
        if (route.Sea) rows.Add(("Corsair risk", $"{route.CorsairRisk:P0}", route.CorsairRisk > .08 ? Ui.Red : Ui.Cream));
        var size = new Vector2(236, 54 + rows.Count * 20);
        var at = Card(g, size);
        g.DrawString(Ui.Font("AB"), at + new Vector2(18, 28), p.Name, HorizontalAlignment.Left, -1, 19, Ui.Cream);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = at.Y + 54 + i * 20;
            g.DrawString(Ui.Font("FR"), new(at.X + 18, y), rows[i].Item1, HorizontalAlignment.Left, -1, 13, Ui.Dim.A(.85f));
            g.DrawString(Ui.Font("FS"), new(at.X + 18, y), rows[i].Item2, HorizontalAlignment.Right, size.X - 36, 13, rows[i].Item3);
        }
    }

    /// Ships and camels go back and forth along the open lanes.
    private void DrawTraffic(CanvasItem g)
    {
        var scale = Mathf.Lerp(1, 1.9f, (Zoom - 1) / (MaxZoom - 1));
        var seed = 0;
        foreach (var route in State.Routes)
        {
            seed++;
            if (!curves.TryGetValue(route.Id, out var lane) || !Sim.Trade.TradeSystem.IsOpen(State, route)) continue;
            var count = lane.Length > 90 ? 2 : 1;
            for (var k = 0; k < count; k++)
            {
                var trip = (clock * (route.Sea ? 1.5f : .9f) / lane.Length + seed * .37f + k / (float)count) % 2;
                var t = (trip < 1 ? trip : 2 - trip) * (lane.Length - 1.01f);
                var i = (int)t;
                var at = Screen(lane[i].Lerp(lane[i + 1], t - i));
                var ahead = (lane[i + 1].X - lane[i].X) * (trip < 1 ? 1 : -1);
                g.DrawSetTransform(at + new Vector2(0, Mathf.Sin(clock * 1.8f + seed) * .7f), Mathf.Sin(clock * 1.3f + seed) * (route.Sea ? .05f : 0), new Vector2(ahead < 0 ? -scale : scale, scale));
                if (route.Sea) DrawShip(g); else DrawCamel(g);
            }
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static void DrawShip(CanvasItem g)
    {
        Color hull = new("3a2214"), sail = new("f6ead0"), shade = new("cdb98c"), line = new("1b0f07");
        g.DrawColoredPolygon([new(-10, -1), new(-8, 4), new(7, 4), new(11, -2), new(6, 0), new(-6, 0)], line);
        g.DrawColoredPolygon([new(-9, 0), new(-7.4f, 3.2f), new(6.6f, 3.2f), new(9.6f, -.8f), new(6, .8f), new(-6, .8f)], hull);
        g.DrawLine(new(-4.5f, 0), new(-4.5f, -12), line, 1, true);
        g.DrawLine(new(2.5f, 0), new(2.5f, -14), line, 1, true);
        g.DrawColoredPolygon([new(-8, -11), new(-2, -11), new(-.6f, -6.4f), new(-1.8f, -2), new(-8, -2), new(-6.8f, -6.4f)], sail);
        g.DrawColoredPolygon([new(-1, -13), new(5.4f, -13), new(7.4f, -7.4f), new(5.8f, -2), new(-1, -2), new(.4f, -7.4f)], sail);
        g.DrawColoredPolygon([new(-1, -4), new(6.5f, -4), new(5.8f, -2), new(-1, -2)], shade);
        g.DrawColoredPolygon([new(2.5f, -16), new(-2, -15), new(2.5f, -14)], new Color("a5352c"));
    }

    private static void DrawCamel(CanvasItem g)
    {
        Color coat = new("a87a48"), line = new("1b0f07"), load = new("a5352c");
        foreach (var (grow, color) in new[] { (1.1f, line), (0f, coat) })
        {
            foreach (var x in new[] { -4.6f, -3f, 2.4f, 4f }) g.DrawLine(new(x, -3), new(x, 4 + grow * .4f), color, 1.2f + grow, true);
            g.DrawColoredPolygon([new(-6 - grow, -6), new(-3, -7 - grow), new(0, -10 - grow), new(3, -7 - grow), new(5.6f + grow, -6), new(5 + grow, -2 + grow), new(-5.4f - grow, -2 + grow)], color);
            g.DrawLine(new(5, -4.6f), new(8.6f, -10), color, 1.7f + grow, true);
            g.DrawLine(new(8.4f, -10.4f), new(11.4f, -9.8f), color, 1.9f + grow, true);
        }
        g.DrawColoredPolygon([new(-2.2f, -7.8f), new(0, -10), new(2.2f, -7.8f), new(1.7f, -4.6f), new(-1.7f, -4.6f)], load);
    }
}
