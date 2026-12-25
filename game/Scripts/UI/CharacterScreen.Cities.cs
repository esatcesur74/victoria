using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Integration;

namespace Victoria.UI;

/// The first choice of a new game: a country on the map of the world, one of its cities, and the page of that city
/// with its people, its estates and what its land gives or lacks.
public partial class CharacterScreen
{
    public static readonly Color[] Hard = [new("8fc06f"), new("cfc35e"), new("efb545"), new("e5813a"), new("d84c3a")];
    private const string Hint = "Then pick the city you will govern.";
    private Control? cities, row, page;
    private StartMap world = null!;
    private Label title = null!, hint = null!;
    private TextItem away = null!;
    private readonly Dictionary<string, SimState> founded = [];

    public static StyleBoxFlat Sheet(Color color, int round, bool rim = true)
    {
        var box = new StyleBoxFlat { BgColor = color, AntiAliasing = true };
        box.SetCornerRadiusAll(round);
        if (!rim) return box;
        box.SetBorderWidthAll(1);
        box.BorderColor = Ui.Gold.A(.75f);
        return box;
    }

    /// Five dashes, as many of them lit as the city is hard.
    public static void Level(CanvasItem g, Vector2 at, int level, float wide, float high)
    {
        for (var i = 0; i < 5; i++) g.DrawStyleBox(Sheet(i < level ? Hard[level - 1] : new Color(1, 1, 1, .19f), (int)(high / 2), false), new Rect2(at + new Vector2(i * (wide + 4), 0), new(wide, high)));
    }

