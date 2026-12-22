using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class MarketLetterTests
{
    [Fact]
    public void CurrentSecretCannotChangeARivalsBudget()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        s.Network.Rivals.Add("bursa");
        city.Goods[city.Material].Stock = 0;
        city.Goods[city.Material].Price = 10;
        s.Market[city.Material].Price = 5;
        s.Network.Supply(s);
        Assert.Equal(0,s.Network.RivalBudget("bursa",city,0));
        s.Week = 3;
        s.Market[city.Material].Price = 50;
        s.Network.Supply(s);
        var letter = s.Copy().Network.KnownPrice("bursa",city.Material,3)!;
        Assert.Equal(3,letter.Age(3));
        Assert.Equal(s.CityId,letter.Source);
        Assert.Equal(5,letter.Price);
        Assert.True(s.Network.RivalBudget("bursa",city,3) > 0);
        Assert.Equal(0,s.Network.RivalBudget("bursa",city,6));
        Assert.Equal(0,s.Network.RivalBudget("bursa",city,17));
    }
}
