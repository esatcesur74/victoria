using Godot;

namespace Victoria.UI;

/// A button of the drawer whose action can be renewed while the player points at it or presses it.
public partial class Choice : Button
{
    public Action? Clicked;
    /// Set when the button carries more than text and action; such a button is always built again.
    public bool Unique;
    public Choice() => Pressed += () => Clicked?.Invoke();
}

/// An entry that draws itself; Print holds everything it shows.
public interface IPrinted { string Print { get; } }

/// Brings a page on screen up to date with a freshly built copy of it. Placing a node on screen costs far
/// more than building it, so the entries that still read the same stay and only the others change.
public static class Revision
{
    private const int Reach = 24;

    public static void Apply(Container shown, Container fresh)
    {
        var old = shown.GetChildren().OfType<Control>().ToArray();
        var next = fresh.GetChildren().OfType<Control>().ToArray();
        var keeps = new Control?[next.Length];
        var from = 0;
        for (var i = 0; i < next.Length; i++)
            for (var j = from; j < Math.Min(old.Length, from + Reach); j++)
                if (Same(old[j], next[i])) { keeps[i] = old[j]; from = j + 1; break; }
        var kept = keeps.OfType<Control>().ToHashSet();
        foreach (var gone in old)
            if (!kept.Contains(gone)) { shown.RemoveChild(gone); gone.QueueFree(); }
        for (var i = 0; i < next.Length; i++)
        {
            fresh.RemoveChild(next[i]);
            if (keeps[i] is { } stays) { Renew(stays, next[i]); next[i].Free(); continue; }
            shown.AddChild(next[i]);
            if (i < shown.GetChildCount() - 1) shown.MoveChild(next[i], i);
        }
    }

    private static bool Same(Control a, Control b)
    {
        if (a.GetType() != b.GetType() || a.Visible != b.Visible || a.TooltipText != b.TooltipText
            || a.CustomMinimumSize != b.CustomMinimumSize || a.SizeFlagsHorizontal != b.SizeFlagsHorizontal) return false;
        string first = a.Name, second = b.Name;
        // Names given by the engine start with @ and differ between two copies of the same entry.
        if (first != second && !(first.StartsWith('@') && (second == "" || second.StartsWith('@')))) return false;
        switch (a)
        {
            case IPrinted x: return x.Print == ((IPrinted)b).Print;
            case HSeparator: return true;
            case Label x:
                var y = (Label)b;
                return x.Text == y.Text && x.HorizontalAlignment == y.HorizontalAlignment && x.AutowrapMode == y.AutowrapMode
                    && x.GetThemeFontSize("font_size") == y.GetThemeFontSize("font_size")
                    && x.GetThemeColor("font_color") == y.GetThemeColor("font_color") && x.GetThemeFont("font") == y.GetThemeFont("font");
            case Choice x:
                var z = (Choice)b;
                return !x.Unique && !z.Unique && x.Text == z.Text && x.Disabled == z.Disabled && x.ToggleMode == z.ToggleMode && x.ButtonPressed == z.ButtonPressed;
            case VBoxContainer or HBoxContainer or MarginContainer or FlowContainer or GridContainer:
                var count = a.GetChildCount();
                if (count != b.GetChildCount()) return false;
                for (var i = 0; i < count; i++)
                    if (a.GetChild(i) is not Control p || b.GetChild(i) is not Control q || !Same(p, q)) return false;
                return true;
            default: return false;
        }
    }

    /// The buttons that stay act on the state of the new copy.
    private static void Renew(Node stays, Node copy)
    {
        if (stays is Choice a) a.Clicked = ((Choice)copy).Clicked;
        else if (stays is Container)
            for (var i = 0; i < stays.GetChildCount(); i++) Renew(stays.GetChild(i), copy.GetChild(i));
    }
}
