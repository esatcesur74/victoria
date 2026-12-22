using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class ContrabandTests
{
    [Theory]
    [InlineData(1,0)]
    [InlineData(0,10)]
    public void OnlyUnseizedGoodsCanLeave(double risk,double shipped)
    {
        var s = SimulationTests.City();
        var r = s.Routes.Single(x => x.Id == "persia");
        r.Prices["cloth"] = r.CurrentPrices["cloth"] = 500;
        r.LastVolumes["cloth"] = r.SmuggledVolumes["cloth"] = 10;
        s.Market["cloth"].Fulfillment = 1;
        var ring = new Contraband { Broker = "merchant", Detection = risk };
        s.Network.Smuggling.Add(r.Id,ring);
        TradeSystem.Settle(s);
        Assert.Equal(shipped,r.SettledVolumes["cloth"]);
        Assert.Equal(10,ring.Seized + ring.Dispatched);
        Assert.True(ring.Fees > 0);
        Assert.Equal(risk == 1,ring.Fines > 0);
        Assert.DoesNotContain(s.Cargoes,c => c.RouteId == r.Id && c.Documented);
        if (risk == 1) Assert.DoesNotContain(s.Cargoes,c => c.RouteId == r.Id);
    }
}
