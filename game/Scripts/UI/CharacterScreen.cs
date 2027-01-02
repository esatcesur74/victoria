using Godot;
using Sim.Core;

namespace Victoria.UI;

/// The look of the governor (cosmetic, kept in user://governor.cfg) and the start city.
/// Background, faith and traits live in the simulation's own Governor.
public static class Governor
{
    public static string Name = "Ahmed", City = "izmir_1600";
    public static readonly Dictionary<string, int> Picks = [];
    /// Follows the career until the game keeps the age itself; it greys the beard.
    public static int Age = 35;
    private const string Path = "user://governor.cfg";

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("governor", "name", Name);
        file.SetValue("governor", "city", City);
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
        foreach (var key in file.GetSectionKeys("governor"))
            if (key is not ("name" or "city" or "age" or "look" or "attributes" or "traits") && file.GetValue("governor", key).VariantType == Variant.Type.Int)
                Picks[key] = Math.Max(0, (int)file.GetValue("governor", key));
        // Governors made before faces and headwear were chosen apart.
        if (!Picks.ContainsKey("face") && file.HasSectionKey("governor", "look"))
        {
            var look = Math.Clamp((int)file.GetValue("governor", "look"), 0, 9);
            Picks["face"] = look == 0 ? 1 : look - 1;
            Picks["hat"] = new[] { 0, 2, 2, 3, 4, 3, 5, 3, 11, 12 }[look];
        }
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

