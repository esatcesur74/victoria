using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class NetworkEconomyTests
{
    [Fact]
    public void ImportsPayOnceAndWaitForSpaceAfterArrival()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Goods["silk_cloth"].Stock = 25;
        var before = s.Treasury + city.Treasury;
        var order = new PlayerCommand("city_trade", "bursa", 800, "buy");
        CommandHandler.Execute(s, order);
        Assert.Equal(before, s.Treasury + city.Treasury);
        Assert.Equal(5, city.Goods["silk_cloth"].Stock);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s = s.Copy();
        var w = s.Warehouses.Single(w => w.Id == "state_granary");
        s.Week = 1;
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        s.Week++;
        w.Capacity = w.Stock.Values.Sum();
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        w.Capacity += 20;
        s.Network.Arrive(s);
        s.Network.Arrive(s);
        Assert.Equal(20, w.Stock["silk_cloth"]);
        Assert.Empty(s.Network.Shipments);
    }
}
