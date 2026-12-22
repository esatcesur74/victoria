using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-61: plots against the governor.
public class PlotTests
{
    private static SimState Made(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        s.Household.Ties.Clear();
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        return s;
    }

    private static string[] Ids(SimState s) => [.. s.Estates.Keys.Order(StringComparer.Ordinal)];

    // Steps the plot clock only; estates keep the satisfaction the test gave them.
    private static void Weeks(SimState s, int weeks, Func<SimState, bool>? until = null)
    {
        for (var i = 0; i < weeks && !s.GameOver && !(until?.Invoke(s) ?? false); i++) { s.Plots.Step(s); s.Week++; }
    }

    [Fact]
    public void OnlyAnUnhappyEstateStartsAPlotAndFamilyTiesKeepAnEstateOut()
    {
        var calm = Made();
        Weeks(calm, 520);
        Assert.Null(calm.Plots.Active);

        var s = Made();
        var e = Ids(s);
        s.Estates[e[0]].Satisfaction = 20;
        s.Estates[e[1]].Satisfaction = 40;
        s.Estates[e[2]].Satisfaction = 40;
        s.Household.Ties.Add(new() { Estate = e[2], Amount = 4 });
        var state = s.Random.State;
        Weeks(s, 520, x => x.Plots.Active != null);
        Assert.Equal(state, s.Random.State);
        var c = s.Plots.Active!;
        Assert.Equal(e[0], c.Leader);
        Assert.Equal([e[1]], c.Supporters);
        Assert.True(Plot.Friends(s, c) >= 1);

        var tied = Made();
        tied.Estates[e[0]].Satisfaction = 20;
        tied.Household.Ties.Add(new() { Estate = e[0], Amount = 4 });
        Weeks(tied, 520);
        Assert.Null(tied.Plots.Active);
    }

    private static Plot.Conspiracy Plant(SimState s, int supporters, double progress = 0, bool discovered = false)
    {
        var e = Ids(s);
        s.Plots.Seeded = true;
        s.Plots.Active = new() { Id = 1, Leader = e[0], Supporters = [.. e.Skip(1).Take(supporters)], Progress = progress, Discovered = discovered, AnswerBy = s.Week + Plot.AnswerWeeks };
        s.Estates[e[0]].Satisfaction = 20;
        foreach (var id in s.Plots.Active.Supporters) s.Estates[id].Satisfaction = 40;
        return s.Plots.Active;
    }

    [Fact]
    public void AnInformantUncoversThePlotAndTheCardOffersInvestigationOrPardon()
    {
        var s = Made(5);
        var c = Plant(s, 1);
        Weeks(s, 200, x => x.Plots.Active is { Discovered: true });
        Assert.True(c.Discovered);
        var card = Prompts.All(s).Single(p => p.Key == "plot:1");
        Assert.Equal(2, card.Options.Length);
        var treasury = s.Treasury;
        Prompts.Take(s, card.Options[0]);
        Assert.Equal(treasury - Plot.InvestigationCost, s.Treasury);
        Assert.Equal(s.Week + Plot.InvestigationWeeks, c.InvestigationEnds);
        Assert.Equal("Ortaya çıkmış bir komplo yok.", s.Plots.Blocker(s, "pardon"));
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("plot:"));
    }

    [Fact]
    public void AnInvestigationEitherBreaksThePlotOrPushesItForward()
    {
        bool crushed = false, missed = false;
        for (ulong seed = 1; seed < 60 && !(crushed && missed); seed++)
        {
            var s = Made(seed);
            s.Plots.Dice = new(seed);
            var c = Plant(s, 1, .3, discovered: true);
            s.Plots.Answer(s, "investigate");
            Weeks(s, Plot.InvestigationWeeks);
            if (s.Plots.Active == null)
            {
                crushed = true;
                Assert.Equal(60 + Plot.CrushedReputation, s.Reputation);
                Assert.Equal("crushed", s.Plots.History.Single().Result);
                Assert.Equal(-Plot.Resentment, s.Plots.Opinion(s.Week, c.Leader));
                Assert.Equal(s.Week - 1 + Plot.QuietWeeks, s.Plots.QuietUntil);
            }
            else
            {
                missed = true;
                Assert.False(c.Discovered);
                Assert.Equal(.3 + Plot.FailedInvestigationSetback, c.Progress, 6);
            }
        }
        Assert.True(crushed && missed);
    }

    [Fact]
    public void AFailedAttemptStrengthensTheGovernorAndBreaksTheLeader()
    {
        for (ulong seed = 1; seed < 40; seed++)
        {
            var s = Made(seed);
            s.Plots.Dice = new(seed);
            var c = Plant(s, 0, .999);
            foreach (var id in Ids(s).Skip(1)) s.Estates[id].Satisfaction = 80;   // loyal: chance falls to the floor
            Assert.Equal(.1, s.Plots.AttemptChance(s, c), 6);
            Weeks(s, 1);
            if (s.GameOver) continue;
            Assert.Null(s.Plots.Active);
            Assert.Equal(60 + Plot.FailedAttemptReputation, s.Reputation);
            Assert.Equal("failed", s.Plots.History.Single().Result);
            Assert.Equal(-Plot.Resentment, s.Plots.Opinion(s.Week, c.Leader));
            return;
        }
        Assert.Fail("no failed attempt");
    }

    [Fact]
    public void ASuccessfulPlotEndsTheTerm()
    {
        for (ulong seed = 1; seed < 40; seed++)
        {
            var s = Made(seed);
            s.Plots.Dice = new(seed);
            var c = Plant(s, 5, .999);
            Assert.Equal(.8, s.Plots.AttemptChance(s, c), 6);
            Weeks(s, 1);
            if (!s.GameOver) continue;
            Assert.True(s.Dismissed);
            Assert.StartsWith("Komplo", s.EndReason);
            Assert.Equal("succeeded", s.Plots.History.Single().Result);
            return;
        }
        Assert.Fail("no successful attempt");
    }

    [Fact]
    public void APardonEndsThePlotAtACost()
    {
        var s = Made();
        var c = Plant(s, 2, .5, discovered: true);
        CommandHandler.Execute(s, new("plot", Choice: "pardon"));
        Assert.Null(s.Plots.Active);
        Assert.Equal(60 - Plot.PardonReputation, s.Reputation);
        Assert.Equal(Plot.Gratitude, s.Plots.Opinion(s.Week, c.Leader));
        Weeks(s, Plot.QuietWeeks - 1);
        Assert.Null(s.Plots.Active);
    }

    [Fact]
    public void APlotSurvivesSaveAndLoad()
    {
        var s = Made();
        Plant(s, 2, .4);
        Weeks(s, 10);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Plots, Definitions.Json), JsonSerializer.Serialize(b.Plots, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
