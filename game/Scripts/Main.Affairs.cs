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
        var brief = shown.Sum(a => a.Actions.Length + 2) <= 14;
        foreach (var affair in shown) ShowAffair(affair, affairsOpen.GetValueOrDefault(affair.Id, brief || affair.Deadline > 0));
    }

    private void Turn() { stalePages.Add("affairs"); BuildPage("affairs"); }

    private void ShowAffair(Affair affair, bool open)
    {
        string Say(string text) => AffairWords.Say(state, affair, text);
        var weeks = affair.Deadline - state.Week;
        var note = affair.Deadline > 0 ? weeks <= 1 ? "last week" : $"{weeks} weeks left" : open || affair.Actions.Length == 0 ? "" : affair.Actions.Length == 1 ? "1 choice" : $"{affair.Actions.Length} choices";
        var head = affairsPage.Add(new AffairHead(Say(affair.Title), Say(affair.Summary), note, affair.Deadline > 0 && weeks <= 4, open));
        head.Pressed += () => { affairsOpen[affair.Id] = !open; Sound.Play("slip", -8); Turn(); };
        if (!open) return;
        Line(affairsPage, Say(affair.Summary));
        foreach (var line in affair.Lines)
            foreach (var part in line.Split(" · ")) Line(affairsPage, Say(part));
        var reasons = affair.Actions.Select(a => Why(a.Blocker) ?? "").ToArray();
        // When one obstacle stands before every choice it is told once.
        var common = reasons.Length > 1 && reasons[0] != "" && reasons.All(r => r == reasons[0]);
        if (common) Line(affairsPage, reasons[0], 14, "AI", new Color("d99a7c"));
        foreach (var (action, reason) in affair.Actions.Zip(reasons).OrderBy(a => a.Second != ""))
        {
            var parts = Say(action.Label).Split(" · ", 2);
            var estate = new[] { action.Command.Target, action.Command.Choice }.SelectMany(t => (t ?? "").Split(':')).FirstOrDefault(state.Defs.Estates.ContainsKey);
            var row = affairsPage.Add(new OrderRow(action.Command.ToString(), parts[0], parts.Length > 1 ? parts[1] : "", common ? "" : reason, action.Blocker != null,
                estate == null ? "" : $"Portraits/{Lexicon.Portrait(estate)}.png", CircleMask));
            var command = action.Command;
            row.Pressed += () => Act(command);
        }
        affairsPage.Add(new Control { CustomMinimumSize = new(0, 10), MouseFilter = MouseFilterEnum.Ignore });
    }
}
