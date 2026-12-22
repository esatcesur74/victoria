using Sim.Core;
using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class SettlementPrecisionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DiscountedFractionsStayWithTheExporterUntilClearance(bool publicPurchase)
    {
        var s = SimulationTests.City();
        s.Week = 3 * 52;
        var seller = Funds(s, "armenian");
        var financier = Funds(s, "vakif");
        for (var i = 0; i < 3; i++)
            s.Bills.Mature(s, new Cargo { RouteId = "persia", OwnerId = "armenian", Payee = "vakif", Payment = 100.75 });
        Assert.Equal(seller, Funds(s, "armenian"));
        var treasury = s.Treasury;
        if (publicPurchase) CommandHandler.Execute(s, new("purchase_claim", "persia", 240, "vakif"));
        s = s.Copy();
        s.Week = 13 * 52;
        s.Bills.Resume(s);
        s.Bills.Resume(s);
        Assert.Equal(seller + 2.25, Funds(s, "armenian"));
        Assert.Equal(financier + (publicPurchase ? 240 : 300), Funds(s, "vakif"));
        Assert.Equal(treasury + (publicPurchase ? 60 : 0), s.Treasury);
        Assert.Equal(300, s.Bills.Collected);
        Assert.Empty(s.Bills.Frozen);
    }

    [Fact]
    public void ImportedGoodsAndCustomsReconcileEvenForSmallOrders()
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "venice");
        var before = Funds(s, route.OwnerId);
        var market = s.Market["wheat"];
        market.Price = 3;
        market.Sell = market.LegalSold = .125;
        route.ImportOffers["wheat"] = .125;
        for (var i = 0; i < 8; i++) TradeSystem.Settle(s);
        Assert.Equal(.09, s.TaxIncome["customs"], 8);
        // Proceeds split between merchant, customs and the porters' hamaliye (ECO-34).
        Assert.Equal(.125 * 8 * s.Policies.Porterage, s.TaxIncome["hamaliye"], 8);
        Assert.Equal(before + 3, Funds(s, route.OwnerId) + s.TaxIncome["customs"] + s.TaxIncome["hamaliye"], 8);
    }

    [Fact]
    public void ExportProceedsAreIndependentOfShipmentSplittingAndSave()
    {
        var s = SimulationTests.City();
        s.Features.Trade = false;
        var before = Funds(s, "merchant");
        for (var i = 0; i < 4; i++)
            s.Cargoes.Add(new() { Export = true, RouteId = "persia", OwnerId = "merchant",
                GoodId = "cloth", Quantity = 1, Payment = 5.25, ArrivalWeek = i });
        for (var i = 0; i < 4; i++)
        {
            s.Week = i;
            if (i == 2) s = s.Copy();
            new TradeSystem().Step(s);
        }
        Assert.Empty(s.Cargoes);
        Assert.Equal(before + 21, Funds(s, "merchant"));
    }

    [Fact]
    public void ForeignPurchaseReservesWholeCashButPaysTheExactPrice()
    {
        var s = SimulationTests.City();
        var r = s.Routes.Single(x => x.Id == "persia");
        s.Routes.RemoveAll(x => x != r);
        r.Prices.Clear();
        r.Prices["wheat"] = 1.25;
        r.CurrentPrices.Clear();
        r.ImportGoods = ["wheat"];
        r.Capacity = 5;
        s.Market["wheat"].Price = 15;
        var opening = Funds(s, r.OwnerId);
        new TradeSystem().Step(s);
        var cargo = Assert.Single(s.Cargoes);
        var cost = cargo.Quantity * r.CurrentPrices["wheat"] * Math.Pow(1 + r.Markup, r.Intermediaries.Length) * (1 + r.Freight);
        Assert.Equal(opening - cost, Funds(s, r.OwnerId), 7);
    }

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
