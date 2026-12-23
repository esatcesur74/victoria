using Godot;
using Sim.Core;
namespace Victoria;

public partial class CityView
{
    private WorldAtlas? atlas;

    public override void _EnterTree()
    {
        if (atlas != null) return;
        var layer = new CanvasLayer { Layer = 5 };
        atlas = new WorldAtlas { City = this };
        layer.AddChild(atlas);
        AddChild(layer);
        GuiInput += atlas.CityInput;
    }
}

public partial class WorldAtlas : Control
{
    public CityView City { get; init; } = null!;
    private SimState State => City.State;
    private const string HomeId = "izmir_1600";
    private record Place(string Id, string Name, float Longitude, float Latitude, int Side, int Row)
    {
        public Vector2 Point => new(Longitude / 360 + .5f, .5f - Latitude / 180);
    }

    // Row and side fan out the labels around the crowded eastern Mediterranean.
    private static readonly Place[] Places = [
        new(HomeId, "İzmir", 27.14f, 38.42f, -1, 1),
        new("istanbul", "İstanbul", 28.98f, 41.01f, 1, -1),
        new("bursa", "Bursa", 29.06f, 40.19f, 1, 0),
        new("selanik", "Selanik", 22.94f, 40.64f, -1, 0),
        new("venice", "Venedik", 12.34f, 45.44f, -1, -1),
        new("marseille", "Marsilya", 5.37f, 43.3f, -1, 0),
        new("london", "Londra", -.13f, 51.51f, -1, -1),
        new("amsterdam", "Amsterdam", 4.9f, 52.37f, 1, -2),
        new("alexandria", "İskenderiye", 29.9f, 31.2f, 1, 1),
        new("persia", "İran", 53, 33, 1, 0),
        new("india", "Hindistan", 78, 21, 1, 0),
        new("china", "Çin", 106, 34, 1, 0),
        new("north_africa", "Kuzey Afrika", 10, 32, -1, 1),
        new("sub_saharan", "Sahra Ötesi", 9, 10, -1, 0)
    ];
    private static readonly Color Ink = new("201911"), Gold = new("e6c582"), Paper = new("f7e9c7");
    private readonly List<(Place Place, Rect2 Box, Vector2 Pin)> labels = [];
    private readonly TextureRect relief = new() {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, ShowBehindParent = true,
        MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps
    };
    private readonly SubViewport world = new() { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
    private readonly ShaderMaterial terrain = new();
    private readonly SystemFont serif = new() { FontNames = ["Georgia", "Liberation Serif", "Times New Roman"] };
    private readonly ShaderMaterial chart = new();
    private readonly TextureRect parchment = new() {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, ShowBehindParent = true,
        MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps
    };
    private readonly ColorRect mist = new() { MouseFilter = MouseFilterEnum.Ignore };
    private Place selected = Places[0];
    private Vector2 center, target;
    private Vector3 lastCamera;
    private float zoom, goal, opacity;
    private bool closing;
    private int week = -1;
    private Vector2 Span => new Vector2(2, 1) * Mathf.Min(Size.X / 2, Size.Y - 80);
    private Vector2 Project(Vector2 point) => Size / 2 + (point - center) * Span * zoom;
    private Rect2 Back => new(Size.X - 202, 11, 182, 40);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
        var backing = new ColorRect { Color = Ink, ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(backing);
        backing.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(relief);
        chart.Shader = GD.Load<Shader>("res://Chart.gdshader");
        parchment.Material = chart;
        AddChild(parchment);
        AddChild(world);
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal,
            KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 2, Position = new(0, 2.4f, 1.8f) };
        world.AddChild(camera);
        camera.LookAt(Vector3.Zero);
        terrain.Shader = GD.Load<Shader>("res://Atlas.gdshader");
        world.AddChild(new MeshInstance3D {
            Mesh = new PlaneMesh { Size = new(2, 2), SubdivideWidth = 511, SubdivideDepth = 319 },
            MaterialOverride = terrain, ExtraCullMargin = 1
        });
        relief.Texture = world.GetTexture();
        mist.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Ascent.gdshader") };
        AddChild(mist);
        mist.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += LayoutMap;
        if (OS.GetCmdlineUserArgs().Contains("--atlas-preview")) Preview();
    }

