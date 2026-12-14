using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FairTests
{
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
