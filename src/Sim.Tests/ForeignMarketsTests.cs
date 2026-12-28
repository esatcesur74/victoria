using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// The world outside: scarce stocks served in the order of standing, doors that close, quarrels,
// the goods every city lacks, and the ports an expedition can open.
public class ForeignMarketsTests
{
    public static readonly TheoryData<string> Cities = ["izmir_1600", "venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600", "bursa_1600", "selanik_1600", "kahire_1600", "istanbul_1600", "london_1600", "lisbon_1600", "seville_1600", "paris_1600", "agra_1600", "beijing_1600", "osaka_1600", "malacca_1600", "manila_1600", "timbuktu_1600", "mexico_1600"];

    private static SimState Made(string city = "izmir_1600", ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static void Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
    }

    private static void Do(SimState s, string id, string action, double value = 0) => CommandHandler.Execute(s, new("abroad", id, value, action));
    private static void Refused(SimState s, string id, string action, double value = 0) => Assert.Throws<InvalidOperationException>(() => Do(s, id, action, value));

    // The user's own example: fifty of seed, and France and Izmir both want it.
    private static Partner Seeds(SimState s, int standing, double france)
    {
        var p = s.Abroad.Of("marseille")!;
        s.Diplomacy.Influence["marseille"] = standing;
        p.Rivals = new() { ["Spain"] = france };
        var lot = p.Lots.First(l => l.Good == ForeignMarkets.Seed);
        (lot.Stock, lot.Wants, lot.Order) = (50, new() { ["Spain"] = 35 }, 4);
        return p;
    }

    [Fact]
    public void TheBuyerWithTheBestStandingIsServedFirst()
    {
        var s = Made();
        Seeds(s, 40, 60);
        var queue = s.Abroad.Queue(s, "marseille", ForeignMarkets.Seed);
        Assert.Equal(["Spain", "You"], queue.Select(q => q.Name));
        Assert.Equal((35, 15), (queue[0].Gets, queue[1].Gets));
        Seeds(s, 70, 60);
        queue = s.Abroad.Queue(s, "marseille", ForeignMarkets.Seed);
        Assert.Equal(("You", 50.0, 0.0), (queue[0].Name, queue[0].Gets, queue[1].Gets));
    }

    [Fact]
    public void TheSaleTakesTheMoneyAndTheGoodsArriveLater()
    {
        var s = Made();
        var p = Seeds(s, 70, 40);
        p.NextSale = 1;
        var before = s.Treasury;
        Run(s, 1);
        var cargo = Assert.Single(s.Abroad.AtSea);
        Assert.Equal((ForeignMarkets.Seed, 50), (cargo.Good, cargo.Quantity));
        Assert.True(s.Treasury < before && p.Bought > 0);
        Assert.Equal(4, p.Lots.First(l => l.Good == ForeignMarkets.Seed).Order);
        Assert.DoesNotContain(s.Modifiers, m => m.Id == "foreign_seed");
        Run(s, cargo.Arrives - s.Week);
        Assert.True(s.Modifiers.Single(m => m.Id == "foreign_seed").Multiplier > 1.1);
        Run(s, CityWorks.WeeksToHarvest(s) + 2);
        Assert.DoesNotContain(s.Modifiers, m => m.Id == "foreign_seed");
    }

    [Fact]
    public void AtTheBottomTheDoorsCloseAndTheTradeLineStops()
    {
        var s = Made();
        var line = s.Routes.First(r => r.Id == "venice");
        Assert.True(TradeSystem.EffectiveCapacity(s, line) > 0);
        s.Diplomacy.Influence["venice"] = 5;
        Run(s, 1);
        Assert.True(s.Abroad.Of("venice")!.Closed);
        Assert.Equal(0, TradeSystem.EffectiveCapacity(s, line));
        Assert.Contains("closed its doors", s.Abroad.Shut(s, "venice"));
        // Presents are still accepted, and bring them back.
        s.Diplomacy.Influence["venice"] = ForeignMarkets.OpenAt - 2;
        Do(s, "venice", "gift");
        Assert.False(s.Abroad.Of("venice")!.Closed);
        Assert.True(TradeSystem.EffectiveCapacity(s, line) > 0);
    }

