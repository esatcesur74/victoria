using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class NetworkStockTests
{
    [Fact]
    public void RegionalShortfallRecoversAtArrivalWithoutDoubleCounting()
    {
        var s = SimulationTests.City();
        var b = s.Cities["bursa"];
        b.Treasury = 5000;
        b.Supply = 10;
        b.WorkshopCapacity = 10;
        b.InputPerUnit = 1;
        b.Residents = 100;
        b.NeedPerResident = .1;
        var raw = b.Goods["raw_silk"];
        raw.Stock = 0;
        raw.Price = 10;
        var goods = b.Goods[b.Product];
        goods.Stock = 0;
        var depot = s.Warehouses.Single(w => w.Id == "state_granary");
        depot.Stock["raw_silk"] = 20;
        var opening = NetworkStock.Read(s,"raw_silk").Total;
        Assert.True(LocalPlan.Decide(b).ImportBudget >= 200);
        s.Network.Dispatch(s,new("city_trade","bursa",200,"sell"));
        Assert.Equal(20,NetworkStock.Read(s,"raw_silk").InTransit);
        for (int i = 0; i < 4; i++,s.Week++)
        {
            s.Network.Arrive(s);
            s.Network.Arrive(s);
            b.Produce("spring",0);
            b.ClearMarket(s);
            Assert.Equal(i < 2 ? 10 : 0,b.Shortfall);
            Assert.Equal(opening - Math.Max(0,i-1)*10,NetworkStock.Read(s,"raw_silk").Total);
        }
        Assert.Empty(s.Network.Shipments);
        b.Produce("spring");
        b.ClearMarket(s);
        Assert.Equal(0,b.Shortfall);
        Assert.Equal(opening-20,NetworkStock.Read(s,"raw_silk").Total);
    }
}
