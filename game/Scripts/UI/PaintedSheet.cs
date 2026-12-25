using Godot;

namespace Victoria.UI;

/// A painted map that glides under the wheel and the hand, with ink and moving traffic drawn over it.
/// Its units are those of the interface; a wide window shows the sheet larger and cuts it above and below.
public abstract partial class PaintedSheet : Control
{
    public abstract float MaxZoom { get; }
    /// The sheet in its own units. A sheet may begin before its zero.
    protected virtual Rect2 Paper => new(0, 0, 1600, 960);
    /// The zoom at which the sheet just fills the window.
    protected float Least => Math.Max(Size.X / Paper.Size.X, Size.Y / Paper.Size.Y);
    /// The zoom and the point a sheet comes to rest at when it is opened.
    protected virtual float Rest => Least;
    protected virtual Vector2 Middle => Center;
    /// 0 for the whole sheet, 1 for the closest view.
    public float Near => (Zoom - Least) / (MaxZoom - Least);
    public float Zoom { get; private set; } = 1;
    protected abstract Vector2 Center { get; }
    protected readonly ShaderMaterial paint = new();
    protected Ornament ink = null!, traffic = null!;
    protected Vector2 offset, mouse;
    protected float clock;
    private TextureRect picture = null!;
    private Vector2 aimOffset;
    private float aim = 1, fitted = 1;
    private bool dragging;

    protected void Lay(string painting, Texture2D areas, Action<CanvasItem> drawInk, Action<CanvasItem> drawTraffic)
    {
        this.FullRect();
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        paint.Shader = GD.Load<Shader>("res://Art/UI/Maps/world.gdshader");
        paint.SetShaderParameter("realms", areas);
        paint.SetShaderParameter("field", areas);
        paint.SetShaderParameter("paper", Paper.Size);
        picture = this.Add(new TextureRect { Texture = Ui.Tex("Maps/" + painting), Material = paint, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps });
        ink = this.Add(new Ornament { Paint = drawInk });
        ink.FullRect();
        traffic = this.Add(new Ornament { Paint = drawTraffic });
        traffic.FullRect();
        VisibilityChanged += () => SetProcess(IsVisibleInTree());
        Resized += Refit;
        Refit();
    }

    /// Begins close above Izmir and draws back to the whole sheet.
    public void Enter()
    {
        var near = Motion.On ? Math.Max(2.6f, Rest) : Rest;
        Zoom = near;
        offset = Fit(Size / 2 - Center * near, near);
        aim = Rest;
        aimOffset = Fit(Size / 2 - Middle * aim, aim);
        Apply();
    }

    private (Vector2 Point, Vector2 Place, float Zoom) from, to;
    private float flight = 1, journey = 1;
    /// 1 while the sheet stands still, below it while it flies.
    protected float Flown => flight;

    /// Flies until a point of the sheet stands at a place of the window: slowly away, quickly across, slowly in.
    /// From one far place to another it rises on the way.
    protected void Fly(Vector2 point, Vector2 place, float zoom, float seconds)
    {
        to = (point, place, Mathf.Clamp(zoom, Least, MaxZoom));
        from = ((place - offset) / Zoom, place, Zoom);
        journey = Math.Max(.01f, seconds);
        flight = Motion.On && seconds > 0 ? 0 : 1;
        if (flight == 1) Soar();
    }

    private void Soar()
    {
        var t = flight < .5f ? 4 * flight * flight * flight : 1 - Mathf.Pow(-2 * flight + 2, 3) / 2;
        var across = from.Point.DistanceTo(to.Point) * Math.Min(from.Zoom, to.Zoom) / 1600;
        var level = Mathf.Abs(Mathf.Log(to.Zoom / from.Zoom));
        var rise = Mathf.Clamp(across - level, 0, .8f);
        Zoom = Math.Max(Least, Mathf.Exp(Mathf.Lerp(Mathf.Log(from.Zoom), Mathf.Log(to.Zoom), t)) * Mathf.Exp(-rise * Mathf.Sin(Mathf.Pi * t)));
        // While the scale changes, the way across is measured on the screen, or the end would rush by.
        var way = level > .2f && rise == 0 ? Mathf.Clamp((1 / from.Zoom - 1 / Zoom) / (1 / from.Zoom - 1 / to.Zoom), 0, 1) : t;
        offset = Fit(to.Place - from.Point.Lerp(to.Point, way) * Zoom, Zoom);
        (aim, aimOffset) = (Zoom, offset);
        Apply();
    }

