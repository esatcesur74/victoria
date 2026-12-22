using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// INT-18/19: the economy's records reach the political reactions, each exactly once.
public class IntegrationFeedTests
{
    [Fact]
    public void LedgerRecordsReachFiscalReactionsOnce()
    {
        var s = SimulationTests.City();
        Assert.True(s.Fiscal.Enabled);
        s.FiscalRecords.Add(new("vakif-1600-1", "late", "vakif", "merchant", 2000, 4));
        s.FiscalRecords.Add(new("vakif-1600-1", "late", "vakif", "merchant", 2000, 4));
        s.Fiscal.Pump(s);
        var first = s.Fiscal.Active.Count;
        Assert.True(first > 0);
        s.Fiscal.Pump(s);
        Assert.Equal(first, s.Fiscal.Active.Count);
        Assert.Equal(2, s.Fiscal.Fed);
    }

    [Fact]
    public void OldSavesIgnoreTheLedger()
    {
        var s = SimulationTests.City();
        s.Fiscal = new();
        s.FiscalRecords.Add(new("x", "late", "vakif", "", 100, 1));
        s.Fiscal.Pump(s);
        Assert.Empty(s.Fiscal.Active);
    }

    [Fact]
    public void NewGamesFeedVeniceArrivals()
    {
        var s = SimulationTests.City();
        Assert.True(s.Venice.ArrivalFeed);
        var old = SimulationTests.City();
        old.Venice.ArrivalFeed = false;
        var runner = new TickRunner();
        s.Paused = old.Paused = false;
        for (var i = 0; i < 52 * 3; i++) { runner.Advance(s); runner.Advance(old); s.PendingEvent = old.PendingEvent = null; }
        Assert.Empty(old.Venice.Arrivals);
        Assert.All(s.Venice.Arrivals, a => Assert.True(a.Week > s.Week - 1));
    }

    [Fact]
    public void WorkforceTalliesBecomeOneEventPerQuarter()
    {
        var s = SimulationTests.City();
        for (var i = 0; i < 12; i++) s.Labour.Count("arrival", "port", 1);
        s.Week = WorkforceReactions.TallyWeeks - 2;
        s.Labour.Flush(s);
        Assert.Empty(s.Labour.Active);
        s.Week++;
        s.Labour.Flush(s);
        Assert.Equal(WorkforceReactions.Effects(new("x", "arrival", "port", 12)).Count, s.Labour.Active.Count);
        Assert.Empty(s.Labour.Tally);
        s.Labour.Flush(s);
        Assert.Equal(2, s.Labour.Active.Count);
    }
}
