using Sim.Core;
using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class PrivateLoanTests
{
#if LOCAL_INSTITUTIONS
    [Fact]
    public void CharterAndLoanCeilingFollowTheOriginCity()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Treasury = 10000;
        city.Estates!.Objections = false;
        Assert.Throws<InvalidOperationException>(() => s.Network.Charter(s, "bursa", "merchant", 4, 2000));
        s.Week = (1695 - s.StartYear) * 52;
        CommandHandler.Execute(s, new("city_institution", "bursa", Choice: "malikane"));
        Assert.Throws<InvalidOperationException>(() => s.Network.Charter(s, "istanbul", "merchant", 4, 2000));
        s.Network.Charter(s, "bursa", "merchant", 4, 2000);
        s = s.Copy();
        s.Cities["bursa"].Estates!.Crisis = new();
        Assert.Throws<InvalidOperationException>(() => s.Network.FinanceTrade(s, "merchant", "armenian", 1001));
        Assert.Equal(2000, s.Network.PrivateBanks["merchant"].Book.Reserve);
        s.Network.FinanceTrade(s, "merchant", "armenian", 1000);
        Assert.Equal(60, s.Network.PrivateBanks["merchant"].FeeDue);
    }
#endif

    private static SimState Open(out string borrower)
    {
        var s = SimulationTests.City();
        s.Network.Charter(s, "bursa", "merchant", 0, 100, RegionalCredit.Compare(1, false, true, false));
        s.Network.PlaceDeposit(s, "bursa", "armenian", 500);
        var firm = s.Owners.First(o => o.Id != "merchant" && o.Id != "armenian");
        firm.Cash = 0;
        borrower = firm.Id;
        return s;
    }

    [Fact]
    public void PrincipalClearsWithdrawalsBeforeOutstandingFee()
    {
        var s = Open(out var id);
        PrivateBank Bank() => s.Network.PrivateBanks["merchant"];
        Owner Firm() => s.Owners.Single(o => o.Id == id);
        long Total() => s.Owners.Sum(o => o.Cash) + Bank().Book.Reserve;
        var opening = Total();
        s.Network.FinanceTrade(s, "merchant", id, 400);
        Assert.Equal(24, Bank().FeeDue);
        Assert.Equal(200, Bank().Book.Withdraw(s.Owners.Single(o => o.Id == "armenian"), true));
        s.Week += 25;
        s.Network.Supply(s);
        Assert.Equal(300, Bank().Book.Waiting);
        s = s.Copy();
        s.Week++;
        s.Network.Supply(s);
        Assert.Equal(0, Bank().Book.Waiting);
        Assert.Equal(0, Firm().Cash);
        Assert.Equal(100, Bank().Book.Reserve);
        Assert.Equal(24, Bank().FeeDue);
        Assert.Equal(opening, Total());
        Assert.Throws<InvalidOperationException>(() => s.Network.FinanceTrade(s, "merchant", id, 10));
        Firm().Cash = 24;
        s.Network.Supply(s);
        Assert.Equal(24, Firm().Cash);
        s = s.Copy();
        s.Week++;
        s.Network.Supply(s);
        Assert.Null(Bank().LoanDue);
        Assert.Equal(124, Bank().Book.Reserve);
        Assert.Equal(0, Firm().Cash);
    }

    [Fact]
    public void ReserveAndRelatedPartyLimitsAreAtomic()
    {
        var s = Open(out var id);
        foreach (var who in new[] { "merchant", "armenian" })
            Assert.Throws<InvalidOperationException>(() => s.Network.FinanceTrade(s, "merchant", who, 5));
        Assert.Throws<InvalidOperationException>(() => s.Network.FinanceTrade(s, "merchant", id, 501));
        Assert.Equal(600, s.Network.PrivateBanks["merchant"].Book.Reserve);
        Assert.Null(s.Network.PrivateBanks["merchant"].LoanDue);
        Assert.Equal(0, s.Owners.Single(o => o.Id == id).Cash);
    }
}
