using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class AgentTests
{
    private static SimState At(int year = 1610)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 5000;
        Assert.True(s.Agents.Enabled);
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week); s.Agents.Step(s); s.Week++; }
    }

    [Fact]
    public void HiringChargesOnceAndWagesWeeklyWhileTheEffectLasts()
    {
        var s = At();
        CommandHandler.Execute(s, new("agent", "simsar"));
        Assert.Equal(4850, s.Treasury);
        Assert.Equal(1.03, s.Multiplier("trade"), 6);
        Step(s, 10);
        Assert.Equal(4700, s.Treasury);
        Assert.Equal(150, s.Agents.WagesPaid);
        Assert.Single(s.Modifiers, m => m.Id.StartsWith("agent:simsar"));
        Assert.Equal(1.03, s.Multiplier("trade"), 6);
        Assert.Equal(2, s.Agents.Opinion(s.Week, "tuccarlar"));
        CommandHandler.Execute(s, new("agent", "simsar", Choice: "dismiss"));
        Assert.Equal(1, s.Multiplier("trade"), 6);
        Assert.Equal(0, s.Agents.Opinion(s.Week, "tuccarlar"));
    }

    [Fact]
    public void OnlyTwoAgentsAndNoUnpaidOnes()
    {
        var s = At();
        CommandHandler.Execute(s, new("agent", "simsar"));
        CommandHandler.Execute(s, new("agent", "tercuman"));
        Assert.Contains("en çok", s.Agents.Blocker(s, "kervanbasi"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("agent", "simsar")));
        s.Treasury = 14;
        Step(s, 1);
        Assert.Equal(["tercuman"], s.Agents.Hired);
        Assert.Contains(s.Notifications, n => n.Contains("ücret alamadı"));
    }

    [Fact]
    public void TheDragomanAddsToTheStandingWithoutStoringIt()
    {
        var s = At();
        var venice = s.Diplomacy.InfluenceWith("venice");
        CommandHandler.Execute(s, new("agent", "tercuman"));
        Assert.Equal(venice + 5, Diplomacy.Standing(s, "venice"));
        Assert.Equal(venice, s.Diplomacy.InfluenceWith("venice"));
        CommandHandler.Execute(s, new("agent", "tercuman", Choice: "dismiss"));
        Assert.Equal(venice, Diplomacy.Standing(s, "venice"));
    }

    [Fact]
    public void TheSmugglingRingIsEventuallyCaughtOnce()
    {
        var s = At();
        s.Treasury = 100000;
        s.Reputation = 60;
        CommandHandler.Execute(s, new("agent", "kacakci"));
        var weeks = 0;
        while (s.Agents.Hired.Count > 0 && weeks < 2000) { Step(s, 1); weeks++; }
        Assert.Empty(s.Agents.Hired);
        Assert.Equal(52, s.Reputation);
        Assert.Contains("smuggling_caught", s.Flags);
        Assert.Equal(Agents.CaughtOpinion, s.Agents.Opinion(s.Week, "ulema"));
        Assert.Contains("hafta boyunca", s.Agents.Blocker(s, "kacakci"));
        Assert.DoesNotContain(s.Modifiers, m => m.Id.StartsWith("agent:kacakci"));
        Step(s, Agents.CaughtWeeks);
        Assert.Equal(0, s.Agents.Opinion(s.Week, "ulema"));
        Assert.Equal(52, s.Reputation);
    }

    [Fact]
    public void AgentsSurviveASaveAndOldSavesHaveNone()
    {
        var a = At();
        a.Treasury = 100000;
        CommandHandler.Execute(a, new("agent", "kacakci"));
        CommandHandler.Execute(a, new("agent", "kervanbasi"));
        Step(a, 5);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Step(a, 200); Step(b, 200);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }

        var node = JsonNode.Parse(JsonSerializer.Serialize(At(), Definitions.Json))!.AsObject();
        node.Remove("agents");
        var old = JsonSerializer.Deserialize<SimState>(node.ToJsonString(), Definitions.Json)!;
        old.Defs = a.Defs;
        Assert.False(old.Agents.Enabled);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(old, new("agent", "simsar")));
        Assert.All(Agents.All.SelectMany(x => x.Opinion.Keys), e => Assert.Contains(e, a.Defs.Estates.Keys));
    }
}
