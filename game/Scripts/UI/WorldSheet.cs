using Godot;
using System.Text.Json;

namespace Victoria.UI;

/// The world in 1600: painted relief, realms that answer the pointer, and the trade lanes of Izmir.
/// Longitude and latitude fall on the sheet as in tools/maps/bake_world.py. Its zero stands off Greenland; the Americas lie before it.
public partial class WorldSheet : PaintedSheet
{
    public static readonly Rect2 Earth = new(-800, -112, 2400, 1248);
    protected override Rect2 Paper => Earth;
    public Sim.Core.SimState State = null!;
    public override float MaxZoom => 4.2f;
    public string Realm => hovered > 0 && hovered <= names.Count ? names[hovered - 1].Text : "";

    private record Territory(string Text, Vector2 At, float Size, float Bend, float Angle, float Length);
    private record Port(string Id, string Name, float Longitude, float Latitude, Vector2 Shift);

    private Port[] Ports => State.CityId switch { "london_1600" => Own(Atlantic), "lisbon_1600" => Own(Conquests), "seville_1600" => Own(Indies), "paris_1600" => Own(France), "agra_1600" => Own(Hindustan), "beijing_1600" => Own(Cathay), "osaka_1600" => Own(Nippon), "malacca_1600" => Own(Straits), "manila_1600" => Own(Islands), "timbuktu_1600" => Own(Sahel), "mexico_1600" => Own(NewSpain), _ => Harbours };
    /// The city's own ends of its lanes, then the common harbours it has no other name for.
    private static Port[] Own(Port[] ends) => [.. ends, .. Harbours.Where(h => ends.All(e => e.Id != h.Id))];
    /// The Barbary and Guinea trades of London go by sea to one place; elsewhere they are whole coasts and deserts.
    private static readonly Port[] Atlantic = [new("marseille", "Bordeaux", -.58f, 44.84f, new(9, 4)), new("venice", "Livorno", 10.3f, 43.55f, new(9, 8)), new("north_africa", "Safi", -9.24f, 32.3f, new(-9, 8)), new("sub_saharan", "The Gold Coast", -1.35f, 5.1f, new(9, 10))];
    /// The ports of the Portuguese crown.
    private static readonly Port[] Conquests =
    [
        new("brazil", "Salvador", -38.5f, -12.97f, new(-9, 8)), new("north_africa", "Tangier", -5.8f, 35.78f, new(-9, 8)), new("sub_saharan", "São Tomé", 6.7f, .3f, new(9, 10)),
        new("marseille", "Rouen", 1.1f, 49.44f, new(9, 6)), new("venice", "Genoa", 8.93f, 44.41f, new(9, -6)), new("india", "Goa", 73.9f, 15.5f, new(-9, 8)), new("china", "Macau", 113.55f, 22.2f, new(9, 10)),
    ];
    /// The ports of Seville. The silk and porcelain of Manila reach it over Acapulco.
    private static readonly Port[] Indies =
    [
        new("new_spain", "Veracruz", -96.13f, 19.2f, new(9, -4)), new("china", "Acapulco", -99.9f, 16.85f, new(-9, 8)), new("tierra_firme", "Portobelo", -79.65f, 9.55f, new(9, 8)), new("north_africa", "Larache", -6.15f, 35.19f, new(-9, 8)),
        new("amsterdam", "Antwerp", 4.4f, 51.22f, new(9, -4)), new("marseille", "Rouen", 1.1f, 49.44f, new(9, 6)), new("venice", "Genoa", 8.93f, 44.41f, new(9, -6)),
    ];
    /// The ends of the roads of Paris. Spain and the Levant are reached from Rouen and Marseille.
    private static readonly Port[] France =
    [
        new("new_france", "Québec", -71.2f, 46.8f, new(-9, -4)), new("seville", "Seville", -5.99f, 37.39f, new(-9, 6)), new("seine", "Auxerre", 3.57f, 47.8f, new(9, 12)), new("amsterdam", "Antwerp", 4.4f, 51.22f, new(9, -4)),
        new("venice", "Venice", 12.34f, 45.44f, new(9, -4)), new("istanbul", "Marseille", 5.37f, 43.3f, new(9, 8)),
    ];
    /// The ends of the roads of Agra.
    private static readonly Port[] Hindustan =
    [
        new("yamuna", "Patna", 85.1f, 25.6f, new(9, 8)), new("ajmer", "Ajmer", 74.64f, 26.45f, new(-9, 2)), new("surat", "Surat", 72.83f, 21.17f, new(-9, 8)), new("deccan", "Golconda", 78.4f, 17.4f, new(9, 8)),
        new("persia", "Kandahar", 65.7f, 31.6f, new(-9, 8)), new("bukhara", "Bukhara", 64.4f, 39.77f, new(9, -4)),
    ];
    /// The ends of the canal and the roads of Beijing.
    private static readonly Port[] Cathay =
    [
        new("jiangnan", "Hangzhou", 120.2f, 30.3f, new(9, 8)), new("linqing", "Linqing", 115.7f, 36.85f, new(9, 2)), new("shanxi", "Taiyuan", 112.5f, 37.9f, new(-9, 8)), new("mongols", "Zhangjiakou", 114.9f, 40.8f, new(-9, -4)),
        new("korea", "Seoul", 127f, 37.55f, new(9, 8)), new("macao", "Canton", 113.26f, 23.13f, new(9, 8)), new("bukhara", "Bukhara", 64.4f, 39.77f, new(9, -4)),
    ];
    /// The ends of the sea lanes and the river of Osaka.
    private static readonly Port[] Nippon =
    [
        new("setouchi", "Hiroshima", 132.45f, 34.39f, new(-9, -4)), new("kinai", "Kyoto", 135.77f, 35.01f, new(9, -2)), new("hokuriku", "Tsuruga", 136.07f, 35.65f, new(9, -8)), new("kyushu", "Nagasaki", 129.87f, 32.75f, new(-9, 6)),
        new("ryukyu", "Shuri", 127.7f, 26.2f, new(9, 8)), new("siam", "Ayutthaya", 100.56f, 14.35f, new(-9, 4)), new("edo", "Edo", 139.76f, 35.68f, new(9, 6)), new("korea", "Seoul", 127f, 37.55f, new(-9, -4)),
    ];
    /// The ends of the monsoons that meet at Malacca.
    private static readonly Port[] Straits =
    [
        new("java", "Japara", 110.65f, -6.59f, new(9, 8)), new("johor", "Johor Lama", 104f, 1.6f, new(9, 2)), new("coromandel", "Nagapattinam", 79.85f, 10.77f, new(9, -4)), new("moluccas", "Ternate", 127.38f, .79f, new(9, 4)),
        new("china", "Macau", 113.55f, 22.2f, new(9, 8)), new("siam", "Ayutthaya", 100.56f, 14.35f, new(9, -4)), new("goa", "Goa", 73.9f, 15.5f, new(-9, 8)),
    ];
    /// Where the junks, the galleon and the cloves of Manila come from. Acapulco lies beyond the edge of the sheet.
    private static readonly Port[] Islands =
    [
        new("acapulco", "To Acapulco", 164f, 21.6f, new(-9, -8)), new("china", "Haicheng", 117.83f, 24.4f, new(-9, -4)), new("japan", "Nagasaki", 129.87f, 32.75f, new(9, 6)), new("moluccas", "Ternate", 127.38f, .79f, new(9, 4)),
        new("borneo", "Brunei", 114.94f, 4.89f, new(-9, 8)), new("provinces", "Cebu", 123.9f, 10.3f, new(9, 4)), new("macao", "Macau", 113.55f, 22.2f, new(-9, 6)),
    ];
    /// The ends of the river and of the desert roads that meet at Timbuktu.
    private static readonly Port[] Sahel =
    [
        new("jenne", "Djenné", -4.55f, 13.9f, new(9, 4)), new("taudeni", "Taoudenni", -3.98f, 22.68f, new(9, 0)), new("tuat", "Marrakesh", -8f, 31.63f, new(-9, -4)), new("ghadames", "Ghadames", 9.5f, 30.13f, new(9, -2)),
        new("mali", "Kangaba", -8.42f, 11.93f, new(-9, 8)), new("hausa", "Katsina", 7.6f, 12.99f, new(9, 6)),
    ];
    /// The ends of the canoes, the mule roads and the ships of Mexico City. The galleon comes in at Acapulco.
    private static readonly Port[] NewSpain =
    [
        new("chalco", "Chalco", -98.9f, 19.26f, new(-9, 14)), new("puebla", "Oaxaca", -96.72f, 17.06f, new(9, 2)), new("zacatecas", "Zacatecas", -102.57f, 22.77f, new(-9, -4)), new("guatemala", "Guatemala", -90.73f, 14.56f, new(9, 2)),
        new("veracruz", "Seville", -5.99f, 37.39f, new(9, 6)), new("galleon", "Acapulco", -99.9f, 16.85f, new(-9, 8)), new("peru", "Callao", -77.15f, -12.06f, new(9, 8)),
    ];
    private static readonly Port[] Harbours =
    [
        new("istanbul", "Istanbul", 28.98f, 41.01f, new(9, -4)), new("venice", "Venice", 12.34f, 45.44f, new(-9, -6)),
        new("marseille", "Marseille", 5.37f, 43.3f, new(-9, 10)), new("london", "London", -.13f, 51.51f, new(-9, 0)),
        new("amsterdam", "Amsterdam", 4.9f, 52.37f, new(9, -8)), new("alexandria", "Alexandria", 29.9f, 31.2f, new(-9, 8)),
        new("persia", "Isfahan", 51.67f, 32.65f, new(9, 4)), new("india", "Surat", 72.83f, 21.17f, new(-9, 8)),
        new("china", "Canton", 113.26f, 23.13f, new(9, 8)), new("izmir", "Izmir", 27.14f, 38.42f, new(-9, 8)), new("nile", "Asyut", 31.18f, 27.18f, new(9, 6)),
    ];

