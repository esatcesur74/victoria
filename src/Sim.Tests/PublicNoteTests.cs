using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class PublicNoteTests
{
    [Fact]
    public void InterestIsNotRolledAndUnfundedDebtSurvives()
    {
        var s = SimulationTests.City();
        Assert.Throws<InvalidOperationException>(() => PublicNote.Issue(s,"a","merchant",1000,true,1620));
        Assert.Throws<InvalidOperationException>(() => PublicNote.Issue(s,"a","merchant",1000,false,1600));
        PublicNote.Issue(s,"a","merchant",1000,true,1600);
        var n = s.Network.Notes["a"];
        s.Week = 52;
        s.Council.Balance = 100;
        n.Settle(s,600,true);
        Assert.Equal(new Renewal(52,1000,60,100,600,360),n.History.Single());
        Assert.Throws<InvalidOperationException>(() => n.Settle(s,1,true));
        s = s.Copy();
        n = s.Network.Notes["a"];
        s.Week = 104;
        s.Council.Balance = 500;
        n.Settle(s,500,false);
        Assert.Equal(new Renewal(104,600,36,500,0,496),n.History.Last());
    }
}
