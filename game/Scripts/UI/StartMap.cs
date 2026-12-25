using Godot;
using Sim.Integration;
using System.Text.Json;

namespace Victoria.UI;

/// The map of a new game. First the world, where every country with a city to govern is coloured; pressing one brings it
/// close, dims the rest and writes the names of its cities on the land.
/// Countries come from the cities: the number under a city on start_realms.png is its country. A new city needs no work here.
public partial class StartMap : PaintedSheet
{
    public record Town(string Id, string Name, int Level, Vector2 At);
    public record Country(int Number, string Name, Color Color, Town[] Towns, Vector2 At, float Size, float Bend, float Angle, float Length);

    /// The country that lies open; null while the whole world is in sight.
    public Country? Open { get; private set; }
    /// Called with the pressed country, or with null when the map is pressed beside the open one.
    public Action<Country?>? Picked;
    public Action<string>? CityPicked;
    /// The city under the hand, here or on the row of cards.
    public Action<string>? CityHovered;
    public string Lit { get => lit; set { if (lit == value) return; lit = value; ink.QueueRedraw(); } }
    public IReadOnlyList<Country> Countries => countries;
    public override float MaxZoom => 5.6f;
    protected override Vector2 Center => new(480, 300);

    private const float Row = 270;
    /// Colours as on the maps of the time where there is a custom, otherwise one drawn from the number.
    private static readonly Dictionary<int, Color> Flags = new()
    {
        [3] = new("2952b3"), [7] = new("d99a1f"), [8] = new("b3291f"), [16] = new("0d8085"), [17] = new("5c8529"), [20] = new("edb324"), [46] = new("1f7a52"),
        [67] = new("bd2e3d"), [72] = new("8a2f6e"), [110] = new("a83866"), [111] = new("f28019"), [112] = new("1f7a52"), [113] = new("7a3b8f"),
    };
    private static readonly Dictionary<int, string> Titles = new() { [7] = "Ming China", [103] = "Philippines", [110] = "Venice", [111] = "Netherlands", [112] = "Portuguese Malacca", [113] = "Pashalik of Timbuktu" };
    /// Small lands carry their name beside them, and one great land has a better place for it than its middle.
    private static readonly Dictionary<int, (float Longitude, float Latitude, float Size, float Length)> Places = new()
    {
        [8] = (34.5f, 38.2f, 21, 205), [16] = (54.5f, 32.6f, 16, 86), [46] = (-11.6f, 36.2f, 8, 0), [67] = (-1.4f, 53f, 10, 40), [110] = (12.2f, 47.6f, 9, 0), [111] = (6.2f, 54.3f, 9, 0),
        [20] = (-3.6f, 40.2f, 13, 42), [3] = (2.4f, 47f, 13, 48), [72] = (138.5f, 36.5f, 12, 0), [103] = (124.5f, 11.5f, 10, 0), [112] = (102.2f, 4.5f, 9, 0), [113] = (-2.2f, 19.1f, 9, 0),
    };
    private static readonly (string Name, float Longitude, float Latitude, float Size, float Bend)[] Seas =
    [
        ("Mediterranean Sea", 18.5f, 34.6f, 9, -.002f), ("Black Sea", 34.6f, 43.4f, 8.5f, -.003f), ("Atlantic Ocean", -17, 45.5f, 11, -.001f), ("Arabian Sea", 64, 14.5f, 14, -.001f), ("Bay of Bengal", 88.5f, 13.5f, 13, -.001f),
        ("Gulf of Guinea", 2, 2.2f, 11, .001f), ("North Sea", 3.4f, 56.4f, 7, 0), ("South China Sea", 113.5f, 14.5f, 12, 0), ("Indian Ocean", 78, -14, 20, -.0006f),
    ];
    private readonly List<Country> countries = [];
    private Image realms = null!;
    private Vector2 pressed;
    private string lit = "";
    private int over;
    private float open;
    private bool wide = true;

