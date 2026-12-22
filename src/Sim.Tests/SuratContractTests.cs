using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SuratContractTests
{
    [Theory]
    [InlineData(21,0,false,0,292)]
    [InlineData(21,1,false,14,264)]
    [InlineData(74,0,false,13,266)]
    [InlineData(35,0,false,0,292)]
    [InlineData(21,1,true,1,-430)]
    public void AdvanceIsSettledExactlyOnce(int week,int delay,bool cancel,int wait,long net)
    {
        var receipt = SuratContract.Settle(10,week,delay,cancel);
        Assert.Equal(wait,receipt.Wait);
        Assert.Equal(cancel ? 0 : 800,receipt.BuyerPaid);
        Assert.Equal(net,receipt.ProducerNet);
        Assert.Equal(cancel ? 200 : 0,receipt.Refund);
    }
}
