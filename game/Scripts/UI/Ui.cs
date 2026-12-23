using Godot;

namespace Victoria.UI;

/// Shared look of the painted interface: fonts, palette, box-less text and gold rules.
public static class Ui
{
    public const float H = 960;
    /// The page is always 960 high; a wide window shows more to the sides than the 1600 the pages are drawn for.
    public static float W => Engine.GetMainLoop() is SceneTree tree ? Math.Max(1600, tree.Root.GetVisibleRect().Size.X) : 1600;
    public static readonly Color Gold = new("c9a465"), GoldLight = new("e9d6a6"), Cream = new("f1e4c2"),
        Dim = new("cdbd9c"), Green = new("9cbf7a"), Red = new("d98b7a"), RuleColor = new("b8955a"),
        Bordo = new("6b2024"), Ink = new("130f0c"), Track = new("4a3a2a");

    private static readonly Dictionary<string, FontFile> files = [];
    private static readonly Dictionary<string, Font> variants = [];
    private static readonly Dictionary<string, Texture2D> textures = [];

    private static readonly Dictionary<string, string> FontNames = new()
    {
        ["AB"] = "Alegreya-Bold", ["AR"] = "Alegreya-Regular", ["AI"] = "Alegreya-Italic",
        ["FR"] = "FiraSans-Regular", ["FM"] = "FiraSans-Medium", ["FS"] = "FiraSans-SemiBold",
    };

    /// AB/AR/AI = Alegreya bold/regular/italic, FR/FM/FS = Fira Sans regular/medium/semibold.
    public static Font Font(string key, float spacing = 0)
    {
        var id = $"{key}:{spacing:F1}";
        if (variants.TryGetValue(id, out var cached)) return cached;
        if (!files.TryGetValue(key, out var file))
            files[key] = file = GD.Load<FontFile>($"res://Art/UI/Fonts/{FontNames[key]}.ttf");
        Font font = file;
        if (Mathf.Abs(spacing) > .05f)
            font = new FontVariation { BaseFont = file, SpacingGlyph = Mathf.RoundToInt(spacing) };
        return variants[id] = font;
    }

    public static Texture2D Tex(string path)
    {
        if (!textures.TryGetValue(path, out var texture))
            textures[path] = texture = GD.Load<Texture2D>($"res://Art/UI/{path}");
        return texture;
    }

    public static Color A(this Color c, float alpha) => new(c.R, c.G, c.B, alpha);

