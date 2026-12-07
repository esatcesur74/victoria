using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Xunit;

namespace Sim.Tests;

public class SimulationTests
{
    internal static Definitions Data() => Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"));
    internal static SimState City(bool core = false) => SimState.Create(Data(), 42, core ? Features.CoreEconomy() : null);

    [Fact]
    public void ApprovedStartHas1925PeopleAndStartsPaused()
    {
        var s = City();
        Assert.Equal(1925, s.Population);
        Assert.Null(s.PendingEvent);
        Assert.False(new TickRunner().Advance(s));
    }

    [Fact]
    public void FirstWeekProducesCalibratedFoodVolumesAndOilScarcity()
    {
        var s = City(true); s.Paused = false;
        new TickRunner().Advance(s);
        Assert.Equal(1200, s.Market["wheat"].Sell, 6);
        Assert.Equal(800, s.Market["barley"].Sell, 6);
        Assert.Equal(300, s.Market["fish"].Sell, 6);
        Assert.True(s.Market["olive_oil"].Price > 15);
        Assert.Equal(1, s.Week);
    }

    [Fact]
    public void EqualSeedsAndInputsProduceIdenticalState()
    {
        var a = City(); var b = City(); a.Paused = b.Paused = false;
        var runner = new TickRunner();
        for (var i = 0; i < 52; i++) { runner.Advance(a); runner.Advance(b); }
        Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        Assert.NotEmpty(a.History);
    }

    [Fact]
    public void RandomSequenceContinuesFromSerializedState()
    {
        var r = new SimRandom(123); r.NextDouble();
        var restored = JsonSerializer.Deserialize<SimRandom>(JsonSerializer.Serialize(r))!;
        Assert.Equal(r.NextDouble(), restored.NextDouble());
        Assert.NotEqual(new SimRandom(2).NextDouble(), new SimRandom(3).NextDouble());
    }

    [Fact]
    public void PriceCeilingCannotCreatePhysicalSupply()
    {
        var s = City(true); s.Paused = false;
        s.Policies.PriceCaps["bread"] = 3;
        new TickRunner().Advance(s);
        var m = s.Market["bread"];
        Assert.Equal(3, m.Price);
        Assert.True(m.BlackMarket > 0);
        Assert.True(m.Buy * m.Fulfillment + m.BlackMarket <= m.Sell + 1e-8);
    }

    [Fact]
    public void HundredWeeksRetainOnlyBoundedHistory()
    {
        var s = City(true); s.Paused = false;
        for (var i = 0; i < 100; i++) new TickRunner().Advance(s);
        Assert.Equal(100, s.Week);
        Assert.Equal(12, s.Market["bread"].History.Count);
        Assert.True(s.History.Count <= 52);
    }
}
