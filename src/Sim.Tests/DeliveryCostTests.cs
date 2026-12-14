using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class DeliveryCostTests
{
    [Fact]
    public void TwoSilkSuppliersReconcileToTheActualQuoteWithoutChargingTwice()
    {
        var s = SimulationTests.City();
        var profiles = s.Defs.City.RegionalSources;
        profiles.Add("peer", profiles["bursa"] with { Name = "Test", ImportedShare = 0, SupplyRoute = "" });
        CityEconomy.EnsureCities(s);
        foreach (var id in new[] { "bursa", "peer" })
        {
            var city = s.Cities[id];
            city.Goods["silk_cloth"].Stock = 20;
            city.Goods["silk_cloth"].Price = 100;
            city.Goods["raw_silk"].Price = 60;
        }
        var cash = s.Treasury;
        DeliveryCost Quote(string id) => DeliveryCost.Estimate(s, id, 10, 2, .03m)!;
        var bursa = Quote("bursa");
        var peer = Quote("peer");
        Assert.Equal(1200m, bursa.Materials);
        Assert.Equal(200m, bursa.Labour);
        Assert.Equal(100m, bursa.Tax);
        Assert.Equal(80m, bursa.Freight);
        Assert.Equal(60m, bursa.Brokerage);
        Assert.Equal(360m, bursa.Margin);
        Assert.Equal(320m, peer.Margin);
        Assert.Equal(2000m, peer.Expenses + peer.Margin);
        s.Cities["peer"].RoadComplete = true;
        Assert.Equal(bursa.Margin, Quote("peer").Margin);
        s.Cities["peer"].Policy = "levy";
        Assert.Equal(160m, Quote("peer").Tax);
        Assert.Equal(cash, s.Treasury);
        Assert.Empty(s.Network.Shipments);
        s.Network.Dispatch(s, new("city_trade", "bursa", bursa.Offer.Price, "buy"));
        Assert.Equal(bursa.Offer, Assert.Single(s.Network.Shipments));
        Assert.Equal(cash - 2000, s.Treasury);
        Assert.Null(DeliveryCost.Estimate(s, "bursa", 10, 2, .03m));
    }

    [Fact]
    public void QuotesRespectBudgetAndExposeLosses()
    {
        var s = SimulationTests.City();
        s.Cities["bursa"].Goods["silk_cloth"].Stock = 40;
        s.Cities["bursa"].Goods["silk_cloth"].Price = 100;
        var quote = DeliveryCost.Estimate(s, "bursa", 101, 0, 0, 399)!;
        Assert.Equal(3, quote.Offer.Quantity);
        Assert.True(quote.Margin < 0);
        Assert.Throws<ArgumentException>(() => DeliveryCost.Estimate(s, "bursa", 0, -1, 0));
    }
}
