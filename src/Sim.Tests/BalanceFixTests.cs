using Sim.Core;
using Sim.Economy;
using Sim.Events;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class BalanceFixTests
{
    [Fact]
    public void ReportsAndScoreNarrativeIgnoreDecimalCommaCulture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new("nb-NO");
            var s = SimulationTests.City();
            var story = GovernanceSystem.Score(s).Story;
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Assert.Equal(story, GovernanceSystem.Score(s).Story);
            System.Globalization.CultureInfo.CurrentCulture = new("nb-NO");
            var account = new Sim.Cli.BalanceAccounts();
            account.Goods["bread"] = new() { Receipts = 12.5, ValueAdded = 8.25, Profit = 3.75 };
            account.Write(path);
            Assert.Contains("good,bread,12.500000,8.250000,3.750000", File.ReadAllText(path));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; File.Delete(path); }
    }

    [Fact]
    public void AccountsSeparateInputsAndWagesAndAllocateByOutputValue()
    {
        var s = SimulationTests.City(); s.Buildings.Clear();
        s.Buildings.Add(new() { DefId = "bakery", Revenue = 100, Costs = 40, Profit = 35, Outputs = new() { ["bread"] = 10 } });
        var a = new Sim.Cli.BalanceAccounts(); a.Record(s);
        Assert.Equal(100, a.Goods["bread"].Receipts);
        Assert.Equal(60, a.Goods["bread"].ValueAdded);
        Assert.Equal(35, a.Buildings["bakery"].Profit);
    }

    [Fact]
    public void PublicReserveHasModerateDiminishingScoreReturns()
    {
        var s = SimulationTests.City(); s.Treasury = 0;
        var baseline = GovernanceSystem.Score(s).Total;
        s.Treasury = 10000; var first = GovernanceSystem.Score(s).Total - baseline;
        s.Treasury = 1000000; var second = GovernanceSystem.Score(s).Total - baseline;
        Assert.InRange(first, 1, 2000);
        Assert.InRange(second, first + 1, 6000);
    }

    [Fact]
    public void SummerDamageSurvivesUntilNextGrainHarvest()
    {
        var s = SimulationTests.City(); s.Week = 30; s.PendingEvent = "bad_harvest";
        EventEngine.Resolve(s, 1);
        s.Week = 77; new ModifierSystem().Step(s);
        Assert.True(s.Multiplier("harvest:wheat") < 1);
        Assert.Equal(1, s.Multiplier("harvest:olive_oil"));
        s.Week = 78; new ModifierSystem().Step(s);
        Assert.Equal(1, s.Multiplier("harvest:wheat"));
    }
}
