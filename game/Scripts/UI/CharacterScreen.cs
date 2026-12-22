using Godot;
using Sim.Core;

namespace Victoria.UI;

/// The look of the governor (cosmetic, kept in user://governor.cfg) and the start city.
/// Background, faith and traits live in the simulation's own Governor.
public static class Governor
{
    public static string Name = "Ahmed", City = "izmir_1600";
    public static readonly Dictionary<string, int> Picks = [];
    public static int Robe;
    private const string Path = "user://governor.cfg";

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("governor", "name", Name);
        file.SetValue("governor", "city", City);
        file.SetValue("governor", "robe", Robe);
        foreach (var (key, value) in Picks) file.SetValue("governor", key, value);
        file.Save(Path);
    }

    public static bool Load()
    {
        var file = new ConfigFile();
        if (file.Load(Path) != Error.Ok) return false;
        Name = (string)file.GetValue("governor", "name", Name);
        City = (string)file.GetValue("governor", "city", City);
        if (Lexicon.Cities.All(c => c.Id != City)) City = "izmir_1600";
        Robe = (int)file.GetValue("governor", "robe", Robe);
        foreach (var key in new[] { "origin", "face", "beard", "headwear" })
            if (file.HasSectionKey("governor", key)) Picks[key] = (int)file.GetValue("governor", key);
        return true;
    }
}

/// Character creation: identity and start city on the left, the model in the middle, career and
/// traits on the right. Every choice runs on a draft city of the chosen start, so the rules shown
/// are the simulation's; Begin hands that draft city to the game.
public partial class CharacterScreen : Control
{
    public Action? Back;
    public Action<SimState>? Begin;
    /// A fresh, unstarted city for the given start id.
    public Func<string, SimState> Draft = null!;

    private static readonly string[] Names = ["Ahmed", "Mehmed", "Mustafa", "Hasan", "Hüseyin", "Ali", "Yusuf", "Süleyman", "İbrahim", "Osman", "Murad", "Ömer"];
    private static readonly (string Key, string Label, string[] Values)[] Identity =
    [
        ("city", "City", Lexicon.Cities.Select(c => c.Name).ToArray()),
        ("origin", "Origin", ["Anatolian Turk", "Rumelian", "Bosnian", "Albanian", "Circassian", "Arab"]),
        ("background", "Background", Sim.Politics.Governor.Backgrounds.Select(b => Lexicon.GovernorName(b.Id)).ToArray()),
        ("faith", "Faith", Sim.Politics.Religion.Choices.Select(f => Lexicon.GovernorName(f.Id)).ToArray()),
        ("age", "Age", []),
        ("face", "Face", Enumerable.Range(1, 12).Select(i => $"Face {i} of 12").ToArray()),
        ("beard", "Beard", ["Full, trimmed", "Long", "Short", "Moustache only"]),
        ("headwear", "Headwear", ["Mücevveze turban", "Kavuk", "Örf turban", "Börk"]),
        ("robe", "Robe", []),
    ];
    private static readonly Color[] Robes = [new("6b2024"), new("2d4a5a"), new("4a5a2d"), new("7a5a28"), new("2b2b2b")];
    private static readonly Sim.Politics.Trait[] Choosable = [.. Sim.Politics.Governor.Traits, .. Sim.Politics.Governor.Flaws];

