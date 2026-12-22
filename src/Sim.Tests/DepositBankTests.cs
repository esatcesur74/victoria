using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class DepositBankTests
{
    [Fact]
    public void PanicWaitsForRecoveryAcrossSave()
    {
        Assert.Throws<InvalidOperationException>(() => DepositBank.Open(RegionalCredit.Compare(1,true,false,false)));
        var s = SimulationTests.City();
        var bank = s.Network.Banks["bursa"] = DepositBank.Open(RegionalCredit.Compare(1,false,true,false));
        var saver = s.Owners.First(x => x.Id == "merchant");
        var firm = s.Owners.First(x => x.Id == "armenian");
        long before = saver.Cash;
        bank.Deposit(saver,1000);
        Assert.Throws<InvalidOperationException>(() => bank.Advance(firm,801));
        bank.Advance(firm,800);
        Assert.Equal(200, bank.Withdraw(saver,true));
        Assert.Equal(800, bank.Waiting);
        Assert.Equal(20, bank.Confidence);
        s = s.Copy();
        bank = s.Network.Banks["bursa"];
        saver = s.Owners.First(x => x.Id == "merchant");
        bank.Recover(s.Owners.First(x => x.Id == "armenian"),800);
        Assert.Equal(800,bank.Withdraw(saver,false));
        Assert.Equal(0,bank.Withdraw(saver,false));
        Assert.Equal(before,saver.Cash);
        Assert.Equal(100,bank.Confidence);
        Assert.Equal(bank.Deposits,bank.Advances + bank.Reserve);
    }
}
