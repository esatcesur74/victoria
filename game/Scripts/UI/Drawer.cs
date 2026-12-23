using System.Text.RegularExpressions;
using Godot;

namespace Victoria.UI;

/// Sets the plain labels of the drawer pages as a ledger: ruled headings, names on the left and figures on the right.
public static partial class Drawer
{

    [GeneratedRegex(@"^([^:·\n]{2,34}): (.{1,30})$")]
    private static partial Regex Entry();
    [GeneratedRegex(@"^([^:·\n]{2,30}) · ([+−\-%]?[\d][^·]{0,24})$")]
    private static partial Regex Figure();

    [GeneratedRegex(@"^(\p{L}[\p{L} ]{1,24}?) ([+−\-%]?\d[\d.,]*(?: [^\d\s]+){0,3})$")]
    private static partial Regex Measure();

    public static void Dress(Container page)
    {
        // A heading brings its own rule.
        Control? before = null;
        foreach (var child in page.GetChildren().OfType<Control>().Where(c => c.Visible))
        {
            if (before is HSeparator && (child is HSeparator || child is Label && child.GetThemeFontSize("font_size") >= 15)) before.Hide();
            before = child;
        }
        foreach (var child in page.GetChildren().ToArray())
        {
            if (child is OptionButton choice) choice.Alignment = HorizontalAlignment.Left;
            if (child is not Label { Visible: true } label || label.HasMeta("set")) continue;
            var size = label.GetThemeFontSize("font_size");
            var lines = label.Text.Split('\n');
            if (size >= 18 && lines.Length == 1) Replace(page, label, new Heading(Title(label.Text), true));
            else if (size >= 15 && lines.Length == 1 && !Figure().IsMatch(label.Text)) Replace(page, label, new Heading(label.Text, false));
            else if (lines.Any(l => Split(l) != null || lines.Length > 1 && Measures(l) != null))
            {
                var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                box.AddThemeConstantOverride("separation", 0);
                foreach (var line in lines)
                    if (Split(line) is var (name, value)) box.Add(new Fact(name, value));
                    else if (lines.Length > 1 && Measures(line) is { } several) foreach (var (part, amount) in several) box.Add(new Fact(part, amount));
                    else box.Add(Prose(line));
                Replace(page, label, box);
            }
            else
            {
                Ui.Style(label, "AR", Math.Max(15, size + 1), Ui.Dim, .92f, 0, false);
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            }
        }
    }

    private static Label Prose(string text)
    {
        var label = Ui.Text(text, "AR", 15, Ui.Dim, .92f, HorizontalAlignment.Left, 0, false);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    private static (string Name, string Value)? Split(string line)
    {
        var match = Entry().Match(line);
        if (!match.Success) match = Figure().Match(line);
        return match.Success ? (match.Groups[1].Value, match.Groups[2].Value) : null;
    }

    /// "Supply 1200 · Demand 759" holds two entries.
    private static (string Name, string Value)[]? Measures(string line)
    {
        var found = line.Split(" · ").Select(p => Measure().Match(p)).ToArray();
        return found.All(m => m.Success) ? found.Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToArray() : null;
    }

    /// Headings written in capitals read better as words.
    private static string Title(string text)
    {
        if (text != text.ToUpperInvariant()) return text;
        var lower = text.ToLowerInvariant();
        return lower.Length == 0 ? lower : char.ToUpperInvariant(lower[0]) + lower[1..];
    }

    private static void Replace(Container page, Label old, Control fresh)
    {
        if (!old.Name.ToString().StartsWith('@')) fresh.Name = old.Name; // a name given by the engine means nothing
        fresh.TooltipText = old.TooltipText;
        var index = old.GetIndex();
        page.RemoveChild(old);
        old.QueueFree();
        page.AddChild(fresh);
        page.MoveChild(fresh, index);
    }
}

/// A heading with a gold rule that runs out to the right edge.
public partial class Heading : Control, IPrinted
{
    public string Print => $"{major} {text}";
    private readonly string text;
    private readonly bool major;
    public Heading(string text, bool major)
    {
        (this.text, this.major) = (text, major);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new(0, major ? 40 : 30);
    }
    public override void _Draw()
    {
        var font = Ui.Font("AB");
        var size = major ? 21 : 17;
        var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var y = Size.Y - (major ? 12 : 9);
        DrawString(font, new(0, y), text, HorizontalAlignment.Left, Size.X, size, major ? Ui.GoldLight : Ui.Cream);
        var start = width + 14;
        if (start > Size.X - 30) return;
        var middle = Mathf.Round(y - size * .28f) + .5f;
        if (major) this.DrawDiamond(new(start + 3, middle), 7, Ui.Gold);
        DrawPolyline([new(start + (major ? 12 : 0), middle), new(Size.X, middle)], Ui.RuleColor.A(major ? .55f : .28f), Ui.Hair);
    }
}

/// One line of the ledger: name, dotted leader, figure.
public partial class Fact : Control, IPrinted
{
    public string Print => $"{tone} {name}\n{value}";
    private readonly string name, value;
    private readonly Color tone;
    public Fact(string name, string value, Color? tone = null)
    {
        (this.name, this.value) = (name, value);
        this.tone = tone ?? Ui.Cream;
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new(0, 25);
    }
    public override void _Draw()
    {
        Font left = Ui.Font("AR"), right = Ui.Font("FM");
        var figure = right.GetStringSize(value, HorizontalAlignment.Left, -1, 14).X;
        var label = left.GetStringSize(name, HorizontalAlignment.Left, -1, 16).X;
        DrawString(left, new(0, 18), name, HorizontalAlignment.Left, Size.X - figure - 10, 16, Ui.Dim);
        DrawString(right, new(Size.X - figure, 18), value, HorizontalAlignment.Left, -1, 14, tone);
        for (var x = label + 10; x < Size.X - figure - 8; x += 6) DrawRect(new(Mathf.Round(x), 17, 1, 1), Ui.Gold.A(.38f));
    }
}

/// The opening figures of a page, large and side by side.
public partial class Figures : HBoxContainer
{
    public Figures(params (string Name, string Value, Color? Tone)[] items)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 0);
        foreach (var (name, value, tone) in items)
        {
            var box = this.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
            box.AddThemeConstantOverride("separation", -2);
            box.Add(Ui.Text(value, "AB", 25, tone ?? Ui.Cream, 1, HorizontalAlignment.Center));
            box.Add(Ui.Text(name, "AI", 14, Ui.Dim, .8f, HorizontalAlignment.Center, 0, false));
        }
    }
}

