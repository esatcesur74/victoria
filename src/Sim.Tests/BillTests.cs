using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class BillTests
{
    [Fact]
    public void AssignmentMovesExistingFundsAndPaysOnlyTheHolderAfterReload()
    {
        var s = SimulationTests.City();
        s.Cargoes.Add(Shipment());
        var lender = s.Owners.Single(o => o.Id == "vakif");
        var seller = s.Owners.Single(o => o.Id == "armenian");
        var before = seller.Cash + lender.Cash;
        var command = new PlayerCommand("discount_bills", "persia", 982, "vakif");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("discount_bills", "persia", 972, "vakif")));
        CommandHandler.Execute(s, command);
        Assert.Equal(before, seller.Cash + lender.Cash);
        Assert.Equal(982, s.Cargoes.Single().DiscountAdvance);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        s = s.Copy();
        s.Week = 4;
        s.Features.Trade = false;
        new TradeSystem().Step(s);
        new TradeSystem().Step(s);
        Assert.Equal(lender.Cash + 1000, s.Owners.Single(o => o.Id == "vakif").Cash);
        Assert.Equal(seller.Cash, s.Owners.Single(o => o.Id == "armenian").Cash);
    }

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
