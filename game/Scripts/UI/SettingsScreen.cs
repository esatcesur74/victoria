using Godot;

namespace Victoria.UI;

/// Player preferences, kept in user://settings.cfg and applied to the window and renderer.
public static class Preferences
{
    public enum Kind { Cycle, Segment, Slider, Info }

    public record Option(string Key, string Label, Kind Kind, string[] Choices, string Default, string Help,
        int Min = 0, int Max = 100, int Step = 5, string Unit = "");

    public static readonly (string Name, Option[] Rows)[] Categories =
    [
        ("Gameplay", [
            new("autosave", "Autosave", Kind.Segment, ["Off", "Yearly"], "Yearly", "Writes the city ledger to disk at the start of every year."),
            new("start_paused", "Start paused", Kind.Segment, ["On", "Off"], "On", "Time stands still until you press a speed button."),
            new("notifications", "City notices", Kind.Segment, ["On", "Off"], "On", "Short notices in the lower right corner when something happens in the city."),
        ]),
        ("Graphics", [
            new("display_mode", "Display mode", Kind.Cycle, ["Windowed", "Borderless window", "Fullscreen"], "Windowed", "Borderless window covers the screen without changing its resolution."),
            new("resolution", "Resolution", Kind.Cycle, ["1280 × 768", "1440 × 864", "1600 × 960", "1920 × 1080", "2560 × 1440"], "1440 × 864", "Window size when the game runs in a window."),
            new("ui_scale", "Interface scale", Kind.Slider, [], "100", "Makes every panel and text larger or smaller.", 75, 150, 5, "%"),
            new("texture_quality", "Texture quality", Kind.Segment, ["Low", "Medium", "High", "Ultra"], "High", "Sharper buildings, ships and terrain. Ultra needs at least 6 GB of video memory."),
            new("shadows", "Shadows", Kind.Segment, ["Off", "Low", "High"], "High", "Sun shadows of buildings, trees and ships."),
            new("antialiasing", "Anti-aliasing", Kind.Cycle, ["Off", "MSAA 2×", "MSAA 4×", "MSAA 8×"], "MSAA 4×", "Smooths the edges of buildings and masts."),
            new("vsync", "Vertical sync", Kind.Segment, ["On", "Off"], "On", "Waits for the screen before drawing a frame to avoid tearing."),
            new("frame_limit", "Frame limit", Kind.Slider, [], "60", "Upper limit for frames per second.", 30, 240, 10, " fps"),
            new("day_night", "Day–night cycle", Kind.Segment, ["On", "Off"], "On", "Lamps are lit and the harbour darkens in the evening."),
        ]),
        ("Audio", [
            new("master_volume", "Master volume", Kind.Slider, [], "80", "Overall volume of the game.", 0, 100, 5, "%"),
            new("music_volume", "Music", Kind.Slider, [], "70", "Volume of the music.", 0, 100, 5, "%"),
            new("effects_volume", "Effects", Kind.Slider, [], "80", "Volume of the city and the sea.", 0, 100, 5, "%"),
        ]),
        ("Controls", [
            new("key_pause", "Pause", Kind.Info, ["Space"], "Space", "Stops or resumes time."),
            new("key_save", "Save the city", Kind.Info, ["F5"], "F5", "Writes the city ledger."),
            new("key_load", "Load the city", Kind.Info, ["F9"], "F9", "Reads the last saved ledger."),
            new("key_atlas", "World atlas", Kind.Info, ["M"], "M", "Opens the atlas of the known world."),
            new("key_regions", "Other harbours", Kind.Info, ["F2 – F6"], "F2 – F6", "Visits Venice, Amsterdam, Isfahan and Surat."),
            new("key_back", "Close a screen", Kind.Info, ["Esc"], "Esc", "Closes the map, a panel or this screen."),
        ]),
        ("Interface", [
            new("ui_scale", "Interface scale", Kind.Slider, [], "100", "Makes every panel and text larger or smaller.", 75, 150, 5, "%"),
            new("notifications", "City notices", Kind.Segment, ["On", "Off"], "On", "Short notices in the lower right corner when something happens in the city."),
        ]),
        ("Language", [
            new("language", "Language", Kind.Cycle, ["English"], "English", "More languages will follow."),
        ]),
    ];

