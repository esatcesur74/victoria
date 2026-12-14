using Sim.Core;
using Sim.Economy;
using Sim.Population;
using Xunit;

namespace Sim.Tests;

public class ApprenticePayrollTests
{
    [Fact]
    public void TwoWorkshopsShareOneGraduateAndPayOneWage()
    {
        var s = SimulationTests.City();
        s.Buildings.Clear();
        s.Applications.Clear();
        s.Estates["loncalar"].Satisfaction = 80;
        s.Pops = [new() { Id = "apprentices", Profession = "kalfa_cirak", Millet = "muslim", Size = 100 }];
        s.Defs.Buildings["shop"] = new() { Id = "shop", Workforce = new() { ["esnaf_ustasi"] = 1 } };
        s.Defs.Methods["work"] = new() { Id = "work", Outputs = new() { ["cloth"] = 10 } };
        foreach (var id in new[] { "a", "b" })
            s.Buildings.Add(new() { Id = id, OwnerId = "merchant", DefId = "shop", MethodId = "work", Wage = 30 });
        for (int i = 0; i < 103; i++) WorkforceTransitions.Step(s);
        var production = new ProductionSystem();
        production.Step(s);
        Assert.Equal(0, s.Market["cloth"].Sell);
        Assert.Single(s.Pops);
        s = s.Copy();
        WorkforceTransitions.Step(s);
        Assert.Equal(100, s.Population);
        Assert.Equal(40, s.Pops.Sum(p => p.Workers));
        production.Step(s);
        Assert.Equal(1, s.Buildings.Sum(b => b.Employment["esnaf_ustasi"]), 8);
        Assert.All(s.Buildings, b => Assert.Equal(5, b.Outputs["cloth"], 8));
        var before = s.Buildings.Sum(b => b.Cash);
        new WagesSystem().Step(s);
        Assert.Equal(30, before - s.Buildings.Sum(b => b.Cash));
        Assert.Equal(30, s.Pops.Sum(p => p.Income), 8);
    }

    [Fact]
    public void RoundingCannotCreateAnExtraWorkerWhenSplittingCohorts()
    {
        var s = SimulationTests.City();
        s.Applications.Clear();
        s.Buildings.Clear();
        s.Defs.Buildings["shop"] = new() { Id = "shop", Workforce = new() { ["esnaf_ustasi"] = 3 } };
        s.Buildings.Add(new() { DefId = "shop" });
        s.Estates["loncalar"].Satisfaction = 80;
        s.Pops = [new() { Profession = "kalfa_cirak", Size = 104, WorkerRatio = .32,
            TrainingWeeks = 103, TrainingTarget = "esnaf_ustasi" }];
        var workers = s.Pops.Single().Workers;
        WorkforceTransitions.Step(s);
        Assert.Equal(workers, s.Pops.Sum(p => p.Workers));
        Assert.Equal(104, s.Population);
        Assert.Equal(1, s.Pops.Single(p => p.Profession == "esnaf_ustasi").Workers);
    }
}
