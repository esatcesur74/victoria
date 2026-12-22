using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class HouseSuccessionTests
{
    [Fact]
    public void TitleAndObligationsPassOncePerGeneration()
    {
        var s = SimulationTests.City();
        var bank = s.Network.Banks["bursa"] = DepositBank.Open(RegionalCredit.Compare(1,false,true,false));
        bank.Deposit(s.Owners.Single(o => o.Id == "armenian"),500);
        var owner = s.Owners.Single(o => o.Id == "merchant");
        bank.Advance(owner,101);
        s.Network.Succeed(s,"merchant",1,5001,"b","a");
        var shares = s.Network.Successions["merchant"].Single();
        Assert.Equal((decimal)owner.Cash,shares.Sum(h => h.Assets));
        Assert.Equal(101,shares.Sum(h => h.Debt));
        Assert.Equal(5001,shares.Sum(h => h.PartnershipBasisPoints));
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => s.Network.Succeed(s,"merchant",1,5001,"a"));
        s.Network.Succeed(s,"merchant",2,5001,"c");
        Assert.Equal(2,s.Network.Successions["merchant"].Count);
    }
}
