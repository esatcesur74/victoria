using Godot;
using System.Text.Json;

namespace Victoria.UI;

/// Painted maps: the sanjaks around Izmir, and zoomed out, the Old World in 1600.
public partial class MapScreen : Control
{
    public Sim.Core.SimState State = null!;
    public Action? Closed;
    public Action<bool>? WorldChanged;
    public Action<bool, Action>? Travel;
    public bool World { get; private set; }

    private record Label(string Text, Vector2 At, int Size, bool Italic, Color Color, float Rotation, float Spacing);
    private record Sheet(List<Label> Labels, List<Vector2> Dots, Rect2 Star, Rect2 Pill, Vector2 PillText, int PillSize,
        List<Vector2[]> Routes, Vector3 Compass);

    private static readonly string[] Regions =
    [
        "sigla", "saruhan", "aydin", "mentese", "karesi", "hudavendigar", "kutahya", "denizli", "hamid", "teke", "biga", "gelibolu",
        "midilli", "sakiz", "sisam", "rodos", "egriboz", "mora", "tinos", "naxos", "limni", "thrace", "rumeli", "cyclades", "eskisehir", "konya",
    ];
    private static readonly Dictionary<string, (string Name, string Seat)> RegionNames = new()
    {
        ["sigla"] = ("Sığla", "Izmir"), ["saruhan"] = ("Saruhan", "Manisa"), ["aydin"] = ("Aydın", "Güzelhisar"),
        ["mentese"] = ("Menteşe", "Muğla"), ["karesi"] = ("Karesi", "Balıkesir"), ["hudavendigar"] = ("Hüdavendigâr", "Bursa"),
        ["kutahya"] = ("Kütahya", "Kütahya"), ["denizli"] = ("Denizli", "Denizli"), ["hamid"] = ("Hamid", "Isparta"),
        ["teke"] = ("Teke", "Antalya"), ["biga"] = ("Biga", "Biga"), ["gelibolu"] = ("Gelibolu", "Gelibolu"),
        ["midilli"] = ("Midilli", "Midilli"), ["sakiz"] = ("Sakız", "Sakız"), ["sisam"] = ("Sisam", "Sisam"),
        ["rodos"] = ("Rodos", "Rodos"), ["egriboz"] = ("Eğriboz", "Eğriboz"), ["mora"] = ("Mora", "Mistra"),
        ["tinos"] = ("İstendil", "İstendil"), ["naxos"] = ("Nakşa", "Nakşa"), ["limni"] = ("Limni", "Limni"),
        ["thrace"] = ("Çirmen", "Edirne"), ["rumeli"] = ("Selanik", "Selanik"), ["cyclades"] = ("Andros", "Andros"),
        ["eskisehir"] = ("Sultanönü", "Eskişehir"), ["konya"] = ("Konya", "Konya"),
    };

