using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class BillTests
{
    private static Cargo Shipment() => new() { RouteId = "persia", OwnerId = "armenian",
        Export = true, Documented = true, GoodId = "cloth", Payment = 1000.9, Quantity = 20, ArrivalWeek = 4 };

    [Fact]
    public void QuotesRequireDocumentedFutureExportsAndUseWholePayments()
    {
        var s = SimulationTests.City();
        s.Cargoes.AddRange([Shipment(), Shipment(), Shipment(), Shipment(), Shipment()]);
        s.Cargoes[2].Export = false;
        s.Cargoes[3].Documented = false;
        s.Cargoes[4].ArrivalWeek = 0;
        s = s.Copy();
        var route = s.Routes.Single(r => r.Id == "persia");
        Assert.Equal(new BillQuote("persia", 2, 2000, 1944, 4), BillBook.Quote(s, route));
        s.Week = 4;
        Assert.Null(BillBook.Quote(s, route));
    }
}
