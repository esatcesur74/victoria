using Sim.Cli;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

public class HarvestComparisonTests(ITestOutputHelper output)
{
    [Fact]
    public void CompareThreeAnnualPathsWithoutChangingTheOpening()
    {
        var s = SimulationTests.City();
        s.Week = 30;
        s.PendingEvent = "bad_harvest";
        var cash = s.Treasury;
        var rows = HarvestComparison.Run(s).ToArray();
        Assert.Equal(156, rows.Length);
        Assert.Equal(30, s.Week);
        Assert.Equal("bad_harvest", s.PendingEvent);
        Assert.Equal(cash, s.Treasury);
        Assert.Null(s.Credit);
        Assert.Empty(s.CommandLog);
        Assert.Equal(rows, HarvestComparison.Run(s).ToArray());
        var local = rows.Where(w => w.Path == "local").ToArray();
        var capital = rows.Where(w => w.Path == "istanbul").ToArray();
        Assert.True(local.Sum(w => w.BreadMissing) < capital.Sum(w => w.BreadMissing));
        Assert.True(local.Sum(w => w.Shortfall) > capital.Sum(w => w.Shortfall));
        Assert.True(capital.Sum(w => w.Received) > local.Sum(w => w.Received));
        Assert.Equal(0, rows[^1].GuaranteedDebt);
        foreach (var path in new[] { "local", "istanbul", "credit" })
        {
            var weeks = rows.Where(w => w.Path == path).ToArray();
            Assert.Equal(Enumerable.Range(1, 52), weeks.Select(w => w.Number));
            Assert.All(weeks, w => Assert.True(w.Received >= -1e-8 && w.BreadMissing >= -1e-8));
            Assert.Equal(path == "credit" ? 5375 : 0, weeks[0].GuaranteedDebt);
            foreach (var week in weeks) output.WriteLine(week.ToString());
            output.WriteLine(FormattableString.Invariant($"TOTAL {path} breadGap={weeks.Sum(w => w.BreadMissing):F2} arrivals={weeks.Sum(w => w.Received):F2} shortage={weeks.Sum(w => w.Shortfall):F2} cash={weeks[^1].Treasury} debt={weeks[^1].Debt}"));
        }
    }
}
