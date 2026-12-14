using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class NetworkEconomyTests
{
    [Fact]
    public void OutboundSilkHonorsOwnershipBansAndTravelTime()
    {
        var s = SimulationTests.City();
        var w = s.Warehouses.Single(x => x.Id == "state_granary");
        w.Stock["raw_silk"] = 50;
        w.ProducerLots.Add(new() { GoodId = "raw_silk", Quantity = 38 });
        var bursa = s.Cities["bursa"];
        var cash = s.Treasury + bursa.Treasury;
        s.Policies.ExportBans.Add("raw_silk");
        Assert.Null(s.Network.Quote(s, "bursa", false));
        s.Policies.ExportBans.Clear();
        var order = new PlayerCommand("city_trade", "bursa", 360, "sell");
        CommandHandler.Execute(s, order);
        Assert.Equal(38, w.Stock["raw_silk"]);
        Assert.Equal(cash, s.Treasury + bursa.Treasury);
        Assert.Equal(60, bursa.Goods["raw_silk"].Stock);
        s.Week = 2;
        s.Network.Arrive(s);
        Assert.Equal(72, bursa.Goods["raw_silk"].Stock);
        Assert.Equal(12, s.TotalTradeVolume);
    }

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
