using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-57: neutrality, retaliation and compromise in a three-party berth crisis, compared.
public class PrivilegeCrisisTests
{
    private static SimState Crisis()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        s.Diplomacy.Treaties.Add(new() { Partner = "venice", Kind = "venice_berth", State = "active", Until = s.Week + 100 });
        s.Dutch.Stance = "premium";
        s.Diplomacy.Adjust("amsterdam", 20);
        s.Crisis.Step(s);
        Assert.NotNull(s.Crisis.Pending);
        return s;
    }

    private static (int Venice, int Amsterdam, int French, double VeniceRoute, double DutchRoute, long Cash) After(string choice)
    {
        var s = Crisis();
        var v = s.Diplomacy.InfluenceWith("venice"); var a = s.Diplomacy.InfluenceWith("amsterdam"); var f = s.Diplomacy.InfluenceWith("marseille");
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("privilege_crisis", "", Choice: choice));
        return (s.Diplomacy.InfluenceWith("venice") - v, s.Diplomacy.InfluenceWith("amsterdam") - a, s.Diplomacy.InfluenceWith("marseille") - f,
            s.Multiplier("route:venice"), s.Multiplier("route:amsterdam"), cash - s.Treasury);
    }

    [Fact]
    public void ThreeAnswersHaveDistinctPricesAndConsequences()
    {
        var neutral = After("neutral");
        var retaliate = After("retaliate");
        var compromise = After("compromise");
        Assert.Equal((-2, -2, 0, 1.0, 1.0, 0L), neutral);
        Assert.Equal(3, retaliate.Venice);
        Assert.Equal(-8, retaliate.Amsterdam);
        Assert.Equal(-2, retaliate.French);
        Assert.Equal(.92, retaliate.DutchRoute, 9);
        Assert.Equal(300, compromise.Cash);
        Assert.Equal((-2, 2, 2), (compromise.Venice, compromise.Amsterdam, compromise.French));
        Assert.Equal(1.02, compromise.VeniceRoute, 9);
        Assert.Equal(1.02, compromise.DutchRoute, 9);
        // Retaliation helps the holder most, compromise keeps both partners on the route.
        Assert.True(retaliate.Venice > compromise.Venice && compromise.Amsterdam > retaliate.Amsterdam);
    }

    [Fact]
    public void OneCrisisPerPrivilegeAndLapseIsNeutralWithoutCost()
    {
        var s = Crisis();
        var cash = s.Treasury;
        for (var i = 0; i < PrivilegeCrisis.Window; i++) { s.Crisis.Step(s); s.Week++; }
        Assert.Null(s.Crisis.Pending);
        Assert.EndsWith(":neutral:lapsed", s.Crisis.Results.Single());
        Assert.Equal(cash, s.Treasury);
        for (var i = 0; i < 20; i++) { s.Crisis.Step(s); s.Week++; }
        Assert.Single(s.Crisis.Results);
    }

    [Fact]
    public void NoCrisisWithoutAWillingChallengerAndItSurvivesSaving()
    {
        var s = SimulationTests.City();
        s.Diplomacy.Treaties.Add(new() { Partner = "venice", Kind = "venice_berth", State = "active", Until = s.Week + 100 });
        s.Dutch.Stance = "open";
        s.Diplomacy.Adjust("amsterdam", 20);
        s.Crisis.Step(s);
        Assert.Null(s.Crisis.Pending);
        var c = Crisis();
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(c, path);
            var b = SaveGame.Read(c.Defs, path);
            CommandHandler.Execute(c, new("privilege_crisis", "", Choice: "retaliate"));
            CommandHandler.Execute(b, new("privilege_crisis", "", Choice: "retaliate"));
            Assert.Equal(JsonSerializer.Serialize(c.Crisis, Definitions.Json), JsonSerializer.Serialize(b.Crisis, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
