using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class LocalPlanTests
{
    [Fact]
    public void OnlyLocalStateDrivesQuarterlyDecisions()
    {
        var s = SimulationTests.City();
        var b = s.Cities["bursa"];
        var c = s.Cities["selanik"];
        b.Treasury = 5000;
        b.Shortfall = 1;
        b.Support = 75;
        b.Goods[b.Material].Stock = 10000;
        c.Goods[c.Material].Stock = 0;
        c.Treasury = 800;
        c.Support = 45;
        Assert.Equal(new LocalPlan("relief", false, 300), LocalPlan.Decide(c));
        s.Network.Rivals.Add("bursa");
        var other = s.Copy();
        other.Cities["selanik"].Treasury = 0;
        foreach (var state in new[] { s, other })
        {
            state.Network.Supply(state);
            state.Network.Supply(state);
            Assert.Equal(13, state.Cities["bursa"].CompletionWeek);
            Assert.Equal(3800, state.Cities["bursa"].Treasury);
        }
    }
}
