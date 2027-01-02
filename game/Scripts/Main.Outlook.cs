using Godot;
using Sim.Economy;
using Sim.Integration;

namespace Victoria;

// Whether the chest lasts until the harvest, and what can be cut when it does not.
public partial class Main
{
    private const int CostsShown = 4, SavingsShown = 4;

    private static string Akce(double sum) => $"{sum:N0} akçe";

    private void RefreshOutlook()
    {
        if (!state.Works.Enabled) return;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            budget.AddChild(label);
        }
        var weeks = CityWorks.WeeksToHarvest(state);
        var left = ChestOutlook.AtHarvest(state);
        var lines = ChestOutlook.Lines(state).ToList();
        budget.AddChild(Text($"Until the harvest · {(weeks == 1 ? "1 week" : $"{weeks} weeks")}", 18));
        budget.AddChild(new UI.Fact("In the chest today", $"{state.Treasury:N0}"));
        foreach (var (title, sum) in lines.Where(l => l.Sum < 0).Select(l => (l.Name, -l.Sum * weeks)))
            budget.AddChild(new UI.Fact(state.Works.Say(title), $"+{sum:N0}", UI.Ui.Green));
        var costs = lines.Where(l => l.Sum > 0).OrderByDescending(l => l.Sum).ToList();
        foreach (var cost in costs.Take(CostsShown)) budget.AddChild(new UI.Fact(state.Works.Say(cost.Name), $"−{cost.Sum * weeks:N0}"));
        if (costs.Count > CostsShown) budget.AddChild(new UI.Fact("Smaller costs", $"−{costs.Skip(CostsShown).Sum(l => l.Sum) * weeks:N0}"));
        if (ChestOutlook.Bills(state) is > 0 and var bills) budget.AddChild(new UI.Fact(state.Works.Say("Istanbul's share and other bills"), $"−{bills:N0}"));
        budget.AddChild(new UI.Fact(left < 0 ? "Missing at the harvest" : "Left at the harvest", left < 0 ? $"−{-left:N0}" : $"{left:N0}", left < 0 ? UI.Ui.Red : UI.Ui.GoldLight));
        var year = ChestOutlook.LastYear(state);
        Line(left < 0
            ? $"{Empty()} After that wages go unpaid, and your name suffers for it. Spend nothing that can wait."
            : $"You may spend up to {Akce(left)}. The chest shrinks every week until the harvest fills it again. That is normal.");
        if (left < 0)
        {
            foreach (var saving in ChestOutlook.Savings(state).Take(SavingsShown))
            {
                budget.AddChild(Button($"{state.Works.Say(saving.Title)} · +{Akce(saving.Weekly * Math.Min(weeks, 52))}", () => Act(saving.Command)));
                budget.AddChild(Aside(state.Works.Say(saving.Effect)));
            }
            budget.AddChild(Button("Ask an estate for a loan", () => ShowCouncil(true, "loans")));
        }
        if (year is null) return;
        var result = year.Came + year.Running + year.Chosen;
        budget.AddChild(Text($"The year {year.Year}", 18));
        budget.AddChild(new UI.Fact("Harvest and taxes", $"+{year.Came:N0}", UI.Ui.Green));
        budget.AddChild(new UI.Fact("What the city costs by itself", $"−{-year.Running:N0}"));
        budget.AddChild(new UI.Fact("What you ordered and answered", $"{year.Chosen:+#,0;−#,0;0}"));
        budget.AddChild(new UI.Fact("The year's result", $"{result:+#,0;−#,0;0}", result < 0 ? UI.Ui.Red : UI.Ui.Green));
        if (year.Came + year.Running < 0)
            Line("The city cost more than it earned, even without your orders. Fewer crews, guards and clerks help at once. Better fields and workshops help later.");
    }

    private static Label Aside(string text)
    {
        var label = UI.Ui.Text(text, "AI", 14, UI.Ui.Dim);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return label;
    }

    private string Empty() => ChestOutlook.Lasts(state) is var n && n < 1 ? "The chest is empty." : n == 1 ? "The chest is empty in one week." : $"The chest is empty in {n} weeks.";

    /// The side list warns only when the money does not reach the harvest. A chest that shrinks until then is no news.
    private (string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)? ChestEntry()
    {
        if (!ChestOutlook.Short(state)) return null;
        var lasts = ChestOutlook.Lasts(state);
        return ("The chest will not last", $"{Akce(-ChestOutlook.AtHarvest(state))} missing before the harvest", lasts < 1 ? "EMPTY NOW" : lasts >= CityWorks.WeeksToHarvest(state) ? "A BILL IS COMING" : $"EMPTY IN {lasts} {(lasts == 1 ? "WEEK" : "WEEKS")}",
            true, -1, () => Open("budget"));
    }

    private string ChestTip() => !state.Works.Enabled ? "Treasury in akçe · weekly change"
        : ChestOutlook.AtHarvest(state) is var left && left < 0 ? $"Treasury in akçe · weekly change\n{Akce(-left)} too little to reach the harvest"
        : $"Treasury in akçe · weekly change\n{Akce(left)} free to spend until the harvest";

    private async Task OutlookShots(Func<string, int, Task> shot)
    {
        Sim.Core.CommandHandler.Execute(state, new("construction_start"));
        for (var i = 0; i < 60; i++)
        {
            state.Paused = false;
            state.PendingEvent = null;
            new Sim.Core.TickRunner().Advance(state);
        }
        state.Dangers.Levels["raid"] = 2;
        state.Dangers.Levels["plague"] = 1;
        state.Works.Crews = 4;
        state.Standing.Orders["rumour"] = 0;
        Adopt(state);
        foreach (var (name, chest) in new[] { ("o1-enough", 140_000L), ("o2-short", 9_000L) })
        {
            state.Treasury = chest;
            promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
            Open(null);
            Refresh();
            Open("budget");
            ClosePrompt();
            await shot(name, 6);
        }
    }
}
