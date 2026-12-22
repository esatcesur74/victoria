using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class BusinessCycleTests
{
    [Fact]
    public void RegionalSlumpAndReboundSurviveMidQuarterSave()
    {
        var s = SimulationTests.City();
        foreach (var city in s.Cities.Values) city.Cycle = new();
        void Quarter(int volume)
        {
            for (int i = 0; i < 13; i++, s.Week++)
            {
                foreach (var (id, city) in s.Cities)
                {
                    var product = new LocalGood { Output = id == "bursa" ? volume : 100, Demand = volume };
                    city.Cycle!.Observe(s.Week, product);
                    city.Cycle.Observe(s.Week, product);
                }
                if (i == 5) s = s.Copy();
            }
        }
        Quarter(100);
        Quarter(50);
        Assert.Equal(.95, s.Cities["bursa"].Cycle!.ShiftFactor());
        Assert.Equal(CyclePhase.Stable, s.Cities["istanbul"].Cycle!.Phase);
        Quarter(80);
        Assert.Equal(CyclePhase.Recovery, s.Cities["bursa"].Cycle!.Phase);
        Quarter(100);
        Assert.Equal(1.05, s.Cities["bursa"].Cycle!.ShiftFactor());
        Quarter(100);
        Assert.Equal(1, s.Cities["bursa"].Cycle!.ShiftFactor());
    }

    [Fact]
    public void ShiftsAffectActualOutputWithoutChangingInstalledCapacity()
    {
        var s = SimulationTests.City();
        var c = s.Cities["bursa"];
        var capacity = c.WorkshopCapacity;
        c.Cycle = new() { Phase = CyclePhase.Contraction };
        c.Goods[c.Material].Stock = 100000;
        c.Goods[c.Product].Stock = 0;
        c.Step(s);
        Assert.Equal(capacity * .95, c.Goods[c.Product].Output, 6);
        Assert.Equal(capacity, c.WorkshopCapacity);
        Assert.Equal(1, c.Cycle.Weeks);
    }
}
