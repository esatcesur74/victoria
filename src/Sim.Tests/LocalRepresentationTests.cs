using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// POL-43: local estates in cities that gain and lose people. Population itself is not touched.
public class LocalRepresentationTests
{
    private static void StepAll(SimState s)
    {
        foreach (var (_, city) in s.Cities) city.Estates!.Step(s, city);
        s.Week++;
    }

    [Fact]
    public void GainingAndLosingCitiesStayConsistent()
    {
        var s = SimulationTests.City();
        var residents = s.Cities.ToDictionary(c => c.Key, c => c.Value.Residents);
        for (var q = 0; q < 8; q++)
        {
            s.Network.Moves.Add(new Migration(s.Week, "selanik", "bursa", 20));
            for (var i = 0; i < 13; i++) StepAll(s);
        }
        foreach (var city in s.Cities.Values)
        {
            Assert.Equal(1, city.Estates!.Members.Values.Sum(m => m.Weight), 9);
            Assert.All(city.Estates.Members.Values, m => Assert.InRange(m.Satisfaction, 0, 100));
            Assert.All(city.Estates.Migration.Values, v => Assert.InRange(v, -15, 15));
        }
        var gaining = s.Cities["bursa"].Estates!.Migration;
        var losing = s.Cities["selanik"].Estates!.Migration;
        Assert.True(gaining["tuccarlar"] > 0 && gaining["loncalar"] < 0);
        Assert.True(losing["ulema"] < 0 && losing["loncalar"] < 0);
        Assert.False(losing.ContainsKey("tuccarlar"));
        Assert.Equal(residents, s.Cities.ToDictionary(c => c.Key, c => c.Value.Residents));
        Assert.Equal(8, s.Notifications.Count(n => n.Contains("Bursa") && n.Contains("kişi geldi")));
    }

    [Fact]
    public void WithoutMigrationEveryEstateIsNeutral()
    {
        var s = SimulationTests.City();
        var still = s.Copy();
        for (var i = 0; i < 260; i++) { StepAll(s); StepAll(still); }
        foreach (var (id, city) in s.Cities)
        {
            Assert.Empty(city.Estates!.Migration);
            foreach (var estate in city.Estates.Members.Keys)
            {
                var r = LocalEstates.Reaction(estate, city, city.Policy, city.CentralShare);
                city.Estates.Migration[estate] = 0;
                Assert.Equal(r, LocalEstates.Reaction(estate, city, city.Policy, city.CentralShare), 12);
                city.Estates.Migration.Remove(estate);
            }
        }
        Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(still, Definitions.Json));
    }

    [Fact]
    public void AMoveSavedBeforeItIsFeltIsFeltOnceAfterReload()
    {
        var a = SimulationTests.City();
        a.Network.Moves.Add(new Migration(a.Week, "istanbul", "bursa", 15));
        a.Week++;
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            for (var i = 0; i < 30; i++) { StepAll(a); StepAll(b); }
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Single(b.Notifications, n => n.Contains("Bursa") && n.Contains("kişi geldi"));
            Assert.Single(b.Notifications, n => n.Contains("İstanbul") && n.Contains("ayrıldı"));
        }
        finally { File.Delete(path); }
    }
}
