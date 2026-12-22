using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class VeniceVoyageTests
{
    [Theory]
    [InlineData(1300, true, 200, 100)]
    [InlineData(1300, false, 240, 60)]
    [InlineData(0, true, 0, -1000)]
    [InlineData(0, false, -1060, 60)]
    [InlineData(600, true, 0, -400)]
    public void FinancingAllocatesEveryCoin(long sale, bool partner, long owner, long lender)
    {
        var v = VeniceVoyage.Settle(1000, sale, partner);
        Assert.Equal(new VeniceVoyage(owner, lender, Math.Max(0,-owner)), v);
        Assert.Equal(sale - 1000, v.OperatorNet + v.FinancierNet);
        Assert.Throws<ArgumentOutOfRangeException>(() => VeniceVoyage.Settle(2501, sale, partner));
    }
}
