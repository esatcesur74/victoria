using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CreditChainTests
{
    [Fact]
    public void ReliefStopsContagionWithoutChangingTheCampaign()
    {
        var s = SimulationTests.City();
        s.Cities["istanbul"].Treasury = 100;
        s.Cities["bursa"].Treasury = 0;
        s.Cities["selanik"].Treasury = 0;
        IntercityCredit.Issue(s,"b","istanbul","bursa",100,1m,4);
        IntercityCredit.Issue(s,"a","bursa","selanik",100,1m,4);
        s.Cities["selanik"].Treasury = 20;
        s.Week = 4;
        s.Council.Balance = 100;
        s.Network.Banks["istanbul"] = new() { Deposits = 90, Advances = 90, Waiting = 90 };
        s.Network.Banks["venice"] = new() { Deposits = 500, Reserve = 500 };
        Assert.Equal(new CreditChain(80,80,70,0),CreditChain.Evaluate(s,"a","b",0));
        Assert.Equal(new CreditChain(0,0,0,80),CreditChain.Evaluate(s,"a","b",100));
        Assert.Equal(500,s.Network.Banks["venice"].Reserve);
        Assert.Equal(100,s.Council.Balance);
        Assert.Equal(100,s.Network.Loans["a"].Outstanding);
    }
}
