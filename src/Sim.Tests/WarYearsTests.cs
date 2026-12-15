using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class WarYearsTests
{
    private static SimState At(int year, int offset = 0)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52 + offset;
        s.Treasury = 5000;
        s.Reputation = 50;
        Assert.True(s.War.Enabled);
        return s;
    }

    private static void Weeks(SimState s, int n)
    {
        for (var i = 0; i < n; i++) { s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week); s.War.Step(s); s.Week++; }
    }

    [Fact]
    public void NothingHappensBeforeOrAfterTheWar()
    {
        var before = At(1640);
        Weeks(before, 52 * 4);
        Assert.Null(before.War.Pending);
        var after = At(1670);
        Weeks(after, 52 * 5);
        Assert.Empty(after.War.Done);
    }

    [Fact]
    public void TheFirstLevyOpensOnceAndPayingCloses()
    {
        var s = At(1645);
        Weeks(s, 11);
        Assert.Equal("levy:1645", s.War.Pending!.Key);
        CommandHandler.Execute(s, new("war_event", "", Choice: "pay"));
        Assert.Equal(5000 - WarYears.LevyBase, s.Treasury);
        Assert.Equal(52, s.Reputation);
        Weeks(s, 40);
        Assert.Null(s.War.Pending);
        Assert.Single(s.War.Done);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("war_event", "", Choice: "pay")));
    }

    [Fact]
    public void DelayingMakesTheNextLevyDearerAndALapseSpreadsItWithoutCredit()
    {
        var s = At(1645);
        Weeks(s, 11);
        CommandHandler.Execute(s, new("war_event", "", Choice: "delay"));
        Assert.Equal(47, s.Reputation);
        Assert.Equal((long)(WarYears.LevyBase * 1.5), s.War.LevyCost);
        s.Week = (1647 - s.StartYear) * 52;
        Weeks(s, 11 + WarYears.Window);
        Assert.Contains("levy:1647", s.War.Done);
        Assert.Equal(0, s.War.Delayed);
        Assert.Equal(47, s.Reputation);
        Assert.Equal(-5, s.War.Opinion(s.Week, "koyluler"));
        Assert.Equal(5000, s.Treasury);
    }

    [Fact]
    public void SpreadingTheLevyAngersTheDistrictsForAYear()
    {
        var s = At(1645);
        Weeks(s, 11);
        CommandHandler.Execute(s, new("war_event", "", Choice: "spread"));
        Assert.Equal(-5, s.War.Opinion(s.Week, "koyluler"));
        Assert.Equal(-3, s.War.Opinion(s.Week, "loncalar"));
        Weeks(s, 53);
        Assert.Equal(0, s.War.Opinion(s.Week, "koyluler"));
    }

    [Fact]
    public void FrenchPriorityRaisesMarseilleOnceAndCostsAmsterdam()
    {
        var s = At(1651, 25);
        var amsterdam = s.Diplomacy.InfluenceWith("amsterdam");
        Weeks(s, 1);
        // The year's levy, still waiting in its window, comes first.
        Assert.Equal("levy:1651", s.War.Pending!.Key);
        CommandHandler.Execute(s, new("war_event", "", Choice: "pay"));
        Weeks(s, 5);
        Assert.Equal("french:1651", s.War.Pending!.Key);
        CommandHandler.Execute(s, new("war_event", "", Choice: "grant"));
        Assert.Equal(1.10, s.Multiplier("route:marseille"), 6);
        Assert.Equal(amsterdam - 3, s.Diplomacy.InfluenceWith("amsterdam"));
        Weeks(s, 54);
        Assert.Equal(1, s.Multiplier("route:marseille"), 6);
    }

    [Fact]
    public void APendingWarDecisionSurvivesASaveAndIsHandedOverAtTheEnd()
    {
        var a = At(1656, 20);
        Weeks(a, 7);
        Assert.Equal("dardanelles:1656", a.War.Pending!.Key);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            CommandHandler.Execute(a, new("war_event", "", Choice: "send"));
            CommandHandler.Execute(b, new("war_event", "", Choice: "send"));
            Weeks(a, 30); Weeks(b, 30);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
        var c = At(1657, 20);
        Weeks(c, 7);
        Assert.NotNull(c.War.Pending);
        Assert.Equal(1, TermEnd.Close(c));
        Assert.Null(c.War.Pending);
    }

    [Fact]
    public void OnlyIzmirAndNewGamesFightThisWar()
    {
        Assert.False(WarYears.Create("bursa_1600").Enabled);
        var s = At(1645);
        PoliticalLayer.Disable(s);
        Weeks(s, 20);
        Assert.Null(s.War.Pending);
        var all = WarYears.Events.SelectMany(e => e.Options).SelectMany(o => o.Opinion ?? []).Select(o => o.Estate);
        Assert.All(all, e => Assert.Contains(e, s.Defs.Estates.Keys));
    }
}
