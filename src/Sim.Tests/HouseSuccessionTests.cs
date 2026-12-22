using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class HouseSuccessionTests
{
    [Fact]
    public void InheritedClaimsBalanceBeforeAndAfterSettlement()
    {
        var s = SimulationTests.City();
        decimal Opening(string id) => (decimal)HouseBalance.Read(s, id).FinancialAssets;
        var merchant = Opening("merchant");
        var investor = Opening("armenian");
        s.Network.Charter(s, "bursa", "merchant", 4, 100, RegionalCredit.Compare(1, false, true, false));
        s.Network.PlaceDeposit(s, "bursa", "armenian", 200);
        s.Network.PrivateBanks["merchant"].Book.Advance(s.Owners.Single(o => o.Id == "armenian"), 50);
        s.Network.Incorporate(s, "a", new() { ["merchant"] = 30, ["armenian"] = 70 });
        s.Network.Leases["bursa"] = new("merchant", "armenian", 100, false) { Arrears = 6 };
        s.Network.SignForward(s, "a", new("bursa", "raw_silk", "merchant", "armenian", 2, 100, 10, s.Week + 1));
        s = s.Copy();
        decimal Net(string id, int generation)
        {
            s.Network.Succeed(s, id, generation, 0, "one", "two");
            return s.Network.Successions[id].Last().Sum(h => h.Assets - h.Debt);
        }
        Assert.Equal(merchant - 6, Net("merchant", 1));
        Assert.Equal(investor + 6, Net("armenian", 1));
        s.Week++;
        s.Network.Supply(s);
        Assert.Equal(merchant + investor, Net("merchant", 2) + Net("armenian", 2));
    }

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
