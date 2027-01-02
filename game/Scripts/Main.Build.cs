using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;
using Victoria.UI;

namespace Victoria;

/// The construction game around the simulation's CityWorks: the builders' page, the world outside and
/// what they add to the ledger. Nothing here shows unless the game was started with scarce money.
public partial class Main
{
    private BuildScreen build = null!;
    private AbroadScreen abroad = null!;
    private CouncilScreen council = null!;

    private void BuildWorks()
    {
        build = hud.Add(new BuildScreen { State = state, Visible = false });
        hud.MoveChild(build, 0);
        build.Closed = () => ShowBuild(false);
        build.Order = Act;
        build.Abroad = good => ShowAbroad(true, "", good);
        build.Lead = OpenTask;
        build.Council = (kind, id) => ShowCouncil(true, kind, id);
        abroad = hud.Add(new AbroadScreen { State = state, Visible = false });
        hud.MoveChild(abroad, 0);
        abroad.Closed = () => ShowAbroad(false);
        abroad.Order = Act;
        abroad.Build = def => ShowBuild(true, def);
        council = hud.Add(new CouncilScreen { State = state, Visible = false });
        hud.MoveChild(council, 0);
        council.Closed = () => ShowCouncil(false);
        council.Order = Act;
        council.ToAffairs = group => { ShowCouncil(false); affairGroup = group; stalePages.Add("affairs"); Open("affairs"); };
        council.Abroad = good => ShowAbroad(true, "", good);
        council.Build = def => ShowBuild(true, def);
        council.Shown = page => Shown("council/" + page);
    }

    private void ShowCouncil(bool visible, string kind = "", string id = "")
    {
        if (visible) { ShowFamily(false); ShowBuild(false); ShowAbroad(false); }
        Cover(council, visible);
        if (visible) council.Open(kind, id);
    }

    private void ShowBuild(bool visible, string def = "")
    {
        if (visible) { ShowFamily(false); ShowAbroad(false); ShowCouncil(false); }
        Cover(build, visible);
        if (visible) build.Open(def);
    }

    /// The task the first year asks for now, if there is one.
    private WorkTask? FirstTask => state.Works.Enabled && state.Week < state.Works.Began + 53 ? state.Works.CurrentTask : null;

    /// Where the task of the first year is done.
    private void OpenTask(WorkTask task)
    {
        switch (task.Id)
        {
            case "study": ShowCouncil(true, "study"); break;
            case "council": ShowCouncil(true, "law"); break;
            case "rival": ShowAbroad(true, "town:"); break;
            case "yard": ShowAbroad(true, state.Abroad.Partners.Where(p => state.Abroad.IsOpen(state, p.Id) && p.Lots.Any(l => l.Good == "iron")).OrderBy(p => state.Abroad.Rank(state, p.Id)).FirstOrDefault()?.Id ?? ""); break;
            case "abroad": ShowAbroad(true); break;
            default: ShowBuild(true); break;
        }
    }

    private void ShowAbroad(bool visible, string country = "", string good = "")
    {
        if (visible) { ShowFamily(false); ShowBuild(false); ShowCouncil(false); }
        Cover(abroad, visible);
        if (visible) abroad.Open(country, good);
    }

    /// A new game starts with little money and the builders' page. The merchant houses need Izmir's neighbours.
    private static bool BeginWorks(SimState fresh)
    {
        if (!CityWorks.Styles.ContainsKey(fresh.CityId) || fresh.Week != 0 || !fresh.Features.Trade || !fresh.Features.Storage || !fresh.Features.Politics) return false;
        CommandHandler.Execute(fresh, new("construction_start"));
        if (fresh.CityId == "izmir_1600") CommandHandler.Execute(fresh, new("houses_start"));
        return true;
    }