    private void Refit()
    {
        // A sheet that filled the window goes on filling it.
        var whole = aim <= fitted + .001f;
        fitted = Rest;
        Zoom = aim = whole ? fitted : Mathf.Clamp(aim, Least, MaxZoom);
        if (whole) aimOffset = Size / 2 - Middle * aim;
        offset = aimOffset = Fit(aimOffset, aim);
        Apply();
    }

    /// The sheet is drawn back as far as it goes.
    public bool Whole => aim <= Least + .001f;
    public bool AtHome(Vector2 at) => at.DistanceTo(Screen(Center)) < 26;
    public void Drag(bool on) => dragging = on;
    protected Vector2 Screen(Vector2 sheet) => sheet * Zoom + offset;
    public abstract void Point(Vector2 at, Vector2 moved);

    protected void Follow(Vector2 at, Vector2 moved)
    {
        mouse = at;
        if (!dragging) return;
        flight = 1;
        offset = aimOffset = Fit(offset + moved, Zoom);
        aim = Zoom;
        Apply();
    }

    protected Vector2 Fit(Vector2 at, float zoom) => at.Clamp((Size - Paper.End * zoom).Min(-Paper.Position * zoom), -Paper.Position * zoom);

    /// False once the sheet cannot come any closer.
    public bool Wheel(Vector2 at, bool inward)
    {
        if (inward && aim >= MaxZoom - .01f) return false;
        flight = 1;
        var before = (at - aimOffset) / aim;
        aim = Mathf.Clamp(aim * (inward ? 1.28f : 1 / 1.28f), Least, MaxZoom);
        aimOffset = Fit(at - before * aim, aim);
        if (!Motion.On) { Zoom = aim; offset = aimOffset; Apply(); }
        return true;
    }

    public override void _Process(double delta)
    {
        clock += (float)delta;
        if (flight < 1)
        {
            flight = Math.Min(1, flight + Math.Min((float)delta, .05f) / journey);
            Soar();
        }
        else if (Zoom != aim || offset != aimOffset)
        {
            var t = 1 - Mathf.Exp(-7 * (float)delta);
            Zoom = Mathf.Lerp(Zoom, aim, t);
            offset = offset.Lerp(aimOffset, t);
            if (Mathf.Abs(Zoom - aim) < .0015f && offset.DistanceTo(aimOffset) < .4f) { Zoom = aim; offset = aimOffset; }
            offset = Fit(offset, Zoom);
            Apply();
        }
        traffic.QueueRedraw();
    }

    /// The pixel of a picture as wide as the sheet that lies at a point of it.
    protected Vector2I Pixel(Image picture, Vector2 at)
    {
        var p = (at - Paper.Position) * picture.GetWidth() / Paper.Size.X;
        return new((int)Mathf.Clamp(p.X, 0, picture.GetWidth() - 1), (int)Mathf.Clamp(p.Y, 0, picture.GetHeight() - 1));
    }

    protected void Apply()
    {
        picture.Position = offset + Paper.Position * Zoom;
        picture.Size = Paper.Size * Zoom;
        paint.SetShaderParameter("zoom", Zoom);
        paint.SetShaderParameter("corner", (-offset / Zoom - Paper.Position) / Paper.Size);
        paint.SetShaderParameter("window", Size / Zoom / Paper.Size);
        ink.QueueRedraw();
        traffic.QueueRedraw();
    }

    protected static Vector2[] Smooth(List<Vector2> p)
    {
        var line = new List<Vector2>();
        for (var i = 1; i < p.Count; i++)
        {
            var n = Math.Max(2, (int)(p[i - 1].DistanceTo(p[i]) / 3));
            for (var k = 0; k < n; k++)
                line.Add(p[i - 1].CubicInterpolate(p[i], p[Math.Max(0, i - 2)], p[Math.Min(p.Count - 1, i + 1)], k / (float)n));
        }
        line.Add(p[^1]);
        return [.. line];
    }

