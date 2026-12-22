using Sim.Cli;
using Xunit;

namespace Sim.Tests;

public class OpeningStudyTests
{
    [Fact]
    public void FiveEconomiesReplayTenCompleteYearsWithoutLeakingState()
    {
        var defs = SimulationTests.City().Defs;
        var runs = OpeningStudy.Centers.Select(id => OpeningStudy.Compare(defs,id,4).ToArray()).ToArray();
        Assert.Equal(5,runs.Length);
        foreach (var run in runs)
        {
            Assert.Equal(Enumerable.Range(1600,10), run.Select(y => y.YearEnd));
            Assert.Equal(run,OpeningStudy.Compare(defs,run[0].City,4).ToArray());
            Assert.All(run, y =>
            {
                Assert.InRange(y.Food,0,1);
                Assert.True(y.Cash >= 0 && y.Debt >= 0);
                Assert.True(y.Cash == 0 || y.Debt == 0);
            });
        }
        Assert.Equal(5,runs.Select(r => r.Last().Cash - r.Last().Debt).Distinct().Count());
    }
}
