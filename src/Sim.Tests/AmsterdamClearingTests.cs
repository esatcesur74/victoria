using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class AmsterdamClearingTests
{
    [Fact]
    public void OpposingBillsFreeCashWithoutCreatingIncome()
    {
        Assert.Equal(new AmsterdamClearing(20,1020,300,720), AmsterdamClearing.Quote(300,1000,800,false));
        Assert.Equal(new AmsterdamClearing(5,205,95,0), AmsterdamClearing.Quote(300,1000,800,true));
        Assert.Equal(995, AmsterdamClearing.Quote(1200,1000,800,true).EndCash);
        Assert.Equal(980, AmsterdamClearing.Quote(1200,1000,800,false).EndCash);
        Assert.Equal(99, AmsterdamClearing.Quote(0,0,99,true).EndCash);
        Assert.Throws<ArgumentOutOfRangeException>(() => AmsterdamClearing.Quote(0,-1,2,true));
    }
}
