using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class LocalEstateTests
{
    private static SimState Start()
    {
        var s = SimulationTests.City();
        s.Features.Events = false;
        s.Paused = false;
        return s;
    }

    private static void Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks; i++) Assert.True(runner.Advance(s));
    }

    [Fact]
    public void NewGamesGiveEachSatelliteCityItsOwnEstateMix()
    {
        var s = SimulationTests.City();
        Assert.Equal("yeniceri", s.Cities["selanik"].Estates!.Members.MaxBy(m => m.Value.Weight).Key);
        Assert.Equal("tuccarlar", s.Cities["bursa"].Estates!.Members.MaxBy(m => m.Value.Weight).Key);
        Assert.All(s.Cities.Values, c => Assert.Equal(1, c.Estates!.Members.Values.Sum(m => m.Weight), 9));
        // Neutral estates reproduce the old balanced target.
        Assert.All(s.Cities.Values, c => Assert.Equal(60, c.Estates!.Target(), 9));
        Assert.Null(SimulationTests.City(true).Cities.Values.FirstOrDefault()?.Estates);
    }

    [Fact]
    public void SameLevyRaisesSupportInSelanikAndLowersItInBursa()
    {
        var baseline = Start();
        var levy = baseline.Copy();
        foreach (var id in new[] { "selanik", "bursa" })
            CommandHandler.Execute(levy, new("city_tax", id, Choice: "levy"));
        // Selanik starts with a bread shortage, so give support time to recover from it.
        Run(baseline, 52);
        Run(levy, 52);
        Assert.True(levy.Cities["selanik"].Support > baseline.Cities["selanik"].Support + 3);
        Assert.True(levy.Cities["bursa"].Support < baseline.Cities["bursa"].Support - 3);
        Assert.True(levy.Cities["selanik"].Estates!.Members["yeniceri"].Satisfaction > 60);
        Assert.True(levy.Cities["bursa"].Estates!.Members["tuccarlar"].Satisfaction < 40);
    }

    [Fact]
    public void SameReliefHasTheOppositeSigns()
    {
        var s = SimulationTests.City();
        var selanik = s.Cities["selanik"];
        var bursa = s.Cities["bursa"];
        Assert.True(selanik.Estates!.Preview(selanik, "relief", 20) < 60);
        Assert.True(bursa.Estates!.Preview(bursa, "relief", 20) > 60);
        Assert.True(selanik.Estates.Preview(selanik, "levy", 20) > 60);
        Assert.True(bursa.Estates.Preview(bursa, "levy", 20) < 60);
    }

    [Fact]
    public void HigherCentralShareSplitsIstanbulAndBursa()
    {
        var baseline = Start();
        var share = baseline.Copy();
        foreach (var id in new[] { "istanbul", "bursa" })
            CommandHandler.Execute(share, new("central_share", id, Value: 30));
        Run(baseline, 20);
        Run(share, 20);
        Assert.True(share.Cities["istanbul"].Support > baseline.Cities["istanbul"].Support);
        Assert.True(share.Cities["bursa"].Support < baseline.Cities["bursa"].Support);
    }

    [Fact]
    public void SavedCampaignContinuesWithIdenticalLocalPolitics()
    {
        var a = Start();
        CommandHandler.Execute(a, new("city_tax", "selanik", Choice: "levy"));
        CommandHandler.Execute(a, new("city_tax", "bursa", Choice: "relief"));
        Run(a, 15);
        var path = Path.Combine(Path.GetTempPath(), "local-estates-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.NotNull(b.Cities["selanik"].Estates);
            Run(a, 30);
            Run(b, 30);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CitiesWithoutLocalEstatesKeepTheUniformRule()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Estates = null;
        city.Support = 60;
        CommandHandler.Execute(s, new("city_tax", "bursa", Choice: "levy"));
        city.Turnover = 100;
        city.Shortfall = 0;
        city.SettleTaxes();
        // 75 − 0.08×300 = 51, one step of at most 1 point per week.
        Assert.Equal(59, city.Support, 9);
    }

    [Fact]
    public void DiscontentedGuildsVetoCentralCoFunding()
    {
        var s = SimulationTests.City();
        var city = s.Cities["selanik"];
        s.Council.Credit("istanbul", 5000);
        city.Treasury = 10000;
        city.Support = 70;
        Assert.Null(s.Council.GrantBlocker(s, "selanik"));
        city.Estates!.Members["loncalar"].Satisfaction = 20;
        Assert.Contains("Loncalar", s.Council.GrantBlocker(s, "selanik"));
        Assert.Throws<InvalidOperationException>(() => s.Council.CoFund(s, "selanik"));
        // A light estate cannot block on its own.
        city.Estates.Members["loncalar"].Satisfaction = 50;
        city.Estates.Members["ulema"].Satisfaction = 0;
        Assert.Null(s.Council.GrantBlocker(s, "selanik"));
    }

    [Fact]
    public void CompletedWorksShiftLocalWeights()
    {
        var s = SimulationTests.City();
        var city = s.Cities["selanik"];
        var guilds = city.Estates!.Members["loncalar"].Weight;
        var merchants = city.Estates.Members["tuccarlar"].Weight;
        city.Expansions = 1;
        city.RoadComplete = true;
        city.Estates.Step(s, city);
        city.Estates.Step(s, city);
        Assert.True(city.Estates.Members["loncalar"].Weight > guilds);
        Assert.True(city.Estates.Members["tuccarlar"].Weight > merchants);
        Assert.Equal(1, city.Estates.Members.Values.Sum(m => m.Weight), 9);
        Assert.Equal(1, city.Estates.SeenExpansions);
    }

    [Fact]
    public void LocalPoliticsLeaveIzmirEstatesAlone()
    {
        var s = SimulationTests.City();
        var before = JsonSerializer.Serialize(s.Estates, Definitions.Json);
        foreach (var (_, city) in s.Cities) city.Estates!.Step(s, city);
        Assert.Equal(before, JsonSerializer.Serialize(s.Estates, Definitions.Json));
    }

    [Fact]
    public void PatronageWinsAnEstateAndOffendsItsRival()
    {
        var s = Start();
        CommandHandler.Execute(s, new("city_tax", "selanik", Choice: "relief"));
        var courted = s.Copy();
        var city = courted.Cities["selanik"];
        var cash = city.Treasury;
        CommandHandler.Execute(courted, new("city_patron", "selanik", Choice: "yeniceri"));
        Assert.Equal(cash - LocalEstates.PatronageCost(.5), city.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(courted, new("city_patron", "selanik", Choice: "loncalar")));
        Run(s, 20);
        Run(courted, 20);
        var plain = s.Cities["selanik"].Estates!.Members;
        var favored = city.Estates!.Members;
        Assert.True(favored["yeniceri"].Satisfaction > plain["yeniceri"].Satisfaction + 10);
        Assert.True(favored["ulema"].Satisfaction < plain["ulema"].Satisfaction);
        Assert.Equal(plain["loncalar"].Satisfaction, favored["loncalar"].Satisfaction, 9);
        // The favour lapses after 26 weeks and a new patron can be chosen.
        Run(courted, 6);
        Assert.Equal(0, city.Estates.Patronage("yeniceri", courted.Week));
        Assert.Null(city.Estates.PatronageBlocker(courted, city, "loncalar"));
    }

    [Fact]
    public void PatronageNeedsALocalEstateAndCash()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("city_patron", "bursa", Choice: "koyluler")));
        city.Treasury = 10;
        Assert.Equal("Yerel hazine yetersiz.", city.Estates!.PatronageBlocker(s, city, "tuccarlar"));
    }

    private static (SimState S, Sim.Economy.CityEconomy City) Angry(string cityId, string estate)
    {
        var s = SimulationTests.City();
        var city = s.Cities[cityId];
        city.Treasury = 5000;
        foreach (var m in city.Estates!.Members.Values) m.Satisfaction = 50;
        city.Estates.Members[estate].Satisfaction = 0;
        city.Estates.Members[estate].UnrestWeeks = LocalEstates.UnrestWeeks - 1;
        // Keep the estate angry: relief and a shortage push guilds and the garrison down.
        city.Goods[city.Product].Demand = 100;
        city.Shortfall = 50;
        city.Policy = estate == "yeniceri" ? "relief" : "levy";
        city.Estates.Step(s, city);
        Assert.NotNull(city.Estates.Crisis);
        return (s, city);
    }

    [Fact]
    public void ThirteenWeeksOfUnrestOpenOneCrisisThatExpiresIntoResistanceOnce()
    {
        var (s, city) = Angry("selanik", "yeniceri");
        Assert.Equal("yeniceri", city.Estates!.Crisis!.Estate);
        Assert.Equal(3, LocalCrisis.Options(s, city).Count);
        var deadline = city.Estates.Crisis.Deadline;
        // No second crisis and no penalty while the first one is open.
        city.Estates.Members["loncalar"].Satisfaction = 0;
        city.Estates.Members["loncalar"].UnrestWeeks = LocalEstates.UnrestWeeks;
        for (s.Week++; s.Week + 1 < deadline; s.Week++) city.Estates.Step(s, city);
        Assert.Equal("yeniceri", city.Estates.Crisis!.Estate);
        Assert.Equal(0, city.ResistanceUntil);
        city.Estates.Step(s, city);
        Assert.Null(city.Estates.Crisis);
        Assert.Equal(s.Week + LocalCrisis.Resistance, city.ResistanceUntil);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("city_crisis", "selanik", Choice: "ignore")));
    }

    [Fact]
    public void SameSuppressionWorksInSelanikAndFailsInBursa()
    {
        var (a, selanik) = Angry("selanik", "loncalar");
        var (b, bursa) = Angry("bursa", "loncalar");
        var weight = selanik.Estates!.Members["loncalar"].Weight;
        CommandHandler.Execute(a, new("city_crisis", "selanik", Choice: "suppress"));
        CommandHandler.Execute(b, new("city_crisis", "bursa", Choice: "suppress"));
        Assert.Equal(59, a.Reputation);
        Assert.Equal(0, selanik.ResistanceUntil);
        Assert.True(selanik.Estates.Members["loncalar"].Weight < weight);
        Assert.Equal(57, b.Reputation);
        Assert.Equal(b.Week + 2 * LocalCrisis.Resistance, bursa.ResistanceUntil);
        Assert.Equal(5000 - LocalCrisis.SuppressionCost, bursa.Treasury);
        Assert.Null(bursa.Estates!.Crisis);
    }

    [Fact]
    public void ConcessionCostsTreasuryAndCalmsTheEstate()
    {
        var (s, city) = Angry("bursa", "tuccarlar");
        var cost = LocalCrisis.ConcessionCost(city.Estates!.Members["tuccarlar"].Weight);
        var guilds = city.Estates.Members["loncalar"].Satisfaction;
        CommandHandler.Execute(s, new("city_crisis", "bursa", Choice: "concede"));
        Assert.Equal(5000 - cost, city.Treasury);
        Assert.Equal(45, city.Estates.Members["tuccarlar"].Satisfaction);
        Assert.Equal(guilds - 5, city.Estates.Members["loncalar"].Satisfaction);
        Assert.Equal(0, city.ResistanceUntil);
        var (y, garrison) = Angry("selanik", "yeniceri");
        Assert.Contains(LocalCrisis.Options(y, garrison), o => o.Id == "suppress" && o.Blocker != null);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(y, new("city_crisis", "selanik", Choice: "suppress")));
    }

    [Fact]
    public void OpenCrisisSurvivesSaveAndResolvesTheSameWay()
    {
        var (a, _) = Angry("bursa", "loncalar");
        var path = Path.Combine(Path.GetTempPath(), "local-crisis-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            foreach (var s in new[] { a, b }) CommandHandler.Execute(s, new("city_crisis", "bursa", Choice: "suppress"));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
