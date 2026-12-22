using Godot;
using System.Text.Json;

namespace Victoria.UI;

/// The sanjaks around Izmir: painted relief with towns, roads, rivers and the traffic of the open routes.
/// The painting and aegean.json come from tools/maps/bake_aegean.py.
public partial class AegeanSheet : PaintedSheet
{
    public Sim.Core.SimState State = null!;
    public override float MaxZoom => 3.4f;
    protected override Vector2 Center => home;

    private record Province(string Name, string Seat);
    private record Town(string Name, Vector2 At, int Rank);
    private record Word(string Text, Vector2 At, float Angle, float Length, float Size);

    // In the order of the numbers on aegean_realms.png, from 1.
    private static readonly Province[] Provinces =
    [
        new("Sığla", "Izmir"), new("Saruhan", "Manisa"), new("Aydın", "Güzelhisar"), new("Menteşe", "Muğla"), new("Karesi", "Balıkesir"),
        new("Hüdavendigâr", "Bursa"), new("Kütahya", "Kütahya"), new("Denizli", "Denizli"), new("Hamid", "Isparta"), new("Teke", "Antalya"),
        new("Biga", "Biga"), new("Gelibolu", "Gelibolu"), new("Midilli", "Midilli"), new("Sakız", "Sakız"), new("Sisam", "Sisam"),
        new("Rodos", "Rodos"), new("Eğriboz", "Eğriboz"), new("Mora", "Mistra"), new("İstendil", "İstendil"), new("Nakşa", "Nakşa"),
        new("Limni", "Limni"), new("Çirmen", "Edirne"), new("Selanik", "Selanik"), new("Andros", "Andros"), new("Sultanönü", "Eskişehir"), new("Konya", "Konya"),
    ];

    // Longitude and latitude pairs from Izmir. Representative, not surveyed.
    private static readonly float[] Gulf = [26.95f, 38.43f, 26.78f, 38.52f, 26.6f, 38.75f];
    private static readonly float[] Straits = [.. Gulf, 26.71f, 39.05f, 26.68f, 39.3f, 26.4f, 39.45f, 26f, 39.5f, 25.95f, 39.75f, 26.12f, 40f, 26.38f, 40.13f, 26.75f, 40.4f, 27.4f, 40.62f, 28.3f, 40.8f];
    private static readonly float[] West = [.. Gulf, 26.2f, 38.75f, 25.6f, 38.72f, 25f, 38.25f, 24.64f, 38f, 24.35f, 37.78f, 24.19f, 37.6f, 23.8f, 37.1f, 23.4f, 36.6f, 22.8f, 36.2f];
    private static readonly float[] South = [.. Gulf, 26.35f, 38.72f, 26.22f, 38.5f, 26.18f, 38.15f, 26.35f, 37.85f, 26.4f, 37.55f, 26.3f, 37.15f, 26.6f, 36.65f, 27f, 36.3f, 27.6f, 35.95f];
    private static readonly string[] Caravan = ["Izmir Manisa", "Manisa Alaşehir", "Alaşehir Uşak", "Uşak Karahisar"];

    // Places picked by hand where a name would run over a town: middle, slope and length on the sheet.
    private static readonly Dictionary<string, (Vector2 At, float Angle, float Length)> Placed = new()
    {
        ["Sığla"] = (new(800, 506), .04f, 92), ["Aydın"] = (new(952, 566), -.08f, 118), ["Hamid"] = (new(1356, 556), -.32f, 130), ["Menteşe"] = (new(985, 700), .16f, 170),
        ["Karesi"] = (new(884, 124), .12f, 128), ["Kütahya"] = (new(1212, 318), .12f, 210), ["Hüdavendigâr"] = (new(1108, 168), -.10f, 190), ["Denizli"] = (new(1142, 566), .08f, 128),
        ["Teke"] = (new(1262, 780), -.12f, 130), ["Konya"] = (new(1486, 640), .75f, 130), ["Sultanönü"] = (new(1432, 104), .16f, 190), ["Biga"] = (new(668, 112), .06f, 100),
        ["Saruhan"] = (new(935, 356), .08f, 220),
    };

