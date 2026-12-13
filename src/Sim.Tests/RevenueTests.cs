using Sim.Core;
using Sim.Politics;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class RevenueTests
{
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
