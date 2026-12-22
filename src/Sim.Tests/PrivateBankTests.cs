using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class PrivateBankTests
{
    [Theory]
    [InlineData(100, 25)]
    [InlineData(1, 1)]
    public void AnnualYieldUsesOnlyFundedEquity(int equity, int expected)
    {
        var s = SimulationTests.City();
        s.Network.Charter(s, "bursa", "merchant", 5, 100, RegionalCredit.Compare(1, false, true, false));
        s.Network.PlaceDeposit(s, "bursa", "armenian", 500);
        s.Network.PrivateBanks["merchant"].Book.Reserve = 500 + equity;
        long Balance() => s.Owners.Single(o => o.Id == "armenian").Cash;
        long before = Balance();
        for (int i = 0; i < 52; i++, s.Week++)
        {
            s.Network.Supply(s);
            if (i == 24) s = s.Copy();
            s.Network.Supply(s);
        }
        var bank = s.Network.PrivateBanks["merchant"].Book;
        Assert.Equal(before + expected, Balance());
        Assert.Equal(500 + equity - expected, bank.Reserve);
        Assert.Equal(500, bank.Deposits);
    }

    [Fact]
    public void UnfundedYieldLosesTheNextDepositAcrossReload()
    {
        var s = SimulationTests.City();
        var offers = RegionalCredit.Compare(1, false, true, false);
        var saver = s.Owners.First(x => x.Id != "merchant" && x.Id != "armenian");
        saver.Cash = 11000;
        s.Network.Charter(s, "bursa", "merchant", 10, 100, offers);
        s.Network.Charter(s, "bursa", "armenian", 5, 100, offers);
        Assert.Equal("merchant", s.Network.PlaceDeposit(s, "bursa", saver.Id, 10400));
        for (int i = 0; i < 20; i++, s.Week++) s.Network.Supply(s);
        s = s.Copy();
        var bank = s.Network.PrivateBanks["merchant"];
        Assert.Equal(13, bank.YieldHistory.Count);
        Assert.Equal(0m, bank.Score);
        Assert.Equal(10400, bank.Book.Reserve);
        Assert.Equal("armenian", s.Network.PlaceDeposit(s, "bursa", saver.Id, 100));
        Assert.Equal(600, s.Owners.Single(o => o.Id == saver.Id).Cash);
    }

    [Fact]
    public void ADelinquentBankCannotFinanceAnOldLoanWithNewDeposits()
    {
        var s = SimulationTests.City();
        var firm = s.Owners.First(x => x.Id != "merchant" && x.Id != "armenian");
        s.Network.Charter(s, "bursa", "merchant", 5, 100, RegionalCredit.Compare(1, false, true, false));
        s.Network.FinanceTrade(s, "merchant", firm.Id, 80);
        Assert.Throws<InvalidOperationException>(() => s.Network.PlaceDeposit(s, "bursa", firm.Id, 5));
        firm.Cash = 0;
        s.Week += 26;
        s.Network.Supply(s);
        Assert.Throws<InvalidOperationException>(() => s.Network.PlaceDeposit(s, "bursa", "armenian", 5));
        firm.Cash = 85;
        s.Week++;
        s.Network.Supply(s);
        Assert.Equal("merchant", s.Network.PlaceDeposit(s, "bursa", "armenian", 5));
    }

    [Fact]
    public void RiskOffsetsHigherRate()
    {
        var s = SimulationTests.City();
        var offers = RegionalCredit.Compare(1, false, true, false);
        var founder = s.Owners.Single(x => x.Id == "merchant");
        var saver = s.Owners.First(x => x.Id != "merchant" && x.Id != "armenian");
        saver.Cash = 1000;
        var cash = founder.Cash;
        Assert.Throws<InvalidOperationException>(() => s.Network.Charter(s, "bursa", founder.Id, 5, 100, []));
        Assert.Equal(cash, founder.Cash);
        s.Network.Charter(s, "bursa", founder.Id, 5, 100, offers);
        s.Network.Charter(s, "bursa", "armenian", 3, 100, offers);
        Assert.Equal(cash - 100, founder.Cash);
        Assert.Equal("merchant", s.Network.PlaceDeposit(s, "bursa", saver.Id, 500));
        s.Network.PrivateBanks["merchant"].Book.Advance(founder, 400);
        s = s.Copy();
        Assert.Equal("armenian", s.Network.PlaceDeposit(s, "bursa", saver.Id, 100));
        Assert.Equal(400, s.Owners.Single(x => x.Id == saver.Id).Cash);
    }
}