    private bool Cairo => State.CityId == "kahire_1600";
    /// Goods that go by the Nile and the Red Sea travel under sail, though the ledger counts them as inland trade.
    private bool Sails(Sim.Core.TradeRoute route) => route.Sea || Cairo && route.Id is "nile" or "india" or "china";

    private (float X, float Y) Seat => State.CityId switch
    {
        "istanbul_1600" => (28.97f, 41.01f), "bursa_1600" => (29.06f, 40.18f), "selanik_1600" => (22.94f, 40.64f), "kahire_1600" => (31.25f, 30.05f),
        "venice_1600" => (12.33f, 45.44f), "amsterdam_1600" => (4.9f, 52.37f), "london_1600" => (-.13f, 51.51f), "lisbon_1600" => (-9.14f, 38.71f), "seville_1600" => (-5.99f, 37.39f), "paris_1600" => (2.35f, 48.86f), "agra_1600" => (78.02f, 27.18f), "beijing_1600" => (116.39f, 39.91f), "osaka_1600" => (135.5f, 34.69f), "malacca_1600" => (102.25f, 2.19f), "manila_1600" => (120.98f, 14.59f), "timbuktu_1600" => (-3f, 16.77f), "mexico_1600" => (-99.13f, 19.43f),
        "isfahan_1600" => (51.67f, 32.65f), "surat_1600" => (72.83f, 21.17f), _ => (27.14f, 38.42f),
    };
    private Vector2 Home => Place(Seat.X, Seat.Y);
    /// The realm of the governed city on the painted sheet; the small republics have no name there.
    private string Sovereign => State.CityId switch
    {
        "venice_1600" or "amsterdam_1600" => "", "london_1600" => "ENGLAND", "lisbon_1600" => "PORTUGAL", "seville_1600" => "SPAIN", "paris_1600" => "FRANCE", "isfahan_1600" => "SAFAVID PERSIA", "surat_1600" or "agra_1600" => "MUGHAL EMPIRE", "beijing_1600" => "MING", "osaka_1600" => "JAPAN", "malacca_1600" or "timbuktu_1600" => "", "manila_1600" => "PHILIPPINES", "mexico_1600" => "NEW SPAIN", _ => "OTTOMAN EMPIRE",
    };
    private readonly List<Territory> names = [];
    private readonly Dictionary<string, Vector2[]> curves = [];
    private Image realms = null!;
    private int hovered;
    private Port? port;

