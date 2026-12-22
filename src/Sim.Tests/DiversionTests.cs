using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class DiversionTests
{
    private static SimState Opening()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        s.Cargoes.Add(new() { RouteId = "persia", GoodId = "raw_silk", OwnerId = "armenian", Quantity = 5, ArrivalWeek = 157 });
        return s;
    }

    [Fact]
    public void RedirectedSilkKeepsOriginalOwnerAndIsSoldExactlyOnce()
    {
        var s = Opening();
        var cash = s.Treasury;
        var quote = ImportDiversion.Quote(s, "persia", "istanbul")!;
        var command = new PlayerCommand("reroute_import", "persia", quote.Cost, "istanbul");
        CommandHandler.Execute(s, command);
        Assert.Equal(cash - quote.Cost, s.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        s = s.Copy();
        var shipment = Assert.Single(s.Cargoes);
        Assert.Equal("armenian", shipment.OwnerId);
        Assert.Equal(159, shipment.ArrivalWeek);
        var trade = new TradeSystem();
        s.Week = 158;
        trade.Step(s);
        Assert.False(shipment.Landed);
        s.Week++;
        new Sim.Economy.ModifierSystem().Step(s);
        trade.Step(s);
        Assert.True(shipment.Landed);
        Assert.Equal(5, s.Routes.Single(r => r.Id == "persia").ImportOffers["raw_silk"]);
        s.Market["raw_silk"].Buy = 5;
        new Sim.Economy.PriceSystem().Step(s);
        TradeSystem.Settle(s);
        Assert.DoesNotContain(shipment, s.Cargoes);
        Assert.Null(ImportDiversion.Quote(s, "persia", "istanbul"));
    }

    [Fact]
    public void IllegalOrUnfundedDiversionDoesNotTouchCargo()
    {
        var s = Opening();
        var cargo = s.Cargoes.Single();
        Assert.Null(ImportDiversion.Quote(s, "persia", "london"));
        var quote = ImportDiversion.Quote(s, "persia", "istanbul")!;
        s.Treasury = quote.Cost - 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s,
            new("reroute_import", "persia", quote.Cost, "istanbul")));
        Assert.Equal(157, cargo.ArrivalWeek);
        Assert.Equal("", cargo.TransitRoute);
        cargo.Quantity = 10000;
        Assert.Null(ImportDiversion.Quote(s, "persia", "istanbul"));
        cargo.Quantity = 5;
        cargo.Export = true;
        Assert.Null(ImportDiversion.Quote(s, "persia", "istanbul"));
    }
}
