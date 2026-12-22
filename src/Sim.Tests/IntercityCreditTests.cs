using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class IntercityCreditTests
{
    [Fact]
    public void PartialPaymentDefaultAndRecoverySurviveReload()
    {
        var s = SimulationTests.City();
        s.Cities["bursa"].Treasury = s.Cities["selanik"].Treasury = 500;
        IntercityCredit.Issue(s,"a","bursa","selanik",100,2m,4);
        Assert.Throws<InvalidOperationException>(() => IntercityCredit.Issue(s,"a","bursa","selanik",100,2m,4));
        Assert.Throws<InvalidOperationException>(() => IntercityCredit.Issue(s,"b","bursa","bursa",1,1m,4));
        Assert.Throws<InvalidDataException>(() => IntercityCredit.Issue(s,"b","bursa","persia",1,1m,4));
        Assert.Throws<InvalidOperationException>(() => IntercityCredit.Issue(s,"b","bursa","bursa_1600",1,1m,4));
        IntercityCredit.Repay(s,"a",25,2.5m);
        s = s.Copy();
        var loan = s.Network.Loans["a"];
        Assert.Equal(75,loan.Outstanding);
        Assert.True(loan.InDefault(4));
        Assert.Throws<InvalidOperationException>(() => IntercityCredit.Repay(s,"a",75,100m));
        Assert.Equal(4,loan.Entries.Count);
        IntercityCredit.Repay(s,"a",75,2.5m);
        Assert.False(loan.InDefault(5));
        Assert.Throws<InvalidOperationException>(() => IntercityCredit.Repay(s,"a",1,2m));
        Assert.Equal(550,s.Cities["bursa"].Treasury);
        Assert.Equal(450,s.Cities["selanik"].Treasury);
        Assert.Equal(50m,loan.Entries.Where(x => x.City == "bursa").Sum(x => x.Exchange));
        foreach (var pair in loan.Entries.Chunk(2))
        {
            Assert.Equal(0,pair.Sum(x => x.Cash));
            Assert.Equal(0,pair.Sum(x => x.Claim));
            Assert.Equal(0,pair.Sum(x => x.Exchange));
        }
    }
}
