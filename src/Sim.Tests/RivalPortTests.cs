using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class RivalPortTests
{
    private static SimState At(int year = 1610)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 20000;
        Assert.True(s.Sakiz.Enabled);
        return s;
    }

    private static void Weeks(SimState s, int n)
    {
        for (var i = 0; i < n; i++) { s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week); s.Focus.Step(s); s.Sakiz.Weekly(s); s.Week++; }
    }

    private static void Run(SimState s, string id)
    {
        CommandHandler.Execute(s, new("focus", id));
        Weeks(s, s.Focus.Get(id).Weeks + 1);
        Assert.Contains(id, s.Focus.Completed);
    }

    [Fact]
    public void WithoutAnAgendaChiosStaysNeutralAndChangesNothing()
    {
        var s = At();
        Weeks(s, 520);
        Assert.Equal(RivalPort.Neutral, s.Sakiz.Pull);
        Assert.DoesNotContain(s.Modifiers, m => m.Id.StartsWith("rival:"));
        Assert.Equal(1, s.Multiplier("route:venice"), 6);
    }

    [Fact]
    public void AnOpenPortDrawsTheWesternShipsFromChiosStepByStep()
    {
        var s = At();
        Run(s, "liman_iskele");
        Run(s, "rakip_sakiz");
        Assert.Equal(RivalPort.Neutral - 13, s.Sakiz.Target(s));
        var pull = s.Sakiz.Pull;
        Assert.InRange(pull, RivalPort.Neutral - 4, RivalPort.Neutral - 1);
        Weeks(s, 13 * 20);
        Assert.Equal(17, s.Sakiz.Pull);
        Assert.Equal("sönük", s.Sakiz.Label);
        var f = 1 + 13 / RivalPort.Spread;
        foreach (var route in RivalPort.Routes) Assert.Equal(f, s.Multiplier($"route:{route}"), 6);
        Assert.Equal(1, s.Multiplier("route:istanbul"), 6);
        Assert.Single(s.Modifiers, m => m.Id == "rival:sakiz:venice");
        Assert.Contains(s.Notifications, n => n.Contains("Sakız limanı artık sönük"));
    }

    [Fact]
    public void ClosedGuildsHandTheTradeBackToChiosWithinTheCap()
    {
        var s = At(1635);
        Run(s, "lonca_gedik");
        Run(s, "iase_ambar");
        Run(s, "iase_narh");
        Run(s, "donem_tutun_sik");
        Assert.Equal(RivalPort.Neutral + 9, s.Sakiz.Target(s));
        Weeks(s, 13 * 20);
        Assert.Equal(39, s.Sakiz.Pull);
        Assert.Equal("dengede", s.Sakiz.Label);
        Assert.Equal(1 - 9 / RivalPort.Spread, s.Multiplier("route:amsterdam"), 6);
        s.Sakiz.Pull = 100;
        Weeks(s, 1);
        Assert.Equal(RivalPort.MinFactor, s.Multiplier("route:venice"), 6);
    }

    [Fact]
    public void ChiosLeavesTheVeniceGrainAndAmsterdamAccountsAlone()
    {
        var s = At();
        var trust = s.Amsterdam.Trust;
        var venice = s.Diplomacy.InfluenceWith("venice");
        s.Sakiz.Pull = 10;
        Weeks(s, 26);
        Assert.Equal(trust, s.Amsterdam.Trust);
        Assert.Equal(venice, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(0, s.Venice.ShortWeeks);
    }

    [Fact]
    public void ThePullSurvivesASaveAndIsOffElsewhere()
    {
        var a = At();
        Run(a, "liman_iskele");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Weeks(a, 200); Weeks(b, 200);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
        Assert.False(RivalPort.Create("istanbul_1600").Enabled);
        var node = JsonNode.Parse(JsonSerializer.Serialize(At(), Definitions.Json))!.AsObject();
        node.Remove("sakiz");
        var old = JsonSerializer.Deserialize<SimState>(node.ToJsonString(), Definitions.Json)!;
        old.Defs = a.Defs;
        Assert.False(old.Sakiz.Enabled);
        var off = At();
        PoliticalLayer.Disable(off);
        Assert.False(off.Sakiz.Enabled);
    }
}
