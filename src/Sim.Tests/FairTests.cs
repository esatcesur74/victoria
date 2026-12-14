using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FairTests
{
    [Fact]
    public void FairLoadsLockThePriceAndPayOnlyOnArrival()
    {
        var s = SimulationTests.City();
        var seller = s.Cities["selanik"];
        seller.Goods["aba"].Stock = 50;
        var before = seller.Treasury;
        Accept(s);
        s.Fairs.Dispatch(s);
        s.Fairs.Dispatch(s);
        Assert.Equal(42, seller.Goods["aba"].Stock);
        Assert.Equal(before, seller.Treasury);
        seller.Goods["aba"].Price = 60;
        s = s.Copy();
        s.Week = 2;
        s.Fairs.Deliver(s);
        s.Fairs.Deliver(s);
        Assert.Equal(before + 216, s.Cities["selanik"].Treasury);
        Assert.Equal(8, s.Fairs.Order!.Delivered);
        s.Policies.ExportBans.Add("aba");
        s.Fairs.Dispatch(s);
        Assert.Empty(s.Fairs.InTransit);
        s.Policies.ExportBans.Clear();
        s.Week = 11;
        s.Fairs.Dispatch(s);
        Assert.Empty(s.Fairs.InTransit);
    }

    private static FairOrder Accept(SimState s)
    {
        var bid = RegionalFairs.Opportunity(s)!;
        CommandHandler.Execute(s, new("fair_accept", bid.Buyer, bid.Budget, bid.Seller));
        return s.Fairs.Order!;
    }

    [Fact]
    public void SeasonalOrdersReserveAndReleaseTheBuyersOwnFundsOnce()
    {
        var s = SimulationTests.City();
        var cash = s.Cities["istanbul"].Treasury;
        var order = Accept(s);
        Assert.Equal("aba", order.Good);
        Assert.Equal(cash - order.Budget, s.Cities["istanbul"].Treasury);
        Assert.Throws<InvalidOperationException>(() => Accept(s));
        s = s.Copy();
        s.Week = 12;
        Assert.Null(RegionalFairs.Opportunity(s));
        s.Fairs.Close(s);
        s.Fairs.Close(s);
        Assert.Equal(cash, s.Cities["istanbul"].Treasury);
        s.Week++;
        var spring = Accept(s);
        Assert.Equal("silk_cloth", spring.Good);
        Assert.Equal("selanik", spring.Buyer);
    }
}
