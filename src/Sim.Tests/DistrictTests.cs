using Sim.Core;
using Sim.Population;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DistrictTests
{
    [Fact]
    public void RelocationRespectsRoomFoodAndCostAndPreservesPeopleAndTraining()
    {
        var s = SimulationTests.City();
        var workers = s.Pops.Sum(p => p.Workers);
        var large = s.Pops.First(p => p.Size == 800);
        Assert.NotNull(Districts.Blocker(s, large, "port"));
        var p = s.Pops.Single(x => x.Size == 180);
        p.TrainingWeeks = 12;
        var move = new PlayerCommand("relocate", p.Id, 360, "port");
        s.Relief.PortShortage = 4;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, move));
        s.Relief.PortShortage = 0;
        s.Treasury = 359;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, move));
        s.Treasury = 500;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, move with { Value = 359 }));
        CommandHandler.Execute(s, move);
        s = s.Copy();
        Assert.Equal(140, s.Treasury);
        Assert.Equal(620, Districts.Census(s, "port").Residents);
        Assert.Equal(1305, Districts.Census(s, "inland").Residents);
        Assert.Equal(workers, Districts.Census(s, "port").Workers + Districts.Census(s, "inland").Workers);
        Assert.Equal(12, s.Pops.Single(x => x.Id == p.Id).TrainingWeeks);
        s.Treasury = 500;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, move with { Choice = "inland" }));
        s.Week = 13;
        CommandHandler.Execute(s, move with { Choice = "inland" });
        Assert.Equal(440, Districts.Census(s, "port").Residents);
    }

    [Fact]
    public void BreadAndReliefFollowResidenceEvenForIdenticalJobs()
    {
        var s = SimulationTests.City();
        s.Pops = [new() { Profession = "hamal", District = "port", Size = 100 },
                  new() { Profession = "hamal", District = "inland", Size = 100 }];
        foreach (var p in s.Pops) p.Basket.Add(new("basic", 100, new() { ["bread"] = 100 }));
        s.Market["bread"].Buy = 200;
        s.Market["bread"].Fulfillment = .4;
        CommandHandler.Execute(s, new("bread_priority", "inland"));
        CommandHandler.Execute(s, new("district_relief", "inland"));
        Sim.Economy.ConsumptionSystem.Settle(s);
        Assert.Equal(30, s.PortBread.Delivered, 8);
        Assert.Equal(70, s.InlandBread.Delivered, 8);
        Assert.Equal(.3, s.Pops[0].BasicFulfillment, 8);
        Assert.Equal(.7, s.Pops[1].BasicFulfillment, 8);
        Assert.Equal(80 * s.Market["bread"].Price, s.Pops.Sum(p => p.Expense), 8);
    }

    [Fact]
    public void ArrivalKeepsItsAddressWhenTrainingForADifferentProfession()
    {
        var s = SimulationTests.City();
        s.Buildings.Clear();
        s.Pops = [new() { Profession = "hamal", Millet = "muslim", District = "port", Size = 10 }];
        using var effect = System.Text.Json.JsonDocument.Parse(
            """{"add_pop":{"profession":"irgat","millet":"muslim","size":100,"district":"inland"}}""");
        Sim.Events.EventEngine.Apply(s, effect.RootElement);
        Assert.Equal("inland", s.Pops.Last().District);
        s.Defs.Buildings["dock"] = new() { Id = "dock", Workforce = new() { ["hamal"] = 30 } };
        s.Buildings.Add(new() { DefId = "dock" });
        for (var i = 0; i < 13; i++) WorkforceTransitions.Step(s);
        Assert.Equal(10, s.Pops.Single(p => p.District == "port").Size);
        Assert.Contains(s.Pops, p => p.District == "inland" && p.Profession == "hamal" && p.Size > 0);
        Assert.Equal(110, s.Population);
    }

    [Fact]
    public void OldAddressesAreFilledOnceAndExplicitResidencesSurviveLoading()
    {
        var s = SimulationTests.City();
        Assert.Equal(440, s.Pops.Where(p => p.District == "port").Sum(p => p.Size));
        var worker = s.Pops.Single(p => p.Profession == "hamal");
        worker.District = "inland";
        s.Pops.Single(p => p.Profession == "balikci").District = "";
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var loaded = SaveGame.Read(s.Defs, path);
            Assert.Equal("inland", loaded.Pops.Single(p => p.Id == worker.Id).District);
            Assert.Equal("port", loaded.Pops.Single(p => p.Profession == "balikci").District);
            Assert.Equal(s.Population, loaded.Population);
        }
        finally { File.Delete(path); }
    }
}
