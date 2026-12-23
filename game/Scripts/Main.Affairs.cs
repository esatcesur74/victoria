using Godot;
using Sim.Integration;
using Victoria.UI;

namespace Victoria;

/// The affairs page of the drawer: everything the city can decide outside the decision cards, drawn from the simulation's register.
public partial class Main
{
    private VBoxContainer affairsPage = null!;
    private string affairGroup = Affairs.Decisions;
    private readonly Dictionary<string, bool> affairsOpen = [];
    private (int Week, int Orders, int Count) affairsWaiting = (-1, -1, 0);
    private int orders;

    private static bool Waits(Affair a) => a.Group == Affairs.Decisions && a.Id != "pledge";

    /// The number in wax on the menu; counted once a week and after each order.
    private int WaitingAffairs()
    {
        if (affairsWaiting.Week != state.Week || affairsWaiting.Orders != orders)
            affairsWaiting = (state.Week, orders, Affairs.All(state).Count(Waits));
        return affairsWaiting.Count;
    }

    private void RefreshAffairs()
    {
        Clear(affairsPage);
        AffairWords.Name(state);
        var all = Affairs.All(state);
        var groups = AffairWords.Groups.Where(g => all.Any(a => a.Group == g.Group)).ToArray();
        if (groups.Length == 0) { Line(affairsPage, "There is nothing to settle now."); return; }
        var chosen = Math.Max(0, Array.FindIndex(groups, g => g.Group == affairGroup));
        affairGroup = groups[chosen].Group;
        affairsPage.Add(new GroupRibbon([.. groups.Select(g => (g.Icon, g.Short, all.Count(a => a.Group == g.Group && Waits(a))))], chosen)
        {
            Picked = i =>
            {
                if (groups[i].Group == affairGroup) return;
                affairGroup = groups[i].Group;
                Sound.Play("page_1", -10);
                Turn();
                ((ScrollContainer)pageScrolls["affairs"]).ScrollVertical = 0;
            }
        });
        var shown = all.Where(a => a.Group == affairGroup).OrderBy(a => a.Deadline == 0 ? int.MaxValue : a.Deadline).ToArray();
        var brief = shown.Sum(a => a.Actions.Count(x => !AffairWords.Never(x.Blocker)) + 2) <= 14;
        foreach (var affair in shown) ShowAffair(affair, affairsOpen.GetValueOrDefault(affair.Id, brief || affair.Deadline > 0));
    }

    private void Turn() { stalePages.Add("affairs"); BuildPage("affairs"); }

    private void ShowAffair(Affair affair, bool open)
    {
        string Say(string text) => AffairWords.Say(state, affair, text);
        var weeks = affair.Deadline - state.Week;
        var choices = affair.Actions.Count(a => !AffairWords.Never(a.Blocker));
        var note = affair.Deadline > 0 ? weeks <= 1 ? "last week" : $"{weeks} weeks left" : open || choices == 0 ? "" : choices == 1 ? "1 choice" : $"{choices} choices";
        var head = affairsPage.Add(new AffairHead(Say(affair.Title), Say(affair.Summary).Split(". ")[0].TrimEnd('.') + ".", note, affair.Deadline > 0 && weeks <= 4, open));
        head.Pressed += () => { affairsOpen[affair.Id] = !open; Sound.Play("slip", -8); Turn(); };
        if (!open) return;
        Line(affairsPage, Say(affair.Summary));
        foreach (var line in affair.Lines)
            foreach (var part in line.Split(" · ")) Line(affairsPage, AffairWords.Entry(Say(part)));
        var actions = affair.Actions.Where(a => !AffairWords.Never(a.Blocker)).ToArray();
        var reasons = actions.Select(a => Why(a.Blocker) ?? "").ToArray();
        // When one obstacle stands before every choice it is told once.
        var common = reasons.Length > 1 && reasons[0] != "" && reasons.All(r => r == reasons[0]);
        if (common)
        {
            Line(affairsPage, reasons[0], 15, "AI", new Color("d99a7c"));
            affairsPage.GetChild(-1).SetMeta("set", true); // keeps its own colour when the page is dressed
        }
        foreach (var (action, reason) in actions.Zip(reasons).OrderBy(a => a.Second != ""))
        {
            var parts = Say(action.Label).Split(" · ", 2);
            // "100 (laws pass faster)": the price stays in its column, the rest is told when the row is touched.
            var told = "";
            if (parts.Length > 1 && parts[1].EndsWith(')') && parts[1].IndexOf(" (", StringComparison.Ordinal) is > 0 and var cut)
                (parts[1], told) = (parts[1][..cut], char.ToUpperInvariant(parts[1][cut + 2]) + parts[1][(cut + 3)..^1] + ".\n");
            var estate = new[] { action.Command.Target, action.Command.Choice }.SelectMany(t => (t ?? "").Split(':')).FirstOrDefault(state.Defs.Estates.ContainsKey);
            var row = affairsPage.Add(new OrderRow(action.Command.ToString(), parts[0], parts.Length > 1 ? AffairWords.Price(parts[1]) : "", common ? "" : reason, action.Blocker != null,
                estate == null ? "" : $"Portraits/{Lexicon.Portrait(estate)}.png", CircleMask));
            var command = action.Command;
            row.Pressed += () => Act(command);
            if (action.Blocker == null && state.Works.Enabled)
                row.Felt = () => told + (Sim.Politics.Echo.Preview(state, [command]) is { Length: > 0 } moved
                    ? "The estates will say:\n" + string.Join("\n", moved.Select(m => $"{(m.Points > 0 ? "+" : "−")}{Math.Abs(m.Points):0.#}  {Lexicon.Estate(m.Estate, state.Defs)}")) : "No estate minds.");
        }
        affairsPage.Add(new Control { CustomMinimumSize = new(0, 10), MouseFilter = MouseFilterEnum.Ignore });
    }
}
