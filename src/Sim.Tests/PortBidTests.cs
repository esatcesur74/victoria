using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class PortBidTests
{
    [Fact]
    public void AManifestPaysOnePortEvenAfterReload()
    {
        var s = SimulationTests.City();
        var a = s.Cities["istanbul"];
        var b = s.Cities["selanik"];
        long opening = a.Treasury+b.Treasury;
        long cash = s.Owners.Single(o => o.Id == "merchant").Cash;
        var safe = new PortBid("istanbul",3,50,100);
        var fast = new PortBid("selanik",1,10,80);
        Assert.Equal(safe,s.Network.BookPort(s,"a","merchant",10,1000,10,fast,safe));
        Assert.Equal(fast,s.Network.BookPort(s,"b","merchant",10,100,10,safe,fast));
        a.RoadComplete = true;
        s.Network.Roads["istanbul"] = new() { Wear=70 };
        Assert.Equal(fast,s.Network.BookPort(s,"c","merchant",10,1000,10,safe,fast));
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => s.Network.BookPort(s,"a","merchant",10,1000,10,fast));
        Assert.Equal(opening+70,s.Cities["istanbul"].Treasury+s.Cities["selanik"].Treasury);
        Assert.Equal(cash-70,s.Owners.Single(o => o.Id == "merchant").Cash);
    }
}
