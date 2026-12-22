using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class MarinePolicyTests
{
    [Theory]
    [InlineData(1200,0,true)]
    [InlineData(950,0,false)]
    [InlineData(700,200,true)]
    [InlineData(0,600,false)]
    public void ClaimIsCappedAndFinal(long revenue,long payout,bool partner)
    {
        var s = SimulationTests.City();
        var p = MarinePolicy.Bind(s,"v1",1000,600,100);
        var (owner,bank,insurer) = p.Close(revenue,partner);
        Assert.Equal(24 - payout,insurer);
        Assert.Equal(revenue - 1000,owner + bank + insurer);
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => s.Network.Insurance["v1"].Close(revenue,partner));
        Assert.Throws<InvalidOperationException>(() => MarinePolicy.Bind(s,"v1",1000,600,100));
    }
}
