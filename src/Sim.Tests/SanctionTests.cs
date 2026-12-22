using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Sim.Save;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class SanctionTests
{
    private static SimState Bound()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        s.Diplomacy.Envoys = false; // instant news; envoy travel is covered in EnvoyTests
        for (var i = 0; i < 26 && s.Diplomacy.Offer("amsterdam") is null; i++) Week(s, 0);
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        return s;
    }

    private static void Week(SimState s, double delivered)
    {
        if (delivered > 0) s.Amsterdam.Receive(delivered);
        s.Amsterdam.EndWeek(s);
        s.Diplomacy.Step(s);
        s.Dutch.Step(s);
        s.Week++;
        s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week);
    }

    private static void Quarter(SimState s, double weekly)
    {
        for (var i = 0; i < Diplomacy.Quarter; i++) Week(s, weekly);
    }

    [Fact]
    public void KeptPromisesBuildInfluenceAndOneBreachWarns()
    {
        var s = Bound();
        Quarter(s, 8);
        Quarter(s, 8);
        Assert.Equal(56, s.Diplomacy.InfluenceWith("amsterdam"));
        Quarter(s, 2);
        Assert.Equal(48, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.Equal("active", s.Diplomacy.Treaties.Single().State);
        Assert.False(s.Diplomacy.Sanctioned("amsterdam", s.Week));
    }

    [Fact]
    public void SecondBreachSanctionsOnlyTheAmsterdamRoute()
    {
        var s = Bound();
        var others = s.Routes.Where(r => r.Id != "amsterdam").ToDictionary(r => r.Id, r => TradeSystem.EffectiveCapacity(s, r));
        Quarter(s, 0);
        Quarter(s, 0);
        Assert.Equal("revoked", s.Diplomacy.Treaties.Single().State);
        Assert.True(s.Diplomacy.Sanctioned("amsterdam", s.Week));
        Assert.Equal(Diplomacy.SanctionCapacity, s.Multiplier("route:amsterdam"));
        Assert.Equal("open", s.Charter.Active(s.Week));
        foreach (var r in s.Routes.Where(r => r.Id != "amsterdam"))
            Assert.Equal(others[r.Id], TradeSystem.EffectiveCapacity(s, r), 9);
        Assert.True(s.Dutch.Sanctioning);
        Assert.Equal(34, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.False(s.Diplomacy.CanOffer(s, "amsterdam"));
    }

    [Fact]
    public void SanctionEndsExactlyOnTime()
    {
        var s = Bound();
        Quarter(s, 0);
        Quarter(s, 0);
        var until = s.Diplomacy.SanctionUntil["amsterdam"];
        while (s.Week < until - 1) Week(s, 0);
        Assert.True(s.Diplomacy.Sanctioned("amsterdam", s.Week));
        Assert.Equal(Diplomacy.SanctionCapacity, s.Multiplier("route:amsterdam"));
        Week(s, 0);
        Assert.False(s.Diplomacy.Sanctioned("amsterdam", s.Week));
        Assert.Equal(1, s.Multiplier("route:amsterdam"));
        Assert.Single(s.Diplomacy.Treaties);
    }

    [Fact]
    public void IndemnityLiftsTheSanctionEarly()
    {
        var s = Bound();
        Quarter(s, 0);
        Quarter(s, 0);
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "compensate"));
        Assert.Equal(cash - Diplomacy.Indemnity, s.Treasury);
        Assert.False(s.Diplomacy.Sanctioned("amsterdam", s.Week));
        Assert.Equal(1, s.Multiplier("route:amsterdam"));
        Assert.Equal(39, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "compensate")));
    }

    [Fact]
    public void SanctionSurvivesSave()
    {
        var a = Bound();
        Quarter(a, 0);
        Quarter(a, 0);
        var path = Path.Combine(Path.GetTempPath(), "sanction-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            foreach (var s in new[] { a, b }) for (var i = 0; i < 30; i++) Week(s, 0);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.False(b.Diplomacy.Sanctioned("amsterdam", b.Week));
        }
        finally { File.Delete(path); }
    }
}
