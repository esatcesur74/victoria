using Sim.Core;
using Sim.Population;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DistrictTests
{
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