    /// A label in the design's terms: font key, pixel size, colour and letter spacing in percent of the size.
    public static Label Text(string text, string font, int size, Color color, float alpha = 1,
        HorizontalAlignment align = HorizontalAlignment.Left, float spacingPercent = 0, bool shadow = true)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        Style(label, font, size, color, alpha, spacingPercent, shadow);
        return label;
    }

    public static void Style(Control control, string font, int size, Color color, float alpha = 1,
        float spacingPercent = 0, bool shadow = true)
    {
        control.AddThemeFontOverride("font", Font(font, size * spacingPercent / 100));
        control.AddThemeFontSizeOverride("font_size", size);
        control.AddThemeColorOverride("font_color", color.A(alpha));
        if (!shadow) return;
        control.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, .72f));
        control.AddThemeConstantOverride("shadow_offset_x", 0);
        control.AddThemeConstantOverride("shadow_offset_y", 1);
        control.AddThemeConstantOverride("shadow_outline_size", 5);
    }

    public static T At<T>(this T control, float x, float y, float w = 0, float h = 0) where T : Control
    {
        control.Position = new(x, y);
        if (w > 0 || h > 0) control.Size = new(w > 0 ? w : control.Size.X, h > 0 ? h : control.Size.Y);
        return control;
    }

    public static T Add<T>(this Control parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }

    public static TextureRect Image(string path, bool cover = false) => new()
    {
        Texture = Tex(path), MouseFilter = Control.MouseFilterEnum.Ignore,
        TextureFilter = path.StartsWith("Icons/") ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.ParentNode,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = cover ? TextureRect.StretchModeEnum.KeepAspectCovered : TextureRect.StretchModeEnum.Scale,
    };

    /// The torn dark panel, stretched without smearing its ragged border.
    public static NinePatchRect Panel(string path = "Bands/panel.png", int margin = 70) => new()
    {
        Texture = Tex(path), MouseFilter = Control.MouseFilterEnum.Stop,
        PatchMarginLeft = margin, PatchMarginRight = margin, PatchMarginTop = margin, PatchMarginBottom = margin,
    };

    public static ColorRect Fill(Color color) => new() { Color = color, MouseFilter = Control.MouseFilterEnum.Ignore };

    /// Darkens the edges of a painting the way the menu screens do.
    public static TextureRect Vignette(float start = .55f, float alpha = .6f)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, new Color("0d0805", 0));
        gradient.SetOffset(0, start);
        gradient.SetColor(1, new Color("0d0805", alpha));
        var texture = new GradientTexture2D
        {
            Gradient = gradient, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f),
            FillTo = new(1.05f, 1.05f), Width = 256, Height = 160,
        };
        return new TextureRect { Texture = texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    /// A 1600 wide page inside a wider one: 0 keeps to the left edge, .5 to the middle, 1 to the right edge.
    public static Control Frame(this Control parent, float side)
    {
        var frame = parent.Add(new Control { MouseFilter = Control.MouseFilterEnum.Ignore });
        (frame.AnchorLeft, frame.AnchorRight) = (side, side);
        (frame.OffsetLeft, frame.OffsetRight, frame.OffsetBottom) = (-1600 * side, 1600 * (1 - side), H);
        return frame;
    }

    /// A band from the left edge to the right edge.
    public static T Across<T>(this T band, float y, float height) where T : Control
    {
        (band.AnchorRight, band.OffsetTop, band.OffsetBottom) = (1, y, y + height);
        return band;
    }

    private static float scale = 1;
    /// Stroke of a one-pixel line. In a window smaller than the pages a width of 1 falls between two
    /// screen pixels and whole edges vanish; a negative width always covers one.
    public static float Hair => scale < 1 ? -1 : 1;
    /// The same for a line made of a filled rectangle.
    public static float Thin => Math.Max(1, 1 / scale);

    /// Wide windows are filled to their edges; only one narrower than the pages keeps a margin above and below.
    public static void Widen(Window window)
    {
        var aspect = window.Size.X * H >= window.Size.Y * 1600 ? Window.ContentScaleAspectEnum.KeepHeight : Window.ContentScaleAspectEnum.Keep;
        if (window.ContentScaleAspect != aspect) window.ContentScaleAspect = aspect;
        scale = Math.Min(window.Size.X / 1600f, window.Size.Y / (float)H);
    }

    public static void FullRect(this Control control) => control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

    /// Calendar day of a week of the 52-week year; progress is the part of that week already gone.
    public static string Date(int weekOfYear, int year, double progress = 0)
    {
        var day = new DateTime(1601, 1, 1).AddDays((int)((weekOfYear + Math.Clamp(progress, 0, .999)) * 365 / 52));
        return $"{day.Day} {day.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture)} {year}";
    }

    /// Horizontal gold gradient that fades to the right, with an optional 2 px bar on the left.
    public static void DrawGlow(this CanvasItem item, Rect2 rect, float strength = .16f, bool bar = true)
    {
        var start = Gold.A(strength);
        item.DrawPolygon([rect.Position, rect.Position + new Vector2(rect.Size.X, 0), rect.End, rect.Position + new Vector2(0, rect.Size.Y)],
            [start, Gold.A(0), Gold.A(0), start]);
        if (bar) item.DrawRect(new Rect2(rect.Position, new Vector2(2, rect.Size.Y)), Gold);
    }

    /// Thin rule — small gold diamond — thin rule.
    public static void DrawDiamondRule(this CanvasItem item, Vector2 center, float side, float diamond = 8, float alpha = .7f, float gap = 8)
    {
        var y = Mathf.Round(center.Y) + .5f;
        item.DrawLine(new(center.X - gap - side, y), new(center.X - gap, y), RuleColor.A(alpha), Hair);
        item.DrawLine(new(center.X + gap, y), new(center.X + gap + side, y), RuleColor.A(alpha), Hair);
        DrawDiamond(item, center, diamond, Gold);
    }

    public static void DrawDiamond(this CanvasItem item, Vector2 center, float size, Color color)
    {
        var r = size * .7071f;
        item.DrawColoredPolygon([center + new Vector2(0, -r), center + new Vector2(r, 0), center + new Vector2(0, r), center + new Vector2(-r, 0)], color);
    }

    public static Vector2[] Star(Vector2 center, float outer, float inner, int points, float rotation = 0)
    {
        var result = new Vector2[points * 2];
        for (var i = 0; i < result.Length; i++)
        {
            var angle = rotation - Mathf.Pi / 2 + i * Mathf.Pi / points;
            result[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? outer : inner);
        }
        return result;
    }
}

/// Draws whatever the callback asks for; keeps small ornaments out of bigger classes.
public partial class Ornament : Control
{
    public Action<Ornament>? Paint;
    public Ornament() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Draw() => Paint?.Invoke(this);
}

/// A box-less text button: brightens on hover and can show a diamond rule underneath.
public partial class TextItem : Button
{
    public bool Selected { get => selected; set { if (selected == value) return; selected = value; Refresh(); } }
    public bool RuleOnHover = true;
    public float RuleSide = 50, RuleOffset = 4;
    public string NormalFont = "AR", SelectedFont = "AB";
    public int NormalSize = 26, SelectedSize = 26;
    public Color NormalColor = new("d8c9a8"), SelectedColor = new("f3e6c4");
    public float NormalAlpha = .72f;
    private bool selected;

    public TextItem()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        MouseEntered += Refresh;
        MouseExited += Refresh;
    }

    public override void _Ready() => Refresh();

    public void Refresh()
    {
        var lit = selected || IsHovered();
        Ui.Style(this, lit ? SelectedFont : NormalFont, lit ? SelectedSize : NormalSize,
            lit ? SelectedColor : NormalColor, lit ? 1 : NormalAlpha);
        AddThemeColorOverride("font_hover_color", SelectedColor);
        AddThemeColorOverride("font_pressed_color", SelectedColor);
        AddThemeColorOverride("font_hover_pressed_color", SelectedColor);
        AddThemeColorOverride("font_disabled_color", NormalColor.A(.35f));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!RuleOnHover || !(selected || IsHovered()) || Disabled) return;
        this.DrawDiamondRule(new(Size.X / 2, Size.Y + RuleOffset), RuleSide, 7);
    }
}

/// A full-width row that lights up with the gold glow on hover or when chosen.
public partial class GlowRow : Button
{
    public bool Chosen { get => chosen; set { chosen = value; QueueRedraw(); } }
    public float Strength = .16f;
    public Action<bool>? HoverChanged;
    private bool chosen;

    public GlowRow()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        MouseEntered += () => { QueueRedraw(); HoverChanged?.Invoke(true); };
        MouseExited += () => { QueueRedraw(); HoverChanged?.Invoke(false); };
    }

    public override void _Draw()
    {
        if (chosen || (IsHovered() && !Disabled)) this.DrawGlow(new Rect2(Vector2.Zero, Size), chosen ? .2f : Strength);
    }
}
