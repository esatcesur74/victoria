using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class SakizPactTests
{
    // Chios has drawn the Western ships away.
    private static SimState Strong()
    {
        var s = SimulationTests.City();
        s.Week = (1610 - s.StartYear) * 52;
        s.Treasury = 20000;
        s.Reputation = 50;
        s.Sakiz.Pull = 60;
        Weeks(s, 1);
        Assert.Equal(RivalPort.MinFactor, s.Multiplier("route:venice"), 6);
        return s;
    }

    private static void Weeks(SimState s, int n)
    {
        for (var i = 0; i < n; i++) { s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week); s.Sakiz.Weekly(s); s.Week++; }
    }

    [Fact]
    public void APactNarrowsTheRivalryThroughTheSameModifier()
    {
        var s = Strong();
        CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "sign"));
        Weeks(s, 13);
        foreach (var route in RivalPort.Routes) Assert.Equal(1 - RivalPort.Band, s.Multiplier($"route:{route}"), 6);
        Assert.Single(s.Modifiers, m => m.Id == "rival:sakiz:venice");
        Assert.Equal(1, s.Multiplier("route:istanbul"), 6);
    }

    [Fact]
    public void NormalRivalryReturnsAtExpiry()
    {
        var s = Strong();
        CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "sign"));
        Weeks(s, RivalPort.PactWeeks + 2);
        Assert.False(s.Sakiz.InPact(s.Week));
        Assert.True(s.Sakiz.Pull > RivalPort.Neutral);
        Assert.Equal(s.Sakiz.Rivalry, s.Multiplier("route:venice"), 6);
        Assert.True(s.Sakiz.Rivalry < 1 - RivalPort.Band);
        Assert.Single(s.Notifications, n => n.Contains("olağan rekabet geri döndü"));
        Assert.NotNull(s.Sakiz.PactBlocker(s, "sign"));
    }

    [Fact]
    public void BreakingGrabsShipsButClosesTheDoor()
    {
        var s = Strong();
        CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "sign"));
        Weeks(s, 10);
        var pull = s.Sakiz.Pull;
        CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "break"));
        Assert.Equal(pull - RivalPort.BreachPull, s.Sakiz.Pull);
        Assert.Equal(50 - RivalPort.BreachReputation, s.Reputation);
        Assert.Equal(s.Sakiz.Rivalry, s.Multiplier("route:venice"), 6);
        Assert.Equal($"Sakız {RivalPort.BreachCooldown} hafta görüşmeyecek.", s.Sakiz.PactBlocker(s, "sign"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "break")));
    }

    [Fact]
    public void APactSurvivesASave()
    {
        var a = Strong();
        CommandHandler.Execute(a, new("sakiz_pact", "", Choice: "sign"));
        Weeks(a, 20);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Weeks(a, 120); Weeks(b, 120);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
