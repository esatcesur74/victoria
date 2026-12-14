using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FairTests
{
    [Fact]
    public void CompletedFairsConserveFundsAndBuildFasterConnections()
    {
        var s = SimulationTests.City();
        var before = s.Cities.Values.Sum(c => c.Treasury);
        var rep = s.Reputation;
        for (var i = 0; i < 2; i++)
        {
            s.Week = 52 * i;
            var order = Accept(s);
            s.Cities[order.Seller].Goods[order.Good].Stock = 100;
            for (var week = 0; week < 13; week++, s.Week++)
            {
                s.Fairs.Deliver(s);
                s.Fairs.Dispatch(s);
                s.Fairs.Close(s);
            }
            Assert.Equal(30, order.Delivered);
            Assert.Equal(before, s.Cities.Values.Sum(c => c.Treasury));
            Assert.Empty(s.Fairs.InTransit);
        }
        Assert.Equal(rep + 2, s.Reputation);
        s = s.Copy();
        s.Week = 104;
        Assert.Null(RegionalFairs.Opportunity(s));
        s.Cities["istanbul"].Treasury += 500;
        var failed = Accept(s);
        Assert.Equal(1, s.Fairs.TransitWeeks(failed));
        s.Week += 12;
        s.Fairs.Close(s);
        Assert.Equal(2, s.Fairs.TransitWeeks(failed));
        Assert.Equal(rep + 1, s.Reputation);
        Assert.Equal(3, s.Fairs.Results.Count);
    }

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
        var bid = Assert.IsType<FairOrder>(RegionalFairs.Opportunity(s));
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
