using Sim.Economy;
using Xunit;
#if LOCAL_INSTITUTIONS
using Sim.Core;
#endif

namespace Sim.Tests;

public class RegionalCreditTests
{
    [Fact]
    public void CompareIdenticalAmountsWithoutChargingForUnusedCapacity()
    {
        Assert.Empty(RegionalCredit.Compare(500, false, false, false));
        var offers = RegionalCredit.Compare(500, true, true, false);
        Assert.Equal(515, offers[0].Repayment);
        Assert.Equal(530, offers[1].Repayment);
        Assert.Equal(1, Assert.Single(RegionalCredit.Compare(1, true, false, false)).Fee);
        Assert.Throws<ArgumentOutOfRangeException>(() => RegionalCredit.Compare(0, true, true, false));
    }

    [Theory]
    [InlineData(false, 1000, 2500)]
    [InlineData(true, 800, 1000)]
    public void CrisisCutsOnlyAvailablePrincipal(bool crisis, long small, long large)
    {
        var quotes = RegionalCredit.Compare(long.MaxValue, true, true, crisis);
        Assert.Equal(new RegionalCredit("vakif", small, small, small * 3 / 100, 200), quotes[0]);
        Assert.Equal(new RegionalCredit("merchant", large, large, large * 6 / 100, 1500), quotes[1]);
    }

#if LOCAL_INSTITUTIONS
    [Fact]
    public void PaidButDisputedFoundationDoesNotOfferCredit()
    {
        var s = SimulationTests.City();
        var c = s.Cities["selanik"];
        c.Treasury = 5000;
        c.Estates!.Objections = true;
        CommandHandler.Execute(s, new("city_institution", "selanik", Choice: "avariz_vakfi"));
        Assert.NotNull(c.Estates.Objection);
        Assert.Empty(RegionalCredit.Offers(s, "selanik", 500));
    }

    [Fact]
    public void OnlyOpenedLocalInstitutionsQuoteAndCrisisCutsBothLimits()
    {
        var s = SimulationTests.City();
        var c = s.Cities["bursa"];
        c.Treasury = 10000;
        c.Estates!.Objections = false;
        CommandHandler.Execute(s, new("city_institution", "bursa", Choice: "avariz_vakfi"));
        Assert.Equal("vakif", Assert.Single(RegionalCredit.Offers(s, "bursa", 500)).Source);
        Assert.Empty(RegionalCredit.Offers(s, "istanbul", 500));
        s.Week = (1695 - s.StartYear) * 52;
        CommandHandler.Execute(s, new("city_institution", "bursa", Choice: "malikane"));
        var before = c.Treasury;
        Assert.Equal(2500, RegionalCredit.Offers(s, "bursa", 3000)[1].Limit);
        c.Estates.Crisis = new();
        Assert.Equal(1000, RegionalCredit.Offers(s, "bursa", 3000)[1].Limit);
        Assert.Equal(before, c.Treasury);
        Assert.Null(s.Credit);
    }
#endif
}