    [Fact]
    public void AFriendsTradeLineCarriesMore()
    {
        var s = Made();
        s.Abroad.TownOf("aleppo")!.Strength = ForeignMarkets.Steady; // a rival city that neither gains nor loses ships
        s.Diplomacy.Influence["venice"] = 50;
        Assert.Equal(1, s.Abroad.LineFactor(s, "venice"), 6);
        s.Diplomacy.Influence["venice"] = 90;
        Assert.True(s.Abroad.LineFactor(s, "venice") > 1.2);
        Assert.Equal(1, s.Abroad.LineFactor(s, "istanbul"));
        Assert.Equal(1, new ForeignMarkets().LineFactor(s, "venice"));
    }

    [Fact]
    public void AGiftPleasesOneCountryAndItsEnemyNotesIt()
    {
        var s = Made();
        var (france, england) = (ForeignMarkets.Standing(s, "marseille"), ForeignMarkets.Standing(s, "london"));
        var worth = ForeignMarkets.GiftWorth(s, "marseille");
        Do(s, "marseille", "gift");
        Assert.Equal((france + worth, england - ForeignMarkets.EnemyCost), (ForeignMarkets.Standing(s, "marseille"), ForeignMarkets.Standing(s, "london")));
        Refused(s, "marseille", "gift");
        s.Diplomacy.Influence["venice"] = 90;
        Assert.True(ForeignMarkets.GiftWorth(s, "venice") < worth);
    }