    private static TextureRect Fade(Color from, Color to, Vector2 start, Vector2 end, params (float At, Color Color)[] between)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, from);
        gradient.SetColor(1, to);
        foreach (var (at, color) in between) gradient.AddPoint(at, color);
        return new() { Texture = new GradientTexture2D { Gradient = gradient, FillFrom = start, FillTo = end, Width = 128, Height = 64 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
    }

    /// The painting of a city; one that has none yet shows the narrow strip of its scene.
    private static TextureRect? View(string id) =>
        new[] { $"Cities/Large/{id}.jpg", $"Cities/{id}.jpg" }.FirstOrDefault(p => ResourceLoader.Exists("res://Art/UI/" + p)) is { } path ? Ui.Image(path, true) : null;

    public void PickCity()
    {
        cities?.QueueFree();
        cities = this.Add(new Control { MouseFilter = MouseFilterEnum.Stop });
        cities.FullRect();
        (row, page) = (null, null);
        world = cities.Add(new StartMap { Picked = land => { if (land == null) LeaveCountry(); else ShowCountry(land); }, CityPicked = ShowCity, CityHovered = id => Raise(id) });
        cities.Add(Ui.Vignette(.62f, .6f)).FullRect();
        cities.Add(new Ornament { Paint = o =>
        {
            o.DrawRect(new Rect2(new(14, 14), o.Size - new Vector2(28, 28)), Ui.Gold.A(.7f), false, Ui.Hair);
            o.DrawRect(new Rect2(new(19, 19), o.Size - new Vector2(38, 38)), Ui.Gold.A(.28f), false, Ui.Hair);
        } }).FullRect();
        var right = cities.Frame(1);
        var corner = cities.Frame(1);
        cities.MoveChild(corner, right.GetIndex());
        var shade = corner.Add(Fade(new Color("07090c", .9f), new Color("07090c", 0), new(1, 0), new(0, 0), (.45f, new Color("07090c", .62f)))).At(600, 0, 1000, 300);
        ((GradientTexture2D)shade.Texture).Fill = GradientTexture2D.FillEnum.Radial;
        title = right.Add(Ui.Text("Choose a Country", "AB", 46, Ui.Cream, 1, HorizontalAlignment.Right)).At(844, 38, 700, 60);
        hint = right.Add(Ui.Text(Hint, "AR", 21, new Color("d9c9a4"), 1, HorizontalAlignment.Right)).At(844, 100, 700, 28);
        away = cities.Frame(0).Add(new TextItem { Text = "‹  Back", NormalSize = 22, SelectedSize = 22, NormalFont = "AR", SelectedFont = "AR",
            NormalColor = Ui.Cream, SelectedColor = Ui.GoldLight, NormalAlpha = 1, RuleOnHover = false }).At(44, 888, 190, 42);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" }) away.AddThemeStyleboxOverride(state, Sheet(new Color("0c0d10", state == "normal" ? .85f : .98f), 4));
        away.Flat = false;
        away.Pressed += () => { if (world.Open != null) LeaveCountry(); else Back?.Invoke(); };
    }

    private void Head(string text, string below, string back)
    {
        (title.Text, hint.Text, away.Text) = (text, below, back);
        if (!Motion.On) return;
        foreach (var label in new[] { title, hint })
        {
            label.Modulate = new Color(1, 1, 1, 0);
            label.CreateTween().TweenProperty(label, "modulate:a", 1f, .5).SetDelay(.35);
        }
    }

    public void ShowCountry(StartMap.Country land)
    {
        if (world.Open == land) return;
        Sound.Play("book", -14);
        ClosePage();
        world.Visit(land);
        Head(land.Name, land.Towns.Length == 1 ? "One city waits for a governor." : $"Choose one of its {Count(land.Towns.Length)} cities.", "‹  The world");
        away.Position = new(44, 38);
        Drop(ref row);
        row = cities!.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        row.FullRect();
        cities!.MoveChild(row, away.GetParent().GetIndex());
        row.Add(Fade(new Color("07090c", 0), new Color("07090c", .9f), Vector2.Zero, new(0, 1), (.6f, new Color("07090c", .8f)))).Across(620, 340);
        var desk = row.Frame(.5f);
        var (n, gap) = (land.Towns.Length, 21f);
        var wide = Math.Min(284, (1512 - (n - 1) * gap) / n);
        var x = 800 - (n * wide + (n - 1) * gap) / 2;
        for (var i = 0; i < n; i++)
        {
            var card = desk.Add(new CityCard { City = land.Towns[i], View = View(land.Towns[i].Id) }).At(x + i * (wide + gap), 716, wide, 200);
            card.Pressed += () => ShowCity(card.City.Id);
            card.MouseEntered += () => { world.Lit = card.City.Id; Raise(card.City.Id); };
            card.MouseExited += () => { if (world.Lit == card.City.Id) world.Lit = ""; Raise(""); };
            if (!Motion.On) continue;
            card.Position += new Vector2(0, 70);
            card.Modulate = new Color(1, 1, 1, 0);
            var come = card.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            come.TweenProperty(card, "position:y", 716f, .5).SetDelay(.55 + i * .07);
            come.TweenProperty(card, "modulate:a", 1f, .4).SetDelay(.55 + i * .07);
        }
    }

    private static string Count(int n) => n < 10 ? new[] { "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" }[n] : $"{n}";

    /// The card of the city under the hand stands out of the row.
    private void Raise(string id)
    {
        if (row == null) return;
        foreach (var card in row.FindChildren("*", "", true, false).OfType<CityCard>()) card.Lit = card.City.Id == id;
    }

    /// The map draws back until the whole world is in sight.
    private void LeaveCountry()
    {
        if (world.Open == null) return;
        Sound.Play("book", -14);
        ClosePage();
        Drop(ref row);
        world.Rise();
        Head("Choose a Country", Hint, "‹  Back");
        away.Position = new(44, 888);
    }

    private void Drop(ref Control? part)
    {
        if (part is not { } old) return;
        part = null;
        old.ProcessMode = ProcessModeEnum.Disabled;
        foreach (var c in old.FindChildren("*", "Control", true, false).OfType<Control>().Append(old)) c.MouseFilter = MouseFilterEnum.Ignore;
        if (!Motion.On) { old.QueueFree(); return; }
        var leave = cities!.CreateTween();
        leave.TweenProperty(old, "modulate:a", 0f, .22);
        leave.TweenCallback(Callable.From(old.QueueFree));
    }

    private void ClosePage()
    {
        if (page != null) Sound.Play("book", -16);
        Drop(ref page);
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (cities == null || world.Open == null || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        if (page != null) ClosePage(); else LeaveCountry();
        GetViewport().SetInputAsHandled();
    }

    /// The map melts into the page of the governor.
    private void Melt()
    {
        var map = cities!;
        (cities, row, page) = (null, null, null);
        if (!Motion.On) { map.QueueFree(); return; }
        map.ProcessMode = ProcessModeEnum.Disabled;
        foreach (var part in map.FindChildren("*", "Control", true, false).OfType<Control>().Append(map)) part.MouseFilter = MouseFilterEnum.Ignore;
        var melt = CreateTween();
        melt.TweenProperty(map, "modulate:a", 0f, .45);
        melt.TweenCallback(Callable.From(map.QueueFree));
    }

    public void ShowCity(string id)
    {
        if (world.Open?.Towns.Any(t => t.Id == id) != true) ShowCountry(world.Countries.First(c => c.Towns.Any(t => t.Id == id)));
        Sound.Play("book", -14);
        Drop(ref page);
        var start = founded.TryGetValue(id, out var known) ? known : founded[id] = Draft(id);
        // The page speaks of goods in the words of that city, whatever city is being governed.
        var home = Lexicon.Governed;
        Lexicon.Governed = id;
        var defs = start.Defs;
        var (_, name, region) = Lexicon.Cities.First(c => c.Id == id);
        var (hard, style) = (Terms.Of(id), CityWorks.Styles[id]);

        page = cities!.Add(new Control { MouseFilter = MouseFilterEnum.Stop });
        page.FullRect();
        page.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) ClosePage(); };
        page.Add(new ColorRect { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Art/UI/Maps/veil.gdshader") }, MouseFilter = MouseFilterEnum.Ignore }).FullRect();
        var frame = page.Frame(.5f);
        frame.Add(new Ornament { Paint = o => { for (var i = 6; i > 0; i--) o.DrawStyleBox(Sheet(new Color(0, 0, 0, .09f), 9 + i * 5, false), new Rect2(110 - i * 5, 74 - i * 5, 1380 + i * 10, 828 + i * 10)); } }).FullRect();
        // What lies in the panel is cut to its round corners.
        var card = frame.Add(new Panel { ClipChildren = ClipChildrenMode.AndDraw, MouseFilter = MouseFilterEnum.Stop }).At(110, 66, 1380, 828);
        card.AddThemeStyleboxOverride("panel", Sheet(new Color("0d0b0a"), 9, false));
        if (View(id) is { } view)
        {
            view.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            card.Add(view).At(380, 0, 1000, 828);
        }
        Color dark = new("0d0b0a");
        card.Add(Fade(dark, dark.A(0), Vector2.Zero, new(1, 0), (.16f, dark), (.42f, dark.A(.92f)), (.62f, dark.A(.55f)))).At(379, 0, 560, 828);

        const float left = 52, broad = 590;
        card.Add(Ui.Text(region, "AR", 20, new Color("d8c08c"))).At(left, 28, broad, 26);
        card.Add(Ui.Text(name, "AB", 68, Ui.Cream)).At(left, 46, broad + 200, 86);
        card.Add(new Ornament { Paint = o => Level(o, new(left, 147), hard.Level, 26, 7) }).FullRect();
        card.Add(Ui.Text(Terms.Levels[hard.Level - 1], "FM", 17, new Color("f3e6c8"))).At(left + 160, 138, 200, 24);
        card.Add(Ui.Text(Terms.Demands(hard.Level), "AI", 17, new Color("c9b68e"))).At(left + 262, 138, 330, 24);
        var why = Ui.Text(hard.Why, "AR", 20, new Color("f2e6cc"), 1, HorizontalAlignment.Left, 0, false);
        why.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.Add(why).At(left, 170, broad, 56);

        void Rule(float y) => card.Add(Ui.Fill(Ui.Gold.A(.3f))).At(left, y, broad, Ui.Thin);
        void Small(string text, float x, float y) => card.Add(Ui.Text(text, "FM", 13, new Color("c9ac6c"))).At(x, y, 200, 18);
        Rule(236);
        var place = left;
        foreach (var (word, value) in new[] { ("People", $"{start.Population:N0}"), ("Treasury", $"{CityWorks.OpeningTreasury:N0} akçe"), ("Communities", Communities(start)) })
        {
            Small(word, place, 245);
            card.Add(Ui.Text(value, "AB", 23, Ui.Cream)).At(place, 260, 400, 32);
            place += Math.Max(Ui.Font("AB").GetStringSize(value, fontSize: 23).X, 60) + 36;
        }
        Rule(300);

        Small("Estates", left, 310);
        Small("Strength", left + 290, 310);
        Small("Mood", left + 508, 310);
        var opening = Sim.Politics.EstateBalance.Opening(start);
        var y = 331f;
        foreach (var (estate, share, mood) in opening)
        {
            var (face, line) = ($"Portraits/{Lexicon.Portrait(estate, id)}.png", y);
            var head = card.Add(new Ornament { Paint = o =>
            {
                o.DrawCircle(new(21, 21), 21, Ui.Gold, true, -1, true);
                o.DrawSetTransform(new(21, 21), 0, new(19.4f, 19.4f));
                o.DrawColoredPolygon(Round, Colors.White, RoundPart, Ui.Tex(face));
                o.DrawSetTransform(Vector2.Zero);
            } }).At(left, y, 42, 42);
            head.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            var called = Lexicon.Estate(estate, defs);
            var size = (int)Math.Min(19, 19 * 224 / Ui.Font("AR").GetStringSize(called, fontSize: 19).X);
            card.Add(Ui.Text(called, "AR", size, Ui.Cream)).At(left + 54, y + 7 + (19 - size) / 2f, 230, 28);
            var bar = card.Add(new Ornament { Paint = o =>
            {
                o.DrawStyleBox(Sheet(new Color(1, 1, 1, .11f), 4, false), new Rect2(0, 0, 162, 9));
                o.DrawStyleBox(Sheet(new Color("e2b85e"), 4, false), new Rect2(0, 0, Math.Max(9, 162 * (float)(share / opening[0].Share)), 9));
            } }).At(left + 290, y + 17, 162, 9);
            card.Add(Ui.Text($"{share * 100:0}%", "FM", 15, Ui.Cream, 1, HorizontalAlignment.Right)).At(left + 452, y + 11, 44, 20);
            var (feeling, tone) = Mood(mood);
            card.Add(Ui.Text(feeling, "FM", 15, tone)).At(left + 508, y + 11, 90, 20);
            y += 43;
        }

        var (rich, lacks) = (Goods(style.Rich ?? []), Goods(style.Lacks ?? []));
        Rule(y + 9);
        y += 20;
        Rows("Known for", rich, Ui.Cream);
        Rows("Has to buy", lacks, new Color("e8dcc0"));

        Lexicon.Governed = home;
        var go = card.Add(new RedButton { Text = $"Govern {name}" }).At(1344 - 300, 728, 300, 64);
        go.Pressed += () => { notice = ""; Open(id, G.Background, G.Faith, [.. G.Picks]); Melt(); };
        var shut = card.Add(new TextItem { Text = "×", NormalSize = 36, SelectedSize = 36, NormalColor = Colors.White, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false, TooltipText = "Back to the map" }).At(1322, 10, 46, 46);
        shut.Pressed += ClosePage;
        frame.Add(new Ornament { Paint = o => { var rim = Sheet(new Color(0, 0, 0, 0), 9); rim.DrawCenter = false; o.DrawStyleBox(rim, new Rect2(110, 66, 1380, 828)); } }).FullRect();
        if (!Motion.On) return;
        page.Modulate = new Color(1, 1, 1, 0);
        frame.PivotOffset = new(800, 480);
        frame.Scale = new(.965f, .965f);
        var come = page.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        come.TweenProperty(page, "modulate:a", 1f, .3);
        come.TweenProperty(frame, "scale", Vector2.One, .45);

        void Rows(string head, string[] goods, Color color)
        {
            Small(head, left, y + 8);
            for (var i = 0; i < goods.Length; i++)
            {
                var (x, top) = (left + 96 + i % 4 * (goods.Length < 4 ? 168 : 126), y + i / 4 * 34);
                card.Add(Ui.Image($"Icons/{BuildScreen.GoodIcon(goods[i])}.png")).At(x, top, 32, 32);
                card.Add(Ui.Text(GoodName(goods[i]), "AR", 17, color)).At(x + 38, top + 4, 92, 24);
            }
            y += (goods.Length + 3) / 4 * 34 + 8;
        }
        string GoodName(string good) => Victoria.UI.Names.Of(defs.Goods[good].Name) is var said && said == "Uşak carpets" && id is not ("izmir_1600" or "bursa_1600") ? "Carpets" : said;
        // What a place is built for, each good once.
        string[] Goods(IEnumerable<string> works) => [.. works.Where(defs.Buildings.ContainsKey).SelectMany(w => defs.Buildings[w].ProductionMethods.Take(1)).Select(m => defs.Methods[m].Outputs.Keys.FirstOrDefault()).OfType<string>().Distinct()];
    }

    /// For the pictures of --ui-tour: a country under the hand, every opened country and the page of every city.
    public async System.Threading.Tasks.Task Tour(Func<string, int, System.Threading.Tasks.Task> shot)
    {
        world.Point(world.Spot(world.Countries.MaxBy(c => c.Towns.Length)!), Vector2.Zero);
        await shot("3-cities-hover", 5);
        foreach (var land in world.Countries.OrderByDescending(c => c.Towns.Length))
        {
            ShowCountry(land);
            world.Lit = land.Towns[^1].Id;
            Raise(world.Lit);
            await shot("3-country-" + land.Name.ToLowerInvariant().Replace(' ', '-'), 5);
            foreach (var town in land.Towns)
            {
                ShowCity(town.Id);
                await shot("3-city-" + town.Id[..^5], 5);
            }
        }
    }

    private static readonly Vector2[] Round = [.. Enumerable.Range(0, 40).Select(i => Vector2.FromAngle(i * Mathf.Tau / 40))];

    private static readonly Vector2[] RoundPart = [.. Round.Select(p => p / 2 + new Vector2(.5f, .5f))];

    private static (string Word, Color Color) Mood(double contentment) => contentment switch
    {
        < 52 => ("Angry", Hard[4]), < 58 => ("Uneasy", Hard[3]), < 62 => ("Calm", new("d9ccb0")), < 65 => ("Content", Hard[1]), _ => ("Friendly", Hard[0]),
    };

    /// Who lives there, the largest community first.
    private static string Communities(SimState s)
    {
        string Name(string id) => (id, s.CityId) switch
        {
            // The data has five communities only; far cities use the nearest one for their own people.
            ("muslim", "beijing_1600") => "Hui", ("frenk", "beijing_1600") => "Han Chinese", ("frenk", "osaka_1600") => "Buddhist and Shinto", ("ermeni", "surat_1600" or "agra_1600") => "Hindu",
            ("muslim", "timbuktu_1600") => "Songhay, Arma and Tuareg, all Muslim", ("muslim", "malacca_1600") => "Malay and Tamil", ("frenk", "malacca_1600") => "Christian", ("muslim", "manila_1600") => "Chinese", ("frenk", "manila_1600") => "Christian",
            ("muslim", _) => "Muslim", ("rum", "kahire_1600") => "Coptic", ("rum", _) => "Greek", ("ermeni", _) => "Armenian", ("yahudi", _) => "Jewish",
            ("frenk", "london_1600" or "amsterdam_1600") => "Protestant", ("frenk", _) => "Catholic", _ => id,
        };
        var all = s.Pops.GroupBy(p => p.Millet).Select(g => (g.Key, Part: g.Sum(p => p.Size) / (double)s.Population)).OrderByDescending(g => g.Part).ToArray();
        return all.Length == 1 ? Name(all[0].Key) : string.Join(", ", all.Take(3).Select(g => $"{g.Part * 100:0}% {Name(g.Key)}"));
    }
}

/// A city of the opened country: its picture, its name and how hard it is.
public partial class CityCard : Button
{
    public StartMap.Town City = null!;
    public TextureRect? View;
    public bool Lit { get => lit; set { if (lit == value) return; lit = value; Stand(); } }
    private bool lit;
    private Panel body = null!;
    private Ornament rim = null!;
    private Tween? move;

    public override void _Ready()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        body = this.Add(new Panel { ClipChildren = ClipChildrenMode.AndDraw, MouseFilter = MouseFilterEnum.Ignore });
        body.FullRect();
        body.AddThemeStyleboxOverride("panel", CharacterScreen.Sheet(new Color("1b1511"), 6, false));
        if (View != null)
        {
            View.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            body.Add(View).FullRect();
        }
        var dusk = new Gradient();
        dusk.SetColor(0, new Color("0a0a0c", 0));
        dusk.SetColor(1, new Color("0a0a0c", .94f));
        body.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = dusk, FillFrom = new(0, .35f), FillTo = new(0, .92f), Width = 4, Height = 64 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).FullRect();
        var foot = body.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        foot.Add(Ui.Text(City.Name, "AB", 28, Ui.Cream)).At(17, -76, 250, 38);
        foot.Add(new Ornament { Paint = o => CharacterScreen.Level(o, new(17, -27), City.Level, 17, 5) }).FullRect();
        foot.Add(Ui.Text(Terms.Levels[City.Level - 1], "FM", 14, new Color("f3e6c8"))).At(132, -35, 120, 20);
        rim = this.Add(new Ornament { Paint = o =>
        {
            var edge = CharacterScreen.Sheet(new Color(0, 0, 0, 0), 6);
            edge.DrawCenter = false;
            edge.BorderColor = lit ? new Color("ffdc8a") : Ui.Gold.A(.65f);
            if (lit) edge.SetBorderWidthAll(2);
            o.DrawStyleBox(edge, new Rect2(Vector2.Zero, o.Size));
        } });
        rim.FullRect();
    }

    private void Stand()
    {
        rim.QueueRedraw();
        move?.Kill();
        move = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        foreach (var part in new Control[] { body, rim })
            move.TweenProperty(part, "offset_top", lit ? -22f : 0f, Motion.On ? .18 : .01);
    }
}

/// The one button that ends the choice: red like a seal, brighter under the hand.
public partial class RedButton : Button
{
    public RedButton()
    {
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        Ui.Style(this, "AB", 26, new Color("fff2d6"));
        foreach (var state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) AddThemeColorOverride(state, Colors.White);
        foreach (var (state, color) in new[] { ("normal", "93301f"), ("hover", "b53d29"), ("pressed", "7a2418"), ("hover_pressed", "7a2418") })
        {
            var box = CharacterScreen.Sheet(new Color(color), 4);
            box.BorderColor = new Color("e2b765");
            (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, .45f), 9, new(0, 4));
            AddThemeStyleboxOverride(state, box);
        }
    }
}
