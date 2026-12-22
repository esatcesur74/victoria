using Godot;

namespace Victoria.UI;

/// Movement between screens. Automated runs switch it off so that every picture shows a finished screen.
public static class Motion
{
    public static bool On = true;
    private const float Slide = 240;
    private static readonly List<Tween> running = [];

    /// Changes one menu page for another: its parts leave sideways while the new ones come in; a shared painting only pans.
    public static void Turn(CanvasLayer layer, Control? old, Control next, bool overGame)
    {
        layer.AddChild(next);
        if (!On) { old?.QueueFree(); return; }
        Settle();
        var stay = old?.GetChildren().OfType<TextureRect>().ToList() ?? [];
        TextureRect? Twin(Control c) => c is TextureRect t ? stay.FirstOrDefault(o => o.Texture == t.Texture && o.Texture is CompressedTexture2D) : null;
        var kept = new HashSet<Control>();
        foreach (var part in Parts(next))
        {
            var twin = Twin(part);
            if (twin != null)
            {
                kept.Add(twin);
                twin.Visible = false;
                Pan(part, twin.Position, twin.Size);
            }
            else if (!Backdrop(part)) Enter(part);
            else if (overGame) Fade(part, 0, part.Modulate.A, .28f, 0);
        }
        if (old == null) return;
        layer.MoveChild(old, -1);
        old.MouseFilter = Control.MouseFilterEnum.Ignore;
        old.ProcessMode = Node.ProcessModeEnum.Disabled;
        foreach (var part in Parts(old))
        {
            if (kept.Contains(part)) continue;
            // The same shade lies over both pages: one of them is enough.
            if (Backdrop(part) && kept.Count > 0) { part.Visible = false; continue; }
            Fade(part, part.Modulate.A, 0, Backdrop(part) ? .45f : .22f, 0);
            if (Backdrop(part) || Side(part) == 0) continue;
            Tween(part).TweenProperty(part, "position:x", part.Position.X + Side(part) * Slide, .26)
                .SetTrans(Godot.Tween.TransitionType.Quad).SetEase(Godot.Tween.EaseType.In);
        }
        layer.CreateTween().TweenCallback(Callable.From(old.QueueFree)).SetDelay(.5);
    }

    /// Lets the finished screen melt into the city behind it.
    public static void Leave(CanvasLayer layer)
    {
        if (!On) { layer.QueueFree(); return; }
        Settle();
        foreach (var screen in layer.GetChildren().OfType<Control>())
        {
            screen.MouseFilter = Control.MouseFilterEnum.Ignore;
            foreach (var part in Parts(screen)) { part.MouseFilter = Control.MouseFilterEnum.Ignore; Fade(part, part.Modulate.A, 0, .55f, 0); }
        }
        layer.CreateTween().TweenCallback(Callable.From(layer.QueueFree)).SetDelay(.6);
    }

    /// A page that is left before it has fully arrived stops where it is.
    private static void Settle()
    {
        foreach (var tween in running) if (tween.IsValid()) tween.Kill();
        running.Clear();
    }

    /// A pressed button lights up for a moment.
    public static void Pulse(CanvasItem item)
    {
        if (!On || !item.IsInsideTree()) return;
        item.SelfModulate = new(1.5f, 1.42f, 1.25f);
        item.CreateTween().TweenProperty(item, "self_modulate", Colors.White, .32).SetEase(Godot.Tween.EaseType.Out);
    }

    /// A panel arrives with a short glide and a fade; it leaves with a fade alone.
    public static void Show(Control panel, Vector2 home, Vector2 from)
    {
        panel.Visible = true;
        panel.Position = home;
        panel.Modulate = Colors.White;
        if (!On) return;
        panel.Position = home + from;
        panel.Modulate = Colors.Transparent;
        var tween = Fresh(panel).SetParallel();
        tween.TweenProperty(panel, "position", home, .28).SetTrans(Godot.Tween.TransitionType.Cubic).SetEase(Godot.Tween.EaseType.Out);
        tween.TweenProperty(panel, "modulate", Colors.White, .2);
    }

