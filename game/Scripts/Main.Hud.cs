using Godot;
using Victoria.UI;

namespace Victoria;

/// The in-game interface in the painted style: ragged dark bands, box-less gold text,
/// estates and the ledger on the left, map layers on the right, menu along the bottom.
public partial class Main
{
    private static readonly (string Key, string Title, string Icon)[] Pages =
    [
        ("build", "Build", "trowel"), ("council", "Council", "gavel"), ("abroad", "Abroad", "globe"), ("market", "Market", "shop"), ("budget", "Treasury", "chest"), ("decisions", "Decrees", "quill"),
        ("detail", "Population", "people"), ("estates", "Estates", "hands"), ("trade", "Trade", "galleon"),
        ("politics", "Politics", "seal"), ("affairs", "Affairs", "scroll"), ("family", "Family", "heart"),
    ];
    private static readonly (string Overlay, string Icon, string Name)[] Layers =
    [
        ("", "map", "Sanjaks"), ("Millet", "people", "Communities"), ("Fiyat", "wheat", "Prices"),
        ("Memnuniyet", "heart", "Contentment"), ("Mülkiyet", "key", "Ownership"),
    ];

    private Control hud = null!, leftPanel = null!, drawer = null!, toast = null!;
    private Ornament layerKey = null!;
    private string layerTitle = "";
    private (string Word, Color Tint)[] layerWords = [];
    private MapScreen map = null!;
    private FamilyScreen family = null!;
    private readonly List<Control> covered = [];
    private Passage passage = null!;
    private string? shownPage;
    private readonly Dictionary<string, Control> pageScrolls = [];
    private readonly Dictionary<string, (TextureRect Icon, TextItem Label, Control Badge, Label Count)> menu = [];
    private readonly List<(TextureRect Icon, Control Bar)> layerButtons = [];
    private VBoxContainer estatePage = null!, tradePage = null!, politicsPage = null!, ledgerPage = null!;
    private Label drawerTitle = null!, emblemName = null!, emblemYear = null!, date = null!, goalHead = null!, goalText = null!, toastTitle = null!;
    private readonly List<(Label Value, Label Delta)> resources = [];
    private readonly List<TextItem> speeds = [];
    private Ornament pauseButton = null!, estatesRow = null!;
    private Control ledger = null!;
    private TextItem fullLedger = null!;
    private TextureRect toastPortrait = null!;
    private string? openPage;
    private string shownToast = "";
    private double toastTime;
    private int lastPopulation = -1;
    private double lastBread = double.NaN;
    private double lastName = double.NaN, nameDelta;
    private int populationDelta;
    private double breadDelta;

