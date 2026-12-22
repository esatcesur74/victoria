using Godot;

namespace Victoria.UI;

/// The governor the player creates before the first year. Stored next to the save;
/// the simulation on this branch does not read it yet.
public static class Governor
{
    public static string Name = "Ahmed";
    public static readonly Dictionary<string, int> Picks = [];
    public static int Age = 34;
    public static int[] Attributes = [7, 5, 8, 3, 6];
    public static readonly HashSet<int> Traits = [0, 1];
    private const string Path = "user://governor.cfg";

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("governor", "name", Name);
        file.SetValue("governor", "age", Age);
        file.SetValue("governor", "attributes", string.Join(',', Attributes));
        file.SetValue("governor", "traits", string.Join(',', Traits));
        foreach (var (key, value) in Picks) file.SetValue("governor", key, value);
        file.Save(Path);
    }

    public static bool Load()
    {
        var file = new ConfigFile();
        if (file.Load(Path) != Error.Ok) return false;
        Name = (string)file.GetValue("governor", "name", Name);
        Age = (int)file.GetValue("governor", "age", Age);
        foreach (var key in file.GetSectionKeys("governor"))
            if (key is not ("name" or "age" or "look" or "attributes" or "traits") && file.GetValue("governor", key).VariantType == Variant.Type.Int)
                Picks[key] = Math.Max(0, (int)file.GetValue("governor", key));
        // Governors made before faces and headwear were chosen apart.
        if (!Picks.ContainsKey("face") && file.HasSectionKey("governor", "look"))
        {
            var look = Math.Clamp((int)file.GetValue("governor", "look"), 0, 9);
            Picks["face"] = look == 0 ? 1 : look - 1;
            Picks["hat"] = new[] { 0, 2, 2, 3, 4, 3, 5, 3, 11, 12 }[look];
        }
        var numbers = ((string)file.GetValue("governor", "attributes", "")).Split(',').Select(t => int.TryParse(t, out var n) ? n : -1).ToArray();
        if (numbers.Length == Attributes.Length && numbers.All(n => n is >= 1 and <= 10)) Attributes = numbers;
        if (file.HasSectionKey("governor", "traits"))
        {
            Traits.Clear();
            foreach (var part in ((string)file.GetValue("governor", "traits")).Split(','))
                if (int.TryParse(part, out var trait) && trait is >= 0 and < 12 && Traits.Count < 2) Traits.Add(trait);
        }
        return true;
    }
}

/// Character creation: identity on the left, the model in the middle, attributes and traits on the right.
public partial class CharacterScreen : Control
{
    public Action? Back, Begin;

    private static readonly string[] Names = ["Ahmed", "Mehmed", "Mustafa", "Hasan", "Hüseyin", "Ali", "Yusuf", "Süleyman", "İbrahim", "Osman", "Murad", "Ömer"];
    private static readonly (string Key, string Label, string[] Values)[] Identity =
    [
        ("origin", "Origin", ["Anatolian Turk", "Rumelian", "Bosnian", "Albanian", "Circassian", "Arab"]),
        ("background", "Background", ["Palace-trained (Enderun)", "Janissary officer", "Merchant family", "Ulema family", "Provincial notable"]),
        ("age", "Age", []),
    ];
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
    private static readonly (string Name, string Hint)[] AttributeNames =
    [
        ("Administration", "Tax and order"), ("Diplomacy", "Envoys and estates"), ("Commerce", "Trade and markets"),
        ("Martial", "Guards and janissaries"), ("Learning", "Ulema and courts"),
    ];
    private static readonly int[] BaseAttributes = [7, 5, 8, 3, 6];
    private static readonly (string Name, string Effect)[] TraitList =
    [
        ("Shrewd", "+10% customs income"), ("Pious", "Ulema +5, Merchants −3"), ("Ambitious", "Faster favour with the Porte"),
        ("Just", "Unrest −10%"), ("Greedy", "+5% taxes, estates −2"), ("Seafarer", "+1 harbour licence"),
        ("Patient", "Events wait a week longer"), ("Charismatic", "All estates +3"), ("Frugal", "Building costs −5%"),
        ("Learned", "Ulema +3, faster reforms"), ("Stern", "Janissaries +5, People −3"), ("Generous", "People +5, treasury −2%"),
    ];

