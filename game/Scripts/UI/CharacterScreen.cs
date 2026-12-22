using Godot;

namespace Victoria.UI;

/// The governor the player creates before the first year. Stored next to the save;
/// the simulation on this branch does not read it yet.
public static class Governor
{
    public static string Name = "Ahmed";
    public static readonly Dictionary<string, int> Picks = [];
    public static int Age = 34, Look;
    public static int[] Attributes = [7, 5, 8, 3, 6];
    public static readonly HashSet<int> Traits = [0, 1];
    private const string Path = "user://governor.cfg";

    public static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("governor", "name", Name);
        file.SetValue("governor", "age", Age);
        file.SetValue("governor", "look", Look);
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
        Look = Math.Clamp((int)file.GetValue("governor", "look", Look), 0, GovernorFigure.Heads.Length - 1);
        foreach (var key in file.GetSectionKeys("governor"))
            if (key is not ("name" or "age" or "look" or "attributes" or "traits") && file.GetValue("governor", key).VariantType == Variant.Type.Int)
                Picks[key] = Math.Max(0, (int)file.GetValue("governor", key));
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
        ("faith", "Faith", ["Sunni Islam"]),
        ("age", "Age", []),
    ];
    /// Cloth dyes that the dyers of the time could make: madder, indigo, weld, walnut and their mixtures.
    private static readonly (string Key, string Label, Color[] Colors)[] Cloth =
    [
        ("robe", "Robe", [new("9c2a2c"), new("2f5674"), new("4d6636"), new("a87a2e"), new("5b3a6b"), new("3a3634"), new("d8ccb0")]),
        ("kaftan", "Kaftan", [new("cdb584"), new("e4dccb"), new("8fa3a0"), new("a9b07c"), new("c98f62"), new("8c3b34"), new("40506a")]),
        ("sash", "Sash", [new("1f6466"), new("8f2430"), new("b58a34"), new("33456e"), new("4f6b3a"), new("5a3a5e"), new("d6c8a6")]),
        ("cap", "Cap", [new("a32022"), new("2d3f58"), new("4a6430"), new("3a2f2a"), new("b08a3c"), new("5e2c58"), new("d8ccb0")]),
    ];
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

    private Control dynamic = null!;
    private readonly RandomNumberGenerator rng = new();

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
        stage = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true }).At(440, 96, 720, 864);
        stage.SetMeta("figure", true);
        figure = stage.Add(new GovernorFigure()).At(60, 29, 600, 750);
        this.Add(Ui.Text("Create Your Governor", "AB", 34, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(400, 34, 800, 46);

        this.Add(Ui.Panel()).At(40, 110, 420, 760);
        this.Add(Ui.Text("Identity", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 136, 420, 33);
        this.Add(Ui.Text("NAME", "FM", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(80, 194, 60, 13);
        this.Add(Ui.Panel()).At(1140, 110, 420, 760);
        this.Add(Ui.Text("Attributes", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(1140, 136, 420, 33);
        this.Add(Ui.Text("Points to spend", "AI", 15, Ui.Dim, .8f)).At(1180, 194, 160, 20);
        this.Add(Ui.Text("Traits", "AB", 20, Ui.GoldLight)).At(1180, 520, 120, 27);
        this.Add(Ui.Text("Choose 2 of 12", "AI", 13, Ui.Dim, .7f, HorizontalAlignment.Right)).At(1380, 524, 140, 18);

        var back = this.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(60, 900, 120, 27);
        back.Pressed += () => Back?.Invoke();
        var begin = this.Add(new TextItem { Text = "Begin  ›", NormalFont = "AB", SelectedFont = "AB", NormalSize = 28, SelectedSize = 28,
            NormalColor = Ui.Cream, SelectedColor = new("fff3d8"), NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1360, 894, 180, 38);
        begin.Pressed += () => { Governor.Save(); Begin?.Invoke(); };
        var random = this.Add(new TextItem { Text = "Randomize all", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(80, 800, 140, 22);
        random.Pressed += Randomize;
        view = this.Add(new TextItem { Text = "Look closer", NormalFont = "AI", SelectedFont = "AI", NormalSize = 17, SelectedSize = 17,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false }).At(700, 906, 200, 24);
        view.Pressed += Approach;
        dynamic = this.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 1600, 960);
        Redraw();
    }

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

    private void Randomize()
    {
        Governor.Name = Names[rng.RandiRange(0, Names.Length - 1)];
        foreach (var (key, _, values) in Identity) if (values.Length > 0) Governor.Picks[key] = rng.RandiRange(0, values.Length - 1);
        Governor.Age = rng.RandiRange(25, 60);
        Governor.Look = rng.RandiRange(0, GovernorFigure.Heads.Length - 1);
        foreach (var (key, _, colors) in Cloth) Governor.Picks[key] = rng.RandiRange(0, colors.Length - 1);
        Redraw();
    }

    /// Another look for the screen tour.
    public void Preview(int look, int dye)
    {
        Governor.Look = look;
        for (var i = 0; i < Cloth.Length; i++) Governor.Picks[Cloth[i].Key] = dye == 0 ? 0 : dye + i;
        Redraw();
    }

    private void Dress()
    {
        Color Dye(int i) => Cloth[i].Colors[Governor.Picks.GetValueOrDefault(Cloth[i].Key) % Cloth[i].Colors.Length];
        figure.Show(Governor.Look, Dye(0), Dye(1), Dye(2), Dye(3), Governor.Age);
    }

    private void Redraw()
    {
        foreach (var child in dynamic.GetChildren()) child.QueueFree();
        Dress();
        dynamic.Add(Ui.Text(Governor.Name, "AB", 24, Ui.Cream)).At(80, 212, 300, 33);
        var reroll = dynamic.Add(new RerollButton()).At(398, 212, 28, 30);
        reroll.Pressed += () => { Governor.Name = Names[(Array.IndexOf(Names, Governor.Name) + 1 + rng.RandiRange(0, Names.Length - 2)) % Names.Length]; Redraw(); };

        for (var i = 0; i < Identity.Length; i++)
        {
            var (key, label, values) = Identity[i];
            var y = 262 + i * 46f;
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
            if (values.Length == 1)
            {
                dynamic.Add(Ui.Text(values[0], "FR", 14, Ui.Dim, 1, HorizontalAlignment.Center)).At(226, y + 1, 188, 17);
                continue;
            }
            dynamic.Add(Ui.Text(Pick(key, values), "FR", 14, Ui.Cream, 1, HorizontalAlignment.Center)).At(226, y + 1, 188, 17);
            void Step(int by) { Governor.Picks[key] = (Governor.Picks.GetValueOrDefault(key) + by + values.Length) % values.Length; Redraw(); }
            var left = dynamic.Add(new TextItem { Text = "‹", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(202, y - 4, 22, 30);
            var right = dynamic.Add(new TextItem { Text = "›", NormalSize = 22, SelectedSize = 22, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(412, y - 4, 22, 30);
            left.Pressed += () => Step(-1);
            right.Pressed += () => Step(1);
            row.Pressed += () => Step(1);
        }

        dynamic.Add(Ui.Text("Appearance", "AB", 20, Ui.GoldLight)).At(80, 452, 160, 27);
        dynamic.Add(Ui.Text(GovernorFigure.Heads[Governor.Look].Name, "AI", 14, Ui.Dim, .85f, HorizontalAlignment.Right)).At(200, 457, 220, 19);
        for (var i = 0; i < GovernorFigure.Heads.Length; i++)
        {
            var look = i;
            var face = dynamic.Add(new FaceButton { Face = GovernorFigure.Face(i), Chosen = Governor.Look == i, TooltipText = GovernorFigure.Heads[i].Name })
                .At(80 + i % 5 * 70, 488 + i / 5 * 70, 60, 60);
            face.Pressed += () => { Governor.Look = look; Redraw(); };
        }
        for (var i = 0; i < Cloth.Length; i++)
        {
            var (key, label, colors) = Cloth[i];
            var y = 636 + i * 38f;
            var worn = key != "cap" || GovernorFigure.Heads[Governor.Look].Cap;
            dynamic.Add(Ui.Text(label, "AR", 18, Ui.Dim, worn ? .9f : .4f)).At(80, y, 100, 24);
            if (!worn) { dynamic.Add(Ui.Text("none with this headwear", "AI", 14, Ui.Dim, .5f, HorizontalAlignment.Right)).At(220, y + 3, 200, 19); continue; }
            for (var r = 0; r < colors.Length; r++)
            {
                var index = r;
                var swatch = dynamic.Add(new Swatch { Fill = colors[r], Chosen = Governor.Picks.GetValueOrDefault(key) % colors.Length == r }).At(178 + r * 35, y - 1, 26, 26);
                swatch.Pressed += () => { Governor.Picks[key] = index; Redraw(); };
            }
        }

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
