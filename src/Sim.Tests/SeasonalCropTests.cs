using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SeasonalCropTests
{
    [Theory]
    [InlineData(0, 30, 12.5)]
    [InlineData(150, 40, 0)]
    public void OnlyARealShortageAtSowingDivertsLand(double barley, double wheatYield, double barleyYield)
    {
        var s = SimulationTests.City();
        s.Features.Politics = false;
        s.Buildings.RemoveAll(b => b.Id != "wheat_farm_1");
        var farm = s.Buildings.Single();
        farm.Level = 1;
        farm.Occupancy = 1;
        var store = s.Warehouses.Single();
        store.Stock.Clear();
        store.Stock["wheat"] = 300;
        store.Stock["barley"] = barley;
        store.Capacity = 10000;
        s.Week = 12;
        s.Market["barley"].Buy = s.Market["wheat"].Buy = 100;
        new ModifierSystem().Step(s);
        Assert.Equal(300 * .998, store.Stock["wheat"], 8);
        var harvest = new HarvestSystem();
        harvest.Step(s);
        Assert.Empty(store.ProducerLots);
        s = s.Copy();
        s.Market["barley"].PreviousBuy = 0;
        s.Week = 25;
        harvest.Step(s);
        var w = s.Warehouses.Single();
        double Stored(string good) => w.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity);
        Assert.Equal(wheatYield * 52, Stored("wheat"), 8);
        Assert.Equal(barleyYield * 52, Stored("barley"), 8);
        Assert.Equal(1, Stored("wheat") / (40 * 52) + Stored("barley") / (50 * 52), 8);
        new ModifierSystem().Step(s);
        Assert.Equal(wheatYield * 52 * .998, Stored("wheat"), 8);
        Assert.All(w.Stock.Values, v => Assert.True(v >= 0));
        s.Week += 52;
        harvest.Step(s);
        Assert.Equal(barleyYield * 52 * .998, Stored("barley"), 8);
    }
}
