using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PledgeTests
{
    private static SimState New()
    {
        var s = SimulationTests.City();
        s.Week = 10;
        s.Reputation = 60;
        Assert.True(s.Pledge.Enabled);
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Pledge.Step(s); s.Week++; }
    }

    [Fact]
    public void AKeptPromiseLeavesLastingTrust()
    {
        var s = New();
        CommandHandler.Execute(s, new("pledge", Choice: "guild_rate"));
        Step(s, Pledge.Term - 1);
        Assert.Equal("", s.Pledge.Result);
        Assert.Equal(0, s.Pledge.Opinion(s.Week, "loncalar"));
        Step(s, 2);
        Assert.Equal("kept", s.Pledge.Result);
        Assert.Equal(63, s.Reputation);
        Assert.Equal(Pledge.KeptOpinion, s.Pledge.Opinion(s.Week + 1000, "loncalar"));
        Assert.Equal(0, s.Pledge.Opinion(s.Week, "tuccarlar"));
        Step(s, 300);
        Assert.Equal(63, s.Reputation);
    }

    [Fact]
    public void ABrokenPromiseIsJudgedOnceAndTheGrudgeFades()
    {
        var s = New();
        CommandHandler.Execute(s, new("pledge", Choice: "guild_rate"));
        Step(s, 20);
        s.Policies.GuildRate += .02;
        Step(s, 1);
        Assert.Equal("broken", s.Pledge.Result);
        Assert.Equal(56, s.Reputation);
        Assert.Equal(Pledge.BrokenOpinion, s.Pledge.Opinion(s.Week, "loncalar"));
        Step(s, 200);
        Assert.Equal(56, s.Reputation);
        Assert.Equal(0, s.Pledge.Opinion(s.Week, "loncalar"));
    }

    [Fact]
    public void MeasuredPromisesCompareWithTheStart()
    {
        var bread = New();
        CommandHandler.Execute(bread, new("pledge", Choice: "bread"));
        foreach (var p in bread.Pops) p.BasicFulfillment = .8;
        Step(bread, Pledge.Term + 1);
        Assert.Equal("broken", bread.Pledge.Result);

        var trade = New();
        trade.TotalTradeVolume = 1000;
        CommandHandler.Execute(trade, new("pledge", Choice: "trade"));
        for (var i = 0; i <= Pledge.Term; i++) { trade.TotalTradeVolume += 130; trade.Pledge.Step(trade); trade.Week++; }
        Assert.Equal("kept", trade.Pledge.Result);
    }

    [Fact]
    public void OnePromiseOnlyInTheFirstYear()
    {
        var s = New();
        CommandHandler.Execute(s, new("pledge", Choice: "pay"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("pledge", Choice: "bread")));
        var late = New();
        late.Week = Pledge.OfferWeeks;
        Assert.Contains("ilk yıl", late.Pledge.Blocker(late, "bread"));
        var none = New();
        Step(none, 400);
        Assert.Equal("", none.Pledge.Result);
        Assert.Equal(60, none.Reputation);
        Assert.All(new[] { "koyluler", "tuccarlar", "loncalar", "yeniceri" }, e => Assert.Equal(0, none.Pledge.Opinion(none.Week, e)));
        Assert.All(Pledge.All, k => Assert.Contains(k.Estate, s.Defs.Estates.Keys));
    }

    [Fact]
    public void APromiseSurvivesASaveAndOldSavesHaveNone()
    {
        var a = New();
        CommandHandler.Execute(a, new("pledge", Choice: "bread"));
        Step(a, 50);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Step(a, 150); Step(b, 150);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.NotEqual("", b.Pledge.Result);
        }
        finally { File.Delete(path); }
        var node = JsonNode.Parse(JsonSerializer.Serialize(New(), Definitions.Json))!.AsObject();
        node.Remove("pledge");
        var old = JsonSerializer.Deserialize<SimState>(node.ToJsonString(), Definitions.Json)!;
        old.Defs = a.Defs;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(old, new("pledge", Choice: "bread")));
    }
}