    private readonly List<Town> towns = [];
    private readonly List<Word> words = [];
    private readonly List<(Vector2[] Lane, bool Sea, string[] Routes)> lanes = [];
    private Image areas = null!;
    private Vector2 home;
    private float[] fit = null!;
    private int hovered;

    private Vector2 Place(float longitude, float latitude) => new(fit[0] + fit[1] * longitude, fit[2] - fit[3] * latitude);

    public override void _Ready()
    {
        var map = Ui.Tex("Maps/aegean_realms.png");
        areas = map.GetImage();
        if (areas.IsCompressed()) areas.Decompress();
        var json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/aegean.json")).RootElement;
        fit = [.. json.GetProperty("fit").EnumerateArray().Select(v => v.GetSingle())];
        foreach (var t in json.GetProperty("towns").EnumerateArray())
            towns.Add(new(t.GetProperty("name").GetString()!, new(t.GetProperty("x").GetSingle(), t.GetProperty("y").GetSingle()), t.GetProperty("rank").GetInt32()));
        home = towns.First(t => t.Name == "Izmir").At;
        foreach (var p in json.GetProperty("provinces").EnumerateObject())
        {
            float N(string key) => p.Value.GetProperty(key).GetSingle();
            var name = Provinces[int.Parse(p.Name) - 1].Name;
            // Small islands carry the name of their town only.
            if (!Placed.TryGetValue(name, out var spot))
            {
                if (N("area") < 14000) continue;
                spot = (new(N("x"), N("y")), N("angle"), N("length"));
            }
            words.Add(new(name.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant(), spot.At, spot.Angle, spot.Length, Mathf.Clamp(spot.Length / (name.Length * .95f), 13, 23)));
        }
        Lay("aegean.jpg", map, DrawInk, DrawTraffic);
        paint.SetShaderParameter("home", 1f);
        Vector2[] Sea(float[] lane)
        {
            var points = new List<Vector2> { home + new Vector2(-6, -2) };
            for (var i = 0; i < lane.Length; i += 2) points.Add(Place(lane[i], lane[i + 1]));
            return Smooth(points);
        }
        lanes.Add((Sea(Straits), true, ["istanbul"]));
        lanes.Add((Sea(West), true, ["venice", "marseille", "london", "amsterdam"]));
        lanes.Add((Sea(South), true, ["alexandria"]));
        var roads = json.GetProperty("roads").EnumerateObject().ToDictionary(r => r.Name, r => r.Value.EnumerateArray().Select(v => v.GetSingle()).ToArray());
        var way = Caravan.SelectMany(leg => roads[leg].Chunk(2).Select(p => new Vector2(p[0], p[1]))).ToList();
        lanes.Add((Smooth(way), false, ["persia", "india", "china"]));
        Apply();
    }

    public override void Point(Vector2 at, Vector2 moved)
    {
        Follow(at, moved);
        var p = (at - offset) / Zoom * areas.GetWidth() / Ui.W;
        var under = p.X >= 0 && p.Y >= 0 && p.X < areas.GetWidth() && p.Y < areas.GetHeight()
            ? Mathf.RoundToInt(areas.GetPixel((int)p.X, (int)p.Y).R * 255) : 0;
        if (under != hovered) { hovered = under; paint.SetShaderParameter("hovered", (float)hovered); }
        ink.QueueRedraw();
    }

    private bool Open(string[] routes) => State.Routes.Any(r => routes.Contains(r.Id) && Sim.Trade.TradeSystem.IsOpen(State, r));

