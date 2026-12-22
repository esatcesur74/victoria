using Sim.Core;
using Sim.Integration;
using Xunit;

namespace Sim.Tests;

// INT-38: generations move between stations by wealth, education, authority and debt,
// keeping population and wealth, once a year.
public class SocialMobilityTests
{
    private static SimState AtStep(SimState s)
    {
        s.Week = (s.Week / 52 + 1) * 52 + SocialMobility.StepWeek;
        return s;
    }

    [Fact]
    public void RichMastersRaiseMerchantsAndPopulationAndWealthHold()
    {
        var s = AtStep(DynastyTests.Governed());
        var master = s.Pops.First(p => p.Profession == "esnaf_ustasi");
        master.Wealth = 60;
        master.Size = Math.Max(master.Size, 500);
        var (people, wealth) = (s.Pops.Sum(p => p.Size), SocialMobility.TotalWealth(s));
        s.Mobility.Step(s);
        Assert.True(s.Mobility.Risen > 0);
        Assert.Contains(s.Pops, p => p.Profession == "tuccar" && p.Size > 0);
        Assert.Equal(people, s.Pops.Sum(p => p.Size));
        Assert.Equal(wealth, SocialMobility.TotalWealth(s));
        var copy = s.Copy();
        var before = copy.Pops.Sum(p => p.Profession == "tuccar" ? p.Size : 0);
        copy.Mobility.Step(copy);                                    // same year after reload: nothing again
        Assert.Equal(before, copy.Pops.Sum(p => p.Profession == "tuccar" ? p.Size : 0));
    }

    [Fact]
    public void SchoolGraduatesJoinTheLearnedFromThePoorest()
    {
        var s = AtStep(DynastyTests.Governed());
        foreach (var p in s.Pops) p.Wealth = 20;
        var poorest = s.Pops.Where(p => SocialMobility.Station(p.Profession) == 0).OrderBy(p => p.Id, StringComparer.Ordinal).First();
        poorest.Wealth = 5;
        var size = poorest.Size;
        s.Schools.Graduates = 10;
        s.Mobility.Step(s);
        Assert.Equal(10, s.Mobility.Schooled);
        Assert.True(poorest.Size < size);
        Assert.Equal(10, s.Pops.Where(p => p.Profession == "ulema").Sum(p => p.Size) - 0);
        s.Week += 52;
        s.Mobility.Step(s);
        Assert.Equal(10, s.Mobility.Schooled);                       // graduates count once
    }

    [Fact]
    public void IndebtedMerchantsFallAndBankingNeedsABank()
    {
        var s = AtStep(DynastyTests.Governed());
        s.Pops.Add(new() { Id = "test_merchants", Profession = "tuccar", Millet = s.Pops[0].Millet, District = s.Pops[0].District, Size = 200, Wealth = 90, WorkerRatio = s.Pops[0].WorkerRatio });
        s.Pops.Add(new() { Id = "test_poor", Profession = "tuccar", Millet = s.Pops[1].Millet, District = "inland", Size = 200, Wealth = 5, WorkerRatio = .37 });
        s.Pops.RemoveAll(p => p.Profession == "sarraf");
        var people = s.Pops.Sum(p => p.Size);
        s.Mobility.Step(s);
        Assert.DoesNotContain(s.Pops, p => p.Profession == "sarraf");  // no bank, no money-changers yet
        Assert.True(s.Mobility.Fallen > 0);
        Assert.Contains(s.Mobility.Log, m => m.Cause == "borç" && m.To == "esnaf_ustasi");
        Assert.Equal(people, s.Pops.Sum(p => p.Size));
    }
}