    public static void Hide(Control panel)
    {
        if (!On || !panel.Visible) { panel.Visible = false; return; }
        var tween = Fresh(panel);
        tween.TweenProperty(panel, "modulate", Colors.Transparent, .14);
        tween.TweenCallback(Callable.From(() => panel.Visible = false));
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Tween> last = [];
    private static Tween Fresh(Control panel)
    {
        if (last.TryGetValue(panel, out var old)) { if (old.IsValid()) old.Kill(); last.Remove(panel); }
        var tween = panel.CreateTween();
        last.Add(panel, tween);
        return tween;
    }

    private static IEnumerable<Control> Parts(Control screen)
    {
        foreach (var child in screen.GetChildren().OfType<Control>())
            if (child.GetType() == typeof(Control) && child.Size.X >= 1200) foreach (var inner in Parts(child)) yield return inner;
            else yield return child;
    }

    private static bool Backdrop(Control c) => c is TextureRect or ColorRect && c.Size.X >= Ui.W && c.Size.Y >= Ui.H;

    /// -1 for the left part of a page, 1 for the right part, 0 for ornaments that span it.
    private static int Side(Control c) => c.Size.X >= 1200 ? 0 : c.Position.X + c.Size.X / 2 <= Ui.W / 2 + 1 ? -1 : 1;

    // A node keeps moving while its page is disabled, so the page tree drives the tween and not the node.
    private static Tween Tween(Control c)
    {
        var tween = c.GetTree().CreateTween();
        tween.BindNode(c).SetPauseMode(Godot.Tween.TweenPauseMode.Process);
        running.Add(tween);
        return tween;
    }

    private static void Fade(Control c, float from, float to, float time, float delay)
    {
        c.Modulate = c.Modulate.A(from);
        Tween(c).TweenProperty(c, "modulate:a", to, time).SetDelay(delay);
    }

    private static void Enter(Control c)
    {
        var side = Side(c);
        // A tall figure in the middle walks in from the left, a little behind the panels.
        var figure = c is TextureRect && c.Size.Y > 600 && c.Position.X > 300;
        var (delay, time) = figure ? (.16f, .62f) : side == 0 ? (.30f, .30f) : (.12f, .40f);
        var end = c.Position.X;
        Fade(c, 0, c.Modulate.A, time * .8f, delay);
        if (side == 0) return;
        c.Position = new(end + side * (figure ? 1.9f : 1) * Slide, c.Position.Y);
        Tween(c).TweenProperty(c, "position:x", end, time).SetDelay(delay)
            .SetTrans(Godot.Tween.TransitionType.Cubic).SetEase(Godot.Tween.EaseType.Out);
    }

    private static void Pan(Control c, Vector2 position, Vector2 size)
    {
        if (c.Position.IsEqualApprox(position) && c.Size.IsEqualApprox(size)) return;
        var (toPosition, toSize) = (c.Position, c.Size);
        c.Position = position;
        c.Size = size;
        foreach (var (name, end) in new[] { ("position", toPosition), ("size", toSize) })
            Tween(c).TweenProperty(c, name, end, .7).SetTrans(Godot.Tween.TransitionType.Cubic).SetEase(Godot.Tween.EaseType.Out);
    }
}

/// Lies between the map and the interface. Travelling blurs the view towards its centre, passes through the
/// colour of the sea and opens on the other view, while the bands of the interface stay in place.
public partial class Passage : ColorRect
{
    private readonly ShaderMaterial blur = new();
    public bool Travelling { get; private set; }

    public Passage()
    {
        blur.Shader = GD.Load<Shader>("res://Art/passage.gdshader");
        Material = blur;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
    }

    public void Travel(bool outward, Action change) => Travel(outward, () => { change(); return Task.CompletedTask; });

    /// The far view may take a while to build; the passage waits for it.
    public async void Travel(bool outward, Func<Task> change)
    {
        if (Travelling) return;
        if (!Motion.On)
        {
            Travelling = true;
            await Finish(change);
            Travelling = false;
            return;
        }
        Travelling = Visible = true;
        Sound.Play("travel", -4);
        var way = outward ? 1f : -1f;
        Amount(0, way);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(a => Amount(a, way)), 0f, 1f, .42).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
        await Finish(change);
        // The first frame of the other view can be slow; hold the sea colour until it is there.
        tween = CreateTween();
        tween.TweenInterval(.08);
        tween.TweenMethod(Callable.From<float>(a => Amount(a, -way)), 1f, 0f, .55).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => Travelling = Visible = false));
    }

    private static async Task Finish(Func<Task> change)
    {
        try { await change(); }
        catch (Exception error) { GD.PushError(error.ToString()); }
    }

    private void Amount(float value, float way)
    {
        blur.SetShaderParameter("amount", value);
        blur.SetShaderParameter("way", way);
    }
}