    protected static void Dashes(CanvasItem g, Vector2[] line, float width, Color color)
    {
        const float on = 9, off = 5.5f;
        float run = 0;
        for (var i = 1; i < line.Length; i++)
        {
            Vector2 a = line[i - 1], b = line[i];
            var length = a.DistanceTo(b);
            for (float t = 0; t < length;)
            {
                var phase = (run + t) % (on + off);
                var step = Math.Min((phase < on ? on : on + off) - phase + .01f, length - t);
                if (phase < on) g.DrawLine(a.Lerp(b, t / length), a.Lerp(b, (t + step) / length), color, width, true);
                t += step;
            }
            run += length;
        }
    }

    /// Letters follow a shallow arc.
    protected static void Letters(CanvasItem g, Font font, string text, Vector2 center, float angle, float bend, float span, int size, Color color, Color halo, float gap = 0)
    {
        var widths = text.Select(c => font.GetCharSize(c, size).X).ToArray();
        var solid = widths.Sum();
        // Wide realms spread their letters, but never so far that the word falls apart.
        if (span > 0) gap = Mathf.Clamp((span - solid) / Math.Max(1, text.Length - 1), size * .04f, size * .85f);
        var x = -(solid + gap * (text.Length - 1)) / 2;
        var turn = new Transform2D(angle, center);
        var drop = font.GetAscent(size) * .36f;
        for (var pass = 0; pass < 2; pass++)
        {
            var at = x;
            for (var i = 0; i < text.Length; i++)
            {
                var mid = at + widths[i] / 2;
                g.DrawSetTransformMatrix(turn * new Transform2D(Mathf.Atan(2 * bend * mid), new Vector2(mid, bend * mid * mid)));
                var pen = new Vector2(-widths[i] / 2, drop);
                if (pass == 0) g.DrawCharOutline(font, pen, text[i].ToString(), size, Math.Max(2, size / 6), halo);
                else g.DrawChar(font, pen, text[i].ToString(), size, color);
                at += widths[i] + gap;
            }
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    protected static void DrawCompass(CanvasItem g, Vector2 c, float r)
    {
        var ivory = new Color("e9dcb4", .85f);
        var dark = new Color("0f1c22", .8f);
        g.DrawArc(c, r * .74f, 0, Mathf.Tau, 96, ivory.A(.7f), 1.2f, true);
        g.DrawArc(c, r * .80f, 0, Mathf.Tau, 96, ivory.A(.35f), 1, true);
        for (var i = 0; i < 32; i++)
        {
            var d = Vector2.FromAngle(i * Mathf.Tau / 32);
            g.DrawLine(c + d * r * .74f, c + d * r * (i % 4 == 0 ? .84f : .79f), ivory.A(.6f), 1, true);
        }
        void Point(float angle, float length, float width, Color a, Color b)
        {
            var d = Vector2.FromAngle(angle - Mathf.Pi / 2);
            var side = d.Orthogonal() * width;
            var root = d * width;
            g.DrawColoredPolygon([c, c + root + side, c + d * length], a);
            g.DrawColoredPolygon([c, c + root - side, c + d * length], b);
        }
        for (var i = 0; i < 4; i++) Point(Mathf.Pi / 4 + i * Mathf.Pi / 2, r * .62f, r * .13f, new Color("b8955a", .9f), dark);
        for (var i = 0; i < 4; i++) Point(i * Mathf.Pi / 2, r, r * .15f, i == 0 ? new Color("a5352c") : ivory, i == 0 ? new Color("5a1a16") : dark);
        g.DrawCircle(c, r * .07f, Ui.Gold);
        g.DrawString(Ui.Font("AB"), c + new Vector2(-20, -r - 4), "N", HorizontalAlignment.Center, 40, (int)(r * .36f), ivory);
    }

    protected Vector2 Card(CanvasItem g, Vector2 size)
    {
        var at = (mouse + new Vector2(22, 18)).Clamp(new(10, 74), new Vector2(Size.X - 70, 836) - size);
        g.DrawRect(new Rect2(at + new Vector2(3, 4), size), new Color(0, 0, 0, .35f));
        g.DrawRect(new Rect2(at, size), new Color("17120e", .95f));
        g.DrawRect(new Rect2(at, size), Ui.Gold.A(.6f), false, Ui.Hair);
        g.DrawRect(new Rect2(at + new Vector2(4, 4), size - new Vector2(8, 8)), Ui.Gold.A(.18f), false, Ui.Hair);
        return at;
    }

    protected static void DrawStar(CanvasItem g, Vector2 at, string name = "Izmir")
    {
        for (var i = 3; i > 0; i--) g.DrawCircle(at, 9 + i * 4, new Color("ffd98a", .07f));
        g.DrawColoredPolygon(Ui.Star(at, 11.5f, 6.4f, 8), new Color("2a0f0b"));
        g.DrawColoredPolygon(Ui.Star(at, 9.5f, 5.4f, 8), new Color("f0cd80"));
        g.DrawCircle(at, 2.6f, new Color("7a1f1c"), true, -1, true);
        var box = new Rect2(at + new Vector2(-16 - Width(name), 7), new(Width(name), 21));
        g.DrawRect(box.Grow(1), new Color("120a05", .7f));
        g.DrawRect(box, new Color("6b1d20"));
        g.DrawRect(box, Ui.Gold, false, Ui.Hair);
        g.DrawString(Ui.Font("AB"), box.Position + new Vector2(0, 15.5f), name, HorizontalAlignment.Center, box.Size.X, 14, new Color("f9ebc9"));
    }

    private static float Width(string name) => Math.Max(60, Ui.Font("AB").GetStringSize(name, fontSize: 14).X + 20);

    protected static void DrawShip(CanvasItem g)
    {
        Color hull = new("3a2214"), sail = new("f6ead0"), shade = new("cdb98c"), line = new("1b0f07");
        g.DrawColoredPolygon([new(-10, -1), new(-8, 4), new(7, 4), new(11, -2), new(6, 0), new(-6, 0)], line);
        g.DrawColoredPolygon([new(-9, 0), new(-7.4f, 3.2f), new(6.6f, 3.2f), new(9.6f, -.8f), new(6, .8f), new(-6, .8f)], hull);
        g.DrawLine(new(-4.5f, 0), new(-4.5f, -12), line, 1, true);
        g.DrawLine(new(2.5f, 0), new(2.5f, -14), line, 1, true);
        g.DrawColoredPolygon([new(-8, -11), new(-2, -11), new(-.6f, -6.4f), new(-1.8f, -2), new(-8, -2), new(-6.8f, -6.4f)], sail);
        g.DrawColoredPolygon([new(-1, -13), new(5.4f, -13), new(7.4f, -7.4f), new(5.8f, -2), new(-1, -2), new(.4f, -7.4f)], sail);
        g.DrawColoredPolygon([new(-1, -4), new(6.5f, -4), new(5.8f, -2), new(-1, -2)], shade);
        g.DrawColoredPolygon([new(2.5f, -16), new(-2, -15), new(2.5f, -14)], new Color("a5352c"));
    }


    protected static void DrawCamel(CanvasItem g)
    {
        Color coat = new("b98a52"), shade = new("8a5f34"), line = new("1b0f07"), load = new("a5352c");
        Vector2[] body = [new(-7.5f, -6.4f), new(-4.6f, -8.2f), new(-1.4f, -11.8f), new(1, -11.6f), new(3.4f, -8), new(6.4f, -6.6f), new(6, -3.6f), new(-6.8f, -3.4f)];
        Vector2[] neck = [new(5.4f, -5), new(8, -5.4f), new(9.6f, -8.4f), new(10.2f, -12.4f)];
        void Legs(float width, Color near, Color far)
        {
            foreach (var (x, lean, tone) in new[] { (-4.4f, 1.3f, far), (3.6f, 1.4f, far), (-6.2f, -.8f, near), (5.2f, -.6f, near) })
                g.DrawPolyline([new(x, -4.4f), new(x + lean * .3f, 0), new(x + lean, 5)], tone, width, true);
        }
        Legs(2.3f, line, line);
        g.DrawPolyline([.. body, body[0]], line, 2, true);
        g.DrawPolyline(neck, line, 3.6f, true);
        g.DrawLine(new(9.6f, -12.6f), new(13.6f, -11.8f), line, 3.4f, true);
        Legs(1.1f, coat, shade);
        g.DrawColoredPolygon(body, coat);
        g.DrawPolyline(neck, coat, 2.2f, true);
        g.DrawLine(new(9.6f, -12.6f), new(13.2f, -11.9f), coat, 2, true);
        g.DrawColoredPolygon([new(-4.4f, -8.4f), new(3.2f, -8.4f), new(2.4f, -3.8f), new(-3.8f, -3.8f)], load);
        g.DrawLine(new(-3.9f, -5.2f), new(2.6f, -5.2f), new Color("e2c27a"), .8f, true);
    }
}
