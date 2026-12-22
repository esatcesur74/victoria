using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class LagoonTests
{
    [Fact]
    public void AcceptedGrainPaysOneFreightAndOneCustomsCharge()
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "venice");
        route.CurrentPrices["wheat"] = 12;
        route.LastVolumes["wheat"] = 6;
        var market = s.Market["wheat"];
        market.Fulfillment = .5;
        var bid = TradeSystem.Quote(s, route, "wheat");
        TradeSystem.Settle(s);
        Assert.Equal(3, s.Lagoon.Delivered);
        Assert.Equal(3 * bid * (1 - route.Freight), s.Lagoon.DirectPayments, 8);
        Assert.Equal(3 * market.Price * TradeSystem.CustomsRate(s, route), s.TaxIncome["customs"], 8);
        Assert.Equal(12 + 3 - 6, s.Lagoon.Grain);
        Assert.Equal(0, s.Amsterdam.Delivered);
    }

    [Fact]
    public void DepletionMovesOnlyGrainBidsAndResumesFromTheSameStock()
    {
        var s = SimulationTests.City();
        var r = s.Routes.Single(r => r.Id == "venice");
        var cotton = TradeSystem.Quote(s, r, "cotton");
        var wheat = TradeSystem.Quote(s, r, "wheat");
        for (var i = 0; i < 3; i++) { s.Lagoon.EndWeek(s); s.Week++; }
        s = s.Copy();
        r = s.Routes.Single(r => r.Id == "venice");
        Assert.Equal(6, s.Lagoon.Shortfall);
        Assert.Equal(wheat * 1.1, TradeSystem.Quote(s, r, "wheat"), 8);
        Assert.Equal(cotton, TradeSystem.Quote(s, r, "cotton"));
    }
}
