using Sim.Core;
using Sim.Save;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class IstanbulSupplyTests
{
    [Fact]
    public void QuotaOnlyProtectsTheLastUnitsWithoutBlockingTheContract()
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "istanbul");
        s.Market["wheat"].Price = 1;
        s.Market["wheat"].Sell = 100;
        s.Provisioning["wheat"] = 999.9;
        var trade = new TradeSystem();
        CommandHandler.Execute(s, new("istanbul_quota_only", Value: 1));
        trade.Step(s);
        Assert.InRange(route.LastVolumes["wheat"], .00001, .100001);
        s.Provisioning["wheat"] = 1000;
        trade.Step(s);
        Assert.Equal(0, route.LastVolumes.GetValueOrDefault("wheat"));
        CommandHandler.Execute(s, new("istanbul_quota_only", Value: 0));
        trade.Step(s);
        Assert.True(route.LastVolumes["wheat"] > 1);
    }

    private static SimState Dispatch(int delay)
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "istanbul");
        route.DelayWeeks = delay;
        route.CurrentPrices["wheat"] = 8;
        route.LastVolumes["wheat"] = 100;
        var market = s.Market["wheat"];
        market.Buy = 100;
        market.Sell = 50;
        market.Fulfillment = .5;
        TradeSystem.Settle(s);
        Assert.Equal(50, s.Provisioning["wheat"], 8);
        return s;
    }

    [Fact]
    public void SameWeekDeliveryConsumesOnlyAvailableWheat()
    {
        var s = Dispatch(0);
        var demand = 1200d / 52;
        Assert.Equal(50 - demand, s.IstanbulWheatStock, 8);
        Assert.Equal(0, s.IstanbulWheatShortfall);
        s.Routes.Clear();
        TradeSystem.Settle(s);
        TradeSystem.Settle(s);
        Assert.Equal(0, s.IstanbulWheatStock);
        Assert.Equal(3 * demand - 50, s.IstanbulWheatShortfall, 8);
    }

    [Fact]
    public void SeasonsRedistributeAnnualDemandAndStockMovesTheQuote()
    {
        var s = SimulationTests.City();
        var shortage = IstanbulMarket.Price(s);
        s.IstanbulWheatStock = 400;
        Assert.True(IstanbulMarket.Price(s) < shortage);
        var total = 0d;
        for (s.Week = 0; s.Week < 52; s.Week++) total += IstanbulMarket.Demand(s);
        Assert.Equal(1000, total, 7);
        Assert.Equal(400, s.IstanbulWheatStock);
    }

    [Fact]
    public void OnlySurplusWheatReceivesTheSpotPrice()
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "istanbul");
        route.DelayWeeks = 1;
        s.Provisioning["wheat"] = 990;
        route.LastVolumes["wheat"] = 30;
        s.Market["wheat"].Fulfillment = 1;
        var quote = IstanbulMarket.Price(s);
        TradeSystem.Settle(s);
        Assert.Equal((10 * 6 + 20 * quote) * (1 - route.Freight), Assert.Single(s.Cargoes).Payment, 8);
    }

    [Fact]
    public void SaveBeforeArrivalPreservesOnePaymentAndOneDelivery()
    {
        var s = Dispatch(2);
        var cargo = Assert.Single(s.Cargoes);
        Assert.Equal(0, s.IstanbulWheatStock);
        var path = Path.GetTempFileName();
        try
        {
            s.Week = 1;
            SaveGame.Write(s, path);
            s = SaveGame.Read(s.Defs, path);
            var owner = s.Owners.Single(o => o.Id == cargo.OwnerId);
            var cash = owner.Cash;
            s.Routes.Clear();
            var trade = new TradeSystem();
            trade.Step(s);
            Assert.Equal(cash, owner.Cash);
            Assert.Equal(0, s.IstanbulWheatStock);
            s.Week++;
            trade.Step(s);
            Assert.Empty(s.Cargoes);
            s.Week++;
            trade.Step(s);
            Assert.Equal(50, s.IstanbulWheatStock, 8);
            Assert.Equal(cash + (long)cargo.Payment, owner.Cash);
            Assert.Equal(50, s.Provisioning["wheat"], 8);
        }
        finally { File.Delete(path); }
    }
}