    private Control dynamic = null!, desk = null!;
    private readonly RandomNumberGenerator rng = new();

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
                o.DrawDiamondRule(new(250, 172), 68, 7, .7f, 12);
                o.DrawDiamondRule(new(1350, 172), 68, 7, .7f, 12);
                o.DrawLine(new(80, 242.5f), new(420, 242.5f), Ui.RuleColor.A(.5f), 1);
                o.DrawLine(new(1180, 504.5f), new(1520, 504.5f), Ui.RuleColor.A(.4f), 1);
                o.DrawLine(new(1440, 934.5f), new(1540, 934.5f), Ui.Gold, 1);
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

        desk.Add(Ui.Panel()).At(40, 110, 420, 760);
        desk.Add(Ui.Text("Identity", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 136, 420, 33);
        desk.Add(Ui.Text("NAME", "FM", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(80, 190, 60, 13);
        AddName();
        desk.Add(Ui.Panel()).At(1140, 110, 420, 760);
        desk.Add(Ui.Text("Attributes", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(1140, 136, 420, 33);
        desk.Add(Ui.Text("Points to spend", "AI", 15, Ui.Dim, .8f)).At(1180, 194, 160, 20);
        desk.Add(Ui.Text("Traits", "AB", 20, Ui.GoldLight)).At(1180, 520, 120, 27);
        desk.Add(Ui.Text("Choose 2 of 12", "AI", 13, Ui.Dim, .7f, HorizontalAlignment.Right)).At(1380, 524, 140, 18);

        var back = desk.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(60, 900, 120, 27);
        back.Pressed += () => Back?.Invoke();
        var begin = desk.Add(new TextItem { Text = "Begin  ›", NormalFont = "AB", SelectedFont = "AB", NormalSize = 28, SelectedSize = 28,
            NormalColor = Ui.Cream, SelectedColor = new("fff3d8"), NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1360, 894, 180, 38);
        begin.Pressed += () => { Governor.Save(); Begin?.Invoke(); };
        var random = desk.Add(new TextItem { Text = "Randomize all", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 806, 140, 22);
        random.Pressed += Randomize;
        view = desk.Add(new TextItem { Text = "Look closer", NormalFont = "AI", SelectedFont = "AI", NormalSize = 17, SelectedSize = 17,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false }).At(700, 906, 200, 24);
        view.Pressed += Approach;
        dynamic = desk.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 1600, 960);
        Redraw();
    }

    /// The name can be typed or drawn from the list.
    private void AddName()
    {
        name = desk.Add(new LineEdit { Text = Governor.Name, MaxLength = 18, ContextMenuEnabled = false, CaretBlink = true, SelectAllOnFocus = true }).At(76, 204, 300, 36);
        Ui.Style(name, "AB", 24, Ui.Cream);
        name.AddThemeColorOverride("caret_color", Ui.GoldLight);
        name.AddThemeColorOverride("selection_color", Ui.Gold.A(.35f));
        name.AddThemeConstantOverride("minimum_character_width", 0);
        var bare = new StyleBoxEmpty { ContentMarginLeft = 4 };
        foreach (var state in new[] { "normal", "focus", "read_only" }) name.AddThemeStyleboxOverride(state, bare);
        name.TextChanged += text => { if (text.Trim() != "") Governor.Name = text.Trim(); };
        name.TextSubmitted += _ => name.ReleaseFocus();
        name.FocusExited += () => name.Text = Governor.Name;
        var reroll = desk.Add(new RerollButton()).At(398, 208, 28, 30);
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

    private string Pick(string key, string[] values) => values[Governor.Picks.GetValueOrDefault(key) % values.Length];

    private static int Of(string key, int count, int usual = 0) => Math.Clamp(Governor.Picks.GetValueOrDefault(key, usual), 0, count - 1);

    private static void Set(params (string Key, int Value)[] picks) { foreach (var (key, value) in picks) Governor.Picks[key] = value; }

    /// The usual look of people from there.
    private static void Settle(int origin) => Set(origin switch
    {
        1 => [("face", 3), ("skin", 40), ("beard", 2)],
        2 => [("face", 8), ("skin", 28), ("beard", 4)],
        3 => [("face", 0), ("skin", 38), ("beard", 3)],
        4 => [("face", 4), ("skin", 26), ("beard", 1)],
        5 => [("face", 5), ("skin", 74), ("beard", 1)],
        _ => [("face", 1), ("skin", 50), ("beard", 0)],
    });

    /// What a man of that calling wore.
    private static void Clothe(int background) => Set(background switch
    {
        1 => [("hat", 12), ("robe", 1), ("robe_weave", 1), ("kaftan", 5), ("kaftan_weave", 2), ("sash", 2), ("fur", 0)],
        2 => [("hat", 6), ("robe", 2), ("robe_weave", 3), ("kaftan", 1), ("kaftan_weave", 2), ("sash", 1), ("fur", 3)],
        3 => [("hat", 3), ("robe", 5), ("robe_weave", 1), ("kaftan", 1), ("kaftan_weave", 1), ("sash", 6), ("fur", 0)],
        4 => [("hat", 9), ("robe", 4), ("robe_weave", 6), ("kaftan", 2), ("kaftan_weave", 3), ("sash", 1), ("fur", 1)],
        _ => [("hat", 0), ("robe", 0), ("robe_weave", 0), ("kaftan", 0), ("kaftan_weave", 0), ("sash", 0), ("fur", 0), ("cap", 0), ("wrap", 0)],
    });

    private void Randomize()
    {
        name.Text = Governor.Name = Names[rng.RandiRange(0, Names.Length - 1)];
        foreach (var (key, _, values) in Identity) if (values.Length > 0) Governor.Picks[key] = rng.RandiRange(0, values.Length - 1);
        Governor.Age = rng.RandiRange(25, 60);
        foreach (var (key, count) in new[] { ("face", GovernorFigure.Faces.Length), ("hat", GovernorFigure.Offered), ("robe", Robes.Length), ("kaftan", Kaftans.Length),
            ("sash", Sashes.Length), ("cap", Caps.Length), ("wrap", 3), ("fur", Furs.Length), ("build", Builds.Length),
            ("robe_weave", GovernorFigure.Weaves.Length), ("kaftan_weave", GovernorFigure.Weaves.Length), ("beard", 5) })
            Governor.Picks[key] = rng.RandiRange(0, count - 1);
        Governor.Picks["skin"] = rng.RandiRange(20, 80);
        ownDress = ownFace = true;
        Redraw();
    }

    /// Another look for the screen tour.
    public void Preview(int origin, int background, int page)
    {
        Set(("origin", origin), ("background", background));
        Settle(origin);
        Clothe(background);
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

    public static string Calling() => Identity[1].Values[Of("background", 5)] + ", aged " + Governor.Age;
    public static IEnumerable<string> TraitNames() => Governor.Traits.OrderBy(t => t).Select(t => TraitList[t].Name);

    private void Dress() => figure.Show(Worn());

    private void Redraw()
    {
        foreach (var child in dynamic.GetChildren()) child.QueueFree();
        Dress();
        for (var i = 0; i < Identity.Length; i++)
        {
            var (key, label, values) = Identity[i];
            var y = 256 + i * 43f;
            var row = dynamic.Add(new GlowRow()).At(60, y - 9, 380, 42);
            var name = dynamic.Add(Ui.Text(label, "AR", 18, Ui.Dim, .9f)).At(80, y, 130, 24);
            row.HoverChanged = lit => Ui.Style(name, lit ? "AB" : "AR", 18, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
            if (i < Identity.Length - 1) dynamic.Add(Ui.Fill(Ui.RuleColor.A(.15f))).At(80, y + 34, 340, 1);
            if (key == "age")
            {
                var slider = dynamic.Add(new GoldSlider { Min = 20, Max = 70, Step = 1, Value = Governor.Age }).At(204, y - 3, 176, 30);
                var age = dynamic.Add(Ui.Text(Governor.Age.ToString(), "FR", 14, Ui.Cream, 1, HorizontalAlignment.Right)).At(384, y + 1, 34, 17);
                slider.Changed = v => { Governor.Age = v; age.Text = v.ToString(); Dress(); };
                continue;
            }
            dynamic.Add(Ui.Text(Pick(key, values), "FR", 14, Ui.Cream, 1, HorizontalAlignment.Center)).At(226, y + 1, 188, 17);
            void Step(int by)
            {
                Governor.Picks[key] = (Governor.Picks.GetValueOrDefault(key) + by + values.Length) % values.Length;
                if (key == "origin" && !ownFace) Settle(Governor.Picks[key]);
                if (key == "background" && !ownDress) Clothe(Governor.Picks[key]);
                Redraw();
            }
            var left = dynamic.Add(new TextItem { Text = "‹", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(202, y - 4, 22, 30);
            var right = dynamic.Add(new TextItem { Text = "›", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(412, y - 4, 22, 30);
            left.Pressed += () => Step(-1);
            right.Pressed += () => Step(1);
            row.Pressed += () => Step(1);
        }

        for (var i = 0; i < Tabs.Length; i++)
        {
            var page = i;
            var item = dynamic.Add(new TextItem { Text = Tabs[i], NormalSize = 19, SelectedSize = 19, Selected = tab == i, RuleSide = 24, RuleOffset = 2 }).At(80 + i * 113, 394, 113, 27);
            item.Pressed += () =>
            {
                tab = page;
                if (close != page < 2) Approach();
                Redraw();
            };
        }
        dynamic.Add(Ui.Fill(Ui.RuleColor.A(.3f))).At(80, 430, 340, 1);
        if (tab == 0) FacePage();
        else if (tab == 1) HeadPage();
        else DressPage();

        var spent = Governor.Attributes.Zip(BaseAttributes, (a, b) => a - b).Sum();
        var left3 = 3 - spent;
        dynamic.Add(Ui.Text(left3.ToString(), "AB", 22, Ui.Cream, 1, HorizontalAlignment.Right)).At(1470, 190, 50, 30);
        for (var i = 0; i < AttributeNames.Length; i++)
        {
            var index = i;
            var y = 234 + i * 54f;
            dynamic.Add(Ui.Text(AttributeNames[i].Name, "AB", 18, Ui.Cream)).At(1180, y, 170, 24);
            dynamic.Add(Ui.Text(AttributeNames[i].Hint, "AI", 13, Ui.Dim, .65f)).At(1180, y + 22, 170, 18);
            var value = Governor.Attributes[i];
            dynamic.Add(new Ornament
            {
                Paint = o => { for (var k = 0; k < 10; k++) o.DrawDiamond(new(3.5f + k * 15, 3.5f), 7, k < value ? Ui.Gold : Ui.Track); }
            }).At(1332, y + 8, 150, 8);
            var minus = dynamic.Add(new TextItem { Text = "–", NormalSize = 18, SelectedSize = 18, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(1482, y - 3, 20, 30);
            var plus = dynamic.Add(new TextItem { Text = "+", NormalSize = 18, SelectedSize = 18, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(1504, y - 3, 20, 30);
            minus.Disabled = value <= 1 || value <= BaseAttributes[i] - 2;
            plus.Disabled = value >= 10 || left3 <= 0;
            minus.Pressed += () => { Governor.Attributes[index]--; Redraw(); };
            plus.Pressed += () => { Governor.Attributes[index]++; Redraw(); };
        }

        for (var i = 0; i < TraitList.Length; i++)
        {
            var index = i;
            var chosen = Governor.Traits.Contains(i);
            var x = i % 2 == 0 ? 1174 : 1350;
            var y = 550 + i / 2 * 52f;
            var cell = dynamic.Add(new GlowRow { Chosen = chosen, Strength = .1f }).At(x, y, 168, 48);
            cell.Pressed += () =>
            {
                if (!Governor.Traits.Remove(index))
                {
                    if (Governor.Traits.Count >= 2) Governor.Traits.Remove(Governor.Traits.First());
                    Governor.Traits.Add(index);
                }
                Redraw();
            };
            dynamic.Add(Ui.Text(TraitList[i].Name, chosen ? "AB" : "AR", 16, chosen ? Ui.Cream : Ui.Dim, chosen ? 1 : .75f)).At(x + 10, y + 6, 156, 22);
            dynamic.Add(Ui.Text(TraitList[i].Effect, "FR", 11, chosen ? Ui.Green : Ui.Dim, chosen ? .95f : .55f)).At(x + 10, y + 26, 156, 13);
        }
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
                .At(80 + i % 5 * 69 + (i > 4 ? 34 : 0), 442 + i / 5 * 70, 64, 64);
            face.Pressed += () => Pick("face", look, true);
        }
        dynamic.Add(Ui.Text(GovernorFigure.Faces[chosen].Name, "AI", 15, Ui.Dim, .85f, HorizontalAlignment.Center)).At(80, 582, 340, 20);
        Caption("Skin", 618);
        var skin = dynamic.Add(new GoldSlider { Min = 0, Max = 100, Step = 2, Value = Of("skin", 101, 50) }).At(172, 615, 252, 30);
        skin.Changed = v => { Governor.Picks["skin"] = v; ownFace = true; Dress(); };
        Dyes("Beard", "beard", Beards, 664, BeardNames, true);
        Caption("Build", 710);
        for (var i = 0; i < Builds.Length; i++)
        {
            var index = i;
            var on = Of("build", Builds.Length, 1) == i;
            var item = dynamic.Add(new TextItem { Text = Builds[i].Name, NormalSize = 16, SelectedSize = 16, Selected = on, RuleOnHover = false, SelectedColor = Ui.GoldLight }).At(172 + i * 84, 711, 84, 22);
            item.Pressed += () => Pick("build", index, true);
        }
        dynamic.Add(Ui.Text("The beard turns grey with age.", "AI", 14, Ui.Dim, .55f)).At(80, 754, 340, 19);
    }

    private void HeadPage()
    {
        var chosen = Of("hat", GovernorFigure.Offered);
        for (var i = 0; i < GovernorFigure.Offered; i++)
        {
            var look = i;
            var hat = dynamic.Add(new FaceButton { Face = GovernorFigure.HatThumb(i), Chosen = chosen == i, TooltipText = GovernorFigure.Hats[i].Name })
                .At(80 + i % 5 * 69, 440 + i / 5 * 69, 64, 64);
            hat.Pressed += () => Pick("hat", look);
        }
        var piece = GovernorFigure.Hats[chosen];
        dynamic.Add(Ui.Text(piece.Name, "AI", 15, Ui.Dim, .85f, HorizontalAlignment.Center)).At(80, 650, 340, 20);
        if (piece.Cap > 0) Dyes("Cap", "cap", Caps, 688);
        if (piece.Wrap > 0) Dyes(piece.File == "cap_felt" ? "Felt" : "Cloth", "wrap", Wraps, piece.Cap > 0 ? 730 : 688);
        if (piece.Cap + piece.Wrap == 0) dynamic.Add(Ui.Text("The corps wears it white, with a gold band.", "AI", 14, Ui.Dim, .55f)).At(80, 690, 340, 19);
    }

    private void DressPage()
    {
        Cloth("Robe", "robe", Robes, 444, new(590, 392, 74, 74));
        Cloth("Kaftan", "kaftan", Kaftans, 546, new(420, 730, 74, 74));
        Dyes("Sash", "sash", Sashes, 652);
        Dyes("Fur", "fur", Furs, 698, FurNames);
        dynamic.Add(Ui.Text(FurNames[Of("fur", Furs.Length)], "AI", 14, Ui.Dim, .85f, HorizontalAlignment.Right)).At(330, 702, 90, 19);
        var part = dynamic.Add(new TextItem { Text = "Dress for the calling", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 748, 200, 22);
        part.Pressed += () => { Clothe(Of("background", 5)); ownDress = false; Redraw(); };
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
        DrawRect(box, Chosen ? new Color("e9d2a0") : IsHovered() ? Ui.Gold : new Color(0, 0, 0, .5f), false, Chosen ? 2 : 1);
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
