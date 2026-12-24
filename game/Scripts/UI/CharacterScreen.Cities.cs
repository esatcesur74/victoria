using Godot;
using Sim.Economy;
using Sim.Integration;

namespace Victoria.UI;

/// The first choice of a new game: a city on the map, and beside it what its land gives and how hard that makes it.
public partial class CharacterScreen
{
    public static readonly Color[] Hard = [new("8fae72"), new("b9b06a"), new("d9a94f"), new("cf7d45"), new("bf4f3f")];
    private Control? cities;
    private Control? page;
    private StartMap world = null!;

    public static void Level(CanvasItem g, Vector2 at, int level, float size = 9)
    {
        for (var i = 0; i < 5; i++) g.DrawDiamond(at + new Vector2(i * (size + 6), 0), size, i < level ? Hard[level - 1] : new Color(Ui.Dim, .22f));
    }

    public void PickCity()
    {
        cities?.QueueFree();
        cities = this.Add(new Control { MouseFilter = MouseFilterEnum.Stop });
        cities.FullRect();
        page = null;
        world = cities.Add(new StartMap { Picked = id => { if (id == "") LeaveCity(); else ShowCity(id); } });
        cities.Add(Ui.Vignette(.5f, .72f)).FullRect();
        var dusk = new Gradient();
        dusk.SetColor(0, new Color("0b0705", .88f));
        dusk.SetColor(1, new Color("0b0705", 0));
        TextureRect Shade(bool top) => new() { Texture = new GradientTexture2D { Gradient = dusk, FillFrom = new(0, top ? 0 : 1), FillTo = new(0, top ? 1 : 0), Width = 4, Height = 64 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore };
        cities.Add(Shade(true)).Across(0, 170);
        cities.Add(Shade(false)).Across(830, 130);

        var desk = cities.Frame(.5f);
        desk.Add(Ui.Text("Choose Your City", "AB", 38, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(400, 22, 800, 52);
        desk.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(800, 84), 150, 7, .8f, 12) }).FullRect();
        hint = desk.Add(Ui.Text(Hint, "AI", 18, Ui.Cream, .9f, HorizontalAlignment.Center)).At(400, 98, 800, 26);

        // What the colours of the points mean.
        var widths = Terms.Levels.Select(l => Ui.Font("AR").GetStringSize(l, HorizontalAlignment.Left, -1, 16).X + 50).ToArray();
        for (var i = 0; i < 5; i++)
        {
            var (level, x) = (i, 814 - widths.Sum() / 2 + widths.Take(i).Sum());
            desk.Add(new Ornament { Paint = o =>
            {
                for (var k = 4; k > 0; k--) o.DrawCircle(new(8, 12), 4 + k * 2, Hard[level].A(.08f));
                o.DrawCircle(new(8, 12), 6.5f, new Color("120a05"), true, -1, true);
                o.DrawCircle(new(8, 12), 4.8f, Hard[level], true, -1, true);
            } }).At(x, 908, 16, 24);
            desk.Add(Ui.Text(Terms.Levels[i], "AR", 16, Ui.Cream, .92f)).At(x + 22, 909, 90, 22);
        }
        var back = cities.Frame(0).Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.GoldLight, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(40, 906, 120, 27);
        back.Pressed += () => { if (world.Chosen != "") LeaveCity(); else Back?.Invoke(); };
    }

    private const string Hint = "Press a point of light. What its land gives decides how hard the years will be.";
    private Label? hint;

    /// The page slides away and the map draws back.
    private void LeaveCity()
    {
        if (world.Chosen == "") return;
        Sound.Play("book", -14);
        world.Rise();
        hint!.Text = Hint;
        Slide(null);
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (cities == null || world.Chosen == "" || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        LeaveCity();
        GetViewport().SetInputAsHandled();
    }

    /// The map melts into the page of the governor.
    private void Melt()
    {
        var map = cities!;
        cities = null;
        page = null;
        if (!Motion.On) { map.QueueFree(); return; }
        map.ProcessMode = ProcessModeEnum.Disabled;
        foreach (var part in map.FindChildren("*", "Control", true, false).OfType<Control>().Append(map)) part.MouseFilter = MouseFilterEnum.Ignore;
        var melt = CreateTween();
        melt.TweenProperty(map, "modulate:a", 0f, .45);
        melt.TweenCallback(Callable.From(map.QueueFree));
    }

    /// One page leaves to the right while the next follows from there.
    private void Slide(Control? next)
    {
        var old = page;
        page = next;
        if (old != null && !Motion.On) old.QueueFree();
        else if (old != null)
        {
            old.MouseFilter = MouseFilterEnum.Ignore;
            old.ProcessMode = ProcessModeEnum.Disabled;
            var away = cities!.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            away.TweenProperty(old, "position:x", old.Position.X + 120, .24);
            away.TweenProperty(old, "modulate:a", 0f, .22);
            away.Chain().TweenCallback(Callable.From(old.QueueFree));
        }
        if (next == null || !Motion.On) return;
        var x = next.Position.X;
        next.Position += new Vector2(190, 0);
        next.Modulate = new Color(1, 1, 1, 0);
        var come = next.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        come.TweenProperty(next, "position:x", x, .55).SetDelay(.45);
        come.TweenProperty(next, "modulate:a", 1f, .4).SetDelay(.45);
    }

    public void ShowCity(string id)
    {
        Sound.Play("book", -14);
        world.Visit(id);
        hint!.Text = "";
        var card = cities!.Frame(1).Add(new Control { MouseFilter = MouseFilterEnum.Stop }).At(1160, 80, 400, 800);
        card.Add(Ui.Fill(new Color(0, 0, 0, .35f))).At(6, 8, 400, 800);
        card.Add(Ui.Fill(new Color("17120e", .97f))).FullRect();
        var (_, name, region) = Lexicon.Cities.First(c => c.Id == id);
        var hard = Terms.Of(id);
        var style = CityWorks.Styles[id];
        if (ResourceLoader.Exists($"res://Art/UI/Cities/{id}.jpg"))
        {
            card.Add(Ui.Image($"Cities/{id}.jpg", true)).At(1, 1, 398, 126);
            var fade = new Gradient();
            fade.SetColor(0, new Color("17120e", 0));
            fade.SetColor(1, new Color("17120e", .96f));
            card.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = fade, FillFrom = Vector2.Zero, FillTo = new(0, 1), Width = 4, Height = 64 },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).At(1, 40, 398, 88);
        }
        card.Add(Ui.Text(name, "AB", 32, Ui.Cream)).At(24, 84, 230, 44);
        card.Add(Ui.Text(region, "AI", 15, Ui.Dim, .95f)).At(24, 132, 230, 22);
        card.Add(Ui.Text(Terms.Levels[hard.Level - 1], "AB", 21, Hard[hard.Level - 1], 1, HorizontalAlignment.Right)).At(236, 96, 140, 30);
        card.Add(new Ornament { Paint = o => { Level(o, new(306, 143), hard.Level); o.DrawLine(new(24, 164), new(376, 164), Ui.RuleColor.A(.4f), Ui.Hair); } }).FullRect();
        var why = Ui.Text(hard.Why, "AR", 16, Ui.Cream, .92f, HorizontalAlignment.Left, 0, false);
        why.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.Add(why).At(24, 174, 352, 84);