    private static string[] Names => Sim.Politics.Names.Men(Governor.City);
    /// Where a governor of the city may come from, with the usual face, skin (darker as it grows) and beard of people from there.
    private static (string Name, int Face, int Skin, int Beard)[] Origins => Governor.City switch
    {
        "venice_1600" => [("Venetian", 8, 32, 2), ("Paduan", 3, 34, 2), ("Veronese", 0, 34, 3), ("Istrian", 4, 32, 1), ("Dalmatian", 1, 40, 0), ("Greek of Crete", 5, 48, 1)],
        "amsterdam_1600" => [("Hollander", 8, 22, 4), ("Zeelander", 0, 24, 3), ("Frisian", 3, 20, 4), ("Brabanter", 4, 28, 2), ("Fleming", 8, 26, 3), ("Huguenot", 1, 32, 1)],
        "london_1600" => [("Londoner", 8, 24, 3), ("Yorkshireman", 0, 22, 2), ("Devon man", 3, 26, 4), ("Welshman", 4, 26, 1), ("Scot", 8, 20, 3), ("Huguenot", 1, 32, 1)],
        "lisbon_1600" => [("Lisboner", 1, 40, 2), ("Man of the Minho", 3, 34, 2), ("Alentejano", 5, 48, 1), ("Algarvian", 0, 50, 1), ("Azorean", 4, 38, 3), ("Castilian", 8, 40, 0)],
        "paris_1600" => [("Parisian", 8, 30, 1), ("Norman", 0, 24, 3), ("Burgundian", 3, 32, 1), ("Gascon", 1, 40, 1), ("Lyonnais", 5, 36, 2), ("Florentine", 1, 42, 2)],
        "seville_1600" => [("Sevillian", 1, 42, 1), ("Castilian", 8, 38, 0), ("Granadan", 5, 50, 1), ("Basque", 3, 30, 2), ("Genoese", 0, 38, 2), ("Fleming", 8, 26, 3)],
        "isfahan_1600" => [("Persian", 1, 52, 1), ("Qizilbash Turkmen", 3, 48, 2), ("Georgian", 4, 34, 1), ("Circassian", 4, 26, 2), ("Kurd", 0, 50, 1), ("Lur", 5, 58, 1)],
        "agra_1600" => [("Hindustani", 1, 66, 1), ("Turani", 4, 48, 1), ("Iranian", 3, 50, 1), ("Rajput", 8, 64, 2), ("Kashmiri", 0, 44, 1), ("Afghan", 5, 56, 2)],
        "beijing_1600" => [("Man of Beijing", 1, 34, 1), ("Zhejiang scholar", 7, 30, 1), ("Shanxi man", 3, 36, 1), ("Shandong man", 0, 38, 1), ("Man of Huizhou", 4, 32, 1), ("Hui of Ox Street", 5, 44, 1)],
        "osaka_1600" => [("Man of Osaka", 1, 34, 2), ("Man of Omi", 3, 32, 1), ("Man of Owari", 0, 36, 1), ("Courtier of Kyoto", 7, 28, 1), ("Man of Satsuma", 5, 44, 2), ("Man of the north", 4, 30, 2)],
        "malacca_1600" => [("Casado of Malacca", 4, 58, 1), ("Reinol from Lisbon", 1, 40, 2), ("Man of Goa", 5, 62, 1), ("Man of Macau", 0, 44, 1), ("Azorean", 3, 38, 3), ("Man of the Minho", 8, 34, 2)],
        "manila_1600" => [("Castilian", 8, 38, 0), ("Sevillian", 1, 42, 1), ("Creole of Mexico", 4, 46, 1), ("Basque", 3, 30, 2), ("Extremaduran", 0, 44, 1), ("Born in Manila", 5, 54, 1)],
        "timbuktu_1600" => [("Man of Marrakesh", 1, 58, 1), ("Andalusian", 8, 42, 2), ("Man of Fez", 3, 46, 1), ("Man of the Dra", 5, 74, 1), ("Man of Tlemcen", 0, 50, 2), ("Songhay", 4, 94, 1)],
        "mexico_1600" => [("Creole of Mexico", 4, 46, 1), ("Castilian", 8, 38, 0), ("Basque", 3, 30, 2), ("Man of Puebla", 1, 50, 1), ("Montañés", 0, 34, 2), ("Noble of Tlatelolco", 5, 66, 1)],
        "surat_1600" => [("Gujarati", 5, 74, 1), ("Hindustani", 1, 70, 1), ("Iranian", 3, 52, 1), ("Turani", 4, 50, 1), ("Afghan", 0, 56, 2), ("Deccani", 5, 80, 1)],
        _ => [("Anatolian Turk", 1, 50, 0), ("Rumelian", 3, 40, 2), ("Bosnian", 8, 28, 4), ("Albanian", 0, 38, 3), ("Circassian", 4, 26, 1), ("Arab", 5, 74, 1)],
    };
    private static readonly (string Key, string Label)[] Identity = [("city", "City"), ("origin", "Origin"), ("background", "Background"), ("faith", "Faith")];
    /// Cloth dyes that the dyers of the time could make: madder, indigo, weld, walnut and their mixtures.
    private static readonly Color[] Robes = [new("9c2a2c"), new("2f5674"), new("4d6636"), new("a87a2e"), new("5b3a6b"), new("3a3634"), new("d8ccb0")];
    private static readonly Color[] Kaftans = [new("cdb584"), new("e4dccb"), new("8fa3a0"), new("a9b07c"), new("c98f62"), new("8c3b34"), new("40506a")];
    private static readonly Color[] Sashes = [new("1f6466"), new("8f2430"), new("b58a34"), new("33456e"), new("4f6b3a"), new("5a3a5e"), new("d6c8a6")];
    private static readonly Color[] Caps = [new("a32022"), new("2d3f58"), new("4a6430"), new("3a2f2a"), new("b08a3c"), new("5e2c58"), new("d8ccb0")];
    private static readonly Color Natural = new(0, 0, 0, 0);
    private static readonly Color[] Wraps = [Natural, new("f2ead8"), new("d9c48c"), new("5d7a4a"), new("8e2c2a"), new("3d5a78"), new("3c3634")];
    private static readonly Color[] Furs = [Natural, new("1d1a19"), new("e9e2d4"), new("a8602c"), new("8d8a86")];
    private static readonly string[] FurNames = ["Sable", "Black lamb", "Ermine", "Red fox", "Grey squirrel"];
    private static readonly Color[] Beards = [Natural, new("1c1714"), new("4a2f1f"), new("7a3d1e"), new("9c7a4a"), new("8f8a82"), new("e2ddd2")];
    private static readonly string[] BeardNames = ["As it grows", "Black", "Chestnut", "Auburn", "Fair", "Iron grey", "White"];
    private static readonly (string Name, float Width)[] Builds = [("Lean", .94f), ("Middling", 1), ("Stout", 1.07f)];
    private static readonly string[] Tabs = ["Face", "Headwear", "Dress"];
    private int tab;
    /// Until the player dresses the governor by hand, origin and background suggest the look.
    private bool ownDress, ownFace;
    private GovernorFigure figure = null!;
    private Control stage = null!;
    private TextItem view = null!;
    private bool close;
    private static readonly Sim.Politics.Trait[] Choosable = [.. Sim.Politics.Governor.Traits, .. Sim.Politics.Governor.Flaws];

