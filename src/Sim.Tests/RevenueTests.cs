using Sim.Core;
using Sim.Politics;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class RevenueTests
{
    [Fact]
    public void BuyBackReturnsCashOnceAndRecordsTheSettlement()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("tax_farm", "guild", 3000, "merchant"));
        var farm = Assert.Single(s.TaxFarms);
        s.Week = 26;
        Assert.Equal(3300, RevenueBook.Refund(farm, s.Week));
        farm.Collected = 2000;
        var price = RevenueBook.Refund(farm, s.Week);
        Assert.Equal(1800, price);
        var command = new PlayerCommand("buyback_farm", "guild", price, "merchant");
        s.Treasury = price - 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        s.Treasury = price;
        var owner = s.Owners.Single(o => o.Id == "merchant");
        var cash = owner.Cash;
        CommandHandler.Execute(s, command);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(cash + price, owner.Cash);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        Assert.Equal(price, Assert.Single(s.Copy().Revenue.Results).Refund);
    }

    [Fact]
    public void FinalWeekPaysContractorThenReopensTender()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("tax_farm", "guild", 3000, "merchant"));
        s.Week = 51;
        s.TaxIncome["guild"] = 11;
        s.Revenue.Collect(s);
        s.Week++;
        s.Revenue.Expire(s, s.Week);
        Assert.Empty(s.TaxFarms);
        Assert.Equal(11, Assert.Single(s.Revenue.Results).Collected);
        Assert.Equal(2, s.Revenue.Bids(s, "guild").Count());
        var cash = s.Treasury;
        s.Revenue.Collect(s);
        Assert.Equal(cash + 11, s.Treasury);
    }

    [Fact]
    public void LaxTitheCollectionTriggersLocalComplaintsAndTimeLimitedOversight()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("tax_farm", "tithe"));
        s.Enforcement["iltizam"] = "lax";
        s.TaxIncome["tithe"] = 100;
        var rep = s.Reputation;
        for (; s.Week < 26; s.Week++) s.Revenue.Collect(s);
        s = s.Copy();
        var farm = Assert.Single(s.TaxFarms);
        Assert.Equal(1, farm.Findings);
        Assert.Equal(rep - 2, s.Reputation);
        Assert.True(RevenueBook.Pressure(s, "koyluler") > 10);
        Assert.Equal(0, RevenueBook.Pressure(s, "loncalar"));
        s.Treasury = RevenueBook.AuditCost - 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("audit_farm", "tithe")));
        s.Treasury = 1000;
        CommandHandler.Execute(s, new("audit_farm", "tithe"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("audit_farm", "tithe")));
        Assert.Equal(600, s.Treasury);
        for (; s.Week < 39; s.Week++) s.Revenue.Collect(s);
        Assert.Equal(9, farm.Grievance);
        s.Revenue.Collect(s);
        Assert.Equal(11, farm.Grievance);
    }

    [Fact]
    public void CompareBiddersAndRejectRepricedOrDuplicateAwards()
    {
        var s = SimulationTests.City();
        s.TaxIncome["tithe"] = 10000;
        s.Revenue.Collect(s);
        var bids = s.Revenue.Bids(s, "tithe").ToArray();
        Assert.Equal(2, bids.Length);
        var shortBid = bids.Single(b => b.Weeks == 52);
        Assert.Equal(8500, shortBid.Advance);
        Assert.Equal(19500, bids.Single(b => b.Weeks == 156).Advance);
        var total = s.Treasury + s.Owners.Sum(o => o.Cash);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("tax_farm", "tithe", 8499, "merchant")));
        CommandHandler.Execute(s, new("tax_farm", "tithe", shortBid.Advance, "merchant"));
        Assert.Equal(total, s.Treasury + s.Owners.Sum(o => o.Cash));
        Assert.Empty(s.Revenue.Bids(s, "tithe"));
        Assert.Single(s.Revenue.Bids(s, "guild"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("tax_farm", "tithe")));
    }

    [Fact]
    public void FinancingAndTimeLimitOffers()
    {
        var s = SimulationTests.City();
        s.Week = 99 * 52;
        Assert.Equal("merchant", Assert.Single(s.Revenue.Bids(s, "guild")).OwnerId);
        s.Owners.Single(o => o.Id == "merchant").Cash = 5999;
        Assert.Empty(s.Revenue.Bids(s, "guild"));
        Assert.Empty(s.Revenue.Bids(s, "other"));
    }

    [Fact]
    public void CollectionKeepsFractionsAndSeparatesCityFromContractor()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("tax_farm", "customs"));
        var farm = Assert.Single(s.TaxFarms);
        var owner = s.Owners.Single(o => o.Id == farm.OwnerId);
        var cityCash = s.Treasury;
        var cash = owner.Cash;
        s.TaxIncome["customs"] = 10.25;
        s.TaxIncome["guild"] = 3.5;
        for (; s.Week < 4; s.Week++) s.Revenue.Collect(s);
        Assert.Equal(41, farm.Collected);
        Assert.Equal(cash + 41, owner.Cash);
        Assert.Equal(cityCash + 14, s.Treasury);
        Assert.True(farm.Advance > 0);
        s.Week = farm.ExpiresWeek;
        s.Revenue.Collect(s);
        Assert.Equal(cash + 41, owner.Cash);
        Assert.Equal(cityCash + 27.75, s.Treasury + s.TreasuryRemainder);
    }

    [Fact]
    public void RollingYearCountsZeroWeeksAndSurvivesReload()
    {
        var s = SimulationTests.City();
        s.TaxIncome["tithe"] = 10000;
        s.Revenue.Collect(s);
        s.TaxIncome.Clear();
        for (var i = 0; i < 51; i++) s.Revenue.Collect(s);
        s = s.Copy();
        Assert.Equal(10000, s.Revenue.LastYear("tithe"));
        s.Revenue.Collect(s);
        Assert.Equal(52, s.Revenue.History.Count);
        Assert.Equal(0, s.Revenue.LastYear("tithe"));
    }
}
