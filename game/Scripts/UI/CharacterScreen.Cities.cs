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
        world = cities.Add(new StartMap { Picked = ShowCity });
        cities.Add(Ui.Vignette()).FullRect();
        var head = cities.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 700, 130);
        head.Add(Ui.Panel()).At(-30, -40, 560, 150);
        head.Add(Ui.Text("Choose Your City", "AB", 32, Ui.GoldLight)).At(40, 16, 460, 44);
        head.Add(Ui.Text("What the land gives decides how hard the years will be.", "AI", 17, Ui.Dim, .95f)).At(40, 62, 460, 24);
        var foot = cities.Frame(0);
        var back = foot.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.GoldLight, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(40, 908, 120, 27);
        back.Pressed += () => Back?.Invoke();
        page = null;
        Aside("Press a city on the map to see what it is rich in, what it has to buy, and how hard it is to govern.");
    }

    /// The page before a city is pressed.
    private void Aside(string text)
    {
        Page(150);
        var hint = Ui.Text(text, "AI", 18, Ui.Cream, .9f, HorizontalAlignment.Center, 0, false);
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        page!.Add(hint).At(34, 34, 332, 90);
    }

    private void Page(float height)
    {
        page?.QueueFree();
        page = cities!.Frame(1).Add(new Control { MouseFilter = MouseFilterEnum.Stop }).At(1170, 90, 400, height);
        page.Add(Ui.Fill(new Color("17120e", .96f))).FullRect();
        page.Add(new Ornament { Paint = o => o.DrawRect(new Rect2(Vector2.Zero, o.Size), Ui.Gold.A(.6f), false, Ui.Hair) }).FullRect();
    }

    public void ShowCity(string id)
    {
        world.Choose(id);
        var (_, name, region) = Lexicon.Cities.First(c => c.Id == id);
        var hard = Terms.Of(id);
        var style = CityWorks.Styles[id];
        Page(800);
        var card = page!;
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
        go.Pressed += () => { cities?.QueueFree(); cities = null; notice = ""; Open(id, G.Background, G.Faith, [.. G.Picks]); };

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