/// Shares of an income as one bar with its legend underneath.
public partial class Shares : Control
{
    private static readonly Color[] Tones = [new("c9a465"), new("7f9a74"), new("a8553f"), new("6f8ba0"), new("8d7096"), new("a89878")];
    private readonly (string Name, double Value)[] items;
    public Shares(IEnumerable<(string Name, double Value)> source)
    {
        items = source.Where(i => i.Value > 0).OrderByDescending(i => i.Value).Take(Tones.Length).ToArray();
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new(0, items.Length == 0 ? 0 : 26 + items.Length * 24);
    }
    public override void _Draw()
    {
        var total = items.Sum(i => i.Value);
        var x = 0f;
        Font left = Ui.Font("AR"), right = Ui.Font("FM");
        for (var i = 0; i < items.Length; i++)
        {
            var (name, value) = items[i];
            var share = (float)(value / total);
            var width = share * Size.X;
            DrawRect(new(x, 6, Mathf.Max(1, width - 2), 8), Tones[i]);
            DrawRect(new(x, 6, Mathf.Max(1, width - 2), 3), new Color(1, 1, 1, .12f));
            x += width;
            var y = 38 + i * 24;
            this.DrawDiamond(new(6, y - 5), 8, Tones[i]);
            DrawString(left, new(20, y), name, HorizontalAlignment.Left, -1, 16, Ui.Dim);
            DrawString(right, new(0, y), $"{value:N0}", HorizontalAlignment.Right, Size.X - 60, 14, Ui.Cream);
            DrawString(right, new(0, y), $"{share * 100:0}%", HorizontalAlignment.Right, Size.X, 13, Ui.Dim.A(.7f));
        }
    }
}

/// A good on the market: name, its price over time, the price and how supply stands against demand.
public partial class GoodRow : GlowRow
{
    private readonly string good;
    private readonly double price, supply, demand;
    private readonly double[] history;
    public GoodRow(string good, double price, double supply, double demand, double[] history)
    {
        (this.good, this.price, this.supply, this.demand, this.history) = (good, price, supply, demand, history);
        CustomMinimumSize = new(0, 38);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TooltipText = $"{good}\nPrice {price:F2} · Supply {supply:F0} · Demand {demand:F0}";
    }
    public override void _Draw()
    {
        base._Draw();
        Font words = Ui.Font("AR"), figures = Ui.Font("FM");
        DrawString(words, new(6, 24), good, HorizontalAlignment.Left, 142, 17, Ui.Cream);
        var recent = history.TakeLast(52).ToArray();
        var change = recent.Length > 1 ? recent[^1] - recent[0] : 0;
        // Dear goods are red: the price is what the townspeople pay.
        var tone = Math.Abs(change) < price * .02 ? Ui.Dim : change > 0 ? Ui.Red : Ui.Green;
        if (recent.Length > 1)
        {
            double low = recent.Min(), high = Math.Max(recent.Max(), low + price * .08 + .01);
            var line = recent.Select((v, i) => new Vector2(154 + i * 112f / (recent.Length - 1), 30 - (float)((v - low) / (high - low)) * 21)).ToArray();
            for (var i = 1; i < line.Length; i++)
                DrawPolygon([line[i - 1], line[i], new(line[i].X, 33), new(line[i - 1].X, 33)], [tone.A(.2f), tone.A(.2f), tone.A(0), tone.A(0)]);
            DrawPolyline(line, tone, 1.4f, true);
        }
        DrawString(figures, new(272, 24), $"{price:F1}", HorizontalAlignment.Right, 54, 15, Ui.GoldLight);
        // The bar leans to the side that is stronger.
        const float middle = 404, half = 52;
        var lean = supply + demand <= 0 ? 0 : (float)((supply - demand) / Math.Max(supply, demand));
        DrawRect(new(middle - half, 12, half * 2, 5), Ui.Track.A(.7f));
        DrawRect(lean < 0 ? new(middle + half * lean, 12, -half * lean, 5) : new(middle, 12, half * lean, 5), lean < 0 ? Ui.Red : Ui.Green);
        DrawRect(new(middle, 9, 1, 11), Ui.GoldLight);
        DrawString(Ui.Font("FR"), new(middle - half, 31), $"{supply:N0} / {demand:N0}", HorizontalAlignment.Center, half * 2, 11, Ui.Dim.A(.8f));
        DrawLine(new(0, Size.Y - .5f), new(Size.X, Size.Y - .5f), Ui.RuleColor.A(.14f), Ui.Hair);
    }
}