    public override void _Ready()
    {
        var map = Ui.Tex("Maps/start_realms.png");
        realms = map.GetImage();
        if (realms.IsCompressed()) realms.Decompress();
        var known = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/world_names.json")).RootElement;
        var towns = Lexicon.Cities.Where(c => RouteMap.Homes.ContainsKey(c.Id)).Select(c => new Town(c.Id, c.Name, Terms.Of(c.Id).Level, WorldSheet.Place(RouteMap.Homes[c.Id][0], RouteMap.Homes[c.Id][1])));
        foreach (var land in towns.GroupBy(t => Number(t.At)))
        {
            var e = land.Key <= known.GetArrayLength() ? known[land.Key - 1] : default;
            float N(string key) => e.GetProperty(key).GetSingle();
            var name = Titles.GetValueOrDefault(land.Key) ?? string.Join(" ", e.GetProperty("name").GetString()!.ToLowerInvariant().Split(' ').Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
            var color = Flags.GetValueOrDefault(land.Key, Color.FromHsv(land.Key * .618f % 1, .72f, .66f));
            Town[] all = [.. land.OrderBy(t => t.Level).ThenBy(t => t.Name)];
            countries.Add(Places.TryGetValue(land.Key, out var p)
                ? new(land.Key, name, color, all, WorldSheet.Place(p.Longitude, p.Latitude), p.Size, p.Length > 60 ? .0011f : 0, 0, p.Length)
                : new(land.Key, name, color, all, new(N("x"), N("y")), Math.Min(N("size"), 18), N("bend"), N("angle"), Math.Min(N("length"), 130)));
        }
        var palette = Image.CreateEmpty(256, 1, false, Image.Format.Rgba8);
        foreach (var c in countries) palette.SetPixel(c.Number, 0, c.Color);
        Lay("start.jpg", map, DrawInk, DrawNames);
        paint.Shader = GD.Load<Shader>("res://Art/UI/Maps/start.gdshader");
        paint.SetShaderParameter("ids", map);
        paint.SetShaderParameter("data", map);
        paint.SetShaderParameter("palette", ImageTexture.CreateFromImage(palette));
        MouseFilter = MouseFilterEnum.Stop;
        Rise(0);
        Resized += () => { if (Open is { } c) Visit(c, 0); else if (wide) Rise(0); };
    }

    /// The country at a point of the sheet, on its land or on the water before it.
    private int Number(Vector2 at)
    {
        var p = at * realms.GetWidth() / Paper.X;
        return Mathf.RoundToInt(realms.GetPixel((int)Mathf.Clamp(p.X, 0, realms.GetWidth() - 1), (int)Mathf.Clamp(p.Y, 0, realms.GetHeight() - 1)).R * 255);
    }

    private bool Water(Vector2 at)
    {
        var p = at * realms.GetWidth() / Paper.X;
        return realms.GetPixel((int)Mathf.Clamp(p.X, 0, realms.GetWidth() - 1), (int)Mathf.Clamp(p.Y, 0, realms.GetHeight() - 1)).B8 > 136;
    }

    /// The whole world, or as much of it as holds a city.
    public void Rise(float seconds = 1.1f)
    {
        (Open, Lit, wide) = (null, "", true);
        var towns = countries.SelectMany(c => c.Towns).ToArray();
        var (from, to) = (towns[0].At, towns[0].At);
        foreach (var t in towns) (from, to) = (from.Min(t.At), to.Max(t.At));
        var room = to - from;
        Fly((from + to) / 2 + new Vector2(0, 18), Size / 2, Math.Min(Size.X * .84f / room.X, Size.Y * .62f / room.Y), seconds);
        ink.QueueRedraw();
    }

    public void Visit(Country c, float seconds = 1.25f)
    {
        (Open, wide, over) = (c, false, 0);
        paint.SetShaderParameter("opened", (float)c.Number);
        paint.SetShaderParameter("stain", Stain(c.Number));
        var (from, to) = (c.Towns[0].At, c.Towns[0].At);
        foreach (var t in c.Towns) (from, to) = (from.Min(t.At), to.Max(t.At));
        var room = (to - from).Max(new Vector2(1, 1));
        var close = c.Towns.Length == 1 ? 4.4f : Math.Min(5.2f, Math.Min((Size.X - 500) / room.X, (Size.Y - Row - 260) / room.Y));
        Fly((from + to) / 2, new(Size.X / 2, (Size.Y - Row + 110) / 2), close, seconds);
        ink.QueueRedraw();
    }

    /// The land of a country as a soft patch: what lies near it catches some of its light.
    private ImageTexture Stain(int number)
    {
        const int step = 8;
        var (data, stride) = (realms.GetData(), realms.GetFormat() == Image.Format.Rgba8 ? 4 : 3);
        var (w, h) = (realms.GetWidth() / step, realms.GetHeight() / step);
        var patch = new float[w * h];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = (y * step * realms.GetWidth() + x * step) * stride;
                patch[y * w + x] = data[i] == number && data[i + 2] < 132 ? 1 : 0;
            }
        // Three box blurs each way are as good as a round one.
        const int r = 2;
        for (var pass = 0; pass < 6; pass++)
        {
            var next = new float[patch.Length];
            var (dx, dy) = pass % 2 == 0 ? (1, 0) : (0, 1);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float sum = 0;
                    for (var k = -r; k <= r; k++) sum += patch[Math.Clamp(y + dy * k, 0, h - 1) * w + Math.Clamp(x + dx * k, 0, w - 1)];
                    next[y * w + x] = sum / (2 * r + 1);
                }
            patch = next;
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.L8, [.. patch.Select(v => (byte)(v * 255))]));
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        var aim = Open == null ? 0 : 1;
        if (open == aim) return;
        open = Motion.On ? Mathf.MoveToward(open, aim, (float)delta * 1.6f) : aim;
        paint.SetShaderParameter("open", Mathf.SmoothStep(0, 1, open));
        ink.QueueRedraw();
    }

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
            if (b.Position.DistanceTo(pressed) >= 6) { wide = false; return; }
            Point(b.Position, Vector2.Zero);
            if (Open != null && lit != "") CityPicked?.Invoke(lit);
            else if (over != 0 || Open != null) Picked?.Invoke(countries.FirstOrDefault(c => c.Number == over));
        }
        else if (e is InputEventMouseMotion m) Point(m.Position, m.Relative);
    }

    public override void Point(Vector2 at, Vector2 moved)
    {
        Follow(at, moved);
        if (Open != null)
        {
            var city = Open.Towns.FirstOrDefault(t => Label(t).Grow(6).HasPoint(at))?.Id ?? "";
            if (city != lit) CityHovered?.Invoke(Lit = city);
        }
        var sheet = (at - offset) / Zoom;
        // A name may be pressed as well as the land it belongs to.
        var under = countries.FirstOrDefault(c => Open == null && Banner(c).HasPoint(at))?.Number ?? (Water(sheet) ? 0 : Number(sheet));
        if (countries.All(c => c.Number != under) || under == Open?.Number) under = 0;
        MouseDefaultCursorShape = under != 0 || Open != null && lit != "" ? CursorShape.PointingHand : CursorShape.Arrow;
        if (under == over) { if (over != 0) traffic.QueueRedraw(); return; }
        over = under;
        paint.SetShaderParameter("hovered", (float)over);
        ink.QueueRedraw();
    }

    private int Letter(Country c) => (int)Mathf.Clamp(c.Size * Zoom, 17, 52);

    private Rect2 Banner(Country c)
    {
        var size = Letter(c);
        var wide = Math.Max(c.Length * Zoom, Ui.Font("AB").GetStringSize(c.Name.ToUpperInvariant(), fontSize: size).X);
        return new Rect2(Screen(c.At) - new Vector2(wide, size) / 2, new(wide, size)).Grow(4);
    }

    private void DrawInk(CanvasItem g)
    {
        foreach (var s in Seas)
        {
            var size = (int)Mathf.Clamp(s.Size * Zoom, 0, 34);
            if (size >= 13) Letters(g, Ui.Font("AI"), s.Name, Screen(WorldSheet.Place(s.Longitude, s.Latitude)), 0, s.Bend / Zoom, size * s.Name.Length * .74f, size, new Color("d6eef2", .62f), new Color("05202c", .25f));
        }
        var rose = Screen(WorldSheet.Place(62, 4));
        if (open < 1) DrawCompass(g, rose, Mathf.Clamp(26 * Zoom, 30, 64));
        var fade = 1 - open;
        if (fade <= 0) return;
        foreach (var c in countries)
        {
            var hot = c.Number == over;
            Letters(g, Ui.Font("AB"), c.Name.ToUpperInvariant(), Screen(c.At), c.Angle, c.Bend / Zoom, c.Length * Zoom, Letter(c), (hot ? new Color("ffe39a") : new Color("fff4d8")).A(fade), new Color("2a140a", .72f * fade));
        }
    }

    /// The middle of the name of a country in the window.
    public Vector2 Spot(Country c) => Screen(c.At);

    private int LetterOf(Town t) => t.Id == lit ? 40 : 28;

    /// Where the name of a city stands: over the place, or beside it where a neighbour is close.
    private Rect2 Label(Town t)
    {
        var size = Ui.Font("AB").GetStringSize(t.Name, fontSize: LetterOf(t));
        var at = Screen(t.At);
        var near = Open!.Towns.Where(o => o != t && Screen(o.At).DistanceTo(at) < 110).MinBy(o => Screen(o.At).DistanceTo(at));
        // A fortress has less land than its name is wide.
        var shift = near == null ? new Vector2(0, Open.Number == 112 ? -52 : -6) : Screen(near.At).Y > at.Y ? new(-size.X * .1f, -30) : new(size.X * .4f, 24);
        return new(at + shift - size / 2, size);
    }

    /// The names of the cities, and what waits in the country under the hand.
    private void DrawNames(CanvasItem g)
    {
        if (Open != null && open > .3f)
        {
            var shown = Mathf.SmoothStep(.3f, 1, open);
            foreach (var t in Open.Towns.OrderBy(t => t.Id == lit))
            {
                var (box, size) = (Label(t), LetterOf(t));
                var pen = box.Position + new Vector2(0, Ui.Font("AB").GetAscent(size));
                g.DrawStringOutline(Ui.Font("AB"), pen, t.Name, HorizontalAlignment.Left, -1, size, 11, new Color("120a05", .55f * shown));
                g.DrawStringOutline(Ui.Font("AB"), pen, t.Name, HorizontalAlignment.Left, -1, size, 6, new Color("2a140a", .9f * shown));
                g.DrawString(Ui.Font("AB"), pen, t.Name, HorizontalAlignment.Left, -1, size, (t.Id == lit ? new Color("ffe08f") : new Color("fffaf0")).A(shown));
            }
        }
        if (countries.FirstOrDefault(c => c.Number == over) is not { } land || Open != null) return;
        var text = land.Towns.Length == 1 ? land.Towns[0].Name : $"{land.Towns.Length} cities to govern";
        var wide = Math.Max(Ui.Font("AB").GetStringSize(land.Name, fontSize: 25).X, Ui.Font("AR").GetStringSize(text, fontSize: 18).X) + 40;
        var at = (mouse + new Vector2(24, 22)).Clamp(new(24, 24), Size - new Vector2(wide + 24, 104));
        g.DrawStyleBox(Plate, new Rect2(at, new(wide, 78)));
        g.DrawString(Ui.Font("AB"), at + new Vector2(20, 34), land.Name, HorizontalAlignment.Left, -1, 25, Ui.Cream);
        g.DrawString(Ui.Font("AR"), at + new Vector2(20, 60), text, HorizontalAlignment.Left, -1, 18, new Color("dccba4"));
    }

    private static readonly StyleBoxFlat Plate = CharacterScreen.Sheet(new Color("120d0a", .95f), 5);
}