    /// Pictures of the construction game: the first page, a work under way, and the yearly cards.
    private async Task HoldingShots(Func<string, int, Task> shot)
    {
        CommandHandler.Execute(state, new("construction_start"));
        (state.Week, state.Treasury) = (Sim.Trade.ForeignMarkets.HoldingWeek + 40, 240_000);
        foreach (var p in state.Abroad.Partners) { state.Diplomacy.Influence[p.Id] = 72; p.NextSale = state.Week + 9; }
        Adopt(state);
        ShowAbroad(true, "venice:share");
        await shot("h1-offers", 8);
        CommandHandler.Execute(state, new("abroad", "venice", Choice: "hold:iron"));
        ShowAbroad(true, "venice:share");
        await shot("h2-owned", 8);
        ShowAbroad(false);
        state.Abroad.Tale = new() { Id = "vein", Land = "venice", Deadline = state.Week + 8 };
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("holding:")));
        await shot("h3-letter", 4);
        ClosePrompt();
        state.Abroad.Tale = null;
        state.Diplomacy.Influence["venice"] = 28;
        state.Abroad.Holdings[0].TakenAt = state.Week + 24;
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("holding-threat")));
        await shot("h4-threat", 4);
        ClosePrompt();
        ShowAbroad(true, "venice:share");
        await shot("h5-threatened", 8);
        ShowAbroad(false);
    }

    /// What a growing city outgrows: the card, and the burden on the Affairs page.
    private async Task GrowthShots(Func<string, int, Task> shot)
    {
        CommandHandler.Execute(state, new("construction_start"));
        (state.Week, state.Treasury) = (1_400, 240_000);
        Adopt(state);
        state.Pops[0].Size += 8_600 - state.Population;
        state.Pains.Answers["streets"] = "leave";
        state.Pains.Since["streets"] = state.Week - 200;
        (state.Pains.Asking, state.Pains.Deadline) = ("suburb", state.Week + 10);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("pain:")));
        await shot("h6-growing", 4);
        ClosePrompt();
        council.ToAffairs?.Invoke(Sim.Integration.Affairs.Province);
        await shot("h7-burden", 8);
        state.Pains.Asking = "";
        state.Abroad.Dare = new() { Id = "insult", Town = "aleppo", Country = "venice", Deadline = state.Week + 6 };
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("rival-town")));
        await shot("h8-late", 4);
        ClosePrompt();
        state.Abroad.Dare = null;
        Open(null);
        (state.Outskirts.Asking, state.Outskirts.Deadline) = ("what", state.Week + 12);
        state.Outskirts.Drawn = ["harbour", "gardens", "learned"];
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("outskirts:")));
        await shot("h9-ground", 8);
        ClosePrompt();
        state.Outskirts.Asking = "harbour";
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("outskirts:")));
        await shot("h10-builders", 4);
        ClosePrompt();
        state.Outskirts.Asking = "";
        (state.Coffers.Asking, state.Coffers.Sum, state.Coffers.Deadline) = ("alchemist", 21_000, state.Week + 6);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("coffers")));
        await shot("h11-visitor", 4);
        ClosePrompt();
        state.Coffers.Asking = "";
        state.Shops.Trades["weaver"] = new() { Year = 214_000 };
        state.Shops.Trades["water_mill"] = new() { Year = 96_000, Rule = "own", Since = state.Week - 260 };
        (state.Shops.Asking, state.Shops.Deadline) = ("weaver", state.Week + 8);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("shops:")));
        await shot("h12-trade", 4);
        ClosePrompt();
        state.Shops.Asking = "";
        // A letter that may be left to a clerk, and the clerk who made something of it.
        state.Works.Began = state.Week - Sim.Integration.Standing.FirstWeek - 1;
        state.Rumours.Live.Add(new() { Id = "veba", Started = state.Week, Until = state.Week + 12 });
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("rumour:")));
        await shot("h13-letter", 4);
        ClosePrompt();
        state.Standing.Orders["petition"] = 0;
        state.Standing.Orders["court"] = Sim.Integration.Standing.Ignore;
        (state.Standing.Asking, state.Standing.Deadline) = ("petition", state.Week + 8);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("standing:")));
        await shot("h14-clerk", 4);
        ClosePrompt();
        council.ToAffairs?.Invoke(Sim.Integration.Affairs.Province);
        await shot("h15-orders", 8);
    }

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
        CommandHandler.Execute(state, new("abroad", "venice", 2, "order:iron"));
        CommandHandler.Execute(state, new("abroad", "london", 4, "order:tools"));
        CommandHandler.Execute(state, new("abroad", "marseille", Choice: "gift"));
        Weeks(6);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        Refresh();
        ShowAbroad(true, "london");
        await shot("w12-country", 8);
        ShowAbroad(true, "golconda");
        await shot("w13-shore", 8);
        state.Treasury += 20_000;
        CommandHandler.Execute(state, new("abroad", "guinea", Choice: "sail:strong"));
        Weeks(9);
        ShowAbroad(true, "guinea");
        await shot("w18-voyage", 8);
        state.Treasury += 5_000;
        state.Diplomacy.Influence["venice"] = 74;
        ShowAbroad(true, "venice:pacts");
        await shot("w27-treaties", 8);
        CommandHandler.Execute(state, new("abroad", "venice", Choice: "pact:supply"));
        ShowAbroad(true, "venice:pacts");
        await shot("w28-treaty", 8);
        ShowAbroad(true, ForeignMarkets.Baltic);
        await shot("w31-baltic", 8);
        ShowAbroad(true, "town:aleppo");
        await shot("w29-rival", 8);
        state.Abroad.Dare = new() { Id = "fire", Town = "sidon", Country = "marseille", Deadline = state.Week + 6 };
        ShowAbroad(false);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("rival-town")));
        await shot("w30-rival-card", 2);
        ClosePrompt();
        ShowAbroad(true, "", "tools");
        await shot("w14-goods", 8);
        ShowAbroad(true, "", "salt");
        await shot("w15-goods-salt", 8);
        ShowAbroad(false);
        ShowBuild(true, "smith");
        await shot("w16-build-smith", 8);
        ShowBuild(true, "wheat_farm:ways");
        await shot("w20-ways", 8);
        ShowCouncil(true, "people");
        await shot("w21-people", 8);
        CommandHandler.Execute(state, new("law", Choice: "propose:leases"));
        Weeks(5);
        ShowCouncil(true, "law", "leases");
        await shot("w22-law", 8);
        ShowCouncil(true, "law", "open");
        await shot("w23-law-open", 8);
        CommandHandler.Execute(state, new("study", "schools", 1));
        ShowCouncil(true, "study", "forge");
        await shot("w24-knowledge", 8);
        ShowCouncil(false);
        state.Works.Classes.Single(c => c.Id == "hands").Anger = .8;
        Weeks(1);
        if (PendingPrompts().FirstOrDefault(p => p.Key.StartsWith("works-demand")) is { } demand) { ShowPrompt(demand); await shot("w25-demand", 2); ClosePrompt(); }
        for (var i = 0; i < 30 && state.Divan.Matter == ""; i++) Weeks(1);
        if (PendingPrompts().FirstOrDefault(p => p.Key.StartsWith("divan:")) is { } matter) { ShowPrompt(matter); await shot("w26-divan", 2); ClosePrompt(); }
        if (PendingPrompts().FirstOrDefault(p => p.Key.StartsWith("abroad-dispute")) is { } quarrel) { ShowPrompt(quarrel); await shot("w17-quarrel", 2); ClosePrompt(); }
        Weeks(30);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        Refresh();
        if (PendingPrompts().FirstOrDefault(p => p.Key.StartsWith("works-claim")) is { } claim) { ShowPrompt(claim); await shot("w6-claim", 2); }
        ClosePrompt();
        for (var i = 0; i < 60 && PendingPrompts().All(p => !p.Key.StartsWith("works-year")); i++) Weeks(1);
        promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
        Refresh();
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("works-year")));
        await shot("w7-year", 2);
        ClosePrompt();
        ShowBuild(true);
        await shot("w8-build-chapter", 8);
        ShowBuild(false);
        state.Works.ChaptersDone = 1;
        // The late game: a city that can afford one thing nobody can take back.
        state.Works.ChaptersDone = 2;
        state.Works.Known.AddRange(new[] { "charts", "kilns", "medicine", "ledgers", "powder" }.Except(state.Works.Known));
        state.Treasury = 120_000;
        state.Diplomacy.Influence["venice"] = 74;
        ShowCouncil(true, "great", "waters");
        await shot("w32-great-choice", 8);
        CommandHandler.Execute(state, new("great", "waters", Choice: "begin:foreign"));
        state.Works.OpenSite!.Stage = 1;
        state.Works.OpenSite.Left = 20;
        foreach (var good in new[] { "timber", "stone", "iron", "copperware", "tools" }) state.Works.Yard[good] = 300;
        ShowCouncil(true, "great", "waters");
        await shot("w33-great-site", 8);
        ShowCouncil(true, "great", "library");
        await shot("w34-great-closed", 8);
        ShowCouncil(false);
        // What comes from outside, and what was built up against it.
        state.Dangers.Levels = new() { ["raid"] = 2, ["fire"] = 1, ["hunger"] = 1 };
        state.Dangers.Past = [new() { Week = state.Week - 20, Kind = "fire", Harm = .24, Text = "The fire burnt for two nights. Closed until they are built again: bakery, soap works." }];
        state.Dangers.QuietUntil = 0;
        (state.Dangers.Coming, state.Dangers.Strikes, state.Dangers.Force) = ("plague", state.Week + 5, .9);
        ShowCouncil(true, "danger");
        await shot("w36-dangers", 8);
        ShowCouncil(false);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("danger")));
        await shot("w37-danger-card", 2);
        ClosePrompt();
        if (!state.Governor.Locked)
        {
            var now = state.Week;
            state.Week = 0;
            CommandHandler.Execute(state, new("governor", "background", Choice: Sim.Politics.Governor.Backgrounds[0].Id));
            CommandHandler.Execute(state, new("governor", "name", Choice: "Ahmed"));
            CommandHandler.Execute(state, new("governor", "confirm"));
            state.Week = now;
        }
        // The town hall: who holds the posts, and what goes wrong at night.
        ShowCouncil(true, "hall");
        await shot("w38-hall-empty", 8);
        foreach (var (post, kind) in new[] { ("naib", Offices.Merit), ("emin", Offices.Loyal) }) CommandHandler.Execute(state, new("office", post, Choice: kind));
        state.Schools.Schools = 2;
        state.Society.Active = new() { Founder = "loncalar", Strength = .3 };
        ShowCouncil(true, "hall");
        await shot("w39-hall", 8);
        ShowCouncil(false);
        state.Society.Active = null;
        state.InspectionRestitution = 2_400;
        state.Works.FineBy = state.Week + 6;
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("fine")));
        await shot("w40-fine", 2);
        ClosePrompt();
        state.InspectionRestitution = 0;
        // A full treasury: its price, its debtors, and somebody at the door.
        state.Treasury = 168_000;
        CommandHandler.Execute(state, new("coffers", "found", Choice: "hospital"));
        state.Coffers.Loans =
        [
            new() { To = "crown", Lent = 24_000, Part = 6_000, Left = 2, Next = state.Week + 20, Back = 6_000, Missed = 1 },
            new() { To = "venice", Lent = 16_000, Part = 5_000, Left = 3, Next = state.Week + 41, Back = 5_000 },
        ];
        ShowCouncil(true, "coffers");
        await shot("w41-treasury", 8);
        ShowCouncil(false);
        (state.Coffers.Asking, state.Coffers.Who, state.Coffers.Sum, state.Coffers.Deadline) = ("country", "venice", 22_000, state.Week + 6);
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("coffers")));
        await shot("w42-loan", 2);
        ClosePrompt();
        state.Coffers.Asking = "";
        state.Dangers.Coming = "";
        state.Works.OpenSite.CrackUntil = state.Week + CityWorks.CrackWeeks;
        ShowPrompt(PendingPrompts().First(p => p.Key.StartsWith("great-crack")));
        await shot("w35-great-crack", 2);
        ClosePrompt();
        state.Works.Path = "";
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
        Adopt(before);
    }

    /// What the builders and the city's current aim add to the ledger.
    private IEnumerable<(string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)> WorkEntries()
    {
        var works = state.Works;
        if (!works.Enabled) yield break;
        if (FirstTask is { } task)
            yield return (works.Say(task.Title), "Your first year", $"{works.TasksDone.Count} OF {CityWorks.Tasks.Length}", false, (double)works.TasksDone.Count / CityWorks.Tasks.Length,
                () => OpenTask(task));
        else if (works.CurrentChapter(state) is { } chapter)
        {
            var goals = works.Goals(state, chapter.Id);
            yield return (works.Say(chapter.Title), goals.OrderBy(g => g.Now / g.Target).First().Text, $"{goals.Count(g => g.Now >= g.Target)} OF {goals.Length} MET", false,
                goals.Average(g => Math.Clamp(g.Now / g.Target, 0, 1)), () => ShowBuild(true));
        }
        if (works.Demand is { } demand)
        {
            var weeks = Math.Max(1, demand.Deadline - state.Week);
            yield return (works.Say(CityWorks.ClassDefOf(demand.Class).Title), "They demand: " + CityWorks.LawOf(demand.Law).Title, weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", true, -1, () => ShowCouncil(true, "people"));
        }
        if (works.AtCourt && works.Supply(state, "bread") is < CityWorks.OvenLow and var bread)
        {
            var weeks = CityWorks.OvensIn(state);
            yield return (works.Say("The sultan asks about the bread"), $"Only {bread * 100:0}% of the city eats its fill", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", true, -1, () => ShowBuild(true));
        }
        var care = state.Care;
        var wear = FormattableString.Invariant($"harvests and tithe −{Sim.Integration.CityCare.Wear * 100:0}%");
        // One missing order, one line: with food short the people blame the governor as well.
        if (works.Neglected(state) is < 16 and var idle)
            yield return ("The city waits for an order", $"Food is short. Your name −{CityWorks.NeglectReputation:0}, {wear}", WeeksText(idle + 1).ToUpperInvariant(), true, -1, () => ShowBuild(true));
        else if (care.WorkDue(state) is <= Sim.Integration.CityCare.Notice and var worn)
            yield return ("Nothing is being built", $"Canals wear out: {wear}", WeeksText(Math.Max(1, worn)).ToUpperInvariant(), true, -1, () => ShowBuild(true));
        else if (care.Worn > 0)
            yield return ("The fields are neglected", FormattableString.Invariant($"Harvests and tithe −{Sim.Integration.CityCare.Wear * care.Worn * 100:0}%. Building mends it"), "BUILD", false, -1, () => ShowBuild(true));
        if (care.CouncilDue(state) is <= Sim.Integration.CityCare.Notice and var silent)
            yield return ("The council has nothing to do", $"No law, no study: every estate −{-Sim.Integration.CityCare.Forgotten}", WeeksText(Math.Max(1, silent)).ToUpperInvariant(), true, -1, () => ShowCouncil(true, "study"));
        else if (care.Unheard > 0)
            yield return ("The estates feel forgotten", $"Every estate −{-care.Opinion}. Propose a law or study", "COUNCIL", false, -1, () => ShowCouncil(true, "study"));
        if (works.Debate is { } debate)
            yield return ("The council debates", works.Say(CityWorks.LawOf(debate.Law).Title), $"{Math.Max(0, debate.Progress):0}% WON", false, Math.Clamp(debate.Progress / 100, 0, 1), () => ShowCouncil(true, "law", debate.Law));
        if (state.Masters.Now != "")
        {
            var (school, rank) = (Sim.Integration.Masteries.Of(state.Masters.Now), state.Masters.Rank(state.Masters.Now));
            var left = state.Masters.Left(school.Id);
            var weeks = Math.Max(1, (int)Math.Ceiling(left / works.Thought(state)));
            yield return (works.Say(school.Title), rank == 0 ? "The city founds a school" : $"Towards rank {rank + 1} of {Sim.Integration.Masteries.Ranks}", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", false, Math.Clamp(1 - left / Sim.Integration.Masteries.Cost[rank], 0, 1), () => ShowCouncil(true, "study", "school:" + school.Field));
        }
        else if (works.Studying != "")
        {
            var learning = CityWorks.StudyOf(works.Studying);
            var (cost, got) = (works.StudyCost(state, learning), works.Learned.GetValueOrDefault(learning.Id));
            var weeks = Math.Max(1, (int)Math.Ceiling((cost - got) / works.Thought(state)));
            yield return (works.Say(learning.Title), "The scholars study", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", false, Math.Clamp(got / cost, 0, 1), () => ShowCouncil(true, "study", learning.Id));
        }
        if (state.Ages.Current is { } age)
        {
            var left = Math.Max(1, state.Ages.Ends - state.Week);
            yield return (works.Say(age.Title), works.Say($"{age.Aim.Text.Split(':')[0]}, {state.Ages.Told(state, age.Aim)}"), left == 1 ? "1 WEEK" : $"{left} WEEKS", false, 1 - left / (double)Sim.Integration.Ages.Length, () => ShowCouncil(true, "danger"));
        }
        if (state.Terms.Now is { } wish)
        {
            var left = Math.Max(1, state.Terms.Ends - state.Week);
            var patience = state.Terms.Patience(state);
            var behind = state.Terms.Behind(state);
            yield return (works.Say(Sim.Integration.Terms.Get(wish.Id).Title), $"Your promise: {state.Terms.Told(state)}. Patience {patience} of {Sim.Integration.Terms.Most(state)}", left == 1 ? "1 WEEK" : $"{left} WEEKS",
                behind && (left <= Sim.Integration.Terms.WarnWeeks || patience == 1), 1 - left / (double)Sim.Integration.Terms.Length, () => ShowCouncil(true, "danger"));
        }
        if (state.Dangers.Coming != "")
        {
            var left = Math.Max(1, state.Dangers.Strikes - state.Week);
            yield return (Sim.Integration.Dangers.Of(state.Dangers.Coming).News, "It may be here in", left == 1 ? "1 WEEK" : $"{left} WEEKS", true, -1, () => ShowCouncil(true, "danger"));
        }
        if (works.OpenSite is { } site)
        {
            var name = works.GreatTitle(CityWorks.GreatOf(site.Id));
            var lack = works.GreatLack(site);
            if (site.Left <= 0) yield return (name, "The masters wait for your order", "GIVE IT", true, -1, () => ShowCouncil(true, "great", site.Id));
            else yield return (name, lack == "" ? CityWorks.StageNames[site.Stage] : $"No {En(state.Defs.Goods[lack].Name).ToLowerInvariant()} in the yard", $"STAGE {site.Stage + 1} OF {CityWorks.GreatStages}", lack != "",
                1 - Math.Min(1, site.Left / CityWorks.StageWeeks), () => ShowCouncil(true, "great", site.Id));
        }
        else if (works.GreatOpen(state) && CityWorks.GreatWorks.FirstOrDefault(w => CityWorks.Builders.Any(b => works.GreatBlocker(state, w.Id, b.Id) is null)) is { } could)
            yield return ("A great work can begin", works.GreatTitle(could), "CHOOSE", false, -1, () => ShowCouncil(true, "great", could.Id));
        if (state.Abroad.Call is { } call)
            yield return (ForeignMarkets.Get(call.From).Name + " calls for help", "Your sworn friend is at war", Math.Max(1, call.Deadline - state.Week) is 1 ? "1 WEEK" : $"{call.Deadline - state.Week} WEEKS", true, -1, () => ShowAbroad(true, call.From));
        if (state.Abroad.Pacts.FirstOrDefault(p => p.Missed > 0) is { } owed)
            yield return ("A promise to " + ForeignMarkets.Get(owed.With).Name, "Buy there at the next sale", "OR THE TREATY BREAKS", true, -1, () => ShowAbroad(true, owed.With));
        if (state.Abroad.Voyage is { } voyage)
        {
            var weeks = Math.Max(1, voyage.Returns - state.Week);
            yield return ("Expedition to " + ForeignMarkets.Get(voyage.Port).Name, "The ships are at sea", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", false,
                (state.Week - voyage.Left) / (double)Math.Max(1, voyage.Returns - voyage.Left), () => ShowAbroad(true, voyage.Port));
        }
        if (works.Active.FirstOrDefault() is { } first)
        {
            var more = works.Active.Count() - 1;
            var weeks = Math.Max(1, first.Due - state.Week);
            yield return (BuildScreen.WorkName(first.DefId), more == 0 ? "Under construction" : $"and {more} more under construction or waiting", weeks == 1 ? "1 WEEK" : $"{weeks} WEEKS", false,
                1 - first.Left / CityWorks.WholeOf(first), () => ShowBuild(true, first.DefId));
        }
        else if (works.Shortages(state).FirstOrDefault() is { } worst)
        {
            // A shortage that no building can end today says so, instead of asking for what cannot be done.
            var makers = state.Defs.Buildings.Values.Where(d => d.ProductionMethods.Any(m => state.Defs.Methods[m].Outputs.ContainsKey(worst.Good))).Select(d => d.Id);
            var can = makers.Any(d => CityWorks.Funders.Any(f => works.Blocker(state, d, f) is null));
            yield return ("The crews are idle", $"{En(state.Defs.Goods[worst.Good].Name)}: only {worst.Met * 100:0}% of what the city needs", can ? "BUILD" : "NOT YET, SEE WHY", can && worst.Met < CityWorks.SevereLine, -1, () => ShowBuild(true));
        }
    }
}