        var y = 262f;
        var (rich, lacks) = (Goods(style.Rich ?? []), Goods(style.Lacks ?? []));
        var raw = Goods(draft.Defs.Buildings.Values.Where(b => (b.Sector == "agriculture" || b.Id is "fishing_boat" or "shepherd" or "lumberyard" or "quarry" or "saltworks") && CityWorks.Plan(b.Id) is not null).Select(b => b.Id));
        var home = raw.Except(lacks).Except(style.NoSea != "" ? Goods(["fishing_boat"]) : []).ToArray();
        Heading($"RAW GOODS AT HOME · {home.Length} OF {raw.Length}", Ui.Gold);
        card.Add(Ui.Fill(Ui.Track)).At(24, y, 352, 5);
        card.Add(Ui.Fill(Hard[hard.Level - 1])).At(24, y, 352f * home.Length / raw.Length, 5);
        var list = Ui.Text(string.Join(", ", home.Except(rich).Select(GoodName)), "AR", 15, Ui.Dim, .95f, HorizontalAlignment.Left, 0, false);
        list.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.Add(list).At(24, y + 12, 352, 66);
        y += 88;
        Heading("FAMOUS FOR", Ui.Green);
        Rows(rich, 32, Ui.Cream);
        y += 10;
        Heading("HAS TO BE BOUGHT ELSEWHERE", Ui.Red);
        Rows(lacks, 23, Ui.Dim);

        card.Add(Ui.Fill(Ui.RuleColor.A(.4f))).At(24, 698, 352, Ui.Thin);
        card.Add(Ui.Text(Terms.Demands(hard.Level), "AI", 16, Ui.Gold)).At(24, 706, 352, 22);
        var go = card.Add(new GoldButton { Text = $"Govern {name}" }).At(24, 738, 352, 44);
        go.Pressed += () => { notice = ""; Open(id, G.Background, G.Faith, [.. G.Picks]); Melt(); };

        card.Add(new Ornament { Paint = o =>
        {
            o.DrawRect(new Rect2(Vector2.Zero, o.Size), Ui.Gold.A(.75f), false, Ui.Hair);
            o.DrawRect(new Rect2(new(5, 5), o.Size - new Vector2(10, 10)), Ui.Gold.A(.2f), false, Ui.Hair);
        } }).FullRect();
        var shut = card.Add(new TextItem { Text = "×", NormalSize = 30, SelectedSize = 30, NormalColor = Ui.Cream, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false, TooltipText = "Back to the whole map" }).At(356, 6, 36, 38);
        shut.Pressed += LeaveCity;
        Slide(card);

        void Heading(string text, Color color)
        {
            card.Add(Ui.Text(text, "FM", 12, color, 1, HorizontalAlignment.Left, 10)).At(24, y, 352, 16);
            y += 24;
        }
        void Rows(string[] goods, float size, Color color)
        {
            for (var i = 0; i < goods.Length; i++)
            {
                var (x, top) = (24 + i % 2 * 178, y + i / 2 * (size + 4));
                card.Add(BuildScreen.Disc(BuildScreen.GoodIcon(goods[i]), size, false)).At(x, top);
                card.Add(Ui.Text(GoodName(goods[i]), "AR", size > 30 ? 17 : 15, color)).At(x + size + 10, top + size / 2 - 11, 168 - size - 10, 22);
            }
            y += (goods.Length + 1) / 2 * (size + 4);
        }
        string GoodName(string good) => Victoria.UI.Names.Of(draft.Defs.Goods[good].Name);
        // What a place is built for, each good once.
        string[] Goods(IEnumerable<string> works) => [.. works.Where(draft.Defs.Buildings.ContainsKey).SelectMany(w => draft.Defs.Buildings[w].ProductionMethods.Take(1)).Select(m => draft.Defs.Methods[m].Outputs.Keys.FirstOrDefault()).OfType<string>().Distinct()];
    }
}