    private Theme BuildTheme()
    {
        var theme = new Theme { DefaultFont = Ui.Font("FR"), DefaultFontSize = 14 };
        theme.SetColor("font_color", "Label", Ui.Dim);
        var panel = new StyleBoxTexture { Texture = Ui.Tex("Bands/panel.png") };
        foreach (var side in new[] { Side.Left, Side.Right, Side.Top, Side.Bottom })
        {
            panel.SetTextureMargin(side, 70);
            panel.SetContentMargin(side, 46);
        }
        theme.SetStylebox("panel", "PanelContainer", panel);
        var normal = new StyleBoxFlat { BgColor = Ui.Gold.A(.055f), BorderColor = Ui.RuleColor.A(.42f),
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 7, ContentMarginBottom = 7 };
        normal.SetBorderWidthAll(1);
        normal.SetCornerRadiusAll(2);
        var hover = new StyleBoxFlat { BgColor = Ui.Gold.A(.16f), BorderColor = Ui.Gold,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 7, ContentMarginBottom = 7 };
        hover.SetBorderWidthAll(1);
        hover.SetCornerRadiusAll(2);
        var pressed = (StyleBoxFlat)hover.Duplicate();
        pressed.BgColor = Ui.Gold.A(.26f);
        var disabled = (StyleBoxFlat)normal.Duplicate();
        disabled.BgColor = new Color(0, 0, 0, .15f);
        disabled.BorderColor = Ui.RuleColor.A(.12f);
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, normal);
            theme.SetStylebox("hover", type, hover);
            theme.SetStylebox("pressed", type, pressed);
            theme.SetStylebox("hover_pressed", type, pressed);
            theme.SetStylebox("disabled", type, disabled);
            theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, Ui.Cream);
            theme.SetColor("font_hover_color", type, new("fff3d8"));
            theme.SetColor("font_pressed_color", type, new("fff3d8"));
            theme.SetColor("font_disabled_color", type, Ui.Dim.A(.4f));
        }
        theme.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Ui.RuleColor.A(.3f), Thickness = 1 });
        theme.SetConstant("separation", "HSeparator", 10);
        var tip = new StyleBoxFlat { BgColor = new Color("17120e", .95f), BorderColor = Ui.Gold.A(.55f),
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 8, ContentMarginBottom = 8 };
        tip.SetBorderWidthAll(1);
        theme.SetStylebox("panel", "TooltipPanel", tip);
        theme.SetColor("font_color", "TooltipLabel", Ui.Cream);
        theme.SetFont("font", "TooltipLabel", Ui.Font("FR"));
        theme.SetStylebox("panel", "PopupMenu", tip);
        theme.SetStylebox("hover", "PopupMenu", hover);
        theme.SetColor("font_color", "PopupMenu", Ui.Cream);
        var grabber = new StyleBoxFlat { BgColor = Ui.Gold.A(.45f), ContentMarginLeft = 2, ContentMarginRight = 2 };
        grabber.SetCornerRadiusAll(2);
        theme.SetStylebox("grabber", "VScrollBar", grabber);
        theme.SetStylebox("grabber_highlight", "VScrollBar", grabber);
        theme.SetStylebox("grabber_pressed", "VScrollBar", grabber);
        theme.SetStylebox("scroll", "VScrollBar", new StyleBoxFlat { BgColor = new Color(0, 0, 0, .25f), ContentMarginLeft = 2, ContentMarginRight = 2 });
        return theme;
    }

    /// Parts of the interface that keep to the middle and to the right edge of a wide window.
    private Control middle = null!, right = null!;

    private void BuildHud()
    {
        Theme = BuildTheme();
        city = new CityView { State = state, BehindTitle = !AutomatedRun };
        AddChild(city);
        city.FullRect();
        city.Selected = id => { selection = id; stalePages.Add("detail"); Open("detail"); };

        map = new MapScreen { State = state, Visible = false };
        AddChild(map);
        map.Closed = () => TravelMap(false);
        map.Travel = (outward, change) => passage.Travel(outward, change);
        city.Leaving = () => TravelMap(true);
        city.Clouds = value => { if (city.IsVisibleInTree()) passage.Gather(value); };
        passage = new Passage { Dim = Hush };
        AddChild(passage);
        AddChild(new Touch());
        passage.FullRect();
        map.WorldChanged = world => { leftPanel.Visible = !world; RefreshLayers(); };

        hud = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(hud);
        hud.FullRect();
        leftPanel = hud.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 330, 620);
        leftPanel.Add(Ui.Image("Bands/left.png")).At(0, 0, 330, 620);
        hud.Add(Ui.Image("Bands/top.png")).Across(0, 72);
        hud.Add(Ui.Image("Bands/bottom.png")).Across(842, 118);
        middle = hud.Frame(.5f);
        right = hud.Frame(1);
        right.Add(Ui.Image("Bands/strip.png")).At(1544, 300, 56, 300);
        BuildTopBand();
        BuildLeftPanel();
        BuildLayers();
        BuildMenu();
        BuildDrawer();
        BuildGoalAndToast();
        BuildNote();
        family = hud.Add(new FamilyScreen { State = state, Visible = false });
        hud.MoveChild(family, 0);
        BuildWorks();
        family.Closed = () => ShowFamily(false);
        family.Card = ShowPrompt;
        family.Decide = option =>
        {
            try { Sim.Politics.Prompts.Take(state, option); status.Text = ""; }
            catch (Exception e) { status.Text = Why(e.Message); }
            Refresh();
        };
    }

    /// The household takes the whole view below the top band; what lies under it waits, unseen.
    /// On the family screen the notice stays clear of the family's own matters.
    private Vector2 ToastHome => family.Visible ? new(56 - (Ui.W - 1600) / 2, 112) : new(1272, 870);

    private void ShowFamily(bool visible, int who = 0)
    {
        if (visible) { ShowBuild(false); ShowAbroad(false); ShowCouncil(false); }
        Cover(family, visible);
        if (visible) family.Open(who);
    }

    /// Puts a full page over the city, or takes it away again.
    private void Cover(Control page, bool visible)
    {
        if (page.Visible != visible)
        {
            if (visible)
            {
                ShowMap(false);
                Open(null);
                covered.AddRange(hud.GetChildren().Concat(right.GetChildren()).OfType<Control>().Where(c => c == leftPanel || c == middle || c != family && c != build && c != abroad && c != council && c != right && c != toast && c != drawer && c.Visible && c.Position.Y > 71));
                foreach (var c in covered) c.Visible = false;
                drawer.Visible = false;
                if (page == build || page == abroad || page == council) toast.Visible = false;
            }
            else
            {
                foreach (var c in covered) c.Visible = true;
                covered.Clear();
            }
            page.Visible = visible;
            toast.Position = ToastHome;
            city.Visible = !visible;
            RefreshMenu();
        }
    }

    private void BuildTopBand()
    {
        var emblem = hud.Add(new Button { Flat = true, FocusMode = FocusModeEnum.None, TooltipText = "Open the map of the sanjaks",
            MouseDefaultCursorShape = CursorShape.PointingHand }).At(10, 4, 70, 66);
        foreach (var s in new[] { "normal", "hover", "pressed", "focus" }) emblem.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
        emblem.Pressed += () => TravelMap(!map.Visible);
        hud.Add(new Ornament
        {
            Paint = o =>
            {
                var c = new Vector2(44, 36);
                var star = Ui.Star(c, 30, 30 * .82f, 8);
                o.DrawPolygon(star, star.Select(p => new Color("e3c280").Lerp(new Color("8c6b3d"), (p.Y - 6) / 60)).ToArray());
                o.DrawCircle(c, 23.75f, new Color("1a120c"));
                o.DrawCircle(c, 23, new Color("5a181b"));
                o.DrawCircle(c + new Vector2(0, -4), 16, new Color("732124", .7f));
                o.DrawArc(c, 20, 0, Mathf.Tau, 48, new Color("d9b878", .6f), .75f, true);
                o.DrawPolygon([new(86, 44), new(174, 44), new(174, 45), new(86, 45)], [Ui.Gold.A(.9f), Ui.Gold.A(0), Ui.Gold.A(0), Ui.Gold.A(.9f)]);
            }
        }).At(0, 0, 200, 72);
        hud.Add(Ui.Image("Icons/galleon.png")).At(31, 23, 26, 26);
        emblemName = hud.Add(Ui.Text("IZMIR", "AB", 26, new("ecd9a8"), 1, HorizontalAlignment.Left, 14)).At(86, 10, 220, 35);
        emblemYear = hud.Add(Ui.Text("", "AI", 13, Ui.Gold)).At(86, 47, 240, 18);

        var row = hud.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }).At(330, 18, 700, 30);
        row.AddThemeConstantOverride("separation", 0);
        var tips = new[]
        {
            "Treasury in akçe · weekly change", "Population · change since last week", $"Price of {Names.Of("Ekmek").ToLowerInvariant()} · weekly change",
            "Standing with the Porte", "Value of the akçe",
        };
        var icons = new[] { "coins", "people", "bread", "laurel", "scales" };
        for (var i = 0; i < icons.Length; i++)
        {
            if (i > 0) row.Add(new Ornament { CustomMinimumSize = new(44, 30), Paint = o => o.DrawDiamond(new(22, 15.5f), 5, new("8a7048")) });
            var item = row.Add(new HBoxContainer { TooltipText = tips[i], MouseFilter = MouseFilterEnum.Stop });
            item.AddThemeConstantOverride("separation", 6);
            item.Add(new TextureRect { Texture = Ui.Tex($"Icons/{icons[i]}.png"), CustomMinimumSize = new(24, 24),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var value = item.Add(Ui.Text("", "AB", 22, Ui.Cream));
            var delta = item.Add(Ui.Text("", "FR", 12, Ui.Green));
            delta.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            delta.CustomMinimumSize = new(0, 22);
            resources.Add((value, delta));
        }

        date = right.Add(Ui.Text("", "AB", 22, Ui.Cream, 1, HorizontalAlignment.Right)).At(1180, 18, 193, 30);
        date.MouseFilter = MouseFilterEnum.Stop;
        pauseButton = right.Add(new Ornament
        {
            MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = "Pause · Space",
            Paint = o =>
            {
                var color = state.Paused ? Ui.Cream : Ui.Dim.A(.6f);
                o.DrawRect(new Rect2(2, 2, 4, 12), color);
                o.DrawRect(new Rect2(9, 2, 4, 12), color);
            }
        }).At(1408, 24, 16, 16);
        pauseButton.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Sound.Play("click", -5); Touch.Spread(pauseButton); Act(new("pause", Value: state.Paused ? 0 : 1)); } };
        var values = new[] { 1, 2, 4 };
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            var item = right.Add(new TextItem { Text = $"{value}×", NormalFont = "FR", SelectedFont = "FS", NormalSize = 14, SelectedSize = 14,
                NormalColor = Ui.Dim, SelectedColor = Ui.Cream, NormalAlpha = .55f, RuleOnHover = false, TooltipText = $"Speed {value}" }).At(1434 + i * 26, 20, 26, 22);
            item.Pressed += () => { speed = value; Act(new("pause", Value: 0)); };
            speeds.Add(item);
        }
        right.Add(new Ornament
        {
            Paint = o =>
            {
                var index = Array.IndexOf(values, speed);
                if (!state.Paused && index >= 0) o.DrawLine(new(1439 + index * 26, 42.5f), new(1455 + index * 26, 42.5f), Ui.Gold, Ui.Hair);
                o.DrawLine(new(1528.5f, 18), new(1528.5f, 50), Ui.RuleColor.A(.5f), Ui.Hair);
            }
        }).FullRect();
        var gears = right.Add(new TextureButton { TextureNormal = Ui.Tex("Icons/gears.png"), IgnoreTextureSize = true,
            StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered, TooltipText = "Settings",
            MouseDefaultCursorShape = CursorShape.PointingHand }).At(1548, 20, 28, 28);
        gears.MouseEntered += () => gears.Modulate = new("fff3d8");
        gears.MouseExited += () => gears.Modulate = Colors.White;
        gears.Pressed += OpenSettings;
    }

    private void BuildLeftPanel()
    {
        estatesRow = leftPanel.Add(new Ornament { Paint = DrawEstates, MouseFilter = MouseFilterEnum.Pass }).At(0, 80, 330, 70);
        BuildEstatePortraits();
        leftPanel.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(160, 166), 108, 7, .7f, 12) }).At(0, 0, 330, 620);
        leftPanel.Add(Ui.Text("Ledger", "AB", 24, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(20, 174, 280, 33);
        ledger = leftPanel.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 216, 330, 330);
        fullLedger = leftPanel.Add(new TextItem { Text = "Open full ledger ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 15, SelectedSize = 15,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(32, 474, 160, 20);
        fullLedger.Pressed += () => Open("ledger");
    }

    /// One portrait per estate of the current city; rebuilt when another city is adopted.
    private void BuildEstatePortraits()
    {
        foreach (var old in leftPanel.GetChildren().OfType<Control>().Where(c => c.Name.ToString().StartsWith("Estate_"))) { leftPanel.RemoveChild(old); old.QueueFree(); }
        var ids = Lexicon.EstatesOf(state);
        for (var i = 0; i < ids.Length; i++)
        {
            var id = ids[i];
            var portrait = leftPanel.Add(new TextureRect { Texture = Ui.Tex($"Portraits/{Lexicon.Portrait(id)}.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Material = CircleMask, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand }).At(24 + i * 50, 90, 36, 36);
            portrait.Name = "Estate_" + id;
            portrait.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Motion.Pulse(portrait); Touch.Spread(portrait); Open("estates"); } };
        }
    }

    /// A named governor is a pasha; one the simulation numbers goes by the office.
    private string Titled(string name) => FamilyWords.Called(name) is var called && called != name ? FamilyWords.Cap(called) : state.CityId switch
    {
        "venice_1600" => "Ser " + name, "amsterdam_1600" => "Heer " + name, "london_1600" => "Sir " + name, "lisbon_1600" or "malacca_1600" => "Dom " + name, "seville_1600" or "manila_1600" or "mexico_1600" => "Don " + name, "paris_1600" => "Monsieur " + name, "beijing_1600" => "Prefect " + name, "osaka_1600" => "Lord " + name, "isfahan_1600" or "surat_1600" or "agra_1600" => name + " Khan", _ => name + " Pasha",
    };

    /// The governor as the player made them, above the affairs of state.
    private Control GovernorCard()
    {
        var governor = state.Governor;
        if (governor.Age > 0) UI.Governor.Age = governor.Age;
        var card = new Control { CustomMinimumSize = new(0, 132), MouseFilter = MouseFilterEnum.Ignore };
        card.Add(UI.People.Bust(UI.CharacterScreen.Worn(), 116, 62, 290)).At(4, 4, 116, 116);
        card.Add(new Ornament { Paint = o => { o.DrawRect(new(3, 3, 118, 118), Ui.Gold.A(.8f), false, 1.5f); o.DrawRect(new(0, 0, 124, 124), Ui.Gold.A(.25f), false, Ui.Hair); } }).At(0, 0, 124, 124);
        card.Add(Ui.Text(Titled(governor.Name == "" ? UI.Governor.Name : governor.Name), "AB", 24, Ui.GoldLight)).At(140, 6, 260, 33);
        card.Add(Ui.Text(governor.Background == "" ? $"Aged {UI.Governor.Age}" : $"{Lexicon.GovernorName(governor.Background)}, aged {UI.Governor.Age}", "AI", 15, Ui.Dim, .85f)).At(140, 40, 260, 20);
        card.Add(Ui.Text(string.Join(" · ", governor.Picks.Concat(governor.Gained).Take(3).Select(Lexicon.GovernorName)), "AB", 16, Ui.Cream)).At(140, 68, 260, 22);
        card.Add(Ui.Text($"Governor of {Lexicon.City(state.CityId).Name}", "AI", 15, Ui.Gold)).At(140, 96, 260, 20);
        return card;
    }

    private static ShaderMaterial? circleMask;
    private static ShaderMaterial CircleMask => circleMask ??= new ShaderMaterial
    {
        Shader = new Shader
        {
            Code = """
                shader_type canvas_item;
                void fragment() {
                    float d = distance(UV, vec2(0.5));
                    COLOR = texture(TEXTURE, UV);
                    COLOR.a *= 1.0 - smoothstep(0.47, 0.5, d);
                }
                """
        }
    };

    private void DrawEstates(Ornament o)
    {
        var ids = Lexicon.EstatesOf(state);
        for (var i = 0; i < ids.Length; i++)
        {
            if (!state.Estates.TryGetValue(ids[i], out var estate)) continue;
            var center = new Vector2(42 + i * 50, 28);
            var value = (float)Math.Clamp(estate.Satisfaction, 0, 100);
            var low = value < 35;
            o.DrawArc(center, 21, 0, Mathf.Tau, 48, new Color("3a2c20"), 2.5f, true);
            o.DrawArc(center, 21, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * value / 100, 48, low ? new Color("a83a33") : Ui.Gold, 2.5f, true);
            var text = $"{value:0}";
            var font = Ui.Font("FM");
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, 11).X;
            o.DrawString(font, new(center.X - width / 2, 62), text, HorizontalAlignment.Left, -1, 11, low ? Ui.Red : Ui.Dim);
        }
    }

    private void BuildLayers()
    {
        layerKey = right.Add(new Ornament { Paint = PaintKey }).At(1366, 322, 176, 200);
        for (var i = 0; i < Layers.Length; i++)
        {
            var layer = Layers[i];
            var y = 322 + i * 54;
            var icon = right.Add(new TextureRect { Texture = Ui.Tex($"Icons/{layer.Icon}.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Stop,
                MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = layer.Name }).At(1558, y, 26, 26);
            var bar = right.Add(Ui.Fill(Ui.Gold)).At(1552, y, 2, 26);
            icon.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                Sound.Play("click", -5);
                Motion.Pulse(icon);
                Touch.Spread(icon);
                if (layer.Overlay == "") TravelMap(!map.Visible);
                else
                {
                    ShowMap(false);
                    Touch.Dissolve(city, .35);
                    Sound.Play("slip", -4);
                    city.Overlay = city.Overlay == layer.Overlay ? "Şehir" : layer.Overlay;
                    city.QueueRedraw();
                }
                RefreshLayers();
            };
            layerButtons.Add((icon, bar));
        }
    }

    private void RefreshLayers()
    {
        var selected = -1;
        for (var i = 0; i < Layers.Length; i++)
        {
            var on = Layers[i].Overlay == "" ? map.Visible : !map.Visible && city.Overlay == Layers[i].Overlay;
            if (on) selected = i;
            layerButtons[i].Bar.Visible = on;
            layerButtons[i].Icon.Modulate = on ? Colors.White : new Color(1, 1, 1, .62f);
        }
        layerTitle = selected < 0 ? "" : selected == 0 && map.World ? "Realms" : Layers[selected].Name;
        layerWords = selected > 0 ? [.. city.Shades()] : [];
        layerKey.Position = new(1366, 322 + Math.Max(0, selected) * 54);
        layerKey.QueueRedraw();
    }

    // The open layer names itself beside its button and says what its colours mean.
    private void PaintKey(Ornament o)
    {
        if (layerTitle == "") return;
        const float wide = 176, head = 30, step = 21;
        var box = new Rect2(0, 0, wide, head + (layerWords.Length > 0 ? layerWords.Length * step + 8 : 0));
        o.DrawRect(box, new Color("1a120ceb"));
        o.DrawRect(box, new Color(Ui.Gold, .45f), false, Ui.Hair);
        o.DrawString(Ui.Font("AB"), new(14, 21), layerTitle, HorizontalAlignment.Left, wide - 28, 17, Ui.Cream);
        if (layerWords.Length > 0) o.DrawLine(new(14, head), new(wide - 14, head), new Color(Ui.Gold, .35f), Ui.Hair);
        for (var i = 0; i < layerWords.Length; i++)
        {
            var y = head + 14 + i * step;
            o.DrawCircle(new(20, y), 5.5f, layerWords[i].Tint, true, -1, true);
            o.DrawString(Ui.Font("FM"), new(34, y + 5), layerWords[i].Word, HorizontalAlignment.Left, wide - 44, 14, Ui.Dim);
        }
    }

    private Ornament menuRule = null!;

    /// The builders' page stands first in the row, and only in a game that has it.
    /// Few pages stand further apart, so that long names do not run together; twelve fill the bar at 70.
    private float MenuStep => state.Works.Enabled ? Math.Clamp(888f / Math.Max(1, Pages.Count(p => Shown(p.Key))), 74, 90) : 90;
    /// Pages that are not open yet leave no gap: the row stays together in the middle.
    private float MenuX(int index)
    {
        if (!state.Works.Enabled) return 443 + (index - 3) * MenuStep;
        var before = 0;
        var all = 0;
        for (var i = 0; i < Pages.Length; i++) if (Shown(Pages[i].Key)) { all++; if (i < index) before++; }
        return 816 + (before - all / 2f) * MenuStep;
    }

    private void BuildMenu()
    {
        menuRule = middle.Add(new Ornament
        {
            Paint = o =>
            {
                var index = Array.FindIndex(Pages, p => p.Key == openPage);
                if (index >= 0) o.DrawDiamondRule(new(MenuX(index) + MenuStep / 2, 942), 26, 7, .7f, 9);
            }
        });
        menuRule.FullRect();
        for (var i = 0; i < Pages.Length; i++)
        {
            var (key, title, iconName) = Pages[i];
            var x = MenuX(i);
            var icon = middle.Add(new TextureRect { Texture = Ui.Tex($"Icons/{iconName}.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore }).At(x + (MenuStep - 28) / 2, 878, 28, 28);
            var label = middle.Add(new TextItem { Text = title, NormalFont = "AR", SelectedFont = "AB", NormalSize = 16, SelectedSize = 17,
                NormalColor = Ui.Dim, SelectedColor = Ui.Cream, NormalAlpha = .7f, RuleOnHover = false }).At(x, 866, MenuStep, 72);
            label.Name = "Menu_" + key;
            label.ClipText = true;
            label.AddThemeConstantOverride("h_separation", 0);
            label.VerticalIconAlignment = VerticalAlignment.Top;
            label.Alignment = HorizontalAlignment.Center;
            label.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginTop = 34 });
            label.AddThemeStyleboxOverride("hover", new StyleBoxEmpty { ContentMarginTop = 34 });
            label.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty { ContentMarginTop = 34 });
            label.AddThemeStyleboxOverride("hover_pressed", new StyleBoxEmpty { ContentMarginTop = 34 });
            label.Pressed += () => Open(openPage == key ? null : key);
            label.MouseEntered += () => icon.Modulate = Colors.White;
            label.MouseExited += RefreshMenu;
            var badge = middle.Add(new Ornament
            {
                Paint = o =>
                {
                    o.DrawCircle(new(8, 8), 8.5f, new("e0b878"));
                    o.DrawCircle(new(8, 8), 7.5f, new("8e2a2c"));
                }
            }).At(x + MenuStep / 2 + 2, 868, 16, 16);
            var count = badge.Add(Ui.Text("", "FS", 10, new("fff3d8"), 1, HorizontalAlignment.Center, 0, false)).At(0, 1, 16, 12);
            menu[key] = (icon, label, badge, count);
        }
    }

    private void RefreshMenu()
    {
        menuRule.QueueRedraw();
        foreach (var (key, (icon, label, badge, count)) in menu)
        {
            var on = openPage == key;
            var x = MenuX(Array.FindIndex(Pages, p => p.Key == key));
            icon.Visible = label.Visible = (key is not ("build" or "abroad" or "council") || state.Works.Enabled) && Shown(key);
            label.Position = new(x - 5, label.Position.Y);
            label.Size = new(MenuStep + 10, 72);
            badge.Position = new(x + MenuStep / 2 + 2, badge.Position.Y);
            label.Selected = on;
            icon.Position = new(icon.Position.X, on ? 872 : 878);
            icon.Size = on ? new(34, 34) : new(28, 28);
            icon.Position = new(x + (MenuStep - icon.Size.X) / 2, icon.Position.Y);
            icon.Modulate = on || label.IsHovered() ? Colors.White : new Color(1, 1, 1, .7f);
            var n = key switch
            {
                "estates" => state.Estates.Values.Count(e => e.Satisfaction < 35),
                "budget" => state.MissedRemittances,
                "affairs" => WaitingAffairs(),
                "build" => state.Works.Enabled && !state.Works.Active.Any() ? state.Works.Shortages(state).Count(x => x.Met < Sim.Economy.CityWorks.SevereLine) : 0,
                "council" => state.Works.Demand is null ? 0 : 1,
                "family" => PendingPrompts().Count(p => p.Key.StartsWith("family:") && !p.Key.Contains(":bride:") && !p.Key.Contains(":education:")),
                _ => 0,
            };
            // In the first year the page of the current task calls for the hand.
            var hint = n == 0 && state.Works.CurrentTask is { } task && state.Week < state.Works.Began + 53 && task.Page == key && task.Id is not ("finish" or "remit");
            badge.Visible = label.Visible && (n > 0 || hint) && !family.Visible && !build.Visible && !abroad.Visible && !council.Visible;
            count.Text = hint ? "!" : n.ToString();
        }
    }

    private void BuildDrawer()
    {
        drawer = hud.Add(new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore }).At(338, 84, 560, 756);
        drawer.Add(Ui.Panel()).At(0, 0, 560, 756);
        drawerTitle = drawer.Add(Ui.Text("", "AB", 26, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(0, 30, 560, 36);
        drawer.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(280, 74), 90, 7) }).At(0, 0, 560, 100);
        var close = drawer.Add(new TextItem { Text = "×", NormalSize = 24, SelectedSize = 24, NormalColor = Ui.Gold, NormalAlpha = .8f,
            SelectedFont = "AR", RuleOnHover = false, TooltipText = "Close · Esc" }).At(500, 26, 30, 34);
        close.Pressed += () => Open(null);
        estatePage = new VBoxContainer();
        tradePage = new VBoxContainer();
        politicsPage = new VBoxContainer();
        ledgerPage = new VBoxContainer();
        affairsPage = new VBoxContainer();
        foreach (var (key, box) in new[] { ("market", market), ("budget", budget), ("decisions", decisions), ("detail", detail),
                     ("estates", estatePage), ("trade", tradePage), ("politics", politicsPage), ("affairs", affairsPage), ("ledger", ledgerPage) })
        {
            var scroll = drawer.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false }).At(44, 96, 488, 620);
            box.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            box.AddThemeConstantOverride("separation", 8);
            var inset = scroll.Add(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            inset.AddThemeConstantOverride("margin_right", 12); // keeps figures clear of the scroll bar
            inset.AddChild(box);
            pageScrolls[key] = scroll;
        }
    }

    private void Open(string? key)
    {
        if (key == "family") { ShowFamily(true); return; }
        if (key == "build") { ShowBuild(true); return; }
        if (key == "abroad") { ShowAbroad(true); return; }
        if (key == "council") { ShowCouncil(true); return; }
        if (key != null) { ShowFamily(false); ShowBuild(false); ShowAbroad(false); }
        openPage = key;
        if (key != null) BuildPage(key);
        var opened = key != null && shownPage == null;
        if (key != shownPage) Sound.Play(key switch { null => "page_2", "budget" or "trade" => "coins_1", "decisions" => "quill", _ => "page_1" }, -8);
        if (key == null) UI.Motion.Hide(drawer);
        else if (opened) UI.Motion.Show(drawer, new(338, 84), new(-46, 0));
        else if (key != shownPage) UI.Motion.Show(pageScrolls[key], new(44, 96), new(0, 14));
        shownPage = key;
        foreach (var (page, scroll) in pageScrolls) { if (key != null) scroll.Visible = page == key; }
        if (key != null)
        {
            ShowMap(false);
            drawerTitle.Text = key == "ledger" ? "Ledger" : Pages.First(p => p.Key == key).Title;
            ((ScrollContainer)pageScrolls[key]).ScrollVertical = 0;
        }
        RefreshMenu();
    }

    /// The same change as ShowMap, seen as a journey between the city and the map.
    private void TravelMap(bool visible)
    {
        if (map.Visible != visible) passage.Travel(visible, () => { ShowMap(visible); if (!visible) city.Arrive(); }, visible ? null : new Vector2(Ui.W, Ui.H) / 2);
    }

    /// The lower bands step back while the view travels.
    private void Hush(float value)
    {
        foreach (var part in hud.GetChildren().Concat(middle.GetChildren()).Concat(right.GetChildren()).OfType<Control>())
            if (part.Position.Y >= 840) part.Modulate = part.Modulate.A(value);
        foreach (var item in menu.Values) item.Icon.Modulate = item.Icon.Modulate.A(value * .7f);
        if (value >= 1) RefreshMenu();
    }

    private void ShowMap(bool visible)
    {
        if (map.Visible == visible) return;
        if (visible) { ShowFamily(false); ShowBuild(false); ShowAbroad(false); }
        map.Visible = visible;
        if (visible) { map.ShowWorld(false); drawer.Visible = false; openPage = shownPage = null; RefreshMenu(); }
        leftPanel.Visible = !(visible && map.World);
        city.Visible = !visible;
        RefreshLayers();
    }

    private void BuildGoalAndToast()
    {
        goalHead = hud.Add(Ui.Text("GOAL", "FR", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(28, 874, 200, 13);
        goalText = hud.Add(Ui.Text("", "AI", 17, Ui.Dim, 1, HorizontalAlignment.Left, 0, false));
        goalText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        goalText.At(28, 890, 324, 50);
        goalText.MouseFilter = MouseFilterEnum.Stop;
        goalText.MouseDefaultCursorShape = CursorShape.PointingHand;
        goalText.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { if (FirstTask is { } task) OpenTask(task); else Open(state.ActiveGoals.Count == 0 ? "decisions" : "politics"); } };
        toast = right.Add(new Control { MouseFilter = MouseFilterEnum.Stop, Visible = false, TooltipText = "Click to dismiss" }).At(1272, 870, 316, 70);
        toast.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) { Sound.Play("slip", -4); Motion.Hide(toast); } };
        toastPortrait = toast.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Material = CircleMask,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore }).At(6, 8, 46, 46);
        toast.Add(new Ornament { Paint = o => o.DrawArc(new(29, 31), 24, 0, Mathf.Tau, 48, new("a83a33"), 2, true) }).At(0, 0, 60, 60);
        toastTitle = toast.Add(Ui.Text("", "AB", 18, Ui.Cream)).At(66, 6, 250, 24);
        status = toast.Add(Ui.Text("", "AI", 14, Ui.Dim, .75f)).At(66, 29, 250, 48);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        status.MaxLinesVisible = 2;
    }

    private void UpdateToast(double delta)
    {
        if (status.Text != shownToast)
        {
            shownToast = status.Text;
            toastTime = 0;
            // The builders' page says by itself what an order did, and leaves no room for a notice.
            var notices = UI.Preferences.On("notifications") && !build.Visible && !abroad.Visible && !council.Visible;
            if (shownToast != "" && notices) Motion.Show(toast, ToastHome, new(family.Visible ? -30 : 30, 0)); else toast.Visible = false;
            var estate = Lexicon.EstatesOf(state).FirstOrDefault(id =>
                shownToast.Contains(Lexicon.Estate(id, state.Defs).Split(' ')[0], StringComparison.OrdinalIgnoreCase));
            toastPortrait.Texture = Ui.Tex($"Portraits/{Lexicon.Portrait(estate ?? (state.CityId.StartsWith("izmir") ? "" : Lexicon.EstatesOf(state).FirstOrDefault() ?? ""))}.png");
            toastTitle.Text = estate != null ? Lexicon.Estate(estate, state.Defs) : state.GameOver ? "The term has ended" : "City notice";
        }
        UpdateNote(delta);
        if (!toast.Visible) return;
        toastTime += delta;
        if (toastTime > 9 && toastTime - delta <= 9) Motion.Hide(toast);
    }

    /// The date moves day by day between the weekly steps of the simulation.
    private void ShowDate()
    {
        var text = Ui.Date(state.WeekOfYear, state.Year, weekClock.Progress);
        if (date.Text != text) date.Text = text;
    }

    private void RefreshHud()
    {
        emblemYear.Text = $"{Lexicon.City(state.CityId).Region} · {state.Year}";
        emblemName.Text = Lexicon.City(state.CityId).Name.ToUpperInvariant();
        if (lastPopulation >= 0 && state.Population != lastPopulation) populationDelta = state.Population - lastPopulation;
        lastPopulation = state.Population;
        var bread = state.Market.TryGetValue("bread", out var b) ? b.Price : 0;
        if (!double.IsNaN(lastBread) && Math.Abs(bread - lastBread) > 1e-9) breadDelta = bread - lastBread;
        lastBread = bread;
        SetResource(0, $"{state.Treasury:N0}", state.TreasuryDelta, $"{state.TreasuryDelta:+#,0;−#,0;0}");
        resources[0].Value.GetParent<Control>().TooltipText = ChestTip();
        SetResource(1, $"{state.Population:N0}", populationDelta, $"{populationDelta:+#,0;−#,0;0}");
        SetResource(2, $"{bread:0.0}", -breadDelta, $"{breadDelta:+0.0;−0.0;0}");
        var name = Math.Round(state.Reputation);
        if (!double.IsNaN(lastName) && name != lastName) nameDelta = name - lastName;
        lastName = name;
        SetResource(3, $"{name:0}", nameDelta, $"{nameDelta:+0;−0;0}");
        if (state.Works.Enabled) resources[3].Value.GetParent<Control>().TooltipText = NameTip();
        SetResource(4, $"{state.CurrencyValue * 100:0}%", 0, "");
        ShowDate();
        date.TooltipText = $"Week {state.WeekOfYear + 1} of {state.Year} · {state.Season switch { "winter" => "Winter", "spring" => "Spring", "summer" => "Summer", _ => "Autumn" }}";
        for (var i = 0; i < speeds.Count; i++) speeds[i].Selected = !state.Paused && speed == new[] { 1, 2, 4 }[i];
        hud.QueueRedrawAll();
        estatesRow.QueueRedraw();
        foreach (var id in Lexicon.EstatesOf(state))
            if (state.Estates.TryGetValue(id, out var e) && leftPanel.GetNodeOrNull<Control>("Estate_" + id) is { } portrait)
                portrait.TooltipText = $"{Lexicon.Estate(id, state.Defs)}\nSatisfaction {e.Satisfaction:0} · Power {e.Power:N0}";
        var goal = state.ActiveGoals.Where(g => !state.CompletedGoals.Contains(g)).OrderBy(g => g).FirstOrDefault();
        // In the first year the corner says how the task at hand is done; the goals of the term come after it.
        goalHead.Text = FirstTask is null ? "GOAL" : "HOW";
        goalText.Text = FirstTask is { } step ? state.Works.Say(step.How) : goal == null ? state.CompletedGoals.Count > 0 && state.CompletedGoals.Count == state.Defs.Goals.Count ? "Every goal of this term is met" : "Choose up to three goals in Decrees" : Lexicon.Goals.TryGetValue(goal, out var text) ? text.Text : state.Defs.Goals[goal].Name;
        CheckNotes();
        RefreshLedger(goal);
        RefreshMenu();
        RefreshLayers();
    }

    private void SetResource(int index, string value, double direction, string delta)
    {
        var (label, change) = resources[index];
        label.Text = value;
        change.Text = delta == "0" ? "" : delta;
        change.AddThemeColorOverride("font_color", direction >= 0 ? Ui.Green : Ui.Red);
    }

    private void RefreshLedger(string? goal)
    {
        foreach (var child in ledger.GetChildren()) child.QueueFree();
        var entries = new List<(string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)>();
        if (state.PendingEvent is { } pending)
        {
            var title = Lexicon.Events.TryGetValue(pending, out var ev) ? ev.Title : state.Defs.Events[pending].Title;
            entries.Add((title, "Awaiting your decision", "NOW", true, -1, ShowCrisis));
        }
        // The task of the first year keeps the first place, unless something cannot wait.
        var works = WorkEntries().ToList();
        if (PromptEntry() is { } decisions) entries.Insert(entries.Count, decisions);
        if (FirstTask is not null && works.Count > 0) { entries.Insert(entries.Count > 0 && !entries[^1].Urgent ? entries.Count - 1 : entries.Count, works[0]); works.RemoveAt(0); }
        entries.AddRange(works);
        if (ChestEntry() is { } chest) entries.Insert(FirstTask is null ? 0 : Math.Min(1, entries.Count), chest);
        else if (!state.Works.Enabled && state.TreasuryDelta < 0)
        {
            var weeks = state.Treasury / Math.Max(1, -state.TreasuryDelta);
            entries.Add(("Treasury shrinking", $"{-state.TreasuryDelta:N0} akçe lost each week", weeks > 260 ? "STABLE FOR YEARS" : $"{weeks} WEEKS LEFT",
                weeks < 26, -1, () => Open("budget")));
        }
        if (NameEntry() is { } danger) entries.Insert(0, danger);
        if (state.MissedRemittances > 0)
            entries.Add(("Remittance overdue", "The Porte awaits the city's payment", $"{state.MissedRemittances} UNPAID", true, -1, () => Open("budget")));
        var restless = state.Estates.Where(e => e.Value.Satisfaction < 40).OrderBy(e => e.Value.Satisfaction).FirstOrDefault();
        if (restless.Value != null)
            entries.Add(($"{Lexicon.Estate(restless.Key, state.Defs)} are restless", $"Satisfaction has fallen to {restless.Value.Satisfaction:0}",
                "ACT SOON", restless.Value.Satisfaction < 25, -1, () => Open("estates")));
        if (goal != null)
        {
            var (name, text) = Lexicon.Goals.TryGetValue(goal, out var g) ? g : (state.Defs.Goals[goal].Name, state.Defs.Goals[goal].Description);
            var def = state.Defs.Goals[goal];
            var current = def.Type switch { "population" => state.Population, "trade" => state.TotalTradeVolume, _ => -1 };
            var meta = current >= 0 ? $"{current:N0} / {def.Target:N0}" : "IN PROGRESS";
            entries.Add((name, text, meta, false, current >= 0 && def.Target > 0 ? Math.Clamp(current / def.Target, 0, 1) : -1, () => Open("detail")));
        }
        if (entries.Count == 0) entries.Add(("The city is calm", "No urgent matters this week", "", false, -1, () => Open("ledger")));
        // Each row is as high as its own words, so that no sentence is cut and the gaps stay even.
        var y = 0f;
        for (var i = 0; i < Math.Min(3, entries.Count); i++)
        {
            var (title, text, meta, urgent, progress, click) = entries[i];
            var first = i == 0;
            var size = first ? 20 : 19;
            float high = Tall(title, first ? "AB" : "AR", size, LedgerWidth, 2), low = Tall(text, "AI", 15, LedgerWidth, 3);
            var tall = 6 + high + 2 + low + (meta == "" ? 0 : 5 + 14) + 6;
            if (i > 0 && y + tall > LedgerFloor) break;
            var row = ledger.Add(new GlowRow { Strength = .1f }).At(20, y, 290, tall);
            row.Pressed += click;
            if (first) ledger.Add(Ui.Fill(Ui.Gold)).At(20, y + 4, 2, tall - 8);
            Told(Ui.Text(title, first ? "AB" : "AR", size, first ? Ui.Cream : Ui.Dim, first ? 1 : .85f), 2, y + 6, high);
            Told(Ui.Text(text, "AI", 15, Ui.Dim, .8f), 3, y + 8 + high, low);
            var foot = y + 13 + high + low;
            ledger.Add(Ui.Text(meta, "FR", 11, urgent ? new Color("d9786a") : Ui.Gold, 1, HorizontalAlignment.Left, 6)).At(32, foot, 160, 14);
            if (progress >= 0)
            {
                ledger.Add(Ui.Fill(new("3a2c20"))).At(160, foot + 6, 128, 3);
                ledger.Add(Ui.Fill(Ui.Gold)).At(160, foot + 6, (float)(128 * progress), 3);
            }
            y += tall + 10;
        }
        fullLedger.Position = new(32, ledger.Position.Y + Math.Max(y + 4, 170));
    }

    private const float LedgerWidth = 272, LedgerFloor = 316;

    private static float Tall(string text, string font, int size, float width, int lines) =>
        Ui.Font(font).GetMultilineStringSize(text, HorizontalAlignment.Left, width, size, lines).Y;

    /// A line of the ledger panel that wraps; its width is set again once it stands in the tree.
    private void Told(Label label, int lines, float y, float tall)
    {
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.MaxLinesVisible = lines;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        ledger.Add(label.At(32, y, LedgerWidth, tall)).At(32, y, LedgerWidth, tall);
    }

    private static void Line(VBoxContainer box, string text, int size = 14, string font = "FR", Color? color = null)
    {
        var label = box.Add(Ui.Text(text, font, size, color ?? Ui.Dim, 1, HorizontalAlignment.Left, 0, false));
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    private void RefreshEstates()
    {
        Clear(estatePage);
        foreach (var id in Lexicon.EstatesOf(state))
            estatePage.Add(new UI.EstateRow(Lexicon.Estate(id, state.Defs), $"Portraits/{Lexicon.Portrait(id)}.png", state.Estates[id].Satisfaction,
                state.Estates[id].Power, state.Estates.Values.Max(e => e.Power), CircleMask));
    }

    private void RefreshTrade()
    {
        Clear(tradePage);
        Line(tradePage, "Foreign markets", 18, "AB", Ui.GoldLight);
        var volumes = state.Routes.Select(r => r.SettledVolumes.Values.Sum(Math.Abs)).ToArray();
        foreach (var (r, volume) in state.Routes.Zip(volumes))
            tradePage.Add(new UI.RouteRow(En(r.Name), Sim.Trade.TradeSystem.IsOpen(state, r), volume, volumes.Max(), r.DelayWeeks));
        Line(tradePage, $"Cargoes at sea: {state.Cargoes.Count}");
        Line(tradePage, $"Total trade volume: {state.TotalTradeVolume:N0}");
    }

    private void RefreshPolitics()
    {
        Clear(politicsPage);
        politicsPage.Add(GovernorCard());
        Line(politicsPage, "Standing", 18, "AB", Ui.GoldLight);
        if (!state.Works.Enabled) Line(politicsPage, $"Standing with the Porte: {state.Reputation:0}");
        else
        {
            RefreshNames();
            Line(politicsPage, "Money and the capital", 18, "AB", Ui.GoldLight);
        }
        Line(politicsPage, $"Value of the akçe: {state.CurrencyValue * 100:0}%");
        Line(politicsPage, $"Annual remittance: {state.Policies.AnnualRemittance:N0} akçe · unpaid {state.MissedRemittances}");
        Line(politicsPage, $"Total debt: {state.TotalDebt:N0} akçe");
        politicsPage.Add(new HSeparator());
        Line(politicsPage, "Goals of the term", 18, "AB", Ui.GoldLight);
        if (state.ActiveGoals.Count + state.CompletedGoals.Count == 0) Line(politicsPage, "No goal has been chosen yet. Up to three can be chosen in Decrees.", 14);
        foreach (var id in state.ActiveGoals.Concat(state.CompletedGoals).Distinct().OrderBy(g => g))
        {
            var (name, text) = Lexicon.Goals.TryGetValue(id, out var g) ? g : (state.Defs.Goals[id].Name, state.Defs.Goals[id].Description);
            var done = state.CompletedGoals.Contains(id);
            Line(politicsPage, (done ? "✓ " : "") + name, 16, "AB", done ? Ui.Green : Ui.Cream);
            Line(politicsPage, text, 13);
        }
    }

    private void RefreshNotices()
    {
        Clear(ledgerPage);
        Line(ledgerPage, "City notices, newest first", 13, "AI");
        foreach (var note in Enumerable.Reverse(state.Notifications).Take(60))
        {
            Line(ledgerPage, note, 14, "FR", Ui.Cream);
            ledgerPage.Add(new HSeparator());
        }
    }
}

internal static class HudExtensions
{
    public static void QueueRedrawAll(this Control root)
    {
        foreach (var child in root.GetChildren())
            if (child is Ornament o) o.QueueRedraw();
    }
}