    private const string Path = "user://settings.cfg";
    private static ConfigFile? file;
    private static ConfigFile File
    {
        get
        {
            if (file != null) return file;
            file = new ConfigFile();
            file.Load(Path);
            return file;
        }
    }

    public static Option Find(string key) => Categories.SelectMany(c => c.Rows).First(r => r.Key == key);
    public static string Get(string key) => (string)File.GetValue("settings", key, Find(key).Default);
    public static void Set(string key, string value) => File.SetValue("settings", key, value);
    public static bool On(string key) => Get(key) is "On" or "Yearly";
    public static void Save() => File.Save(Path);

    public static void Apply(Window window)
    {
        if (DisplayServer.GetName() == "headless") return;
        var mode = Get("display_mode");
        window.Mode = mode switch
        {
            "Borderless window" => Window.ModeEnum.Fullscreen,
            "Fullscreen" => Window.ModeEnum.ExclusiveFullscreen,
            _ => Window.ModeEnum.Windowed,
        };
        if (mode == "Windowed")
        {
            var parts = Get("resolution").Split('×', StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && int.TryParse(parts[0], out var w) && int.TryParse(parts[1], out var h))
                window.Size = new(w, h);
        }
        window.ContentScaleFactor = int.Parse(Get("ui_scale")) / 100f;
        window.Msaa3D = Get("antialiasing") switch
        {
            "Off" => Viewport.Msaa.Disabled, "MSAA 2×" => Viewport.Msaa.Msaa2X,
            "MSAA 8×" => Viewport.Msaa.Msaa8X, _ => Viewport.Msaa.Msaa4X,
        };
        DisplayServer.WindowSetVsyncMode(Get("vsync") == "On" ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = int.Parse(Get("frame_limit"));
        var shadows = Get("shadows");
        RenderingServer.DirectionalShadowAtlasSetSize(shadows == "Low" ? 1024 : 4096, true);
        foreach (var node in window.FindChildren("*", nameof(DirectionalLight3D), true, false))
            ((DirectionalLight3D)node).ShadowEnabled = shadows != "Off";
        Sound.SetVolumes(int.Parse(Get("master_volume")) / 100f, int.Parse(Get("music_volume")) / 100f, int.Parse(Get("effects_volume")) / 100f);
    }
}

/// Settings screen: categories on the dark band, rows of box-less options on the torn panel.
public partial class SettingsScreen : Control
{
    public Action? Back;
    private int category = 1;
    private Control rows = null!;
    private readonly List<TextItem> tabs = [];
    private Label caption = null!, help = null!;
    private Label heading = null!;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/title.jpg", true)).FullRect();
        this.Add(Ui.Vignette()).FullRect();
        this.Add(Ui.Image("Bands/title_left.png")).At(0, 0, 520, 960);
        this.Add(Ui.Text("IZMIR", "AB", 52, Ui.GoldLight, 1, HorizontalAlignment.Center, 8)).At(60, 70, 340, 71);
        this.Add(Ui.Text("1600", "AR", 20, Ui.Gold, 1, HorizontalAlignment.Center, 30)).At(60, 148, 340, 27);
        this.Add(Ui.Text("Settings", "AB", 34, Ui.Cream, 1, HorizontalAlignment.Center)).At(60, 250, 340, 46);
        this.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawDiamondRule(new(230, 138), 96, 8, .7f, 10);
                o.DrawLine(new(150, 300.5f), new(300, 300.5f), Ui.RuleColor.A(.5f), 1);
            }
        }).At(0, 0, 520, 960);
        for (var i = 0; i < Preferences.Categories.Length; i++)
        {
            var index = i;
            var tab = this.Add(new TextItem
            {
                Text = Preferences.Categories[i].Name, NormalSize = 24, SelectedSize = 28, NormalColor = Ui.Dim,
                SelectedColor = Ui.Cream, NormalAlpha = .7f, RuleSide = 56, RuleOffset = 4,
            }).At(60, 330 + i * 50, 340, 38);
            tab.Pressed += () => Show(index);
            tabs.Add(tab);
        }
        var back = this.Add(new TextItem { Text = "‹  Back", NormalFont = "AI", SelectedFont = "AI", NormalSize = 20, SelectedSize = 20,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleSide = 30 }).At(60, 880, 340, 27);
        back.Pressed += Close;

        var page = this.Frame(.5f);
        page.Add(Ui.Panel()).At(560, 96, 960, 770);
        heading = page.Add(Ui.Text("", "AB", 32, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(560, 136, 960, 44);
        page.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawDiamondRule(new(1040, 184), 166, 8, .7f, 10);
                o.DrawLine(new(630, 722.5f), new(1450, 722.5f), Ui.RuleColor.A(.4f), 1);
            }
        }).At(0, 0, 1600, 960);
        rows = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 0, 1600, 960);
        caption = page.Add(Ui.Text("", "FM", 11, Ui.Gold, 1, HorizontalAlignment.Left, 14)).At(630, 738, 520, 13);
        help = page.Add(Ui.Text("", "AI", 16, Ui.Dim, .8f)).At(630, 756, 540, 44);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var reset = page.Add(new TextItem { Text = "Reset to defaults", NormalFont = "AI", SelectedFont = "AI", NormalSize = 17, SelectedSize = 17,
            NormalColor = Ui.Dim, SelectedColor = Ui.Cream, NormalAlpha = .75f, RuleOnHover = false }).At(1190, 754, 120, 23);
        reset.Pressed += () =>
        {
            foreach (var row in Preferences.Categories[category].Rows) Preferences.Set(row.Key, row.Default);
            Show(category);
        };
        var apply = page.Add(new TextItem { Text = "Apply", NormalFont = "AB", SelectedFont = "AB", NormalSize = 22, SelectedSize = 22,
            NormalColor = Ui.Cream, SelectedColor = new("fff3d8"), NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1360, 750, 90, 30);
        apply.Pressed += () => { Preferences.Save(); Preferences.Apply(GetWindow()); };
        page.Add(new Ornament { Paint = o => o.DrawLine(new(1396, 780.5f), new(1450, 780.5f), Ui.Gold, 1) }).At(0, 0, 1600, 960);
        Show(category);
    }

    private void Close()
    {
        Preferences.Save();
        Back?.Invoke();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { Close(); GetViewport().SetInputAsHandled(); }
    }

    private void Show(int index)
    {
        category = index;
        for (var i = 0; i < tabs.Count; i++) tabs[i].Selected = i == index;
        heading.Text = Preferences.Categories[index].Name;
        foreach (var child in rows.GetChildren()) child.QueueFree();
        var list = Preferences.Categories[index].Rows;
        for (var i = 0; i < list.Length; i++) BuildRow(list[i], 202 + i * 56, i < list.Length - 1);
        Describe(list[0]);
    }

    private void Describe(Preferences.Option option)
    {
        caption.Text = option.Label.ToUpperInvariant();
        help.Text = option.Help;
    }

    private void BuildRow(Preferences.Option option, float top, bool divider)
    {
        var row = rows.Add(new GlowRow()).At(610, top + 4, 860, 50);
        var label = rows.Add(Ui.Text(option.Label, "AR", 20, Ui.Dim, .9f)).At(630, top + 12, 420, 27);
        row.HoverChanged = lit =>
        {
            Ui.Style(label, lit ? "AB" : "AR", 20, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
            if (lit) Describe(option);
        };
        if (divider) rows.Add(new Ornament { Paint = o => o.DrawLine(new(0, .5f), new(820, .5f), Ui.RuleColor.A(.15f), 1) }).At(630, top + 56, 820, 2);
        var value = Preferences.Get(option.Key);
        switch (option.Kind)
        {
            case Preferences.Kind.Info:
                rows.Add(Ui.Text(value, "FS", 16, Ui.Cream, 1, HorizontalAlignment.Right)).At(1100, top + 13, 350, 19);
                row.MouseDefaultCursorShape = CursorShapeArrow;
                break;
            case Preferences.Kind.Cycle:
                var cycleIndex = Array.IndexOf(option.Choices, value);
                void Step(int by)
                {
                    var next = option.Choices[(Math.Max(0, cycleIndex) + by + option.Choices.Length) % option.Choices.Length];
                    Preferences.Set(option.Key, next);
                    Show(category);
                }
                rows.Add(Ui.Text(value, "FR", 16, Ui.Cream, 1, HorizontalAlignment.Center)).At(1100, top + 13, 330, 19);
                var left = rows.Add(new TextItem { Text = "‹", NormalSize = 24, SelectedSize = 24, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(1072, top + 6, 24, 36);
                var right = rows.Add(new TextItem { Text = "›", NormalSize = 24, SelectedSize = 24, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedFont = "AR", RuleOnHover = false }).At(1430, top + 6, 24, 36);
                left.Pressed += () => Step(-1);
                right.Pressed += () => Step(1);
                row.Pressed += () => Step(1);
                break;
            case Preferences.Kind.Segment:
                var width = 370f / option.Choices.Length;
                for (var i = 0; i < option.Choices.Length; i++)
                {
                    var choice = option.Choices[i];
                    var chosen = choice == value;
                    var item = rows.Add(new TextItem
                    {
                        Text = choice, NormalFont = "FR", SelectedFont = "FS", NormalSize = 16, SelectedSize = 16,
                        NormalColor = Ui.Dim, SelectedColor = Ui.Cream, NormalAlpha = .55f, Selected = chosen, RuleOnHover = false,
                    }).At(1080 + i * width, top + 8, width, 30);
                    item.MouseEntered += () => row.HoverChanged?.Invoke(true);
                    item.Pressed += () => { Preferences.Set(option.Key, choice); Show(category); };
                    if (chosen)
                        rows.Add(Ui.Fill(Ui.Gold)).At(1080 + i * width + width / 2 - 16, top + 38, 32, 2);
                }
                break;
            case Preferences.Kind.Slider:
                var slider = rows.Add(new GoldSlider { Min = option.Min, Max = option.Max, Step = option.Step, Value = int.Parse(value) }).At(1074, top + 10, 312, 30);
                var text = rows.Add(Ui.Text(value + option.Unit, "FR", 15, Ui.Cream, 1, HorizontalAlignment.Right)).At(1380, top + 14, 70, 18);
                slider.Changed = v => { Preferences.Set(option.Key, v.ToString()); text.Text = v + option.Unit; };
                slider.MouseEntered += () => row.HoverChanged?.Invoke(true);
                break;
        }
    }

    private static CursorShape CursorShapeArrow => CursorShape.Arrow;
}

/// Thin track, gold fill and a pale diamond knob.
public partial class GoldSlider : Control
{
    public int Min, Max = 100, Step = 1, Value;
    public Action<int>? Changed;
    private const float Pad = 6;

    public GoldSlider() => MouseDefaultCursorShape = CursorShape.PointingHand;

    public override void _Draw()
    {
        var y = Size.Y / 2;
        var t = (Value - Min) / (float)Math.Max(1, Max - Min);
        var w = Size.X - Pad * 2;
        DrawRect(new Rect2(Pad, y - 1, w, 2), Ui.Track);
        DrawRect(new Rect2(Pad, y - 1, w * t, 2), Ui.Gold);
        this.DrawDiamond(new(Pad + w * t, y), 11, new("e9d2a0"));
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b) SetFrom(b.Position.X);
        else if (e is InputEventMouseMotion m && m.ButtonMask.HasFlag(MouseButtonMask.Left)) SetFrom(m.Position.X);
    }

    private void SetFrom(float x)
    {
        var t = Mathf.Clamp((x - Pad) / (Size.X - Pad * 2), 0, 1);
        var v = Min + (int)Math.Round(t * (Max - Min) / Step) * Step;
        if (v == Value) return;
        Value = v;
        Changed?.Invoke(v);
        QueueRedraw();
    }
}
