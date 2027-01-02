using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// The regional economy modules at work in a normal Izmir game, not in a test scenario.
public class MerchantHousesTests
{
    private static SimState New(string city = "izmir_1600", ulong seed = 3) =>
        SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);

    private static SimState Started(ulong seed = 3)
    {
        var s = New(seed: seed);
        CommandHandler.Execute(s, new("construction_start"));
        CommandHandler.Execute(s, new("houses_start"));
        return s;
    }

    private static void Do(SimState s, string action, string choice = "") => CommandHandler.Execute(s, new("houses", action, Choice: choice));

    private static SimState Run(SimState s, int weeks, Action<SimState>? each = null)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++)
        {
            s.Paused = false; s.PendingEvent = null; s.Reputation = 60;
            s.Care.LastWork = s.Care.LastCouncil = s.Week; // Somebody tends the city; what neglect does is in CityCareTests.
            each?.Invoke(s);
            runner.Advance(s);
        }
        return s;
    }

    [Theory]
    [InlineData("venice_1600")]
    [InlineData("surat_1600")]
    public void OtherCitiesRefuse(string city) => Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(New(city), new("houses_start")));

    [Fact]
    public void AGameWithoutTheHousesIsUntouched()
    {
        var s = Run(New(), 60);
        Assert.False(s.Houses.Enabled);
        Assert.Null(s.Network.Port);
        Assert.Empty(s.Network.Hoards);
        Assert.All(s.Cities.Values, c => Assert.Null(c.Fields));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("houses_start")));
    }

    [Fact]
    public void EveryModuleIsAtWorkWithinTwelveYears()
    {
        long luxuries = 0; var hoarded = false; var lent = false;
        var s = Run(Started(), 52 * 12, s =>
        {
            foreach (var a in new[] { "bank", "company" }) if (s.Houses.Blocker(s, a, "") is null) Do(s, a);
            if (s.Houses.Blocker(s, "insurance", "on") is null) Do(s, "insurance", "on");
            luxuries += s.Network.Baskets.Values.Sum(b => b.Spent);
            hoarded |= s.Network.Hoards.Count > 0;
            lent |= s.Network.PrivateBanks.Values.Any(b => b.Book.Advances > 0);
            Assert.All(s.Owners, o => Assert.True(o.Cash >= 0, $"{o.Id} {o.Cash} week {s.Week}"));
            Assert.All(s.Cities.Values, c => Assert.All(c.Goods.Values, g => Assert.True(double.IsFinite(g.Stock) && g.Stock >= 0)));
            foreach (var b in s.Network.PrivateBanks.Values) Assert.True(b.Book.Reserve + b.Book.Advances >= b.Book.Deposits);
        });
        Assert.False(s.GameOver, s.EndReason);
        Assert.True(luxuries > 0 && hoarded && lent, $"{luxuries} {hoarded} {lent}");
        Assert.True(s.Network.Specialties["bursa"].Grade > 0);
        Assert.NotEmpty(s.Network.PortCalls);
        Assert.NotEmpty(s.Network.Insurance);
        Assert.NotEmpty(s.Network.Successions);
        Assert.Contains(s.Network.Forwards.Values, f => f.Delivered == true);
        Assert.True(s.Network.Port!.Spent > 0);
        Assert.True(s.Network.Companies["silk"].Cash >= s.Network.Companies["silk"].Capital);
        Assert.True(s.Network.Banks["selanik"].Deposits > 0);
    }

    [Fact]
    public void ASavedGameContinuesTheSameWay()
    {
        static SimState Play(bool reload)
        {
            var s = Started(5);
            for (var part = 0; part < 6; part++)
            {
                Run(s, 47, x => { if (x.Houses.Blocker(x, "bank", "") is null) Do(x, "bank"); });
                if (reload) s = s.Copy();
            }
            return s;
        }
        string Json(SimState s) => JsonSerializer.Serialize(new { s.Treasury, s.Houses, s.Network, s.Cities, s.Owners }, Definitions.Json);
        Assert.Equal(Json(Play(false)), Json(Play(true)));
    }

    [Fact]
    public void LicencesPayTheCityOnceAndMoveTheEstates()
    {
        var s = Started();
        Assert.NotNull(s.Houses.Blocker(s, "bank", ""));
        Run(s, 53);
        var before = s.Treasury;
        var capital = s.Owners.Single(o => o.Id == "armenian").Cash;
        Do(s, "bank");
        Assert.InRange(s.Treasury, before + MerchantHouses.BankFee - 1, before + MerchantHouses.BankFee + 1);
        Assert.Equal(capital - MerchantHouses.BankFee - MerchantHouses.BankCapital, s.Owners.Single(o => o.Id == "armenian").Cash);
        Assert.True(s.Houses.Opinion(s.Week, "ulema") < 0 && s.Houses.Opinion(s.Week, "tuccarlar") > 0);
        Assert.True(s.Houses.Influence("tuccarlar") > 0);
        Assert.Throws<InvalidOperationException>(() => Do(s, "bank"));
    }

    [Fact]
    public void PloughingEverythingGivesMoreNowAndLessLater()
    {
        double Harvest(string plan, int from, int weeks)
        {
            var s = Started();
            if (plan != "rotation") Do(s, "fields", $"selanik:{plan}");
            double sum = 0;
            Run(s, from + weeks, x => { if (x.Week > from) sum += x.Cities["selanik"].Goods["wool"].Output; });
            return sum;
        }
        Assert.True(Harvest("continuous", 0, 13) > Harvest("rotation", 0, 13));
        Assert.True(Harvest("continuous", 104, 13) < Harvest("rotation", 104, 13));
    }

    [Fact]
    public void PuttingOffRepairsSavesMoneyAndNarrowsTheHarbour()
    {
        var s = Started();
        Do(s, "upkeep", "izmir:defer");
        Run(s, 60);
        Assert.Equal(0, s.Network.Port!.Spent);
        Assert.True(s.Network.Port.Capacity(35) < 20);
        Do(s, "upkeep", "izmir:pay");
        Run(s, 1);
        Assert.Equal(0, s.Network.Port.Wear);
        Assert.True(s.Network.Port.Spent > 0);
    }

    [Fact]
    public void ForcingTheStoresOpenNeedsHighPricesAndReturnsTheGoods()
    {
        var s = Started();
        s.Network.Hoards.Add(new("selanik", "wool", "rum_merchant", 20));
        Assert.NotNull(s.Houses.Blocker(s, "release", "selanik"));
        var wool = s.Cities["selanik"].Goods["wool"];
        wool.Price = s.Defs.Goods["wool"].BasePrice * 1.3;
        var stock = wool.Stock;
        Do(s, "release", "selanik");
        Assert.Equal(stock + 20, wool.Stock);
        Assert.DoesNotContain(s.Network.Hoards, h => h.City == "selanik");
        Assert.Equal(-6, s.Houses.Opinion(s.Week, "tuccarlar"));
    }

    [Fact]
    public void ATenderKeepsTheCrewsInMaterial()
    {
        var s = Started();
        CommandHandler.Execute(s, new("build", "bakery", Choice: "city"));
        Run(s, 1);
        foreach (var good in CityWorks.YardGoods) s.Works.Yard[good] = good == "iron" ? 50 : 0;
        Run(s, 1);
        Assert.True(s.Works.MaterialShare < 1);
        var before = s.Treasury;
        Do(s, "tender", "open");
        Assert.True(s.Treasury < before);
        Assert.True(s.Tenders.Awards.Single().Reconciled);
        Run(s, 6);
        Assert.Equal(1, s.Works.MaterialShare);
        Assert.NotNull(s.Houses.Blocker(s, "tender", "open"));
    }

    [Theory]
    [InlineData("tax")]
    [InlineData("waive")]
    public void AnInheritanceIsADecisionWithAPrice(string answer)
    {
        var s = Started();
        for (var i = 0; i < 52 * 9 && s.Houses.Heirs == ""; i++) Run(s, 1);
        Assert.Equal("merchant", s.Houses.Heirs);
        var prompt = Politics.Prompts.All(s).Single(p => p.Key.StartsWith("works-heirs"));
        Assert.Equal(2, prompt.Options.Length);
        var (city, due) = (s.Treasury, s.Houses.HeirDue(s));
        Do(s, "heirs", answer);
        Assert.Equal("", s.Houses.Heirs);
        var expected = city + (answer == "tax" ? due : 0);
        Assert.InRange(s.Treasury, expected - 1, expected + 1);
        Assert.Equal(answer == "tax" ? -5 : 3, s.Houses.Opinion(s.Week, "tuccarlar"));
    }

    [Fact]
    public void APortRumourEmptiesTheMoneyChangers()
    {
        var s = Started();
        Run(s, 53);
        Do(s, "bank");
        Run(s, 26);
        Assert.True(s.Network.Banks["selanik"].Deposits > 0);
        var story = Politics.Rumours.Stories.First(x => x.Source == Politics.Rumours.Port);
        s.Rumours.Spread(s, story.Id);
        Run(s, 3);
        Assert.True(s.Panic.Demanded > 0);
        Assert.Contains(Affairs.All(s), a => a.Id == "panic");
    }

    [Fact]
    public void EveryHouseActionRunsOrGivesAReason()
    {
        var s = Started();
        for (var year = 0; year < 5; year++)
        {
            var mine = Affairs.All(s).Where(a => a.Id.StartsWith("houses:")).ToArray();
            Assert.Equal(8, mine.Length);
            foreach (var act in mine.SelectMany(a => a.Actions))
            {
                var copy = s.Copy();
                if (act.Blocker is null) CommandHandler.Execute(copy, act.Command);
                else Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(copy, act.Command));
            }
            Run(s, 52);
        }
    }
}
