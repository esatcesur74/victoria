using Sim.Core;
using Sim.Economy;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class GranaryReliefTests
{
    private static SimState Crisis()
    {
        var s = SimulationTests.City();
        s.PendingEvent = "bad_harvest";
        s.Week = 30;
        return s;
    }

    [Theory]
    [InlineData("treasury", 5000, 0)]
    [InlineData("vakif", 0, 5375)]
    [InlineData("merchant", 0, 5750)]
    public void InvestmentFundsReliefOnceAndCreatesNoGrain(string source, long cost, long debt)
    {
        var s = Crisis();
        var cash = s.Treasury;
        var stock = s.Warehouses.Single().Stock["wheat"];
        CommandHandler.Execute(s, new("granary_relief", source));
        Assert.Null(s.PendingEvent);
        Assert.Equal(cash - cost, s.Treasury);
        Assert.Equal(debt, s.TotalDebt);
        Assert.Equal(stock, s.Warehouses.Single().Stock["wheat"]);
        Assert.Equal(.75, s.Multiplier("harvest:wheat"), 8);
        Assert.Single(s.CommandLog);
        s.PendingEvent = "bad_harvest";
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("granary_relief", source)));
        Assert.Equal("bad_harvest", s.PendingEvent);
        Assert.Equal(cash - cost, s.Treasury);
    }

    [Fact]
    public void FailedFinancingLeavesCrisisAndTreasuryUntouched()
    {
        var s = Crisis();
        s.Treasury = 4999;
        s.Owners.Single(o => o.Id == "merchant").Cash = 0;
        foreach (var source in new[] { "treasury", "merchant", "vakif", "invalid" })
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("granary_relief", source)));
        Assert.Empty(s.CommandLog);
        Assert.Null(s.Credit);
        Assert.Null(s.Warehouses.Single().GrainUpgradeWeek);
        Assert.Equal("bad_harvest", s.PendingEvent);
        Assert.Equal(4999, s.Treasury);
    }

    [Fact]
    public void OnlyGrainLossesFallAfterConstructionAndReload()
    {
        var s = Crisis();
        var w = s.Warehouses.Single();
        w.ProducerLots.Add(new() { GoodId = "wheat", Quantity = w.Stock["wheat"] / 2 });
        CommandHandler.Execute(s, new("granary_relief", "vakif"));
        var step = new ModifierSystem();
        for (int i = 0; i < 4; i++, s.Week++) step.Step(s);
        Assert.Equal(31200 * Math.Pow(.998, 4), w.Stock["wheat"], 7);
        var file = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, file);
            s = SaveGame.Read(s.Defs, file);
            w = s.Warehouses.Single();
            Assert.Equal(34, w.GrainUpgradeWeek);
            var wheat = w.Stock["wheat"];
            var barley = w.Stock["barley"];
            var oil = w.Stock["olive_oil"];
            step.Step(s);
            Assert.Equal(wheat * .999, w.Stock["wheat"], 8);
            Assert.Equal(barley * .999, w.Stock["barley"], 8);
            Assert.Equal(w.Stock["wheat"] / 2, w.ProducerLots.Single().Quantity, 8);
            Assert.Equal(oil * (1 - s.Defs.Goods["olive_oil"].SpoilRateWeekly), w.Stock["olive_oil"], 8);
        }
        finally { File.Delete(file); }
    }
}
