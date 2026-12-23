using Godot;

namespace Victoria.UI;

/// The small answers of the interface to a click. They are drawn above the pages, because a page is often rebuilt by the click itself.
public partial class Touch : CanvasLayer
{
    private static Touch? current;

    public Touch() => Layer = 60;
    public override void _EnterTree() => current = this;
    public override void _ExitTree() { if (current == this) current = null; }

    /// Warm light spreads over the button from the place that was pressed.
    public static void Spread(Control button)
    {
        if (!Motion.On || current == null || !button.IsVisibleInTree()) return;
        var area = button.GetGlobalRect();
        if (area.Size.X < 4 || area.Size.X > 900) return;
        var from = (button.GetGlobalMousePosition() - area.Position).Clamp(Vector2.Zero, area.Size);
        current.Light(area, from, Mathf.Clamp(area.Size.X * .55f, 26, 190), true);
    }

    /// A ring on the ground of the city.
    public static void Ring(Vector2 at) { if (Motion.On) current?.Light(new(at - new Vector2(34, 34), new(68, 68)), new(34, 34), 26, false); }

    private void Light(Rect2 area, Vector2 from, float reach, bool fill)
    {
        var age = 0f;
        var spot = new Ornament { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        spot.Paint = o =>
        {
            var radius = reach * (1 - Mathf.Pow(1 - age, 3));
            var left = (1 - age) * (1 - age);
            if (fill) for (var i = 5; i > 0; i--) o.DrawCircle(from, radius * i / 5, Ui.GoldLight.A(.055f * left));
            o.DrawArc(from, radius, 0, Mathf.Tau, 48, Ui.GoldLight.A((fill ? .16f : .75f) * left), fill ? 1.2f : 1.8f, true);
        };
        AddChild(spot);
        spot.Position = area.Position;
        spot.Size = area.Size;
        var tween = spot.CreateTween();
        tween.TweenMethod(Callable.From<float>(v => { age = v; spot.QueueRedraw(); }), 0f, 1f, .42);
        tween.TweenCallback(Callable.From(spot.QueueFree));
    }

    /// The present picture of the city stays for a moment and melts into the changed one. Call this before the change.
    public static void Dissolve(Control place, double time = .45)
    {
        if (!Motion.On || !place.IsVisibleInTree() || DisplayServer.GetName() == "headless") return;
        foreach (var older in place.GetChildren().OfType<TextureRect>().Where(c => c.HasMeta("dissolve"))) older.QueueFree();
        var picture = place.GetViewport().GetTexture().GetImage();
        if (picture == null || picture.IsEmpty()) return;
        var sheet = new TextureRect { Texture = ImageTexture.CreateFromImage(picture), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        sheet.SetMeta("dissolve", true);
        place.AddChild(sheet);
        sheet.Position = Vector2.Zero;
        sheet.Size = place.GetViewportRect().Size;
        var tween = sheet.CreateTween();
        tween.TweenProperty(sheet, "modulate:a", 0f, time).SetTrans(Tween.TransitionType.Sine);
        tween.TweenCallback(Callable.From(sheet.QueueFree));
    }
}
