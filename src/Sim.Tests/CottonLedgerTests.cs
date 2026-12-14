using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class CottonLedgerTests
{
    [Fact]
    public void DutchBidIsLockedAtDispatchAndStockReconcilesAfterDelivery()
    {
        var s = SimulationTests.City();
        s.Week = 12 * 52;
        var port = s.Routes.Single(r => r.Id == "amsterdam");
        port.DelayWeeks = 2;
        s.Amsterdam.PolicyFactor = 1.1;
        Assert.Equal(27.5, TradeSystem.Quote(s, port, "cotton"), 8);
        port.LastVolumes["cotton"] = 10;
        s.Market["cotton"].Fulfillment = 1;
        TradeSystem.Settle(s);
        var shipment = Assert.Single(s.Cargoes);
        Assert.Equal(253, shipment.Payment, 8);
        Assert.Equal(0, s.Amsterdam.DirectPayments);
        s = s.Copy();
        s.Amsterdam.PolicyFactor = .5;
        s.Week += 2;
        s.Features.Trade = false;
        new TradeSystem().Step(s);
        new TradeSystem().Step(s);
        var book = s.Amsterdam;
        Assert.Equal(10, book.Delivered);
        Assert.Equal(253, book.DirectPayments, 8);
        Assert.Equal(0, book.AssignedFace);
        Assert.Equal(32 + book.Delivered, book.Cotton + book.Consumed, 8);
        Assert.Equal(AmsterdamMarket.WeeklyNeed, book.Consumed + book.UnfilledNeed, 8);
    }

    [Fact]
    public void FrozenAssignmentCanArriveWithoutPayingExporterAgain()
    {
        var s = SimulationTests.City();
        s.Week = 624;
        var port = s.Routes.Single(r => r.Id == "amsterdam");
        port.ClosedFrom = port.ClosedThrough = s.Year;
        s.Features.Trade = false;
        s.Cargoes.Add(new() { Export = true, RouteId = port.Id, OwnerId = port.OwnerId,
            GoodId = "cotton", Quantity = 10, Payment = 230, Payee = "merchant", ArrivalWeek = s.Week });
        var owner = s.Owners.Single(o => o.Id == port.OwnerId);
        var before = owner.Cash;
        new TradeSystem().Step(s);
        Assert.Equal(before, owner.Cash);
        Assert.Equal(230, Assert.Single(s.Bills.Frozen).Face);
        Assert.Equal(230, s.Amsterdam.AssignedFace);
        Assert.Equal(0, s.Amsterdam.DirectPayments);
        Assert.Equal(42, s.Amsterdam.Cotton);
    }
}
