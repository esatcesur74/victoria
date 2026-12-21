using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class CashBookTests
{
    private static SimState Run(int weeks)
    {
        var s = SimulationTests.City();
        s.Paused = false;
        var runner = new TickRunner();
        for (var i = 0; i < weeks; i++)
        {
            if (s.PendingEvent != null) CommandHandler.Execute(s, new("event_option", Value: 0));
            s.Paused = false;
            Assert.True(runner.Advance(s));
        }
        return s;
    }

    [Fact]
    public void EveryYearReconcilesWithNothingUnattributed()
    {
        var s = Run(52 * 3 + 10);
        Assert.Equal(4, s.CashBook.Years.Count);
        foreach (var y in s.CashBook.Years) Assert.InRange(y.Unattributed, -1e-6, 1e-6);
        for (var i = 1; i < s.CashBook.Years.Count; i++)
            Assert.Equal(s.CashBook.Years[i - 1].Closing, s.CashBook.Years[i].Opening, 6);
        Assert.Equal(CashBook.Cash(s), s.CashBook.Years[^1].Closing, 6);
        Assert.Contains("wages", s.CashBook.Years[1].Flows.Keys);
        Assert.Contains("tax:hamaliye", s.CashBook.Years[1].Flows.Keys);
        Assert.Contains(s.CashBook.Years[1].Flows.Keys, k => k.StartsWith("tax:"));
    }

    [Fact]
    public void NestedMeasurementsAreCountedOnce()
    {
        var s = SimulationTests.City();
        var book = new CashBook();
        book.Measure(s, "outer", () =>
        {
            s.AddTreasury(-100);
            book.Measure(s, "inner", () => s.AddTreasury(-30));
            s.AddTreasury(10);
        });
        var y = book.Years[^1];
        Assert.Equal(-90, y.Flows["outer"], 9);
        Assert.Equal(-30, y.Flows["inner"], 9);
        Assert.Equal(0, y.Unattributed, 9);
        Assert.Equal([("outer", -90.0), ("inner", -30.0)], book.LargestCosts(y, 2));
    }

    [Fact]
    public void CommandsAreBookedByType()
    {
        var s = SimulationTests.City();
        s.CashBook.Measure(s, "x", () => { });
        var before = CashBook.Cash(s);
        CommandHandler.Execute(s, new("pause"));
        Assert.Equal(before, CashBook.Cash(s));
        Assert.DoesNotContain("command:pause", s.CashBook.Years[^1].Flows.Keys);
    }

    [Fact]
    public void TheBookDoesNotChangeTheSimulationAndSurvivesSaving()
    {
        var a = Run(60);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            var runner = new TickRunner();
            b.Paused = false; a.Paused = false;
            for (var i = 0; i < 20; i++)
                foreach (var x in new[] { a, b })
                {
                    if (x.PendingEvent != null) CommandHandler.Execute(x, new("event_option", Value: 0));
                    x.Paused = false;
                    runner.Advance(x);
                }
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
        var plain = Run(60);
        plain.CashBook = new();
        var other = Run(60);
        Assert.Equal(plain.Treasury, other.Treasury);
    }

    [Fact]
    public void MarkersFindThePeakAndTheFirstUnpaidWages()
    {
        var s = Run(60);
        Assert.InRange(s.CashBook.PeakWeek, 0, 60);
        Assert.Equal(-1, s.CashBook.FirstArrearsWeek);
        s.PublicPayrollArrears = 5;
        s.CashBook.Seal(s);
        Assert.Equal(s.Week, s.CashBook.FirstArrearsWeek);
        s.PublicPayrollArrears = 0;
        s.CashBook.Seal(s);
        Assert.Equal(s.Week, s.CashBook.FirstArrearsWeek);
    }
}
