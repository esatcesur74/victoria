using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Every city is weighed differently, and the governor finds everybody in a mood that wears off.
public class EstateBalanceTests
{
    public static TheoryData<string> Cities => [.. Sim.Integration.Terms.Cities.Select(c => c.City)];

    [Theory, MemberData(nameof(Cities))]
    public void ACityHasItsOwnBalance(string city)
    {
        var s = EstateLoansTests.Started(city);
        var opening = EstateBalance.Opening(s);
        Assert.Equal(s.Estates.Count, opening.Count);
        Assert.Equal(1, opening.Sum(e => e.Share), 6);
        Assert.InRange(opening[0].Share, .2, .4);
        Assert.All(opening, e => Assert.InRange(e.Mood, 45, 70));
        Assert.Contains(opening, e => e.Mood < 60);
        Assert.Contains(opening, e => e.Mood > 60);
    }

    [Fact]
    public void NoTwoCitiesAreGovernedAlike()
    {
        var all = Sim.Integration.Terms.Cities.Select(c => string.Join(",", EstateBalance.Opening(EstateLoansTests.Started(c.City)).Select(e => $"{e.Estate}{e.Share:0.00}"))).ToArray();
        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Fact]
    public void AnEstateGrowsWithItsPeople()
    {
        var s = EstateLoansTests.Started("istanbul_1600");
        var before = EstateBalance.Power(s, "koyluler");
        foreach (var pop in s.Pops.Where(p => p.Profession == "ciftci")) pop.Size *= 2;
        Assert.True(EstateBalance.Power(s, "koyluler") > before * 1.5);
    }

    [Fact]
    public void TheOldGrudgeWearsOff()
    {
        var s = EstateLoansTests.Started("istanbul_1600");
        var first = EstateBalance.Mood(s, "yeniceri");
        Assert.True(first < 0);
        s.Week = EstateBalance.Fades / 2;
        Assert.Equal(first / 2, EstateBalance.Mood(s, "yeniceri"), 6);
        s.Week = EstateBalance.Fades;
        Assert.Equal(0, EstateBalance.Mood(s, "yeniceri"), 6);
    }
}
