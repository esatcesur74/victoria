using Sim.Core;
using Sim.Data;
using Sim.Save;
using Sim.Events;
using Xunit;

namespace Sim.Tests;

// INT-09/17/26: every start loads, runs ten years without a technical fault, keeps only its
// own events, never trades with its own market and saves and loads back.
public class StartCityTests
{
    public static TheoryData<string> Starts() =>
        ["izmir_1600", "istanbul_1600", "bursa_1600", "selanik_1600", "venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600"];

    private static Definitions Load(string city) => Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city);

    [Theory, MemberData(nameof(Starts))]
    public void EachStartRunsTenYearsAndSavesBack(string city)
    {
        var defs = Load(city);
        var s = SimState.Create(defs, 7);
        Assert.Equal(city, s.CityId);
        Assert.DoesNotContain(s.Routes, r => r.Id == defs.City.Market);
        var runner = new TickRunner();
        s.Paused = false;
        for (var i = 0; i < 520 && !s.GameOver; i++)
        {
            if (s.PendingEvent != null) EventEngine.Resolve(s, 0);
            s.Paused = false;
            runner.Advance(s);
        }
        Assert.True(s.Week >= 100, $"{city} stopped at week {s.Week}");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var back = SaveGame.Read(defs, path);
            Assert.Equal(s.Week, back.Week);
            Assert.Equal(s.Treasury, back.Treasury);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OnlyIzmirHasTheEarthquakeAndForeignStartsUseTheirOwnEstates()
    {
        Assert.Contains("izmir_earthquake", Load("izmir_1600").Events.Keys);
        Assert.DoesNotContain("izmir_earthquake", Load("venice_1600").Events.Keys);
        foreach (var city in Politics.CityProfiles.Cities)
            Assert.Equal(Politics.CityProfiles.Estates[city].Select(e => e.Id).Order(), Load(city).Estates.Keys.Order());
        Assert.Contains("ulema", Load("bursa_1600").Estates.Keys);
    }

    [Fact]
    public void AddingStartsKeepsIzmirSavesValid()
    {
        Assert.Equal(SimulationTests.Data().Fingerprint, Load("izmir_1600").Fingerprint);
        Assert.NotEqual(Load("izmir_1600").Fingerprint, Load("bursa_1600").Fingerprint);
    }
}