    private Control dynamic = null!, desk = null!;
    private readonly RandomNumberGenerator rng = new();
    private SimState draft = null!;
    private string notice = "";
    private Sim.Politics.Governor G => draft.Governor;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        var painting = this.Add(Ui.Image("Paintings/title.jpg", true));
        painting.FullRect();
        painting.OffsetLeft = -260;
        this.Add(Ui.Vignette()).FullRect();
        this.Add(Ui.Fill(new Color("0d0907", .5f))).FullRect();
        desk = this.Frame(.5f);
        var light = new Gradient();
        light.SetColor(0, new Color("d9a661", .28f));
        light.SetColor(1, new Color(0, 0, 0, 0));
        desk.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = light, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new(.5f, .5f), FillTo = new(1, .5f), Width = 128, Height = 160 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).At(480, 80, 640, 820);
        desk.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawSetTransform(new(800, 870), 0, new(1, 20 / 160f));
                o.DrawArc(Vector2.Zero, 160, 0, Mathf.Tau, 96, Ui.Gold.A(.5f), 8);
                o.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                o.DrawDiamondRule(new(800, 84), 138, 7, .7f, 12);
                o.DrawLine(new(1540 - Ui.Font("AB").GetStringSize("Begin  ›", fontSize: 28).X, 941.5f), new(1540, 941.5f), Ui.Gold, Ui.Hair);
            }
        }).FullRect();
        desk.Add(new Ornament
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
        stage = desk.Add(new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true }).At(440, 96, 720, 864);
        stage.SetMeta("figure", true);
        figure = stage.Add(new GovernorFigure()).At(60, 29, 600, 750);
        desk.Add(Ui.Text("Create Your Governor", "AB", 34, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(400, 34, 800, 46);

        desk.Add(Ui.Panel()).At(40, 104, 420, 784);
        desk.Add(Ui.Panel()).At(1140, 104, 420, 784);
        desk.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawDiamondRule(new(250, 172), 68, 7, .7f, 12);
                o.DrawDiamondRule(new(1350, 172), 68, 7, .7f, 12);
                o.DrawLine(new(80, 248.5f), new(420, 248.5f), Ui.RuleColor.A(.5f), Ui.Hair);
                o.DrawLine(new(1180, TraitsTop - 14.5f), new(1520, TraitsTop - 14.5f), Ui.RuleColor.A(.4f), Ui.Hair);
            }
        }).FullRect();
        desk.Add(Ui.Text("Identity", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 130, 420, 33);
        desk.Add(Ui.Text("NAME", "FM", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(80, 190, 60, 13);
        AddName();
        desk.Add(Ui.Text("Career", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(1140, 130, 420, 33);
        Line("Points to spend", "AI", 16, Ui.Dim, .85f, 1300, TraitsTop, 190, 28, desk, HorizontalAlignment.Right);
        Line("Traits", "AB", 20, Ui.GoldLight, 1, 1180, TraitsTop, 80, 28, desk);

        var back = desk.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(60, 907, 120, 27);
        back.Pressed += () => Back?.Invoke();
        var begin = desk.Add(new TextItem { Text = "Begin  ›", NormalFont = "AB", SelectedFont = "AB", NormalSize = 28, SelectedSize = 28,
            NormalColor = Ui.Cream, SelectedColor = new("fff3d8"), NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1360, 901, 180, 38);
        begin.Pressed += Start;
        var random = desk.Add(new TextItem { Text = "Randomize all", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 826, 140, 22);
        random.Pressed += Randomize;
        view = desk.Add(new TextItem { Text = "Look closer", NormalFont = "AI", SelectedFont = "AI", NormalSize = 17, SelectedSize = 17,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false }).At(700, 908, 200, 24);
        view.Pressed += Approach;
        dynamic = desk.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 1600, 960);
        if (!Governor.Picks.ContainsKey("robe")) Clothe("tuccar_ailesi");
        Open(Governor.City, "tuccar_ailesi", "sunni", []);
    }

    /// A new draft for the city, carrying over the choices that are still allowed there.
    private void Open(string city, string background, string faith, IEnumerable<string> traits)
    {
        var moved = Governor.City != city;
        Governor.City = city;
        // A name the player typed stays; one from the list of another city gives way to one that is used here.
        if (!Names.Contains(Governor.Name) && Lexicon.Cities.Any(c => Sim.Politics.Names.Men(c.Id).Contains(Governor.Name)))
        {
            name.Text = Governor.Name = Names[0];
            moved = true;
        }
        if (moved && !ownFace) Settle(Governor.Picks.GetValueOrDefault("origin"));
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

    /// The name can be typed or drawn from the list.
    private void AddName()
    {
        name = desk.Add(new LineEdit { Text = Governor.Name, MaxLength = 18, ContextMenuEnabled = false, CaretBlink = true, SelectAllOnFocus = true }).At(76, 205, 300, 36);
        Ui.Style(name, "AB", 24, Ui.Cream);
        name.AddThemeColorOverride("caret_color", Ui.GoldLight);
        name.AddThemeColorOverride("selection_color", Ui.Gold.A(.35f));
        name.AddThemeConstantOverride("minimum_character_width", 0);
        var bare = new StyleBoxEmpty { ContentMarginLeft = 4 };
        foreach (var state in new[] { "normal", "focus", "read_only" }) name.AddThemeStyleboxOverride(state, bare);
        name.TextChanged += text => { if (text.Trim() != "") Governor.Name = text.Trim(); };
        name.TextSubmitted += _ => name.ReleaseFocus();
        name.FocusExited += () => name.Text = Governor.Name;
        var reroll = desk.Add(new RerollButton()).At(398, 209, 28, 30);
        reroll.Pressed += () => { Governor.Name = Names[(Array.IndexOf(Names, Governor.Name) + 1 + rng.RandiRange(0, Names.Length - 2)) % Names.Length]; name.Text = Governor.Name; };
    }

    private LineEdit name = null!;

    /// Between the whole figure and the face.
    public void Approach()
    {
        close = !close;
        view.Text = close ? "Step back" : "Look closer";
        var (place, size) = close ? (new Vector2(-394, -70), new Vector2(1500, 1875)) : (new Vector2(60, 29), new Vector2(600, 750));
        if (!Motion.On) { figure.Position = place; figure.Size = size; return; }
        var move = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        move.TweenProperty(figure, "position", place, .55);
        move.TweenProperty(figure, "size", size, .55);
    }

    private static int Of(string key, int count, int usual = 0) => Math.Clamp(Governor.Picks.GetValueOrDefault(key, usual), 0, count - 1);

    private static void Set(params (string Key, int Value)[] picks) { foreach (var (key, value) in picks) Governor.Picks[key] = value; }

    /// The usual look of people from there.
    private static void Settle(int origin)
    {
        var from = Origins[origin % Origins.Length];
        Set(("face", from.Face), ("skin", from.Skin), ("beard", from.Beard));
    }

    /// What a man of that calling wore.
    private static void Clothe(string background) => Set(background switch
    {
        "tuccar_ailesi" => [("hat", 4), ("robe", 2), ("robe_weave", 3), ("kaftan", 1), ("kaftan_weave", 2), ("sash", 1), ("fur", 3)],
        "medrese" => [("hat", 3), ("robe", 5), ("robe_weave", 1), ("kaftan", 1), ("kaftan_weave", 1), ("sash", 6), ("fur", 0)],
        "sipahi" => [("hat", 9), ("robe", 4), ("robe_weave", 6), ("kaftan", 2), ("kaftan_weave", 3), ("sash", 1), ("fur", 1)],
        "levent" => [("hat", 5), ("robe", 1), ("robe_weave", 1), ("kaftan", 5), ("kaftan_weave", 2), ("sash", 2), ("fur", 0)],
        _ => [("hat", 0), ("robe", 0), ("robe_weave", 0), ("kaftan", 0), ("kaftan_weave", 0), ("sash", 0), ("fur", 0), ("cap", 0), ("wrap", 0)],
    });

    private void Randomize()
    {
        name.Text = Governor.Name = Names[rng.RandiRange(0, Names.Length - 1)];
        Governor.Picks["origin"] = rng.RandiRange(0, Origins.Length - 1);
        foreach (var (key, count) in new[] { ("face", GovernorFigure.Faces.Length), ("hat", GovernorFigure.Offered), ("robe", Robes.Length), ("kaftan", Kaftans.Length),
            ("sash", Sashes.Length), ("cap", Caps.Length), ("wrap", 3), ("fur", Furs.Length), ("build", Builds.Length),
            ("robe_weave", GovernorFigure.Weaves.Length), ("kaftan_weave", GovernorFigure.Weaves.Length), ("beard", 5) })
            Governor.Picks[key] = rng.RandiRange(0, count - 1);
        Governor.Picks["skin"] = rng.RandiRange(20, 80);
        ownDress = ownFace = true;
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
                // The two faiths that may govern Beijing are both on offer there, but the first is the usual one.
                Open(next, G.Background, next == Sim.Politics.CityProfiles.Beijing ? "uc_ogreti" : next == Sim.Politics.CityProfiles.Osaka ? "buda_kami" : G.Faith, [.. G.Picks]);
                return;
            case "background":
                var all = Sim.Politics.Governor.Backgrounds;
                var calling = all[(Array.FindIndex(all, b => b.Id == G.Background) + by + all.Length) % all.Length].Id;
                if (!ownDress) Clothe(calling);
                Choose("background", calling);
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
                var values = Origins;
                Governor.Picks[key] = (Governor.Picks.GetValueOrDefault(key) + by + values.Length) % values.Length;
                if (key == "origin" && !ownFace) Settle(Governor.Picks[key]);
                Redraw();
                return;
        }
    }

    private string Shown(string key) => key switch
    {
        "city" => Lexicon.City(Governor.City).Name,
        "background" => G.Background == "" ? "—" : $"{Lexicon.GovernorIn(Governor.City, G.Background).Name}, {Sim.Politics.Governor.StartAge.GetValueOrDefault(G.Background, 35)}",
        "faith" => Lexicon.GovernorIn(Governor.City, G.Faith == "" ? "sunni" : G.Faith).Name,
        "origin" => Origins[Governor.Picks.GetValueOrDefault("origin") % Origins.Length].Name,
        _ => "",
    };

    /// Another look for the screen tour.
    public void Preview(int origin, int background, int page)
    {
        cities?.QueueFree();
        cities = null;
        Set(("origin", origin));
        Try("background", Sim.Politics.Governor.Backgrounds[background].Id);
        Settle(origin);
        Clothe(G.Background);
        tab = page;
        Redraw();
    }

    public static Outfit Worn()
    {
        var weaves = GovernorFigure.Weaves;
        return new(Of("face", GovernorFigure.Faces.Length, 1), GovernorFigure.Hats[Of("hat", GovernorFigure.Offered)].File,
            Robes[Of("robe", Robes.Length)], Kaftans[Of("kaftan", Kaftans.Length)], Sashes[Of("sash", Sashes.Length)])
        {
            RobeWeave = weaves[Of("robe_weave", weaves.Length)].File, KaftanWeave = weaves[Of("kaftan_weave", weaves.Length)].File,
            Cap = Caps[Of("cap", Caps.Length)], Wrap = Wraps[Of("wrap", Wraps.Length)], Fur = Furs[Of("fur", Furs.Length)],
            Beard = Beards[Of("beard", Beards.Length)], Grey = Mathf.Clamp((Governor.Age - 42) / 28f, 0, 1) * .85f,
            Skin = Of("skin", 101, 50) / 50f - 1, Build = Builds[Of("build", Builds.Length, 1)].Width,
        };
    }

    private void Dress()
    {
        Governor.Age = Sim.Politics.Governor.StartAge.GetValueOrDefault(G.Background, 35);
        figure.Show(Worn());
    }

    private void Redraw()
    {
        foreach (var child in dynamic.GetChildren()) child.QueueFree();
        Dress();
        for (var i = 0; i < Identity.Length; i++)
        {
            var (key, label) = Identity[i];
            var y = 254 + i * 40f;
            var row = dynamic.Add(new GlowRow()).At(60, y, 380, 40);
            var name = Line(label, "AR", 18, Ui.Dim, .9f, 80, y, 110, 40);
            row.HoverChanged = lit => Ui.Style(name, lit ? "AB" : "AR", 18, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
            if (i < Identity.Length - 1) dynamic.Add(Ui.Fill(Ui.RuleColor.A(.15f))).At(80, y + 40, 340, Ui.Thin);
            // A long calling takes two lines instead of running under the arrows.
            var shown = Shown(key);
            var wide = Ui.Font("FR").GetStringSize(shown, fontSize: 14).X > 188;
            var value = Ui.Text(shown, "FR", wide ? 13 : 14, Ui.Cream, 1, HorizontalAlignment.Center);
            value.VerticalAlignment = VerticalAlignment.Center;
            if (wide) value.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            value.AddThemeConstantOverride("line_spacing", -1);
            dynamic.Add(value.At(222, y, 188, 40)).At(222, y, 188, 40); // The width before the text breaks, the height after it.
            var left = dynamic.Add(new TextItem { Text = "‹", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(198, y + 3, 22, 32);
            var right = dynamic.Add(new TextItem { Text = "›", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(412, y + 3, 22, 32);
            left.Pressed += () => Step(key, -1);
            right.Pressed += () => Step(key, 1);
            row.Pressed += () => { if (key == "city") PickCity(); else Step(key, 1); };
        }

        for (var i = 0; i < Tabs.Length; i++)
        {
            var page = i;
            var item = dynamic.Add(new TextItem { Text = Tabs[i], NormalSize = 19, SelectedSize = 19, Selected = tab == i, RuleSide = 24, RuleOffset = 9 }).At(80 + i * 113, 424, 113, 28);
            item.Pressed += () =>
            {
                tab = page;
                if (close != page < 2) Approach();
                Redraw();
            };
        }
        dynamic.Add(Ui.Fill(Ui.RuleColor.A(.3f))).At(80, 462, 340, Ui.Thin);
        if (tab == 0) FacePage();
        else if (tab == 1) HeadPage();
        else DressPage();

        // Career: what the chosen background and faith do, in the simulation's numbers.
        Line(G.PointsLeft.ToString(), "AB", 22, G.PointsLeft < 0 ? Ui.Red : Ui.Cream, 1, 1480, TraitsTop - 1, 40, 28, null, HorizontalAlignment.Right);
        var (terms, from, until) = (Sim.Integration.Terms.Of(Governor.City), 192f, TraitsTop - 26f);
        var lines = new (string Head, string Body)[]
        {
            (Lexicon.City(Governor.City).Name, terms.Why),
            Told(G.Background),
            Told(G.Faith == "" ? "sunni" : G.Faith),
        };
        // Every block is as high as its text; what is left over becomes the same gap between all of them.
        var free = until - from - lines.Sum(l => 28 + High(l.Body, "AR", 15, 322));
        var gap = Math.Clamp(free / (lines.Length - 1), 8, 24);
        for (var i = 0; i < lines.Length; i++)
        {
            var y = from;
            dynamic.Add(new Ornament { Paint = o => o.DrawDiamond(new(5, 13), 7, Ui.Gold) }).At(1180, y, 12, 26);
            var room = i == 0 ? 120 : 322;
            Line(lines[i].Head, "AB", Fit(lines[i].Head, "AB", 19, room), Ui.Cream, 1, 1198, y, room, 26);
            from += 28 + Block(lines[i].Body, "AR", 15, Ui.Dim, .85f, 1198, y + 28, 322) + gap;
            if (i > 0) continue;
            dynamic.Add(new Ornament { Paint = o => Level(o, new(1330, y + 11), terms.Level, 14, 5) }).FullRect();
            Line(Sim.Integration.Terms.Levels[terms.Level - 1], "AB", 15, Hard[terms.Level - 1], 1, 1430, y, 90, 26, null, HorizontalAlignment.Right);
        }

        // A refusal stands where the rule about flaws is, next to what was pressed.
        var (hint, tone) = notice == "" ? ("Flaws give a point · one at most", Ui.Dim.A(.75f)) : (notice, new Color("e0907a"));
        Line(hint, "AI", 14, tone, tone.A, 1180, TraitsTop + 27, 340, 20);

        var effects = Choosable.Select(t => Told(t.Id).Effect).ToArray();
        var (top, small) = (TraitsTop + 58f, 12);
        float[] Heights() => [.. effects.Chunk(2).Select(pair => 28 + pair.Max(e => High(e, "FR", small, 158)))];
        var heights = Heights();
        // The estates of some cities have long names.
        if (heights.Sum() + 10 > Floor - top) { small = 11; heights = Heights(); }
        var air = Math.Clamp((Floor - top - heights.Sum()) / (heights.Length - 1), 1, 9);
        for (var i = 0; i < Choosable.Length; i++)
        {
            var trait = Choosable[i];
            var chosen = G.Picks.Contains(trait.Id);
            var flaw = trait.Kind == "flaw";
            var (x, y) = (i % 2 == 0 ? 1170 : 1352, top);
            var cell = dynamic.Add(new GlowRow { Chosen = chosen, Strength = .1f }).At(x, y, 178, heights[i / 2]);
            cell.Pressed += () => Choose(chosen ? "remove" : "add", trait.Id);
            Line(Lexicon.GovernorIn(Governor.City, trait.Id).Name, chosen ? "AB" : "AR", 16, chosen ? Ui.Cream : flaw ? new Color("c98a7a") : Ui.Dim, chosen ? 1 : .85f, x + 10, y + 3, 132, 20);
            var cost = flaw ? "+1" : new string('◆', trait.Points);
            Line(cost, "FS", 11, flaw ? Ui.Green : Ui.Gold, .9f, x + 128, y + 3, 40, 20, null, HorizontalAlignment.Right);
            Block(effects[i], "FR", small, chosen ? (flaw ? Ui.Red : Ui.Green) : Ui.Dim, chosen ? .95f : .65f, x + 10, y + 23, 158);
            if (i % 2 == 1) top += heights[i / 2] + air;
        }
    }

    /// Name and effect, with every number kept on the line of the word it belongs to.
    private static (string Name, string Effect) Told(string id)
    {
        var (name, effect) = Lexicon.GovernorIn(Governor.City, id);
        return (name, effect.Replace(" +", "\u00a0+").Replace(" −", "\u00a0−").Replace(" ×", "\u00a0×").Replace(" a year", "\u00a0a\u00a0year"));
    }

    /// Where the traits begin; the three career blocks stand above, whatever city is chosen.
    private const float TraitsTop = 470, Floor = 858;

    /// One line of text standing in the middle of its row, so that label, value and mark keep one height.
    private Label Line(string text, string font, int size, Color color, float alpha, float x, float y, float w, float h, Control? on = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = Ui.Text(text, font, size, color, alpha, align);
        label.VerticalAlignment = VerticalAlignment.Center;
        return (on ?? dynamic).Add(label).At(x, y, w, h);
    }

    /// A piece of text that breaks into lines; returns how high it stands.
    private float Block(string text, string font, int size, Color color, float alpha, float x, float y, float w)
    {
        var label = Ui.Text(text, font, size, color, alpha, HorizontalAlignment.Left, 0, false);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.AddThemeConstantOverride("line_spacing", 0);
        var high = High(text, font, size, w);
        dynamic.Add(label.At(x, y, w, high)).At(x, y, w, high);
        return high;
    }

    private static float High(string text, string font, int size, float w) => Ui.Font(font).GetMultilineStringSize(text, HorizontalAlignment.Left, w, size).Y;

    private static int Fit(string text, string font, int size, float w)
    {
        while (size > 11 && Ui.Font(font).GetStringSize(text, fontSize: size).X > w) size--;
        return size;
    }

    private void Caption(string label, float y, string value = "")
    {
        dynamic.Add(Ui.Text(label, "AR", 18, Ui.Dim, .9f)).At(80, y, 100, 24);
        if (value != "") dynamic.Add(Ui.Text(value, "AI", 14, Ui.Dim, .85f, HorizontalAlignment.Right)).At(200, y + 4, 220, 19);
    }

    private void Dyes(string label, string key, Color[] colors, float y, string[]? names = null, bool face = false)
    {
        Caption(label, y);
        for (var i = 0; i < colors.Length; i++)
        {
            var index = i;
            var swatch = dynamic.Add(new Swatch { Fill = colors[i], Chosen = Of(key, colors.Length) == i, TooltipText = names?[i] ?? (colors[i].A == 0 ? "As it was made" : "") })
                .At(178 + i * 35, y - 1, 26, 26);
            swatch.Pressed += () => { Pick(key, index, face); };
        }
    }

    private void Pick(string key, int value, bool face = false)
    {
        Governor.Picks[key] = value;
        if (face) ownFace = true; else ownDress = true;
        Redraw();
    }

    private void FacePage()
    {
        var chosen = Of("face", GovernorFigure.Faces.Length, 1);
        for (var i = 0; i < GovernorFigure.Faces.Length; i++)
        {
            var look = i;
            var face = dynamic.Add(new FaceButton { Face = GovernorFigure.FaceThumb(i), Chosen = chosen == i, TooltipText = GovernorFigure.Faces[i].Name })
                .At(80 + i % 5 * 69 + (i > 4 ? 34 : 0), 476 + i / 5 * 70, 64, 64);
            face.Pressed += () => Pick("face", look, true);
        }
        dynamic.Add(Ui.Text(GovernorFigure.Faces[chosen].Name, "AI", 15, Ui.Dim, .85f, HorizontalAlignment.Center)).At(80, 618, 340, 20);
        Caption("Skin", 654);
        var skin = dynamic.Add(new GoldSlider { Min = 0, Max = 100, Step = 2, Value = Of("skin", 101, 50) }).At(172, 651, 252, 30);
        skin.Changed = v => { Governor.Picks["skin"] = v; ownFace = true; Dress(); };
        Dyes("Beard", "beard", Beards, 696, BeardNames, true);
        Caption("Build", 738);
        for (var i = 0; i < Builds.Length; i++)
        {
            var index = i;
            var on = Of("build", Builds.Length, 1) == i;
            var item = dynamic.Add(new TextItem { Text = Builds[i].Name, NormalSize = 16, SelectedSize = 16, Selected = on, RuleOnHover = false, SelectedColor = Ui.GoldLight }).At(172 + i * 84, 739, 84, 22);
            item.Pressed += () => Pick("build", index, true);
        }
        dynamic.Add(Ui.Text("The beard turns grey with age.", "AI", 14, Ui.Dim, .55f)).At(80, 778, 340, 19);
    }

    private void HeadPage()
    {
        var chosen = Of("hat", GovernorFigure.Offered);
        for (var i = 0; i < GovernorFigure.Offered; i++)
        {
            var look = i;
            var hat = dynamic.Add(new FaceButton { Face = GovernorFigure.HatThumb(i), Chosen = chosen == i, TooltipText = GovernorFigure.Hats[i].Name })
                .At(80 + i % 5 * 69, 476 + i / 5 * 69, 64, 64);
            hat.Pressed += () => Pick("hat", look);
        }
        var piece = GovernorFigure.Hats[chosen];
        dynamic.Add(Ui.Text(piece.Name, "AI", 15, Ui.Dim, .85f, HorizontalAlignment.Center)).At(80, 688, 340, 20);
        if (piece.Cap > 0) Dyes("Cap", "cap", Caps, 724);
        if (piece.Wrap > 0) Dyes(piece.File == "cap_felt" ? "Felt" : "Cloth", "wrap", Wraps, piece.Cap > 0 ? 766 : 724);
        if (piece.Cap + piece.Wrap == 0) dynamic.Add(Ui.Text("The corps wears it white, with a gold band.", "AI", 14, Ui.Dim, .55f)).At(80, 726, 340, 19);
    }

    private void DressPage()
    {
        Cloth("Robe", "robe", Robes, 480, new(590, 392, 74, 74));
        Cloth("Kaftan", "kaftan", Kaftans, 574, new(420, 730, 74, 74));
        Dyes("Sash", "sash", Sashes, 672);
        Dyes("Fur", "fur", Furs, 718, FurNames);
        dynamic.Add(Ui.Text(FurNames[Of("fur", Furs.Length)], "AI", 14, Ui.Dim, .85f)).At(80, 742, 98, 19);
        var part = dynamic.Add(new TextItem { Text = "Dress for the calling", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 782, 200, 22);
        part.Pressed += () => { Clothe(G.Background); ownDress = false; Redraw(); };
    }

    private void Cloth(string label, string key, Color[] colors, float y, Rect2 sample)
    {
        Dyes(label, key, colors, y);
        var weaves = GovernorFigure.Weaves;
        var chosen = Of(key + "_weave", weaves.Length);
        dynamic.Add(Ui.Text(weaves[chosen].Name, "AI", 14, Ui.Dim, .85f)).At(80, y + 44, 98, 19);
        for (var i = 0; i < weaves.Length; i++)
        {
            var index = i;
            var weave = dynamic.Add(new WeaveButton { Weave = weaves[i].File, Sample = sample, Dye = colors[Of(key, colors.Length)], Chosen = chosen == i, TooltipText = weaves[i].Name })
                .At(174 + i * 35, y + 36, 34, 34);
            weave.Pressed += () => Pick(key + "_weave", index);
        }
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
        if (Fill.A > 0) DrawCircle(c, 11, Fill);
        else this.DrawDiamond(c, 9, Ui.Gold.A(.8f)); // left as it was made
        DrawArc(c, 11, 0, Mathf.Tau, 32, Chosen ? new Color("e9d2a0") : new Color(0, 0, 0, .4f), Chosen ? 2 : 1, true);
    }
}

/// A piece of cloth to choose the motif by.
public partial class WeaveButton : Button
{
    public string Weave = "";
    public Rect2 Sample;
    public Color Dye;
    public bool Chosen;
    private static readonly StyleBoxEmpty Bare = new();
    public WeaveButton()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" }) AddThemeStyleboxOverride(state, Bare);
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }
    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size).Grow(-3);
        if (Weave == "") DrawTextureRectRegion(Ui.Tex("Characters/Governor/body.png"), box, Sample);
        else
        {
            DrawRect(box, Dye);
            // The tile holds the metal thread in red and the second colour in green.
            if (Weave != "plain") Motif(box);
        }
        DrawRect(box, Chosen ? new Color("e9d2a0") : IsHovered() ? Ui.Gold : new Color(0, 0, 0, .5f), false, Chosen ? 2 : Ui.Hair);
    }
    private void Motif(Rect2 box)
    {
        if (!shown.TryGetValue(Weave, out var gold))
        {
            var image = GovernorFigure.Weave(Weave).GetImage();
            if (image.IsCompressed()) image.Decompress();
            image.ClearMipmaps();
            image.Convert(Image.Format.Rgba8);
            for (var y = 0; y < image.GetHeight(); y++)
                for (var x = 0; x < image.GetWidth(); x++)
                {
                    var c = image.GetPixel(x, y);
                    image.SetPixel(x, y, c.R >= c.G ? new Color(.90f, .72f, .36f, c.R) : new Color(0, 0, 0, c.G * .45f));
                }
            image.GenerateMipmaps();
            shown[Weave] = gold = ImageTexture.CreateFromImage(image);
        }
        DrawTextureRect(gold, box, false);
    }
    private static readonly Dictionary<string, Texture2D> shown = [];
}

/// A round portrait to choose a face by.
public partial class FaceButton : Button
{
    public Texture2D Face = null!;
    public bool Chosen;
    private static readonly StyleBoxEmpty Bare = new();
    public FaceButton()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" }) AddThemeStyleboxOverride(state, Bare);
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }
    public override void _Draw()
    {
        var c = Size / 2;
        var radius = Size.X / 2 - 2;
        var atlas = (AtlasTexture)Face;
        var whole = atlas.Atlas.GetSize();
        var points = new Vector2[48];
        var uvs = new Vector2[48];
        for (var i = 0; i < 48; i++)
        {
            var way = Vector2.FromAngle(i * Mathf.Tau / 48);
            points[i] = c + way * radius;
            uvs[i] = (atlas.Region.Position + (way * .5f + new Vector2(.5f, .5f)) * atlas.Region.Size) / whole;
        }
        DrawColoredPolygon(points, new Color("3a2c20"));
        DrawPolygon(points, Enumerable.Repeat(Chosen || IsHovered() ? Colors.White : new Color(.78f, .76f, .74f), 48).ToArray(), uvs, atlas.Atlas);
        DrawArc(c, radius, 0, Mathf.Tau, 64, Chosen ? new Color("e9d2a0") : IsHovered() ? Ui.Gold : Ui.Gold.A(.35f), Chosen ? 2.5f : 1.2f, true);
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
