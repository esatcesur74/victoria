using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TransportAssetTests
{
    [Fact]
    public void DeferredRepairsReduceActualDispatchAndChargeOnce()
    {
        var s = SimulationTests.City();
        var c = s.Cities["bursa"];
        c.RoadComplete = true;
        c.Treasury = s.Treasury = 10000;
        c.Goods[c.Product].Stock = 100;
        c.Goods[c.Product].Price = 1;
        s.Network.Port = new() { Defer = true };
        s.Network.Roads["bursa"] = new() { Defer = true };
        for (s.Week = 0; s.Week < 26; s.Week++) s.Network.Supply(s);
        Assert.Equal(22,s.Network.Quote(s,"bursa",true)!.Quantity);
        s.Network.Port.Defer = false;
        s.Network.Roads["bursa"].Defer = false;
        s.Network.Supply(s);
        s.Network.Supply(s);
        Assert.Equal(30,s.Network.Quote(s,"bursa",true)!.Quantity);
        Assert.Equal(10000-27*4,c.Treasury);
        Assert.Equal(10000-27*8,s.Treasury);
        var poor = new TransportAsset { Wear=15 };
        Assert.Equal(0,poor.Upkeep(1,0,8));
        Assert.Equal(16,poor.Wear);
    }
}
