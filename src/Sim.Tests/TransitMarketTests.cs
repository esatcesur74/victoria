using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TransitMarketTests
{
    [Fact]
    public void CompareOpenPortsAndBookOnlyOnce()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        s.Cargoes.Add(new() { RouteId = "persia", GoodId = "raw_silk", OwnerId = "armenian",
            Quantity = 5, ArrivalWeek = 157 });
        var options = TransitMarket.Offers(s, "persia", 0);
        Assert.True(options.Length >= 2);
        Assert.Equal(options.Min(q => q.Cost), options[0].Cost);
        var cash = s.Treasury;
        var best = TransitMarket.Offers(s, "persia", 100)[0];
        Assert.True(TransitMarket.Redirect(s, "persia", 100));
        Assert.False(TransitMarket.Redirect(s, "persia", 100));
        Assert.Equal(best.Via, s.Cargoes.Single().TransitRoute);
        Assert.Equal(cash - best.Cost, s.Treasury);
    }

    [Fact]
    public void OverCapacityDoesNotSpendOrMove()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        var cash = s.Treasury;
        s.Cargoes.Add(new() { RouteId = "persia", GoodId = "raw_silk", Quantity = 10000 });
        Assert.False(TransitMarket.Redirect(s, "persia", 0));
        Assert.Equal(cash, s.Treasury);
        Assert.Empty(s.Cargoes.Single().TransitRoute);
    }
}