    [Fact]
    public void AWhisperHarmsTheRivalOrComesOut()
    {
        var (worked, failed) = (0, 0);
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var s = Made(seed: seed);
            var p = s.Abroad.Of("amsterdam")!;
            var (rival, own) = (p.Rivals["France"], ForeignMarkets.Standing(s, "marseille"));
            Do(s, "amsterdam", "whisper:France");
            if (p.Rivals["France"] < rival) worked++;
            else { failed++; Assert.Equal(own - 10, ForeignMarkets.Standing(s, "marseille")); }
            Refused(s, "amsterdam", "whisper:France");
        }
        Assert.True(worked > failed && failed > 0, $"{worked}/{failed}");
    }

    [Fact]
    public void EveryQuarrelPleasesSomebodyAndOffendsSomebody()
    {
        foreach (var kind in new[] { "berth", "refuge", "cargo", "duty", "hunger", "prize", "map", "masters" })
            foreach (var answer in new[] { "a", "b", "none" })
            {
                var s = Made();
                s.Abroad.Quarrel = new() { Id = kind, A = "venice", B = "marseille", Deadline = 8, Title = "T", Text = "X" };
                Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("abroad-dispute") && p.Options.Length == 3);
                var (a, b) = (ForeignMarkets.Standing(s, "venice"), ForeignMarkets.Standing(s, "marseille"));
                Do(s, "", $"answer:{answer}");
                Assert.True((a, b) != (ForeignMarkets.Standing(s, "venice"), ForeignMarkets.Standing(s, "marseille")), $"{kind} {answer}");
                Assert.Null(s.Abroad.Quarrel);
                Refused(s, "", $"answer:{answer}");
            }
    }

    [Fact]
    public void QuarrelsComeByThemselvesAndSilenceSettlesThem()
    {
        var s = Made();
        Run(s, 39);
        Assert.NotNull(s.Abroad.Quarrel);
        Run(s, ForeignMarkets.AnswerWeeks);
        Assert.Null(s.Abroad.Quarrel);
        Assert.True(s.Abroad.NextQuarrel > s.Week);
    }

    [Theory, MemberData(nameof(Cities))]
    public void EveryCityNeedsTheWorldAndTheWorldHasWhatItLacks(string city)
    {
        var s = Made(city);
        Assert.True(s.Abroad.Partners.Count >= 3);
        Assert.Contains("iron", s.Abroad.Partners.SelectMany(p => p.Lots.Select(l => l.Good)));
        Assert.Empty(CityWorks.MadeBy(s, "iron"));
        Assert.All(s.Works.Lacks, def => Assert.NotNull(s.Works.Blocker(s, def, "city")));
        Assert.All(s.Works.Lacks.Concat(s.Works.Rich), def => Assert.NotNull(CityWorks.Plan(def)));
        // Every raw material the recipes of this city ask for is made here or sold by somebody.
        var sold = ForeignMarkets.Countries.SelectMany(c => c.Goods.Select(g => g.Good)).Concat(s.Routes.SelectMany(r => r.ImportGoods)).ToHashSet();
        foreach (var def in CityWorks.Catalogue.Except(s.Works.Lacks))
            foreach (var good in s.Defs.Methods[s.Defs.Buildings[def].ProductionMethods[0]].Inputs.Keys)
                Assert.True(CityWorks.MadeBy(s, good).Except(s.Works.Lacks).Any() || sold.Contains(good), $"{city}: {good} for {def}");
    }

    [Fact]
    public void WithoutToolsFromAbroadTheFieldsWearOut()
    {
        var (with, without) = (Made(), Made());
        for (var i = 0; i < 104; i++)
        {
            with.Works.Bales["tools"] = 200;
            Run(with, 1); Run(without, 1);
        }
        Assert.True(without.Works.HelperBonus("wheat_farm") < .9);
        Assert.True(with.Works.HelperBonus("wheat_farm") > without.Works.HelperBonus("wheat_farm") + .15);
        Assert.Contains(without.Works.Shortages(without).Take(1), x => x.Good == "tools");
    }

    [Fact]
    public void BoughtGoodsAreSoldInTheCityOrShippedOn()
    {
        var s = Made();
        s.Works.Land("tools", 40); s.Works.Land("ivory", 10);
        Run(s, 1);
        Assert.True(s.Market["tools"].Sell > 0);
        Run(s, 60);
        Assert.False(s.Works.Bales.ContainsKey("ivory"));
        Assert.False(s.Works.Bales.ContainsKey("tools"));
    }

    [Fact]
    public void ACountryThatKnowsItIsTheOnlyOneAsksForMore()
    {
        var s = Made();
        var fair = s.Abroad.Price(s, "london", "iron");
        s.Abroad.Of("london")!.Bought = 10_000;
        Assert.True(s.Abroad.Price(s, "london", "iron") > fair * 1.1);
        s.Abroad.Of("venice")!.Bought = 10_000;
        Assert.Equal(fair, s.Abroad.Price(s, "london", "iron"), 6);
    }

    [Fact]
    public void AnExpeditionOpensACheapPortOrIsLost()
    {
        var (found, lost) = (0, 0);
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var s = Made(seed: seed);
            s.Treasury = 100_000;
            Refused(s, "golconda", "gift");
            Do(s, "golconda", "sail:small");
            Assert.Equal(100_000 - ForeignMarkets.Outfit("golconda", "small"), s.Treasury);
            Refused(s, "mocha", "sail:small");
            s.Abroad.Voyage!.Returns = 1;
            Run(s, 1);
            if (s.Abroad.Of("golconda") is { } port)
            {
                found++;
                Assert.True(s.Abroad.Price(s, "golconda", "iron") < s.Abroad.Price(s, "london", "iron") * .7);
                Assert.Equal(ForeignMarkets.Get("golconda").Goods.Select(g => g.Good).Order(), port.Riches.Keys.Order());
                Refused(s, "golconda", "sail:small");
            }
            else lost++;
            Assert.Null(s.Abroad.Voyage);
        }
        Assert.True(found > 2 && lost > 1, $"{found}/{lost}");
    }

    [Fact]
    public void BetterShipsAndAMapMakeTheVoyageSafer()
    {
        var s = Made();
        var plain = s.Abroad.DangerOf(s, "bengal", "small");
        Assert.True(s.Abroad.DangerOf(s, "bengal", "strong") < plain);
        foreach (var g in new[] { "sailcloth", "rope", "gunpowder" }) s.Works.Care[$"use:{g}"] = 1;
        var ready = s.Abroad.DangerOf(s, "bengal", "small");
        Assert.True(ready < plain);
        s.Abroad.Maps.Add("bengal");
        Assert.True(s.Abroad.DangerOf(s, "bengal", "small") < ready);
    }

    [Fact]
    public void TheCityHasRoomForAFewTradesAndPeopleAndNameMakeMore()
    {
        var s = Made();
        s.Treasury = 1_000_000;
        s.Works.Known.AddRange(CityWorks.Studies.Select(x => x.Id));
        var room = s.Works.TradeRoom(s);
        Assert.InRange(room, 2, 5);
        foreach (var def in new[] { "lumberyard", "quarry", "saltworks", "shepherd", "valonia_grove" }.Take(room))
        {
            CommandHandler.Execute(s, new("build", def, Choice: "city"));
            s.Works.Projects[^1].Done = true;
        }
        Assert.Contains("room for", s.Works.Blocker(s, "apiary", "city"));
        Assert.Null(s.Works.Blocker(s, "water_mill", "city"));
        s.Reputation = 95;
        Assert.True(s.Works.TradeRoom(s) > room);
        Assert.Null(s.Works.Blocker(s, "apiary", "city"));
        // A trade can be given up to make room; one from before the start cannot.
        CommandHandler.Execute(s, new("trade_close", "saltworks"));
        Assert.DoesNotContain(s.Buildings, b => b.DefId == "saltworks");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("trade_close", "bakery")));
        s.Reputation = 0;
        Assert.True(s.Works.Crowding(s) < 1);
    }

    [Fact]
    public void HandsComeSlowlyToACityWithABadName()
    {
        var (loved, hated) = (Made(), Made());
        hated.Reputation = 31;
        foreach (var s in new[] { loved, hated }) CommandHandler.Execute(s, new("build", "wheat_farm", Choice: "city"));
        Assert.True(hated.Works.Welcome(hated) < loved.Works.Welcome(loved));
        while (!loved.Works.Projects[0].Done) { Run(loved, 1); hated.Reputation = 31; Run(hated, 1); }
        Assert.True(hated.Population < loved.Population);
        Assert.True(hated.Works.Hands(hated) < loved.Works.Hands(loved));
        Assert.True(loved.Works.Hands(loved) < 1);
        Run(loved, 30);
        Assert.True(loved.Works.Hands(loved) > .99);
    }

    [Fact]
    public void TheCatalogueIsWholeAndEveryWorkIsInOneGroup()
    {
        var s = Made();
        Assert.Equal(CityWorks.Catalogue.Order(), CityWorks.Groups.SelectMany(g => g.Works).Order());
        Assert.All(CityWorks.Groups, g => Assert.InRange(g.Works.Length, 1, 12));
        Assert.All(CityWorks.Helpers, h => Assert.True(s.Defs.Goods.ContainsKey(h.Good) && CityWorks.Plan(h.DefId) is not null, h.ToString()));
        Assert.All(CityWorks.Uses, u => Assert.True(s.Defs.Goods.ContainsKey(u.Good)));
        Assert.All(ForeignMarkets.Countries.SelectMany(c => c.Goods), g => Assert.True(g.Good == ForeignMarkets.Seed || s.Defs.Goods.ContainsKey(g.Good), g.Good));
        foreach (var def in CityWorks.Catalogue) { s.Works.Forecast(s, def); Assert.True(double.IsFinite(s.Works.Earns(s, def))); }
    }

    [Fact]
    public void WithoutTheStartNothingOfThisExists()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"));
        Run(s, 30);
        Assert.False(s.Abroad.Enabled);
        Assert.Empty(s.Abroad.Partners);
        Assert.Empty(s.Works.Care);
        Refused(s, "venice", "gift");
    }

    [Fact]
    public void ASavedGameContinuesTheSameWay()
    {
        var s = Made();
        Do(s, "london", "order:iron", 2); Do(s, "mocha", "sail:strong");
        Run(s, 30);
        var copy = s.Copy();
        Run(s, 60); Run(copy, 60);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(s.Abroad), System.Text.Json.JsonSerializer.Serialize(copy.Abroad));
        Assert.Equal((s.Treasury, s.Population), (copy.Treasury, copy.Population));
    }
}
