using Sim.Core;
using Sim.Population;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DistrictTests
{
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
