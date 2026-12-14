using Sim.Core;
using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class SettlementPrecisionTests
{
    private static double Funds(SimState s, string id)
    {
        var owner = s.Owners.Single(x => x.Id == id);
        return owner.Cash + owner.MoneyRemainder;
    }

    [Fact]
    public void WarehouseSplitsSalesWithTheOwnerOfADemolishedFarm()
    {
        var s = SimulationTests.City();
        var merchant = Funds(s, "merchant");
        var foundation = Funds(s, "vakif");
        s.Warehouses.Clear();
        s.Warehouses.Add(new()
        {
            OwnerId = "merchant", Stock = new() { ["wheat"] = 4 }, PostedSells = new() { ["wheat"] = 1 },
            ProducerLots = [new() { OwnerId = "vakif", BuildingId = "removed", GoodId = "wheat", Quantity = 1 }]
        });
        s.Market["wheat"] = new() { Price = 3, Sell = 1, LegalSold = 1 };
        WarehouseSystem.Settle(s);
        Assert.Equal(foundation + .75, Funds(s, "vakif"));
        Assert.Equal(merchant + 2.25, Funds(s, "merchant"));
        s = s.Copy();
        for (var i = 0; i < 3; i++) WarehouseSystem.Settle(s);
        Assert.Equal(foundation + 3, Funds(s, "vakif"));
        Assert.Equal(merchant + 9, Funds(s, "merchant"));
        Assert.Empty(s.Warehouses.Single().ProducerLots);
    }

    [Fact]
    public void PrivateWarehouseCannotAcquireRepeatedSmallOrdersForFree()
    {
        var s = SimulationTests.City();
        var before = Funds(s, "merchant");
        s.Warehouses.Clear();
        s.Warehouses.Add(new() { OwnerId = "merchant", PostedBuys = new() { ["wheat"] = .125 } });
        s.Market["wheat"] = new() { Price = 3, Buy = 1 };
        WarehouseSystem.Settle(s);
        Assert.Equal(before - 1, s.Owners.Single(o => o.Id == "merchant").Cash);
        for (var i = 1; i < 8; i++) WarehouseSystem.Settle(s);
        Assert.Equal(1, s.Warehouses.Single().Stock["wheat"]);
        Assert.Equal(before - 3, Funds(s, "merchant"));
    }
}
