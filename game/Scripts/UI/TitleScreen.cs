using Godot;

namespace Victoria.UI;

/// Title screen: full painting, dark ragged band on the left, box-less menu.
public partial class TitleScreen : Control
{
    public Action? Continue, NewGame, LoadGame, Settings, Quit;
    public string? SaveInfo;
    private Control? about;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/title.jpg", true)).FullRect();
        this.Add(Ui.Vignette()).FullRect();
        this.Add(Ui.Image("Bands/title_left.png")).At(0, 0, 520, 960);

        this.Add(Ui.Text("IZMIR", "AB", 84, Ui.GoldLight, 1, HorizontalAlignment.Center, 8)).At(60, 92, 340, 114);
        this.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(230, 196), 110, 9, .8f, 30) }).At(0, 0, 520, 960);
        this.Add(Ui.Text("1600", "AR", 30, Ui.Gold, 1, HorizontalAlignment.Center, 30)).At(60, 210, 340, 41);
        this.Add(Ui.Text("A century of a harbour city", "AI", 18, new("b9a888"), 1, HorizontalAlignment.Center)).At(60, 256, 340, 24);

        var hasSave = SaveInfo != null;
        var first = this.Add(new TextItem
        {
            Text = "Continue", NormalFont = "AB", SelectedFont = "AB", NormalSize = 34, SelectedSize = 34,
            Selected = hasSave, Disabled = !hasSave, RuleSide = 100, RuleOffset = 32, NormalAlpha = .45f,
        }).At(60, 400, 340, 46);
        first.Pressed += () => Continue?.Invoke();
        this.Add(Ui.Text(SaveInfo ?? "No saved city yet", "FR", 13, new("a89878"), hasSave ? 1 : .6f, HorizontalAlignment.Center, 4)).At(60, 446, 340, 16);

        var items = new (string, Action)[]
        {
            ("New Game", () => NewGame?.Invoke()), ("Load Game", () => LoadGame?.Invoke()),
            ("Settings", () => Settings?.Invoke()), ("About", ShowAbout), ("Quit", () => Quit?.Invoke()),
        };
        for (var i = 0; i < items.Length; i++)
        {
            var (text, action) = items[i];
            var item = this.Add(new TextItem { Text = text, RuleSide = 40, RuleOffset = 2 }).At(60, 510 + i * 54, 340, 35);
            if (text == "Load Game") item.Disabled = !hasSave;
            item.Pressed += action;
        }
        var right = this.Frame(1);
        right.Add(Ui.Text("v0.7.3 · prototype", "FR", 12, new("e8dcc0"), .55f)).At(1460, 925, 120, 14);
        right.Add(Ui.Text("Bonaventura Peeters, An Oriental Harbour (17th c.)", "AI", 13, new("f2e8d0"), .6f, HorizontalAlignment.Right)).At(1220, 22, 360, 18);
    }

    private void ShowAbout()
    {
        if (about != null) { about.GetParent().QueueFree(); about = null; return; }
        about = this.Frame(.5f).Add(new Control()).At(600, 300, 760, 360);
        about.Add(Ui.Panel()).At(0, 0, 760, 360);
        about.Add(Ui.Text("About", "AB", 30, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(0, 34, 760, 40);
        about.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(380, 84), 90, 7) }).At(0, 0, 760, 360);
        var body = about.Add(Ui.Text(
            "Izmir 1600 is a city-building and trade game set in an Ottoman harbour.\n\n" +
            "Paintings: Bonaventura Peeters and Thomas Wijck, public domain.\n" +
            "Icons: game-icons.net (Lorc, Delapouite and others), CC BY 3.0.\n" +
            "Fonts: Alegreya and Fira Sans, SIL Open Font License.",
            "AR", 17, Ui.Dim, .95f, HorizontalAlignment.Center)).At(60, 104, 640, 180);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var close = about.Add(new TextItem { Text = "Close", NormalFont = "AI", SelectedFont = "AI", NormalSize = 18, SelectedSize = 18,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleSide = 24 }).At(330, 290, 100, 28);
        close.Pressed += ShowAbout;
    }
}

/// Loading screen: painting, dark bottom band with title and a tip, progress across the full width.
public partial class LoadingScreen : Control
{
    public int Year = 1600;
    public string City = "izmir_1600";
    public Action? Finished;
    /// The bar waits just short of its end until the city stands.
    public Func<bool> Awaited = () => true;
    public float Duration = 2.2f;
    private float elapsed;
    private Label percent = null!;
    private ColorRect bar = null!;
    private ColorRect tip = null!;
    private TextureRect glow = null!;
    private bool done;

