using Godot;

namespace Victoria.UI;

/// The groups of the affairs page as a row of engraved signs, with the waiting ones counted in wax.
public partial class GroupRibbon : Control, IPrinted
{
    public string Print => $"{chosen} {string.Join(",", items.Select(i => $"{i.Icon}{i.Waiting}"))}";
    public Action<int>? Picked;
    private readonly (string Icon, string Name, int Waiting)[] items;
    private readonly int chosen;
    private int over = -1;
    private float Step => Size.X / items.Length;

    public GroupRibbon((string Icon, string Name, int Waiting)[] items, int chosen)
    {
        (this.items, this.chosen) = (items, chosen);
        CustomMinimumSize = new(0, 74);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseExited += () => { over = -1; QueueRedraw(); };
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouse mouse)
        {
            var at = Mathf.Clamp((int)(mouse.Position.X / Step), 0, items.Length - 1);
            if (at != over) { over = at; TooltipText = items[at].Name; QueueRedraw(); }
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); Picked?.Invoke(over); }
    }

    public override void _Draw()
    {
        for (var i = 0; i < items.Length; i++)
        {
            var (icon, name, waiting) = items[i];
            var on = i == chosen;
            var side = on ? 34f : 27f;
            var middle = new Vector2(Step * (i + .5f), 24);
            if (on) this.DrawGlow(new(Step * i, 0, Step, 66), .2f, false);
            DrawTextureRect(Ui.Tex($"Icons/{icon}.png"), new(middle - new Vector2(side, side) / 2, new(side, side)), false, new(1, 1, 1, on || i == over ? 1 : .55f));
            DrawString(Ui.Font(on ? "AB" : "AR"), new(Step * i - 10, 59), name, HorizontalAlignment.Center, Step + 20, on ? 15 : 13, on ? Ui.GoldLight : Ui.Dim.A(i == over ? 1 : .75f));
            if (waiting == 0) continue;
            var seal = middle + new Vector2(17, -13);
            DrawCircle(seal, 8.5f, new("e0b878"));
            DrawCircle(seal, 7.5f, new("8e2a2c"));
            DrawString(Ui.Font("FS"), seal + new Vector2(-8, 3.5f), waiting.ToString(), HorizontalAlignment.Center, 16, 10, new("fff3d8"));
        }
        var y = Size.Y - 4.5f;
        var peak = Step * (chosen + .5f);
        DrawPolyline([new(0, y), new(peak - 8, y)], Ui.RuleColor.A(.4f), Ui.Hair);
        DrawPolyline([new(peak + 8, y), new(Size.X, y)], Ui.RuleColor.A(.4f), Ui.Hair);
        this.DrawDiamond(new(peak, y), 8, Ui.Gold);
    }
}

/// The head of one affair: its title, how long it waits, and its first words while it is folded.
public partial class AffairHead : GlowRow, IPrinted
{
    public string Print => $"{title}\n{words}\n{note}\n{urgent}{open}";
    private readonly string title, words, note;
    private readonly bool urgent, open;

    public AffairHead(string title, string words, string note, bool urgent, bool open)
    {
        (this.title, this.words, this.note, this.urgent, this.open) = (title, words, note, urgent, open);
        CustomMinimumSize = new(0, open ? 38 : 58);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    public override void _Draw()
    {
        base._Draw();
        Font heading = Ui.Font("AB"), small = Ui.Font("AI");
        var arrow = new Vector2(9, 21);
        DrawColoredPolygon(open ? [arrow + new Vector2(-5, -3), arrow + new Vector2(5, -3), arrow + new Vector2(0, 4)]
                                : [arrow + new Vector2(-3, -5), arrow + new Vector2(4, 0), arrow + new Vector2(-3, 5)], Ui.Gold);
        var right = note == "" ? 0 : small.GetStringSize(note, HorizontalAlignment.Left, -1, 15).X;
        DrawString(heading, new(24, 27), title, HorizontalAlignment.Left, Size.X - right - 40, 19, open || IsHovered() ? Ui.GoldLight : Ui.Cream);
        if (note != "") DrawString(small, new(Size.X - right, 26), note, HorizontalAlignment.Left, -1, 15, urgent ? new("e08a6c") : Ui.Dim.A(.8f));
        if (!open) DrawString(small, new(24, 47), words, HorizontalAlignment.Left, Size.X - 34, 14, Ui.Dim.A(.8f));
        DrawLine(new(0, Size.Y - .5f), new(Size.X, Size.Y - .5f), Ui.RuleColor.A(open ? .4f : .16f), Ui.Hair);
    }
}

/// One thing the player may order: what it does on the left, its price on the right, and the obstacle beneath when there is one.
public partial class OrderRow : GlowRow, IPrinted
{
    public string Print => $"{key}\n{label}\n{price}\n{reason}\n{Disabled}{portrait}";
    private const int Indent = 36;
    private readonly string key, label, price, reason, portrait;
    private readonly float top;
    /// What the estates think of it; worked out only when the pointer rests on the row.
    public Func<string>? Felt;
    private string? felt;
    public override string _GetTooltip(Vector2 atPosition) => felt ??= Felt?.Invoke() ?? "";

    public OrderRow(string key, string label, string price, string reason, bool blocked, string portrait, Material mask)
    {
        (this.key, this.label, this.price, this.reason, this.portrait) = (key, label, price, reason, portrait);
        Disabled = blocked;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseDefaultCursorShape = blocked ? CursorShape.Arrow : CursorShape.PointingHand;
        var width = 470 - Indent - (price == "" ? 0 : Ui.Font("FM").GetStringSize(price, HorizontalAlignment.Left, -1, 14).X + 14);
        top = Ui.Font("AR").GetMultilineStringSize(label, HorizontalAlignment.Left, width, 17).Y;
        CustomMinimumSize = new(0, Math.Max(portrait == "" ? 0 : 40, top + 14 + (reason == "" ? 0 : 17)));
        if (portrait == "") return;
        this.Add(new TextureRect { Texture = Ui.Tex(portrait), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Material = mask, Modulate = new(1, 1, 1, blocked ? .45f : 1),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore }).At(2, 6, 28, 28);
    }

    public override void _Draw()
    {
        base._Draw();
        Font words = Ui.Font("AR"), figures = Ui.Font("FM");
        var on = IsHovered() && !Disabled;
        var alpha = Disabled ? .5f : 1;
        var y = reason == "" ? (Size.Y - top) / 2 : 6;
        if (portrait == "") this.DrawDiamond(new(15, y + 11), on ? 9 : 7, Ui.Gold.A(Disabled ? .35f : 1));
        var cost = price == "" ? 0 : figures.GetStringSize(price, HorizontalAlignment.Left, -1, 14).X;
        DrawMultilineString(words, new(Indent, y + 16), label, HorizontalAlignment.Left, Size.X - Indent - (cost > 0 ? cost + 14 : 0), 17, -1, (on ? new("fff3d8") : Ui.Cream).A(alpha));
        if (cost > 0) DrawString(figures, new(Size.X - cost - 2, y + 16), price, HorizontalAlignment.Left, -1, 14, Ui.GoldLight.A(alpha));
        if (reason != "") DrawString(Ui.Font("AI"), new(Indent, y + top + 11), reason, HorizontalAlignment.Left, Size.X - Indent, 13, new Color("d99a7c").A(.85f));
        DrawLine(new(Indent, Size.Y - .5f), new(Size.X, Size.Y - .5f), Ui.RuleColor.A(.12f), Ui.Hair);
    }
}
