using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class PorterageTests
{
    [Fact]
    public void MerchantsPayThePortersAndTheCentreTakesNoShare()
    {
        var s = SimulationTests.City();
        Assert.Equal(Policies.DefaultPorterage, s.Policies.Porterage);
        var route = s.Routes.Single(r => r.Id == "venice");
        var owner = s.Owners.First(o => o.Id == route.OwnerId);
        var market = s.Market["wheat"];
        market.Price = 3;
        market.Sell = market.LegalSold = 10;
        route.ImportOffers["wheat"] = 10;
        var cash = owner.Cash;
        TradeSystem.Settle(s);
        Assert.Equal(10 * s.Policies.Porterage, s.TaxIncome["hamaliye"], 8);
        var taxable = s.TaxableRevenueYear;
        new Sim.Politics.TaxSystem().Step(s);
        Assert.Equal(s.TaxIncome.Values.Sum() - s.TaxIncome.GetValueOrDefault("hamaliye"), s.TaxableRevenueYear - taxable, 6);
    }

    [Fact]
    public void OldSavesAndPortlessCitiesPayNothing()
    {
        var s = SimulationTests.City();
        s.Policies.Porterage = 0;
        var owner = s.Owners.First();
        TradeSystem.Porterage(s, owner, 100);
        Assert.False(s.TaxIncome.ContainsKey("hamaliye"));
        s.Policies.Porterage = 1;
        s.Buildings.RemoveAll(b => b.DefId == "port");
        TradeSystem.Porterage(s, owner, 100);
        Assert.False(s.TaxIncome.ContainsKey("hamaliye"));
    }
}
