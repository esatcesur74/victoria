using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class LuxuryBasketTests
{
    [Fact]
    public void RentTakesPriorityOverLuxuryGoods()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        var lease = s.Network.Leases["bursa"] = new("merchant", "armenian", city.Residents, false);
        var trader = s.Owners.Single(o => o.Id == "merchant");
        trader.Cash = lease.Value(city) / 52;
        city.Goods["silk_cloth"].Price = 1;
        city.Goods["silk_cloth"].Stock = 100;
        s.Network.Baskets["merchant"] = new("bursa", "silk_cloth", HouseholdRank.Notable, 0);
        s.Network.Supply(s);
        Assert.Equal(0, trader.Cash);
        Assert.Equal(0, lease.Arrears);
        Assert.Equal(0, s.Network.Baskets["merchant"].Units);
    }

    [Theory]
    [InlineData(HouseholdRank.Laborer, 1)]
    [InlineData(HouseholdRank.Artisan, 5)]
    [InlineData(HouseholdRank.Merchant, 10)]
    [InlineData(HouseholdRank.Notable, 12)]
    public void OnlySurplusFundsConsumption(HouseholdRank rank, int expected)
    {
        var s = SimulationTests.City();
        s.Owners.Single(o => o.Id == "merchant").Cash = 2000;
        var city = s.Cities["bursa"];
        var opening = city.Treasury;
        var good = city.Goods["silk_cloth"];
        good.Stock = 12;
        good.Price = 10;
        s.Network.Baskets["merchant"] = new("bursa", "silk_cloth", rank, 1000);
        s.Network.Supply(s);
        s = s.Copy();
        s.Network.Supply(s);
        Assert.Equal(expected, s.Network.Baskets["merchant"].Units);
        Assert.Equal(opening + expected * 10, s.Cities["bursa"].Treasury);
        Assert.Equal(12 - expected, s.Cities["bursa"].Goods["silk_cloth"].Stock);
        var owner = s.Owners.Single(o => o.Id == "merchant");
        Assert.Equal(2000 - expected * 10, owner.Cash);
        owner.Cash = 999;
        s.Week++;
        s.Network.Supply(s);
        Assert.Equal(0, s.Network.Baskets["merchant"].Spent);
    }
}