    private Control dynamic = null!;
    private readonly RandomNumberGenerator rng = new();
    private SimState draft = null!;
    private string notice = "";
    private Sim.Politics.Governor G => draft.Governor;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/title.jpg", true)).At(-260, 0, 1860, 960);
        this.Add(Ui.Vignette()).FullRect();
        this.Add(Ui.Fill(new Color("0d0907", .5f))).FullRect();
        var light = new Gradient();
        light.SetColor(0, new Color("d9a661", .28f));
        light.SetColor(1, new Color(0, 0, 0, 0));
        this.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = light, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new(.5f, .5f), FillTo = new(1, .5f), Width = 128, Height = 160 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).At(480, 80, 640, 820);
        this.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawSetTransform(new(800, 870), 0, new(1, 20 / 160f));
                o.DrawArc(Vector2.Zero, 160, 0, Mathf.Tau, 96, Ui.Gold.A(.5f), 8);
                o.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                o.DrawDiamondRule(new(800, 84), 138, 7, .7f, 12);
                o.DrawDiamondRule(new(250, 172), 68, 7, .7f, 12);
                o.DrawDiamondRule(new(1350, 172), 68, 7, .7f, 12);
                o.DrawLine(new(80, 246.5f), new(420, 246.5f), Ui.RuleColor.A(.5f), 1);
                o.DrawLine(new(1180, 504.5f), new(1520, 504.5f), Ui.RuleColor.A(.4f), 1);
                o.DrawLine(new(1440, 934.5f), new(1540, 934.5f), Ui.Gold, 1);
            }
        }).FullRect();
        this.Add(new Ornament
        {
            Paint = o =>
            {
                for (var i = 0; i < 10; i++)
                {
                    o.DrawSetTransform(new(800, 868), 0, new(1, .13f));
                    o.DrawCircle(Vector2.Zero, 150 - i * 9, new Color(0, 0, 0, .09f));
                }
                o.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
        }).FullRect();
        var figure = this.Add(Ui.Image("Characters/governor.png")).At(500, 125, 600, 750);
        figure.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        this.Add(Ui.Text("Create Your Governor", "AB", 34, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(400, 34, 800, 46);

        this.Add(Ui.Panel()).At(40, 110, 420, 760);
        this.Add(Ui.Text("Identity", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 136, 420, 33);
        this.Add(Ui.Text("NAME", "FM", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(80, 194, 60, 13);
        this.Add(Ui.Panel()).At(1140, 110, 420, 760);
        this.Add(Ui.Text("Career", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(1140, 136, 420, 33);
        this.Add(Ui.Text("Points to spend", "AI", 15, Ui.Dim, .8f)).At(1180, 194, 160, 20);
        this.Add(Ui.Text("Traits", "AB", 20, Ui.GoldLight)).At(1180, 520, 120, 27);
        this.Add(Ui.Text("Flaws give a point · one at most", "AI", 13, Ui.Dim, .7f, HorizontalAlignment.Right)).At(1300, 524, 220, 18);

        var back = this.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(60, 900, 120, 27);
        back.Pressed += () => Back?.Invoke();
        var begin = this.Add(new TextItem { Text = "Begin  ›", NormalFont = "AB", SelectedFont = "AB", NormalSize = 28, SelectedSize = 28,
            NormalColor = Ui.Cream, SelectedColor = new("fff3d8"), NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1360, 894, 180, 38);
        begin.Pressed += Start;
        var random = this.Add(new TextItem { Text = "Randomize all", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 812, 140, 22);
        random.Pressed += Randomize;
        dynamic = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 1600, 960);
        Open(Governor.City, "tuccar_ailesi", "sunni", []);
    }

    /// A new draft for the city, carrying over the choices that are still allowed there.
    private void Open(string city, string background, string faith, IEnumerable<string> traits)
    {
        Governor.City = city;
        draft = Draft(city);
        Try("name", Governor.Name);
        Try("background", background);
        if (!Try("faith", faith)) Try("faith", Sim.Politics.Religion.Choices.First(f => G.Blocker(draft, "faith", f.Id) == null).Id);
        foreach (var t in traits.OrderBy(id => Sim.Politics.Governor.Get(id).Points)) Try("add", t);
        Redraw();
    }

    private bool Try(string action, string id)
    {
        if (G.Blocker(draft, action, id) != null) return false;
        CommandHandler.Execute(draft, new("governor", action, Choice: id));
        return true;
    }

    /// The simulation's refusals are Turkish; the screen says them in English.
    private string Refusal(string action, string id) => action switch
    {
        "add" when Sim.Politics.Governor.Get(id).Kind == "flaw" && G.Picks.Any(p => Sim.Politics.Governor.Get(p).Kind == "flaw") => "Only one flaw can be chosen.",
        "add" => $"Not enough points: {G.PointsLeft} left.",
        "remove" => "Remove a trait first: this flaw pays for it.",
        "faith" => $"This faith may not hold office in {Lexicon.City(Governor.City).Name}. A convert may.",
        _ => "Not allowed.",
    };

    private void Choose(string action, string id)
    {
        notice = Try(action, id) ? "" : Refusal(action, id);
        Redraw();
    }

    private void Start()
    {
        Governor.Save();
        Try("name", Governor.Name);
        if (G.Blocker(draft, "confirm") != null) { notice = "Choose a background first."; Redraw(); return; }
        CommandHandler.Execute(draft, new("governor", "confirm"));
        Begin?.Invoke(draft);
    }

    private string Pick(string key, string[] values) => values[Governor.Picks.GetValueOrDefault(key) % values.Length];

    private void Randomize()
    {
        Governor.Name = Names[rng.RandiRange(0, Names.Length - 1)];
        foreach (var key in new[] { "origin", "face", "beard", "headwear" })
            Governor.Picks[key] = rng.RandiRange(0, Identity.First(i => i.Key == key).Values.Length - 1);
        Governor.Robe = rng.RandiRange(0, Robes.Length - 1);
        var backgrounds = Sim.Politics.Governor.Backgrounds;
        var traits = Sim.Politics.Governor.Traits.OrderBy(_ => rng.Randi()).Take(2).Select(t => t.Id);
        notice = "";
        Open(Governor.City, backgrounds[rng.RandiRange(0, backgrounds.Length - 1)].Id, G.Faith, traits);
    }

    private void Step(string key, int by)
    {
        notice = "";
        switch (key)
        {
            case "city":
                var cities = Lexicon.Cities;
                var next = cities[(Array.FindIndex(cities, c => c.Id == Governor.City) + by + cities.Length) % cities.Length].Id;
                Open(next, G.Background, G.Faith, [.. G.Picks]);
                return;
            case "background":
                var all = Sim.Politics.Governor.Backgrounds;
                Choose("background", all[(Array.FindIndex(all, b => b.Id == G.Background) + by + all.Length) % all.Length].Id);
                return;
            case "faith":
                var faiths = Sim.Politics.Religion.Choices;
                var at = Array.FindIndex(faiths, f => f.Id == G.Faith);
                for (var i = 1; i <= faiths.Length; i++)
                {
                    var f = faiths[((at + by * i) % faiths.Length + faiths.Length) % faiths.Length];
                    if (G.Blocker(draft, "faith", f.Id) == null) { Choose("faith", f.Id); return; }
                }
                notice = Refusal("faith", "");
                Redraw();
                return;
            default:
                var values = Identity.First(i => i.Key == key).Values;
                Governor.Picks[key] = (Governor.Picks.GetValueOrDefault(key) + by + values.Length) % values.Length;
                Redraw();
                return;
        }
    }

    private string Shown(string key, string[] values) => key switch
    {
        "city" => Lexicon.City(Governor.City).Name,
        "background" => G.Background == "" ? "—" : Lexicon.GovernorName(G.Background),
        "faith" => Lexicon.GovernorName(G.Faith == "" ? "sunni" : G.Faith),
        _ => Pick(key, values),
    };

    private void Redraw()
    {
        foreach (var child in dynamic.GetChildren()) child.QueueFree();
        dynamic.Add(Ui.Text(Governor.Name, "AB", 24, Ui.Cream)).At(80, 212, 300, 33);
        var reroll = dynamic.Add(new RerollButton()).At(398, 212, 28, 30);
        reroll.Pressed += () => { Governor.Name = Names[(Array.IndexOf(Names, Governor.Name) + 1 + rng.RandiRange(0, Names.Length - 2)) % Names.Length]; Try("name", Governor.Name); Redraw(); };

        for (var i = 0; i < Identity.Length; i++)
        {
            var (key, label, values) = Identity[i];
            var y = 270 + i * 56f;
            var row = dynamic.Add(new GlowRow()).At(60, y - 8, 380, 48);
            var name = dynamic.Add(Ui.Text(label, "AR", 18, Ui.Dim, .9f)).At(80, y, 130, 24);
            row.HoverChanged = lit => Ui.Style(name, lit ? "AB" : "AR", 18, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
            if (i < Identity.Length - 1) dynamic.Add(Ui.Fill(Ui.RuleColor.A(.15f))).At(80, y + 38, 340, 1);
            if (key == "age")
            {
                // The simulation sets the starting age from the background.
                var age = Sim.Politics.Governor.StartAge.GetValueOrDefault(G.Background, 35);
                dynamic.Add(Ui.Text($"{age}  ·  set by background", "FR", 14, Ui.Cream, 1, HorizontalAlignment.Center)).At(226, y + 1, 188, 17);
                continue;
            }
            if (key == "robe")
            {
                for (var r = 0; r < Robes.Length; r++)
                {
                    var index = r;
                    var swatch = dynamic.Add(new Swatch { Fill = Robes[r], Chosen = Governor.Robe == r }).At(218 + r * 40, y - 2, 26, 26);
                    swatch.Pressed += () => { Governor.Robe = index; Redraw(); };
                }
                continue;
            }
            dynamic.Add(Ui.Text(Shown(key, values), "FR", 14, Ui.Cream, 1, HorizontalAlignment.Center)).At(226, y + 1, 188, 17);
            var left = dynamic.Add(new TextItem { Text = "‹", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(202, y - 4, 22, 30);
            var right = dynamic.Add(new TextItem { Text = "›", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(412, y - 4, 22, 30);
            left.Pressed += () => Step(key, -1);
            right.Pressed += () => Step(key, 1);
            row.Pressed += () => Step(key, 1);
        }

        // Career: what the chosen background and faith do, in the simulation's numbers.
        dynamic.Add(Ui.Text(G.PointsLeft.ToString(), "AB", 22, G.PointsLeft < 0 ? Ui.Red : Ui.Cream, 1, HorizontalAlignment.Right)).At(1470, 190, 50, 30);
        var region = Lexicon.City(Governor.City);
        var lines = new (string Head, string Body)[]
        {
            (region.Name, region.Region),
            (Lexicon.GovernorName(G.Background), Lexicon.Governor.GetValueOrDefault(G.Background).Effect ?? ""),
            (Lexicon.GovernorName(G.Faith == "" ? "sunni" : G.Faith), Lexicon.Governor.GetValueOrDefault(G.Faith == "" ? "sunni" : G.Faith).Effect ?? ""),
        };
        for (var i = 0; i < lines.Length; i++)
        {
            var y = 240 + i * 82f;
            dynamic.Add(new Ornament { Paint = o => o.DrawDiamond(new(5, 12), 7, Ui.Gold) }).At(1180, y, 12, 24);
            dynamic.Add(Ui.Text(lines[i].Head, "AB", 19, Ui.Cream)).At(1198, y, 322, 26);
            var body = Ui.Text(lines[i].Body, "AR", 15, Ui.Dim, .85f, HorizontalAlignment.Left, 0, false);
            body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            dynamic.Add(body.At(1198, y + 27, 322, 44));
        }

        for (var i = 0; i < Choosable.Length; i++)
        {
            var trait = Choosable[i];
            var chosen = G.Picks.Contains(trait.Id);
            var flaw = trait.Kind == "flaw";
            var x = i % 2 == 0 ? 1174 : 1350;
            var y = 550 + i / 2 * 52f;
            var cell = dynamic.Add(new GlowRow { Chosen = chosen, Strength = .1f }).At(x, y, 168, 48);
            cell.Pressed += () => Choose(chosen ? "remove" : "add", trait.Id);
            var (title, effect) = Lexicon.Governor.GetValueOrDefault(trait.Id, (trait.Title, trait.Summary));
            dynamic.Add(Ui.Text(title, chosen ? "AB" : "AR", 16, chosen ? Ui.Cream : flaw ? new Color("c98a7a") : Ui.Dim, chosen ? 1 : .8f)).At(x + 10, y + 6, 130, 22);
            var cost = flaw ? "+1" : new string('◆', trait.Points);
            dynamic.Add(Ui.Text(cost, "FS", 11, flaw ? Ui.Green : Ui.Gold, .9f, HorizontalAlignment.Right)).At(x + 120, y + 9, 40, 14);
            dynamic.Add(Ui.Text(effect, "FR", 11, chosen ? (flaw ? Ui.Red : Ui.Green) : Ui.Dim, chosen ? .95f : .55f)).At(x + 10, y + 26, 156, 13);
        }

        if (notice != "")
            dynamic.Add(Ui.Text(notice, "AI", 17, new("e0907a"), 1, HorizontalAlignment.Center)).At(480, 900, 640, 24);
    }
}

public partial class Swatch : Button
{
    public Color Fill;
    public bool Chosen;
    public Swatch()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
    }
    public override void _Draw()
    {
        var c = Size / 2;
        DrawCircle(c, 11, Fill);
        DrawArc(c, 11, 0, Mathf.Tau, 32, Chosen ? new Color("e9d2a0") : new Color(0, 0, 0, .4f), Chosen ? 2 : 1, true);
    }
}

/// Circular arrow for picking another name.
public partial class RerollButton : Button
{
    public RerollButton()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TooltipText = "Another name";
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }
    public override void _Draw()
    {
        var color = IsHovered() ? Ui.Cream : Ui.Gold;
        var c = Size / 2;
        DrawArc(c, 8, -2.2f, 3.4f, 24, color, 1.6f, true);
        var tip = c + new Vector2(Mathf.Cos(-2.2f), Mathf.Sin(-2.2f)) * 8;
        DrawColoredPolygon([tip + new Vector2(-4, -2), tip + new Vector2(3, -3), tip + new Vector2(0, 4)], color);
    }
}
