using Godot;
using Sim.Core;
using Sim.Economy;
using Victoria.UI;

namespace Victoria;

/// The construction game around the simulation's CityWorks: the builders' page, the quay card and
/// what they add to the ledger. Nothing here shows unless the game was started with scarce money.
public partial class Main
{
    private BuildScreen build = null!;

    private void BuildWorks()
    {
        build = hud.Add(new BuildScreen { State = state, Visible = false });
        hud.MoveChild(build, 0);
        build.Closed = () => ShowBuild(false);
        build.Order = Act;
        build.Quay = ShowQuay;
    }

    private void ShowBuild(bool visible, string def = "")
    {
        if (visible) ShowFamily(false);
        Cover(build, visible);
        if (visible) build.Open(def);
    }

    /// A new game starts with little money and the builders' page. The merchant houses need Izmir's neighbours.
    private static bool BeginWorks(SimState fresh)
    {
        if (!CityWorks.Styles.ContainsKey(fresh.CityId) || fresh.Week != 0 || !fresh.Features.Trade || !fresh.Features.Storage || !fresh.Features.Politics) return false;
        CommandHandler.Execute(fresh, new("construction_start"));
        if (fresh.CityId == "izmir_1600") CommandHandler.Execute(fresh, new("houses_start"));
        return true;
    }

    /// The offers for the quay, with the harbour in sight above them.
    private void ShowQuay()
    {
        ClosePrompt();
        ShowBuild(false);
        ShowFamily(false);
        ShowMap(false);
        Open(null);
        var card = new QuayCard { State = state, ZIndex = 20 };
        card.Choose = path =>
        {
            ClosePrompt();
            Act(new("quay", Choice: path));
        };
        card.Later = () => { ClosePrompt(); Refresh(); };
        promptCard = card;
        leftPanel.Visible = false;
        AddChild(card);
        Motion.Show(card, Vector2.Zero, new(0, 26));
    }

    /// Pictures of the construction game: the first page, a work under way, the quay and the yearly cards.
    private async Task WorksShots(Func<string, int, Task> shot)
    {
        var before = state;
        var fresh = SimState.Create(DefsFor("izmir_1600"));
        BeginWorks(fresh);
        Adopt(fresh);
        ShowBuild(true);
        await shot("w1-build-first", 8);
        CommandHandler.Execute(state, new("build", "water_mill", Choice: "merchants"));
        CommandHandler.Execute(state, new("build", "wheat_farm", Choice: "city"));
        CommandHandler.Execute(state, new("build", "olive_grove_press", Choice: "city"));
        void Weeks(int n)
        {
            for (var i = 0; i < n; i++)
            {
                state.PendingEvent = null;
                state.Paused = false;
                runner.Advance(state);
            }
            state.PendingEvent = null;
            state.Paused = true;
        }
        Weeks(9);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        ShowBuild(true, "wheat_farm");
        Refresh();
        await shot("w2-build-under-way", 8);
        ShowBuild(true, "bakery");
        await shot("w3-build-bakery", 8);
        ShowBuild(false);
        await shot("w4-hud", 2);
        ShowQuay();
        await shot("w5-quay", 2);
        ClosePrompt();
        CommandHandler.Execute(state, new("quay", Choice: "venice"));
        Weeks(30);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        Refresh();
        if (PendingPrompts().FirstOrDefault(p => p.Key.StartsWith("works-claim")) is { } claim) { ShowPrompt(claim); await shot("w6-claim", 2); }
        ClosePrompt();
        Weeks(state.Works.Began + 53 - state.Week);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        Refresh();
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("works-year")));
        await shot("w7-year", 2);
        ClosePrompt();
        ShowBuild(true);
        await shot("w8-build-chapter", 8);
        ShowBuild(false);
        state.Works.ChaptersDone = 1;
        ShowPrompt(PendingPrompts().First(p => p.Key == "works-path"));
        await shot("w9-path", 2);
        ClosePrompt();
        // The same game in the words and faces of another city.
        var abroad = SimState.Create(DefsFor("isfahan_1600"));
        BeginWorks(abroad);
        Adopt(abroad);
        ShowBuild(true);
        await shot("w10-isfahan", 8);
        ShowBuild(false);
        Weeks(9);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        ShowQuay();
        await shot("w11-caravanserai", 2);
        ClosePrompt();
        Adopt(before);
    }

    /// What the builders and the city's current aim add to the ledger.
    private IEnumerable<(string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)> WorkEntries()
    {
        var works = state.Works;
        if (!works.Enabled) yield break;
        if (works.CurrentTask is { } task && state.Week < works.Began + 53)
            yield return (works.Say(task.Title), "Your first year", $"{works.TasksDone.Count} OF {CityWorks.Tasks.Length}", false, (double)works.TasksDone.Count / CityWorks.Tasks.Length,
                () => { if (task.Id == "quay" && works.QuayPending(state)) ShowQuay(); else ShowBuild(true); });
        else if (works.CurrentChapter(state) is { } chapter)
        {
            var goals = works.Goals(state, chapter.Id);
            yield return (works.Say(chapter.Title), goals.OrderBy(g => g.Now / g.Target).First().Text, $"{goals.Count(g => g.Now >= g.Target)} OF {goals.Length} MET", false,
                goals.Average(g => Math.Clamp(g.Now / g.Target, 0, 1)), () => ShowBuild(true));
        }
        if (works.Active.FirstOrDefault() is { } first)
        {
            var more = works.Active.Count() - 1;
            var weeks = Math.Max(1, first.Due - state.Week);
            yield return (BuildScreen.WorkName(first.DefId), more == 0 ? "Under construction" : $"and {more} more under construction or waiting", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", false,
                1 - first.Left / CityWorks.Plan(first.DefId)!.Weeks, () => ShowBuild(true, first.DefId));
        }
        else if (works.Shortages(state).FirstOrDefault() is { } worst)
            yield return ("The crews are idle", $"{En(state.Defs.Goods[worst.Good].Name)}: only {worst.Met * 100:0}% of what the city needs", "BUILD", worst.Met < CityWorks.SevereLine, -1, () => ShowBuild(true));
    }
}