    private static readonly string[] Tips =
    [
        "Did you know? When caravans bring Bursa silk to Izmir, customs revenue can double within a week.",
        "Did you know? A full granary before summer protects the city from a poor harvest.",
        "Did you know? Unhappy janissaries make every other estate harder to please.",
        "Did you know? Frankish consuls bring trade, but the ulema watch them closely.",
    ];

    private static readonly string[] Stages = ["Surveying the harbour…", "Reading city records…", "Counting the households…", "Opening the bazaar…"];

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/loading.jpg", true)).FullRect();
        this.Add(Ui.Image("Bands/title_bottom.png")).Across(700, 260);
        var page = this.Frame(.5f);
        page.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(798, 790), 220, 9, .6f, 18) }).At(0, 0, 1600, 960);
        page.Add(Ui.Text($"{Lexicon.City(City).Name}, {Year}", "AB", 30, new("efe0bc"), 1, HorizontalAlignment.Center)).At(300, 804, 1000, 41);
        page.Add(Ui.Text(City is "venice_1600" or "amsterdam_1600" or "london_1600" or "lisbon_1600" or "seville_1600" or "paris_1600" or "agra_1600" or "beijing_1600" or "osaka_1600" or "malacca_1600" or "manila_1600" or "timbuktu_1600" or "mexico_1600" or "isfahan_1600" or "surat_1600" ? Lexicon.City(City).Region : $"{Hijri(Year)} AH · Reign of {Sultan(Year)}", "FR", 13, new("b9a888"), 1, HorizontalAlignment.Center, 6)).At(300, 844, 1000, 16);
        page.Add(Ui.Text(Tips[(int)(Time.GetTicksMsec() / 1000 % (ulong)Tips.Length)], "AI", 19, new("e4d6b6"), 1, HorizontalAlignment.Center)).At(260, 872, 1080, 26);
        this.Add(Ui.Fill(new("2a1f17"))).Across(948, 12);
        var gradient = new Gradient();
        gradient.SetColor(0, new("661a1f"));
        gradient.SetColor(1, new("9e3333"));
        glow = this.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = gradient, Width = 256, Height = 4 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore }).At(0, 948, 1, 12);
        bar = this.Add(Ui.Fill(Ui.RuleColor.A(.55f))).Across(947, 1);
        tip = this.Add(Ui.Fill(new Color("e9d2a0", .9f))).At(0, 946, 6, 16);
        percent = this.Frame(1).Add(Ui.Text("", "FR", 13, new("d8c9a8"), .85f, HorizontalAlignment.Right)).At(1260, 918, 320, 16);
        this.Add(Ui.Text("Thomas Wijck, A Levantine Harbour (17th c.)", "AI", 13, new("f2e8d0"), .6f)).At(20, 20, 400, 18);
        SetProgress(0);
    }

    public void SetProgress(float value)
    {
        value = Mathf.Clamp(value, 0, 1);
        var width = Mathf.Max(1, value * Ui.W);
        glow.Size = new(width, 12);
        tip.Position = new(width - 4, 946);
        percent.Text = $"{Stages[Math.Min(Stages.Length - 1, (int)(value * Stages.Length))]}  {value * 100:0}%";
    }

    public override void _Process(double delta)
    {
        if (done) return;
        elapsed += (float)delta;
        var t = Mathf.Clamp(elapsed / Duration, 0, 1);
        var ready = Awaited();
        SetProgress((1 - Mathf.Pow(1 - t, 2.2f)) * (ready ? 1 : .92f));
        if (t < 1 || !ready) return;
        done = true;
        Finished?.Invoke();
    }

    public static int Hijri(int year) => (int)Math.Round((year - 622) * 33.0 / 32 + .4);

    public static string Sultan(int year) => year switch
    {
        < 1603 => "Sultan Mehmed III", < 1617 => "Sultan Ahmed I", < 1618 => "Sultan Mustafa I",
        < 1622 => "Sultan Osman II", < 1623 => "Sultan Mustafa I", < 1640 => "Sultan Murad IV",
        < 1648 => "Sultan Ibrahim", < 1687 => "Sultan Mehmed IV", < 1691 => "Sultan Suleiman II",
        < 1695 => "Sultan Ahmed II", _ => "Sultan Mustafa II",
    };
}