    private void DrawInk(CanvasItem g)
    {
        var near = (Zoom - 1) / (MaxZoom - 1);
        foreach (var (lane, sea, routes) in lanes)
        {
            if (!sea) continue;
            var open = Open(routes);
            var line = lane.Select(Screen).ToArray();
            var width = Mathf.Lerp(1.7f, 3, near);
            Dashes(g, line, width + 1.6f, new Color("150b06", open ? .40f : .14f));
            Dashes(g, line, width, open ? new Color("e8c27a") : new Color("d8cba6", .32f));
        }
        for (var i = 0; i < words.Count; i++)
        {
            var w = words[i];
            var lit = hovered > 0 && w.Text[0] == char.ToUpperInvariant(Provinces[hovered - 1].Name[0]) && w.Text.Length == Provinces[hovered - 1].Name.Length;
            var size = (int)(w.Size * Mathf.Lerp(1, 1.9f, near));
            Letters(g, Ui.Font("AB"), w.Text, Screen(w.At), w.Angle, 0, w.Length * Zoom, size, lit ? new Color("fff3d2") : new Color("f6e7c0", .92f), new Color("1b0f07", lit ? .85f : .62f));
        }
        Sea(g, "AEGEAN SEA", Place(25.05f, 38.95f), 30, -.62f, 9);
        Sea(g, "MEDITERRANEAN", Place(30.62f, 36.52f), 15, 0, 3);
        if (Zoom > 1.5f) Sea(g, "Gulf of Smyrna", Place(26.42f, 38.86f), 11, 0, .5f);
        Sea(g, "SEA OF CRETE", Place(25.4f, 36.28f), 17, 0, 4);
        DrawCompass(g, Screen(new(455, 578)), 52 * Mathf.Lerp(1, 1.6f, near));
        foreach (var t in towns.OrderBy(t => t.Rank)) if (t.Name != "Izmir") DrawTown(g, t, near);
        DrawStar(g, Screen(home));
        if (hovered > 0) DrawTooltip(g, Provinces[hovered - 1], hovered == 1);
    }

    private void Sea(CanvasItem g, string text, Vector2 at, float size, float angle, float gap)
    {
        size *= Mathf.Lerp(1, 1.8f, (Zoom - 1) / (MaxZoom - 1));
        Letters(g, Ui.Font("AI"), text, Screen(at), angle, 0, 0, (int)size, new Color("e4dcb8", .62f), new Color("0c1a20", .32f), gap * Zoom);
    }

    /// A handful of roofs, a dome and minaret for the greater towns.
    private void DrawTown(CanvasItem g, Town t, float near)
    {
        var shown = t.Rank > 1 ? 1 : Mathf.SmoothStep(1.25f, 1.6f, Zoom);
        if (shown <= 0) return;
        var at = Screen(t.At);
        if (at.X < -80 || at.Y < -40 || at.X > Ui.W + 80 || at.Y > Ui.H + 40) return;
        var k = Mathf.Lerp(.82f, 1.55f, near) * (t.Rank == 3 ? 1.25f : t.Rank == 2 ? 1 : .8f);
        Color line = new("1b0f07", .9f * shown), wall = new("eadcb8", shown), dim = new("bfa983", shown), roof = new("a8482f", shown), dark = new("7d3022", shown), lead = new("8796a0", shown);
        void House(float x, float y, float w)
        {
            var o = at + new Vector2(x, y) * k;
            g.DrawRect(new Rect2(o + new Vector2(-w - 1, -4.6f) * k, new Vector2(2 * w + 2, 5.6f) * k), line);
            g.DrawRect(new Rect2(o + new Vector2(-w, -2.6f) * k, new Vector2(w * 1.1f, 2.8f) * k), wall);
            g.DrawRect(new Rect2(o + new Vector2(w * .1f, -2.6f) * k, new Vector2(w * .9f, 2.8f) * k), dim);
            g.DrawColoredPolygon([o + new Vector2(-w - .8f, -2.4f) * k, o + new Vector2(-w * .5f, -5.2f) * k, o + new Vector2(w * .3f, -5.2f) * k, o + new Vector2(w * .1f, -2.4f) * k], roof);
            g.DrawColoredPolygon([o + new Vector2(w * .1f, -2.4f) * k, o + new Vector2(w * .3f, -5.2f) * k, o + new Vector2(w + .8f, -2.4f) * k], dark);
        }
        g.DrawCircle(at + new Vector2(0, 1) * k, 7.5f * k, new Color("1b0f07", .16f * shown), true, -1, true);
        House(-5.5f, -1, 3);
        House(5.6f, -1.5f, 2.8f);
        if (t.Rank > 1)
        {
            var o = at + new Vector2(0, -2.4f) * k;
            g.DrawRect(new Rect2(o + new Vector2(3.6f, -13) * k, new Vector2(1.9f, 13) * k), line);
            g.DrawRect(new Rect2(o + new Vector2(4, -11.6f) * k, new Vector2(1.1f, 11.6f) * k), wall);
            g.DrawCircle(o + new Vector2(0, -4) * k, 4.4f * k, line, true, -1, true);
            g.DrawRect(new Rect2(o + new Vector2(-4.4f, -4) * k, new Vector2(8.8f, 4.6f) * k), line);
            g.DrawCircle(o + new Vector2(0, -4) * k, 3.6f * k, lead, true, -1, true);
            g.DrawRect(new Rect2(o + new Vector2(-3.7f, -3.6f) * k, new Vector2(7.4f, 3.8f) * k), wall);
        }
        House(-1.2f, 2.6f, 3);
        if (t.Rank == 3) { House(-9.5f, 2, 2.6f); House(8, 2.6f, 3); }
        var font = Ui.Font("AB");
        var size = (int)(Mathf.Lerp(12, 17, near) + (t.Rank == 3 ? 2 : t.Rank == 1 ? -1 : 0));
        var pen = at + new Vector2(-70, 5 * k + size);
        g.DrawStringOutline(font, pen, t.Name, HorizontalAlignment.Center, 140, size, 5, new Color("120a05", .8f * shown));
        g.DrawString(font, pen, t.Name, HorizontalAlignment.Center, 140, size, new Color("fbeecb", shown));
    }

