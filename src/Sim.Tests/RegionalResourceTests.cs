using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class RegionalResourceTests
{
    [Fact]
    public void RouteClosureRemovesOnlyTheImportedPortion()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        var silk = s.Cities["bursa"];
        var wool = s.Cities["selanik"];
        silk.Step(s, 0);
        wool.Step(s, 0);
        Assert.Equal(26 * .75 * .6, silk.Goods["raw_silk"].Output, 8);
        Assert.Equal(48 * .75, wool.Goods["wool"].Output, 8);
        s.Week = 676;
        silk.Step(s, 0);
        Assert.Equal(26 * .75, silk.Goods["raw_silk"].Output, 8);
    }

    [Fact]
    public void PreviousCatalogueKeepsPricesAndExistingSupply()
    {
        var s = SimulationTests.City();
        s.DefinitionFingerprint = "E7720E7AE4A2D67C0623AFA9FF9A8F965B3A2AEAA9F235D7877E133440DA0294";
        s.Market["cloth"].Price = 4;
        s.Cities["bursa"].Supply = 39;
        s.Cities["bursa"].Goods["raw_silk"].Stock = 15;
        var path = Path.GetTempFileName();
        try
        {
            Sim.Save.SaveGame.Write(s, path);
            var loaded = Sim.Save.SaveGame.Read(s.Defs, path);
            Assert.Equal(s.Defs.Fingerprint, loaded.DefinitionFingerprint);
            Assert.Equal(4, loaded.Market["cloth"].Price);
            Assert.Equal(39, loaded.Cities["bursa"].Supply);
            Assert.Equal(15, loaded.Cities["bursa"].Goods["raw_silk"].Stock);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void AddingASourcePreservesExistingQuotesAndStocks()
    {
        var s = SimulationTests.City();
        var profiles = s.Defs.City.RegionalSources;
        var silk = s.Cities["bursa"].Goods["raw_silk"];
        silk.Price = 71.25;
        silk.Stock = 13;
        profiles.Add("test", profiles["bursa"] with { Name = "Test", ImportedShare = .8 });
        s.Defs.Validate();
        CityEconomy.EnsureCities(s);
        Assert.Equal(.8, s.Cities["test"].ImportedShare);
        Assert.Equal(.4, s.Cities["bursa"].ImportedShare);
        Assert.Equal(71.25, s.Cities["bursa"].Goods["raw_silk"].Price);
        Assert.Equal(13, s.Cities["bursa"].Goods["raw_silk"].Stock);
        Assert.Equal(60, s.Cities["test"].Goods["raw_silk"].Stock);
        profiles["test"] = profiles["test"] with { SupplyRoute = "london" };
        Assert.Throws<InvalidDataException>(s.Defs.Validate);
    }
}
