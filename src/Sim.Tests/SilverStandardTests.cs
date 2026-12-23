using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SilverStandardTests
{
    [Fact]
    public void LowerSilverReducesAffordableLotsAndDoesNotRewriteSpot()
    {
        var s = SimulationTests.City();
        var stock = s.Cities["bursa"].Goods["silk_cloth"];
        stock.Stock = 100;
        stock.Price = 40;
        s.Treasury = 400;
        int Lots() => s.Network.Quote(s, "bursa", true)!.Quantity;
        Assert.Equal(10, Lots());
        s.Network.ImportStandards["bursa"] = new(80, 100);
        Assert.Equal(8, Lots());
        s.Network.ImportStandards["bursa"] = new(80, 0);
        s = s.Copy();
        Assert.Equal(6, Lots());
        Assert.Equal(375, s.Network.Quote(s, "bursa", true)!.Price);
        s.Network.ImportStandards["bursa"] = new(100, 100);
        Assert.Equal(10, Lots());
        Assert.Equal(40, s.Cities["bursa"].Goods["silk_cloth"].Price);
        Assert.Equal(2, new SilverStandard(1, 0).Premium());
        Assert.Throws<InvalidOperationException>(() => new SilverStandard(0, 100).Premium());
    }
}