    private Sheet sanjaks = null!;
    private Texture2D sanjakImage = null!;
    private WorldSheet sheet = null!;
    private Image regionImage = null!;
    private readonly ShaderMaterial highlight = new();
    private float zoom = 1;
    private Vector2 offset;
    private int hovered = -1;
    private Vector2 mouse;
    private bool dragging;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        sanjakImage = Ui.Tex("Maps/sanjaks.jpg");
        var regions = Ui.Tex("Maps/sanjak_regions.png");
        regionImage = regions.GetImage();
        if (regionImage.IsCompressed()) regionImage.Decompress();
        highlight.Shader = new Shader
        {
            Code = """
                shader_type canvas_item;
                uniform sampler2D regions : filter_nearest;
                uniform float hovered = -1.0;
                uniform float home = 1.0;
                void fragment() {
                    float id = floor(texture(regions, UV).r * 255.0 + 0.5);
                    vec4 c = vec4(0.0);
                    if (abs(id - home) < 0.5) c = vec4(0.42, 0.11, 0.13, 0.10);
                    if (abs(id - hovered) < 0.5) c = vec4(1.0, 0.93, 0.76, 0.16);
                    COLOR = c;
                }
                """
        };
        highlight.SetShaderParameter("regions", regions);
        var json = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://Art/UI/Maps/labels.json")).RootElement;
        sanjaks = Read(json.GetProperty("sanjaks"));
        sheet = this.Add(new WorldSheet { State = State, Visible = false });
        overlay = this.Add(new TextureRect { Texture = regions, Material = highlight,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore });
        ink = this.Add(new Ornament { Paint = DrawInk });
        ink.FullRect();
        offset = Vector2.Zero;
        Clamp();
    }

    private static Sheet Read(JsonElement e)
    {
        var labels = e.GetProperty("labels").EnumerateArray().Select(l => new Label(
            l[0].GetString()!, new(l[1].GetSingle(), l[2].GetSingle()), l[3].GetInt32(), l[4].GetString() == "I",
            new Color(l[5].GetString()!, l[6].GetSingle()), l[7].GetSingle(), l[3].GetInt32() * l[8].GetSingle() / 100)).ToList();
        var dots = e.GetProperty("dots").EnumerateArray().Select(d => new Vector2(d[0].GetSingle() + 3.5f, d[1].GetSingle() + 3.5f)).ToList();
        var home = e.GetProperty("home");
        var star = home.GetProperty("star");
        var pill = home.GetProperty("pill");
        var label = home.GetProperty("label");
        var routes = e.GetProperty("routes").EnumerateArray()
            .Select(r => r.EnumerateArray().Select(p => new Vector2(p[0].GetSingle(), p[1].GetSingle())).ToArray()).ToList();
        var c = e.GetProperty("compass");
        return new(labels, dots, new(star[0].GetSingle(), star[1].GetSingle(), star[2].GetSingle(), star[2].GetSingle()),
            new(pill[0].GetSingle(), pill[1].GetSingle(), pill[2].GetSingle(), pill[3].GetSingle()),
            new(label[0].GetSingle(), label[1].GetSingle()), label[2].GetInt32(), routes,
            new(c[0].GetSingle(), c[1].GetSingle(), c[2].GetSingle()));
    }

    private void Go(bool world)
    {
        if (Travel != null) Travel(world, () => ShowWorld(world));
        else ShowWorld(world);
    }

    public void ShowWorld(bool world)
    {
        if (World == world) return;
        World = world;
        hovered = -1;
        sheet.State = State;
        sheet.Visible = world;
        if (world) sheet.Enter();
        else { zoom = 1; offset = Vector2.Zero; }
        WorldChanged?.Invoke(world);
        QueueRedraw();
    }

    private void Clamp()
    {
        zoom = Mathf.Clamp(zoom, 1, 3);
        offset = offset.Clamp(new Vector2(Ui.W, Ui.H) * (1 - zoom), Vector2.Zero);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton b && b.Pressed)
        {
            if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                var factor = b.ButtonIndex == MouseButton.WheelUp ? 1.15f : 1 / 1.15f;
                if (World) { if (!sheet.Wheel(b.Position, factor > 1)) Go(false); }
                else if (factor < 1 && zoom <= 1.001f) Go(true);
                else if (factor > 1 && zoom >= 2.999f) Closed?.Invoke();
                else
                {
                    var before = (b.Position - offset) / zoom;
                    zoom *= factor;
                    Clamp();
                    offset = b.Position - before * zoom;
                    Clamp();
                }
                QueueRedraw();
                AcceptEvent();
                return;
            }
            dragging = b.ButtonIndex is MouseButton.Left or MouseButton.Middle;
            if (World && b.ButtonIndex == MouseButton.Left)
            {
                if (sheet.AtHome(b.Position)) { Go(false); dragging = false; return; }
                if (ZoomBar.Grow(6).HasPoint(b.Position))
                {
                    sheet.Wheel(new Vector2(Ui.W, Ui.H) / 2, b.Position.Y < ZoomBar.GetCenter().Y);
                    dragging = false;
                    return;
                }
            }
            sheet.Drag(World && dragging);
        }
        else if (e is InputEventMouseButton { Pressed: false }) { dragging = false; sheet.Drag(false); }
        else if (e is InputEventMouseMotion m)
        {
            mouse = m.Position;
            if (World) { sheet.Point(m.Position, m.Relative); return; }
            if (dragging && !World) { offset += m.Relative; Clamp(); }
            var id = -1;
            if (!World)
            {
                var p = (m.Position - offset) / zoom;
                if (p.X >= 0 && p.Y >= 0 && p.X < regionImage.GetWidth() && p.Y < regionImage.GetHeight())
                    id = Mathf.RoundToInt(regionImage.GetPixel((int)p.X, (int)p.Y).R * 255) - 1;
            }
            hovered = id;
            QueueRedraw();
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key || !Visible) return;
        if (key.Keycode == Key.Escape) { Closed?.Invoke(); GetViewport().SetInputAsHandled(); }
    }

    private static Vector2 Home(Sheet s) => s.Star.Position + s.Star.Size / 2;

    public override void _Draw()
    {
        if (!World)
        {
            DrawSetTransform(offset, 0, Vector2.One * zoom);
            DrawTextureRect(sanjakImage, new Rect2(0, 0, Ui.W, Ui.H), false);
        }
        overlay.Visible = !World;
        overlay.Position = offset;
        overlay.Size = new Vector2(Ui.W, Ui.H) * zoom;
        highlight.SetShaderParameter("hovered", hovered + 1f);
        ink.QueueRedraw();
    }

    // The knob follows the sheet while it glides.
    public override void _Process(double delta) { if (World && Visible) ink.QueueRedraw(); }

    private void DrawInk(CanvasItem g)
    {
        if (!World) DrawSheet(g, sanjaks);
        DrawZoom(g);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (!World && hovered >= 0) DrawTooltip(g);
    }

    private TextureRect overlay = null!;
    private Ornament ink = null!;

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
        var here = Mathf.Lerp(bottom, top, (sheet.Zoom - 1) / (WorldSheet.MaxZoom - 1));
        g.DrawLine(new(x, here), new(x, bottom), Ui.Gold, 2);
        g.DrawDiamond(new(x, here), 11, new("e9d2a0"));
        var font = Ui.Font("AR");
        g.DrawString(font, new(ZoomBar.Position.X, ZoomBar.Position.Y + 16), "+", HorizontalAlignment.Center, ZoomBar.Size.X, 20, Ui.Gold);
        g.DrawString(font, new(ZoomBar.Position.X, ZoomBar.End.Y - 4), "–", HorizontalAlignment.Center, ZoomBar.Size.X, 20, Ui.Gold);
    }

    private void DrawSheet(CanvasItem g, Sheet s)
    {
        foreach (var route in s.Routes)
            for (var i = 0; i < route.Length - 1; i++)
                g.DrawDashedLine(route[i], route[i + 1], Ui.Bordo.A(.9f), 2, 8, true, true);
        foreach (var dot in s.Dots)
        {
            g.DrawCircle(dot, 4.1f, new Color("efe3c6"));
            g.DrawCircle(dot, 3.5f, new Color("3e2c1c"));
        }
        foreach (var l in s.Labels)
        {
            var font = Ui.Font(l.Italic ? "AI" : "AB", l.Spacing);
            var height = font.GetHeight(l.Size);
            var rotation = Mathf.DegToRad(-l.Rotation);
            g.DrawSetTransformMatrix(GetCanvasTransformFor() * new Transform2D(rotation, l.At));
            g.DrawString(font, new Vector2(0, font.GetAscent(l.Size) + (height - font.GetAscent(l.Size) - font.GetDescent(l.Size)) / 2), l.Text,
                HorizontalAlignment.Left, -1, l.Size, l.Color);
        }
        g.DrawSetTransformMatrix(GetCanvasTransformFor());
        var (cx, cy, size) = (s.Compass.X, s.Compass.Y, s.Compass.Z);
        var center = new Vector2(cx + size / 2, cy + size / 2);
        var ink = new Color("3d4a4c");
        g.DrawColoredPolygon(Ui.Star(center, size / 2, size / 2 * .22f, 4), ink);
        g.DrawArc(center, size * .364f, 0, Mathf.Tau, 64, ink, 1, true);
        g.DrawColoredPolygon(Ui.Star(center, size * .21f, size * .21f * .35f, 8), new Color("6b2124"));
        var n = Ui.Font("AB");
        g.DrawString(n, center + new Vector2(-5, -size / 2 - 6), "N", HorizontalAlignment.Left, -1, 14, ink.A(.7f));

        var star = s.Star;
        var c = star.Position + star.Size / 2;
        var outline = Ui.Star(c, star.Size.X / 2 + 1.2f, (star.Size.X / 2 + 1.2f) * .6f, 8);
        g.DrawColoredPolygon(outline, new Color("3a1a10"));
        g.DrawColoredPolygon(Ui.Star(c, star.Size.X / 2, star.Size.X / 2 * .6f, 8), new Color("e2c27a"));
        var pill = s.Pill;
        g.DrawRect(pill, new Color("6b1d20"));
        g.DrawRect(pill, Ui.Gold, false, 1);
        g.DrawString(Ui.Font("AB"), new(pill.Position.X + 6, pill.Position.Y + pill.Size.Y / 2 + s.PillSize * .36f), "Izmir",
            HorizontalAlignment.Center, pill.Size.X - 12, s.PillSize, new Color("f6e6c4"));
    }

    private Transform2D GetCanvasTransformFor() => new Transform2D(0, Vector2.One * zoom, 0, offset);

    private void DrawTooltip(CanvasItem g)
    {
        var key = Regions[hovered];
        var (name, seat) = RegionNames[key];
        var rows = new List<(string, string, Color)> { ("Seat", seat, Ui.Cream) };
        if (key == "sigla")
        {
            var mood = State.Estates.Count == 0 ? 60 : State.Estates.Values.Average(e => e.Satisfaction);
            rows.Add(("Population", State.Population.ToString("N0"), Ui.Cream));
            rows.Add(("Standing", $"{State.Reputation:0}", Ui.Cream));
            rows.Add(("Unrest", mood < 40 ? "High" : mood < 60 ? "Moderate" : "Low", mood < 40 ? Ui.Red : mood < 60 ? Ui.Gold : Ui.Green));
        }
        else rows.Add(("Governed by", "Another sancakbeyi", Ui.Dim));
        var size = new Vector2(240, 58 + rows.Count * 17);
        var at = (mouse + new Vector2(22, 18)).Clamp(Vector2.Zero, new Vector2(Ui.W, Ui.H) - size);
        g.DrawRect(new Rect2(at, size), new Color("17120e", .93f));
        g.DrawRect(new Rect2(at, size), Ui.Gold.A(.55f), false, 1);
        g.DrawString(Ui.Font("AB"), at + new Vector2(20, 32), $"Sanjak of {name}", HorizontalAlignment.Left, -1, 19, Ui.Cream);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = at.Y + 58 + i * 17;
            g.DrawString(Ui.Font("FR"), new(at.X + 20, y), rows[i].Item1, HorizontalAlignment.Left, -1, 12, Ui.Dim.A(.8f));
            g.DrawString(Ui.Font("FS"), new(at.X + 20, y), rows[i].Item2, HorizontalAlignment.Right, size.X - 40, 12, rows[i].Item3);
        }
    }
}