    private void DrawTooltip(CanvasItem g, Province p, bool own)
    {
        var rows = new List<(string, string, Color)> { ("Seat", p.Seat, Ui.Cream) };
        if (own)
        {
            var mood = State.Estates.Count == 0 ? 60 : State.Estates.Values.Average(e => e.Satisfaction);
            rows.Add(("Population", State.Population.ToString("N0"), Ui.Cream));
            rows.Add(("Standing", $"{State.Reputation:0}", Ui.Cream));
            rows.Add(("Unrest", mood < 40 ? "High" : mood < 60 ? "Moderate" : "Low", mood < 40 ? Ui.Red : mood < 60 ? Ui.Gold : Ui.Green));
        }
        else rows.Add(("Governed by", "Another sancakbeyi", Ui.Dim));
        var size = new Vector2(244, 54 + rows.Count * 20);
        var at = Card(g, size);
        g.DrawString(Ui.Font("AB"), at + new Vector2(18, 28), $"Sanjak of {p.Name}", HorizontalAlignment.Left, -1, 19, Ui.Cream);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = at.Y + 54 + i * 20;
            g.DrawString(Ui.Font("FR"), new(at.X + 18, y), rows[i].Item1, HorizontalAlignment.Left, -1, 13, Ui.Dim.A(.85f));
            g.DrawString(Ui.Font("FS"), new(at.X + 18, y), rows[i].Item2, HorizontalAlignment.Right, size.X - 36, 13, rows[i].Item3);
        }
    }

    private void DrawTraffic(CanvasItem g)
    {
        var scale = Mathf.Lerp(1.15f, 2, (Zoom - 1) / (MaxZoom - 1));
        for (var n = 0; n < lanes.Count; n++)
        {
            var (lane, sea, routes) = lanes[n];
            if (!Open(routes)) continue;
            for (var k = 0; k < 2; k++)
            {
                var trip = (clock * (sea ? 1.6f : .8f) / lane.Length + n * .43f + k * .8f) % 2;
                var t = (trip < 1 ? trip : 2 - trip) * (lane.Length - 1.01f);
                var i = (int)t;
                var ahead = (lane[i + 1].X - lane[i].X) * (trip < 1 ? 1 : -1);
                g.DrawSetTransform(Screen(lane[i].Lerp(lane[i + 1], t - i)) + new Vector2(0, Mathf.Sin(clock * 1.8f + n + k) * .7f), Mathf.Sin(clock * 1.3f + n + k) * (sea ? .05f : 0), new Vector2(ahead < 0 ? -scale : scale, scale));
                if (sea) DrawShip(g); else DrawCamel(g);
            }
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
