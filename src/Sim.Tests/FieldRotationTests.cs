using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class FieldRotationTests
{
    [Fact]
    public void RotationOvertakesExhaustedFieldsAndRestIsNotFree()
    {
        var field = new FieldRotation();
        var mixed = new FieldRotation { Plan = FieldUse.Rotation };
        Assert.True(field.Harvest(0) > mixed.Harvest(0));
        for (int week = 1; week <= 104; week++) field.Harvest(week);
        Assert.Equal(.4, field.Harvest(104));
        Assert.True(field.Harvest(104) < mixed.Harvest(104));
        field.Plan = FieldUse.Fallow;
        Assert.Equal(.4, field.Harvest(105));
        Assert.Equal(0, field.Harvest(117));
        field.Plan = FieldUse.Continuous;
        Assert.Equal(.6, field.Harvest(130));
    }

    [Fact]
    public void FallowLeavesImportsIntactAfterReload()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Fields = new() { Plan = FieldUse.Fallow };
        city.ImportedShare = .25;
        city.SupplyRoute = "";
        var baseline = s.Copy().Cities["bursa"];
        baseline.Fields = null;
        baseline.Step(s);
        s = s.Copy();
        city = s.Cities["bursa"];
        city.Step(s);
        Assert.Equal(baseline.Goods[city.Material].Output / 4, city.Goods[city.Material].Output, 6);
    }
}
