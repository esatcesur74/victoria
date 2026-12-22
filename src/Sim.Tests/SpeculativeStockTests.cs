using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SpeculativeStockTests
{
    [Fact]
    public void BubbleReversesWithoutCreatingGoods()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.Treasury = 100000;
        var stock = town.Goods["raw_silk"];
        stock.Stock = stock.Demand = 20;
        long Cash() => town.Treasury + s.Owners.Single(o => o.Id == "merchant").Cash;
        double Spot() => SpeculativeStock.Spot(s,"bursa","raw_silk");
        var opening = NetworkStock.Read(s,"raw_silk").Total;
        var money = Cash();
        var price = Spot();
        SpeculativeStock.Trade(s,"bursa","raw_silk","merchant",10);
        Assert.True(Spot() > price);
        Assert.Equal(opening,NetworkStock.Read(s,"raw_silk").Total);
        SpeculativeStock.Trade(s,"bursa","raw_silk","merchant",-10);
        Assert.Equal(price,Spot());
        Assert.Equal(money,Cash());
        stock.Stock -= 10;
        Assert.Equal(opening-10,NetworkStock.Read(s,"raw_silk").Total);
        Assert.Throws<InvalidOperationException>(() => SpeculativeStock.Trade(s,"bursa","raw_silk","merchant",-1));
    }
}
