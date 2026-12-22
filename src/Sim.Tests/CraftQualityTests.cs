using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CraftQualityTests
{
    [Fact]
    public void WeeklyTrainingRaisesOnlyTheExportQuote()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Goods[city.Material].Used = city.Goods[city.Material].Output = 10;
        city.Goods[city.Product].Price = 50;
        city.Goods[city.Product].Stock = 10;
        s.Treasury = 5000;
        s.Network.Trades["bursa"] = new() { Masters = 5 };
        s.Network.Specialties["bursa"] = new(city.Material, 5);
        for (int i = 0; i < 24; i++) { s.Network.Supply(s); s.Week++; }
        Assert.Equal(600, s.Network.Quote(s, "bursa", true)!.Price);
        s = s.Copy();
        s.Network.Trades["bursa"].Masters--;
        s.Network.Supply(s);
        s.Network.Supply(s);
        Assert.Equal(18, s.Network.Specialties["bursa"].Grade);
        s.Week++;
        s.Network.Trades["bursa"].Masters++;
        s.Cities["bursa"].Goods[city.Material].Output = 0;
        s.Network.Supply(s);
        Assert.Equal(16, s.Network.Specialties["bursa"].Grade);
    }
}