/// An estate: portrait in a ring that fills with its satisfaction, and its share of the city's power.
public partial class EstateRow : Control
{
    public EstateRow(string name, string portrait, double satisfaction, double power, double strongest, Material mask)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new(0, 86);
        this.Add(new TextureRect { Texture = Ui.Tex(portrait), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Material = mask,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore }).At(9, 11, 56, 56);
        var tone = satisfaction < 35 ? Ui.Red : satisfaction < 55 ? Ui.Gold : Ui.Green;
        this.Add(new Ornament
        {
            Paint = o =>
            {
                Font figures = Ui.Font("FM"), words = Ui.Font("AI");
                o.DrawArc(new(37, 39), 32, 0, Mathf.Tau, 64, Ui.Track, 3, true);
                o.DrawArc(new(37, 39), 32, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)satisfaction / 100, 64, tone, 3, true);
                o.DrawString(Ui.Font("AB"), new(88, 24), name, HorizontalAlignment.Left, -1, 19, Ui.Cream);
                Bar(44, "Satisfaction", $"{satisfaction:0}", (float)satisfaction / 100, tone);
                Bar(64, "Power", $"{power:N0}", (float)(power / Math.Max(1, strongest)), Ui.Gold);
                o.DrawLine(new(88, 82.5f), new(Size.X, 82.5f), Ui.RuleColor.A(.18f), Ui.Hair);
                void Bar(float y, string title, string value, float share, Color color)
                {
                    o.DrawString(words, new(88, y + 4), title, HorizontalAlignment.Left, -1, 14, Ui.Dim.A(.85f));
                    o.DrawRect(new(174, y - 3, Size.X - 240, 5), Ui.Track.A(.7f));
                    o.DrawRect(new(174, y - 3, (Size.X - 240) * Mathf.Clamp(share, 0, 1), 5), color);
                    o.DrawString(figures, new(0, y + 4), value, HorizontalAlignment.Right, Size.X, 14, Ui.Cream);
                }
            }
        }).FullRect();
    }
}

/// A foreign market: whether the way is open, how long it takes and how much moves along it.
public partial class RouteRow : Control, IPrinted
{
    public string Print => $"{name} {open} {volume:N1} {busiest:N1} {delay}";
    private readonly string name;
    private readonly bool open;
    private readonly double volume, busiest;
    private readonly int delay;
    public RouteRow(string name, bool open, double volume, double busiest, int delay)
    {
        (this.name, this.open, this.volume, this.busiest, this.delay) = (name, open, volume, busiest, delay);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new(0, 50);
    }
    public override void _Draw()
    {
        var tone = open ? Ui.Green : Ui.Red;
        this.DrawDiamond(new(8, 18), 9, tone);
        DrawString(Ui.Font("AB"), new(24, 23), name, HorizontalAlignment.Left, 230, 17, open ? Ui.Cream : Ui.Dim);
        DrawString(Ui.Font("AI"), new(24, 41), open ? delay == 0 ? "Open · arrives within the week" : $"Open · {delay} weeks on the way" : "Closed", HorizontalAlignment.Left, -1, 14, open ? Ui.Dim.A(.8f) : Ui.Red);
        const float bar = 150;
        DrawString(Ui.Font("FM"), new(0, 23), $"{volume:N1}", HorizontalAlignment.Right, Size.X, 15, Ui.GoldLight);
        DrawRect(new(Size.X - bar, 34, bar, 4), Ui.Track.A(.7f));
        var share = (float)(volume / Math.Max(.01, busiest));
        DrawRect(new(Size.X - bar * share, 34, bar * share, 4), Ui.Gold);
        DrawLine(new(0, Size.Y - .5f), new(Size.X, Size.Y - .5f), Ui.RuleColor.A(.16f), Ui.Hair);
    }
}