    public static Vector2 Place(float longitude, float latitude) => new(236.863f + 8.15123f * longitude, 563.034f - 7.50625f * latitude);

    public override void _Ready()
    {
        var map = Ui.Tex("Maps/world_realms.png");
        realms = map.GetImage();
        if (realms.IsCompressed()) realms.Decompress();
        foreach (var e in JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/world_names.json")).RootElement.EnumerateArray())
        {
            float N(string key) => e.GetProperty(key).GetSingle();
            names.Add(new(e.GetProperty("name").GetString()!, new(N("x"), N("y")), N("size"), N("bend"), N("angle"), N("length")));
        }
        Lay("world.jpg", map, DrawInk, DrawTraffic);
        paint.SetShaderParameter("home", names.FindIndex(n => n.Text == Sovereign) + 1f);
        foreach (var route in State.Routes)
        {
            if (Ports.FirstOrDefault(p => p.Id == route.Id) is not { } end) continue;
            var way = Seaways.Way(Seat.X, Seat.Y, end.Longitude, end.Latitude, Sails(route));
            var points = new List<Vector2> { Home };
            for (var i = 0; i < way.Length; i += 2) points.Add(Place(way[i], way[i + 1]));
            points.Add(Place(end.Longitude, end.Latitude));
            curves[route.Id] = Smooth(points);
        }
        lanes = curves.Values.SelectMany(c => c).Aggregate(new Rect2(Home, new(1, 1)), (box, p) => box.Expand(p));
        Apply();
    }

    protected override Vector2 Center => Home;
    /// Every lane of the city is in sight when the sheet comes to rest, but it goes no further back than that by itself.
    protected override float Rest => Mathf.Clamp(Math.Min(Size.X * .86f / lanes.Size.X, Size.Y * .7f / lanes.Size.Y), Least, Math.Max(Size.X / 1600, Size.Y / 900));
    /// The city stands in the middle, unless a lane would then leave the window.
    protected override Vector2 Middle
    {
        get
        {
            var room = Size / 2 / Rest - new Vector2(100, 60);
            float Between(float home, float from, float to, float half) => to - half > from + half ? (from + to) / 2 : Mathf.Clamp(home, to - half, from + half);
            return new(Between(Home.X, lanes.Position.X, lanes.End.X, room.X), Between(Home.Y, lanes.Position.Y, lanes.End.Y, room.Y));
        }
    }
    private Rect2 lanes = new(0, 0, 1, 1);

    public override void Point(Vector2 at, Vector2 moved)
    {
        Follow(at, moved);
        var under = at.Y is > 62 and < 842 ? realms.GetPixelv(Pixel(realms, (at - offset) / Zoom)).R8 : 0;
        var close = Ports.Where(q => Shown(q)).MinBy(q => Screen(Place(q.Longitude, q.Latitude)).DistanceTo(at));
        port = close != null && Screen(Place(close.Longitude, close.Latitude)).DistanceTo(at) < 14 ? close : null;
        if (under != hovered) { hovered = under; paint.SetShaderParameter("hovered", (float)hovered); }
        ink.QueueRedraw();
    }

    private bool Shown(Port p) => State.Routes.Any(r => r.Id == p.Id);

    private void DrawInk(CanvasItem g)
    {
        foreach (var route in State.Routes)
        {
            if (!curves.TryGetValue(route.Id, out var lane)) continue;
            var open = Sim.Trade.TradeSystem.IsOpen(State, route);
            var chosen = port?.Id == route.Id;
            var line = lane.Select(Screen).ToArray();
            var width = Mathf.Lerp(1.6f, 3f, Near) * (chosen ? 1.6f : 1);
            // Lanes to closed harbours stay on the sheet as a faint pencil line.
            Dashes(g, line, width + 1.6f, new Color("150b06", open ? .42f : .15f));
            Dashes(g, line, width, open ? new Color(chosen ? "ffe2a0" : "e8c27a") : new Color("d8cba6", .35f));
        }
        for (var i = 0; i < names.Count; i++) DrawName(g, names[i], i + 1 == hovered);
        DrawCompass(g, Screen(new(1068, 750)), 40 * Mathf.Lerp(1, 1.7f, Near));
        Sea(g, "INDIAN OCEAN", new(812, 640), 21, 0, 11);
        Sea(g, "ATLANTIC OCEAN", new(-60, 395), 21, -.5f, 11);
        Sea(g, "SOUTH ATLANTIC", new(110, 760), 15, 0, 8);
        Sea(g, "PACIFIC OCEAN", new(1465, 430), 17, 1.15f, 7);
        Sea(g, "SOUTH SEA", new(-640, 640), 21, 0, 14);
        Sea(g, "CARIBBEAN SEA", new(-368, 451), 7, 0, 2);
        Sea(g, "GULF OF MEXICO", new(-500, 376), 6.5f, 0, 1.5f);
        Sea(g, "HUDSON BAY", new(-460, 122), 7, 0, 1);
        Sea(g, "TERRA AUSTRALIS INCOGNITA", new(800, 1108), 16, 0, 16);
        Sea(g, "ARABIAN SEA", new(752, 462), 10, -.2f, 4);
        Sea(g, "BAY OF BENGAL", new(957, 462), 8, -.35f, 2);
        Sea(g, "MEDITERRANEAN SEA", new(383, 301), 6.5f, .1f, 1.5f);
        Sea(g, "BLACK SEA", new(514, 240), 5, .1f, 1);
        Sea(g, "CASPIAN SEA", new(652, 243), 4.5f, 1.2f, 1);
        Sea(g, "SOUTH CHINA SEA", new(1170, 470), 7.5f, -.9f, 2);
        Sea(g, "NORTH SEA", new(262, 143), 5.5f, .6f, 1);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        foreach (var p in Ports) if (Shown(p)) DrawPort(g, p);
        DrawStar(g, Screen(Home), Lexicon.City(State.CityId).Name);
        DrawTitle(g);
        if (port != null) DrawCard(g, port);
        else if (Realm != "") DrawRealm(g);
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
        if (center.X < -300 || center.X > Size.X + 300 || center.Y < -80 || center.Y > Ui.H + 80) return;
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

    private void DrawPort(CanvasItem g, Port p)
    {
        var at = Screen(Place(p.Longitude, p.Latitude));
        var lit = port == p;
        g.DrawCircle(at, lit ? 7.5f : 5.4f, new Color("1b0f07", .9f), true, -1, true);
        g.DrawCircle(at, lit ? 5.6f : 3.8f, lit ? new Color("ffe7ad") : new Color("f2dfb0"), true, -1, true);
        g.DrawCircle(at, 1.7f, new Color("7a1f1c"), true, -1, true);
        var font = Ui.Font("AB");
        var size = (int)Mathf.Lerp(12, 17, Near);
        var width = font.GetStringSize(p.Name, HorizontalAlignment.Left, -1, size).X;
        var pen = at + new Vector2(p.Shift.X > 0 ? p.Shift.X : p.Shift.X - width, p.Shift.Y + size * .32f);
        g.DrawStringOutline(font, pen, p.Name, HorizontalAlignment.Left, -1, size, 5, new Color("120a05", .85f));
        g.DrawString(font, pen, p.Name, HorizontalAlignment.Left, -1, size, new Color("fbeecb"));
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

    private void DrawRealm(CanvasItem g)
    {
        var text = Title(Realm);
        var width = Math.Max(150, Ui.Font("AB").GetStringSize(text, HorizontalAlignment.Left, -1, 18).X + 36);
        var home = Realm == Sovereign;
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
            ("Travels by", route.Id is "chalco" ? "Canoe" : route.Id is "jiangnan" or "linqing" ? "Canal" : route.Id is "nile" or "seine" or "yamuna" or "kinai" or "jenne" ? "River" : Sails(route) ? "Sea" : "Caravan", Ui.Cream),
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
        var scale = Mathf.Lerp(1, 1.9f, Near);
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
                if (Sails(route)) DrawShip(g); else DrawCamel(g);
            }
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

}