    public void CityInput(InputEvent e)
    {
        if (Visible || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }) return;
        // Only leave the local scene once another outward step no longer moves its camera.
        var camera = City.GetViewport().GetCamera3D();
        if (camera != null && !camera.Position.IsEqualApprox(lastCamera))
        {
            lastCamera = camera.Position;
            return;
        }
        Open(86);
    }

    private void Open(float scale)
    {
        parchment.Texture ??= GD.Load<Texture2D>("res://Relief.jpg");
        terrain.SetShaderParameter("earth", parchment.Texture);
        terrain.SetShaderParameter("heights", GD.Load<Texture2D>("res://Aegean.png"));
        selected = Places[0];
        center = selected.Point;
        zoom = 260;
        goal = scale;
        target = ClampCenter(center - new Vector2(.0018f, 0), goal);
        opacity = 0;
        Modulate = new Color(1, 1, 1, 0);
        closing = false;
        Show();
        LayoutMap();
    }

    private void Return()
    {
        closing = true;
        target = Places[0].Point;
        goal = 260;
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.M && !Visible) Open(1);
        else if (Visible && key.Keycode is Key.M or Key.Home or Key.Escape) Return();
        else return;
        GetViewport().SetInputAsHandled();
    }

    private static Vector2 ClampCenter(Vector2 p, float scale)
    {
        var edge = Vector2.One * (.5f / scale);
        return p.Clamp(edge, Vector2.One - edge);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (closing) return;
        if (e is InputEventMouseMotion m && (m.ButtonMask & (MouseButtonMask.Middle | MouseButtonMask.Left)) != 0)
        {
            target = center = ClampCenter(center - m.Relative / (Span * zoom), zoom);
            goal = zoom;
            LayoutMap();
        }
        if (e is not InputEventMouseButton { Pressed: true } b) return;
        if (b.ButtonIndex == MouseButton.Left && Back.HasPoint(b.Position)) { Return(); return; }
        var hit = labels.FirstOrDefault(l => l.Box.HasPoint(b.Position)).Place ??
            labels.Where(l => l.Pin.DistanceTo(b.Position) < 11).OrderBy(l => l.Pin.DistanceTo(b.Position)).FirstOrDefault().Place;
        if (b.ButtonIndex == MouseButton.Left && hit != null)
        {
            selected = hit;
            if (b.DoubleClick && hit == Places[0]) Return();
            else if (b.DoubleClick) { goal = 72; target = ClampCenter(hit.Point, goal); }
            QueueRedraw();
        }
        if (b.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)) return;
        bool inward = b.ButtonIndex == MouseButton.WheelUp;
        var cursor = (b.Position - Size / 2) / Span;
        var anchor = center + cursor / zoom;
        if (inward && goal >= 125 && (hit == Places[0] || (anchor - Places[0].Point).Length() < .002f))
        {
            Return();
            return;
        }
        goal = Mathf.Clamp(goal * (inward ? 1.6f : .625f), 1, 155);
        target = ClampCenter(inward && hit != null ? hit.Point : anchor - cursor / goal, goal);
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        float end = closing ? 0 : 1;
        if (opacity == end && zoom == goal && center == target && week == State.Week) return;
        week = State.Week;
        var t = 1 - Mathf.Exp(-7 * (float)delta);
        if (!closing || zoom > 32)
            opacity = Mathf.MoveToward(opacity, end, (float)delta * 1.32f);
        Modulate = new Color(1, 1, 1, opacity);
        // Interpolate the visible extent to keep the port on screen throughout the flight.
        zoom = 1 / Mathf.Lerp(1 / zoom, 1 / goal, t);
        center = center.Lerp(target, t);
        if (Mathf.Abs(zoom - goal) < .001f) zoom = goal;
        if (center.DistanceTo(target) < .00001f) center = target;
        LayoutMap();
        if (closing && opacity == 0)
        {
            Hide();
            world.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        }
    }

    private void LayoutMap()
    {
        if (!Visible) return;
        relief.Size = (Span * zoom).Min(Size);
        relief.Position = (Size - relief.Size) / 2;
        parchment.Size = relief.Size;
        parchment.Position = relief.Position;
        chart.SetShaderParameter("origin", center);
        chart.SetShaderParameter("span", relief.Size / Span / zoom);
        float blend = Mathf.SmoothStep(12, 32, zoom);
        parchment.Modulate = new Color(1, 1, 1, 1 - blend);
        parchment.Visible = blend < 1;
        relief.Visible = blend > 0;
        world.RenderTargetUpdateMode = relief.Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        world.Size = (Vector2I)relief.Size;
        terrain.SetShaderParameter("origin", center);
        terrain.SetShaderParameter("extent", new Vector2(1, 2) * relief.Size.X / Span.X / zoom);
        terrain.SetShaderParameter("scale", zoom);
        mist.Visible = opacity < 1;
        ((ShaderMaterial)mist.Material).SetShaderParameter("amount", Mathf.Sin(opacity * Mathf.Pi));
        QueueRedraw();
    }

    private async void Preview()
    {
        async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        void Click(MouseButton button, Vector2 at)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton {
                    ButtonIndex = button, Pressed = down, Position = at, GlobalPosition = at
                }, true);
        }
        async Task Capture(string view)
        {
            await Frames(3);
            if (DisplayServer.GetName() == "headless") return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var file = ProjectSettings.GlobalizePath($"res://../.tools/atlas-{view}.png");
            if (GetViewport().GetTexture().GetImage().SavePng(file) != Error.Ok) throw new IOException(file);
        }
        try
        {
            await Frames(15);
            if (City.GetViewport().GetCamera3D() != null)
                GetViewport().PushInput(new InputEventKey { Keycode = Key.B, Pressed = true });
            await Frames(10);
            await Capture("city");
            for (int i = 0; i < 12 && !Visible; i++)
            {
                Click(MouseButton.WheelDown, City.GetGlobalRect().GetCenter());
                await Frames(3);
            }
            if (!Visible) throw new Exception("Outward zoom did not open atlas");
            await ToSignal(GetTree().CreateTimer(1.3), SceneTreeTimer.SignalName.Timeout);
            await Capture("region");
            for (int i = 0; i < 4; i++) Click(MouseButton.WheelDown, Size / 2);
            await ToSignal(GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
            await Capture("basin");
            Click(MouseButton.Left, labels.First(l => l.Place.Id == "bursa").Box.GetCenter());
            if (selected.Id != "bursa") throw new Exception("City selection failed");
            for (int i = 0; i < 6; i++) Click(MouseButton.WheelDown, Size / 2);
            await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
            await Capture("world");
            if (goal != 1 || labels.Count != Places.Length || labels.Any(a => labels.Any(b =>
                    a.Place != b.Place && a.Box.Intersects(b.Box))))
                throw new Exception($"World layout failed, {labels.Count} labels");
            Click(MouseButton.Left, Back.GetCenter());
            await ToSignal(GetTree().CreateTimer(1.7), SceneTreeTimer.SignalName.Timeout);
            if (Visible) throw new Exception("Return failed");
            GD.Print("ATLAS PREVIEW PASS");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(2); }
    }

    private void Text(string text, Vector2 pos, int size, Color color) =>
        DrawString(serif, pos, text, HorizontalAlignment.Left, -1, size, color);

    private void DrawTown(Vector2 pin, string id)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)id.Length + 73 };
        float size = Mathf.Clamp(zoom / 72, .5f, 1.65f);
        for (int i = 0; i < 96; i++)
        {
            var offset = Vector2.FromAngle(rng.Randf() * Mathf.Tau) * rng.RandfRange(1, 21);
            var a = pin + offset * new Vector2(1, .61f) * size;
            var b = new Vector2(3, 2) * size;
            DrawRect(new Rect2(a + Vector2.One * size, b * 1.4f), new Color("272622ae"));
            DrawRect(new Rect2(a, b * 1.18f), new Color("e3c9a5"));
            DrawRect(new Rect2(a - Vector2.Up * .2f, b), i % 3 == 0 ? new("748685") : new("945644"));
        }
        DrawLine(pin, pin + new Vector2(0,-32), Ink, 2);
        DrawColoredPolygon([pin + new Vector2(0,-33),pin + new Vector2(15,-31),
            pin + new Vector2(12,-24),pin + new Vector2(0,-26)],new("b12d28"));
    }

    public override void _Draw()
    {
        var bounds = new Rect2(0, 62, Size.X, Size.Y - 124);
        var font = serif;
        if (zoom < 1.8f)
        {
            void Caption(float longitude, float latitude, string caption, bool ocean = false)
            {
                var at = Project(new Vector2(.5f + longitude / 360, .5f - latitude / 180));
                var tint = ocean ? new Color("19363b") : new Color("4b3019");
                Text(caption, at - new Vector2(serif.GetStringSize(caption, fontSize: 19).X / 2, 0),
                    19, new Color(tint, .78f * (1 - Mathf.SmoothStep(1.1f, 1.8f, zoom))));
            }
            Caption(-105, 49, "K U Z E Y   A M E R İ K A");
            Caption(-59, -13, "G Ü N E Y   A M E R İ K A");
            Caption(89, 58, "A S Y A");
            Caption(20, -6, "A F R İ K A");
            Caption(134, -25, "A V U S T R A L Y A");
            Caption(-146, -13, "B Ü Y Ü K   O K Y A N U S", true);
            Caption(-39, 24, "A T L A S   O K Y A N U S U", true);
            Caption(80, -19, "H İ N T   O K Y A N U S U", true);
        }
        labels.Clear();
        foreach (var p in Places)
        {
            bool city = p == Places[0] || State.Cities.ContainsKey(p.Id);
            if (!city && !State.Routes.Any(r => r.Id == p.Id)) continue;
            var pin = Project(p.Point);
            if (!bounds.HasPoint(pin)) continue;
            var size = city ? 16 : 14;
            float width = font.GetStringSize(p.Name, fontSize: size).X + 22;
            float gap = Mathf.Lerp(48, zoom > 22 ? 34 : 14, Mathf.Clamp((zoom - 1) / 6, 0, 1));
            var start = pin + new Vector2(p.Side > 0 ? gap : -gap - width, -14 + p.Row * gap * .75f);
            var box = new Rect2(start, width, 28);
            for (int i = 0; i < 36; i++)
            {
                float shift = ((i + 1) / 2) * (i % 2 == 0 ? 32 : -32);
                box.Position = (start + new Vector2(0, shift)).Clamp(bounds.Position, bounds.End - box.Size);
                if (!labels.Any(l => l.Box.Grow(3).Intersects(box)) &&
                    !Places.Any(other => box.Grow(7).HasPoint(Project(other.Point)))) break;
            }
            labels.Add((p, box, pin));
        }
        foreach (var (p, box, pin) in labels)
        {
            if (zoom > 22) continue;
            var lineEnd = pin.Clamp(box.Position, box.End);
            DrawLine(pin, lineEnd, Ink, 3, true);
            DrawLine(pin, lineEnd, Gold, 1, true);
        }
        foreach (var (p, box, pin) in labels)
        {
            bool city = p == Places[0] || State.Cities.ContainsKey(p.Id);
            var color = city ? Gold : Paper;
            if (zoom > 22)
            {
                if (city) DrawTown(pin, p.Id);
                else DrawCircle(pin, 3, Paper);
                DrawStringOutline(font, box.Position + new Vector2(11, 20), p.Name,
                    HorizontalAlignment.Left, -1, city ? 16 : 14, 4, Ink);
                Text(p.Name, box.Position + new Vector2(11, 20), city ? 16 : 14, Paper);
                continue;
            }
            DrawCircle(pin, city ? 6 : 4, Ink);
            DrawCircle(pin, city ? 4 : 2, color);
            DrawRect(box, p == selected ? new Color("782d26") : new Color(Ink, .9f));
            DrawRect(box, new Color(Gold, .7f), false, UI.Ui.Hair);
            Text(p.Name, box.Position + new Vector2(11, 20), city ? 16 : 14, p == selected ? Paper : color);
        }
        DrawRect(new Rect2(0, 0, Size.X, 62), new Color(Ink, .89f));
        DrawRect(new Rect2(0, Size.Y - 62, Size.X, 62), new Color(Ink, .78f));
        Text($"{(zoom > 22 ? selected.Name : "DÜNYA")}    ◆    {State.Year}", new(25, 39), 20, Gold);
        Text("Tekerlek ile yaklaş    ◆    Sürükleyerek kaydır    ◆    Çift tıkla odaklan", new(360, 38), 16, Paper);
        DrawRect(Back, Gold, false, UI.Ui.Hair);
        Text("İzmir’e dön    [M]", Back.Position + new Vector2(24, 26), 16, Gold);
        string info = selected == Places[0] ? $"Nüfus  {State.Population:N0}     Hazine  {State.Treasury:N0} akçe" :
            State.Cities.TryGetValue(selected.Id, out var c) ? $"Nüfus  {c.Residents:N0}     Hazine  {c.Treasury:N0} akçe" :
            State.Routes.FirstOrDefault(r => r.Id == selected.Id) is { } route ? $"Ticaret ağı    /    {route.Name}    /    {route.OpensYear}" : "";
        Text(selected.Name, new(25, Size.Y - 24), 19, Gold);
        Text(info, new(220, Size.Y - 24), 17, Paper);
        Text("●  Şehir", new(Size.X - 286, Size.Y - 24), 16, Gold);
        Text("●  Ticaret noktası", new(Size.X - 180, Size.Y - 24), 16, Paper);
    }
}
