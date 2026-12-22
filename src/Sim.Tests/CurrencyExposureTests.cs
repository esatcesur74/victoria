using Sim.Economy;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class CurrencyExposureTests
{
    [Theory]
    [InlineData(1, 100, 20)]
    [InlineData(.8, 125, 25)]
    [InlineData(.5, 200, 40)]
    public void ImportsAndPayrollRepriceButExistingCreditDoesNot(double value, double price, double wage)
    {
        var s = SimulationTests.City();
        TermCredit.Sign(s, "merchant");
        s.CurrencyValue = value;
        var route = s.Routes.Single(r => r.Id == "persia");
        route.CurrentPrices["raw_silk"] = 100;
        route.Markup = 0;
        var before = route.CurrentPrices["raw_silk"];
        for (int i = 0; i < 10; i++) Assert.Equal(price, TradeSystem.ImportQuote(s, route, "raw_silk"), 8);
        Assert.Equal(before, route.CurrentPrices["raw_silk"]);
        s.Buildings = [new() { DefId = "weaver", OwnerId = "merchant", Wage = 20, Employment = new() { ["esnaf_ustasi"] = 1 } }];
        new WagesSystem().Step(s);
        Assert.Equal(wage, 10000 - s.Buildings.Single().Cash, 8);
        Assert.Equal(5750, s.Credit!.LenderClaim);
    }

    [Fact]
    public void UnprofitableReplacementCannotReverseTradeOrRebillExistingCargo()
    {
        var s = SimulationTests.City();
        s.Routes.RemoveAll(r => r.Id != "persia");
        var route = s.Routes.Single();
        route.Prices = new() { ["raw_silk"] = 25 };
        route.CurrentPrices = new(route.Prices);
        s.Market["raw_silk"].Price = 40;
        var trade = new TradeSystem();
        trade.Step(s);
        var shipment = Assert.Single(s.Cargoes);
        var owner = s.Owners.Single(o => o.Id == shipment.OwnerId);
        var paid = owner.Cash + owner.MoneyRemainder;
        s.Week++;
        s.CurrencyValue = .5;
        trade.Step(s);
        Assert.Same(shipment, Assert.Single(s.Cargoes));
        Assert.Equal(paid, owner.Cash + owner.MoneyRemainder);
        Assert.Empty(route.LastVolumes);
    }
}
