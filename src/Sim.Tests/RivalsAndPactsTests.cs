using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// Treaties that bind both sides, the cities that want the same trade, and the frozen timber coast.
public class RivalsAndPactsTests
{
    private static SimState Made(string city = "izmir_1600", ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 60_000;
        return s;
    }

    private static void Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
    }

    private static void Pact(SimState s, string id, string kind)
    {
        s.Diplomacy.Influence[id] = Math.Max(80, ForeignMarkets.Standing(s, id));
        CommandHandler.Execute(s, new("abroad", id, Choice: $"pact:{kind}"));
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryCityHasRivalsWhoBidAbroad(string city)
    {
        var s = Made(city);
        Assert.Equal(3, s.Abroad.Towns.Count);
        foreach (var t in s.Abroad.Towns)
        {
            var def = s.Abroad.DefOf(t.Id);
            Assert.True(s.Defs.Goods.ContainsKey(def.Good));
            Assert.All(def.Buys, id => Assert.True(s.Abroad.Of(id)?.Rivals.ContainsKey(def.Name), $"{def.Name} in {id}"));
        }
        Run(s, 60);
        Assert.All(s.Abroad.Towns, t => Assert.InRange(t.Strength, 0, 100));
    }

    [Fact]
    public void ATreatyIsRefusedWithoutStandingAndCoinsHelp()
    {
        var s = Made();
        s.Diplomacy.Influence["marseille"] = 37;
        Assert.Contains("refuse", s.Abroad.Blocker(s, "marseille", "pact:supply"));
        Assert.Null(s.Abroad.Blocker(s, "marseille", "pact:supply:sweet"));
        var before = s.Treasury;
        CommandHandler.Execute(s, new("abroad", "marseille", Choice: "pact:supply:sweet"));
        Assert.Equal(before - ForeignMarkets.PactCost(true), s.Treasury);
        Assert.Equal("supply", s.Abroad.PactWith("marseille")!.Kind);
    }

    [Fact]
    public void AFixedShareIsKeptForTheLastInTheQueue()
    {
        var s = Made();
        var lot = s.Abroad.Of("venice")!.Lots.First(l => l.Good == "iron");
        s.Diplomacy.Influence["venice"] = 80;
        var dear = s.Abroad.Price(s, "venice", "iron");
        Pact(s, "venice", "supply");
        s.Diplomacy.Influence["venice"] = 80;
        Assert.Equal(dear * (1 - ForeignMarkets.SupplyDiscount), s.Abroad.Price(s, "venice", "iron"), 6);
        s.Diplomacy.Influence["venice"] = 12;
        (lot.Stock, lot.Order) = (100, 4);
        foreach (var r in lot.Wants.Keys.ToArray()) lot.Wants[r] = 100;
        var queue = s.Abroad.Queue(s, "venice", "iron");
        Assert.Equal(30, queue.Single(q => q.Own).Gets, 6);
        Assert.Equal(100, queue.Sum(q => q.Gets), 6);
        lot.Order = 1;
        Assert.Equal(25, s.Abroad.Queue(s, "venice", "iron").Single(q => q.Own).Gets, 6);
    }

    [Fact]
    public void NotBuyingTwiceBreaksTheShareAndEverybodyRemembers()
    {
        var s = Made();
        Pact(s, "venice", "supply");
        var france = ForeignMarkets.Standing(s, "marseille");
        Run(s, 40);
        Assert.Null(s.Abroad.PactWith("venice"));
        Assert.Single(s.Abroad.Broken);
        Assert.True(ForeignMarkets.Standing(s, "marseille") < france);
        Assert.Contains(s.Abroad.Weighs(s, "marseille", "supply", false), w => w.Points == ForeignMarkets.WordPoints);
        Assert.Contains("will not talk", s.Abroad.Blocker(s, "venice", "pact:supply"));
    }

    [Fact]
    public void AnEmbargoBreaksOpenHarbours()
    {
        var s = Made();
        Pact(s, "venice", "open");
        Assert.True(s.Abroad.LineFactor(s, "venice") > .7 + .006 * 80);
        CommandHandler.Execute(s, new("embargo", "venice", Choice: "impose"));
        Run(s, 1);
        Assert.Null(s.Abroad.PactWith("venice"));
    }

    [Fact]
    public void ASwornFriendCallsAndRefusingBreaksTheTreaty()
    {
        var s = Made();
        Pact(s, "london", "brothers");
        s.Abroad.Call = new() { From = "london", Foe = "Holland", Deadline = s.Week + 8 };
        var prompt = Prompts.All(s).Single(p => p.Key.StartsWith("abroad-call"));
        var rep = s.Reputation;
        Prompts.Take(s, prompt.Options[2]);
        Assert.Null(s.Abroad.PactWith("london"));
        Assert.Equal(rep - ForeignMarkets.BreakReputation, s.Reputation);
    }

    [Fact]
    public void WrongingASwornFriendInAQuarrelIsWrittenOnTheAnswer()
    {
        var s = Made();
        Pact(s, "london", "brothers");
        s.Abroad.Quarrel = new() { Id = "refuge", A = "london", B = "amsterdam", Deadline = s.Week + 8 };
        var answers = s.Abroad.Answers(s);
        Assert.Contains("breaks your friendship", answers.Single(a => a.Id == "b").Label);
        Assert.DoesNotContain("breaks your friendship", answers.Single(a => a.Id == "a").Label);
        CommandHandler.Execute(s, new("abroad", Choice: "answer:b"));
        Assert.Null(s.Abroad.PactWith("london"));
    }

    [Fact]
    public void AFriendSendsGrainOnceAYear()
    {
        var s = Made();
        Pact(s, "venice", "brothers");
        for (var i = 0; i < 30; i++)
        {
            foreach (var w in s.Warehouses) { w.Stock.Clear(); w.ProducerLots.Clear(); }
            s.Diplomacy.Influence["venice"] = 80;
            Run(s, 1);
            if (s.Abroad.AtSea.Any(f => f.From == "venice" && f.Good == "wheat")) break;
        }
        Assert.Single(s.Abroad.AtSea, f => f.From == "venice" && f.Good == "wheat");
        Assert.True(s.Abroad.PactWith("venice")!.HelpAfter > s.Week + 40);
    }

    [Fact]
    public void AStrongRivalDrawsShipsAndAFallenOneBringsThemForGood()
    {
        var s = Made();
        var t = s.Abroad.TownOf("aleppo")!;
        t.Strength = 80;
        var weak = s.Abroad.LineFactor(s, "venice");
        t.Strength = 18;
        Assert.True(s.Abroad.LineFactor(s, "venice") > weak);
        var others = s.Abroad.TownOf("sidon")!.Strength;
        CommandHandler.Execute(s, new("rival", "aleppo", Choice: "ruin"));
        Assert.True(t.Fallen);
        Assert.Equal(others + 8, s.Abroad.TownOf("sidon")!.Strength, 6);
        Assert.DoesNotContain("Aleppo", s.Abroad.Of("venice")!.Rivals.Keys);
        Run(s, 30);
        Assert.DoesNotContain("Aleppo", s.Abroad.Of("venice")!.Lots.SelectMany(l => l.Wants.Keys));
        Assert.NotNull(s.Abroad.TownBlocker(s, "aleppo", "press"));
        s.Treasury = 100_000;
        s.Abroad.TownOf("sidon")!.Strength = 10;
        CommandHandler.Execute(s, new("rival", "sidon", Choice: "ruin"));
        s.Abroad.TownOf("scala_nova")!.Strength = 10;
        s.Treasury = 100_000;
        Assert.Contains("the last one", s.Abroad.TownBlocker(s, "scala_nova", "ruin"));
    }

    [Fact]
    public void PressingAndTrucesExcludeEachOther()
    {
        var s = Made();
        var t = s.Abroad.TownOf("sidon")!;
        var before = t.Strength;
        var harm = ForeignMarkets.PressHarm(t);
        CommandHandler.Execute(s, new("rival", "sidon", Choice: "press"));
        Assert.Equal(before - harm, t.Strength, 6);
        CommandHandler.Execute(s, new("rival", "sidon", Choice: "truce"));
        Assert.Contains("agreed", s.Abroad.TownBlocker(s, "sidon", "lure"));
        CommandHandler.Execute(s, new("rival", "sidon", Choice: "break"));
        Assert.Contains("remember", s.Abroad.TownBlocker(s, "sidon", "truce"));
    }

    [Theory]
    [InlineData("masters"), InlineData("court"), InlineData("fire"), InlineData("flood")]
    public void EveryAnswerToARivalMovesTheEstates(string kind)
    {
        foreach (var id in new[] { "a", "b", "none" })
        {
            var s = Made();
            s.Abroad.Dare = new() { Id = kind, Town = "aleppo", Country = "venice", Deadline = s.Week + 6 };
            var prompt = Prompts.All(s).Single(p => p.Key.StartsWith("rival-town"));
            var option = prompt.Options.Single(o => o.Commands[0].Choice == $"answer:{id}");
            Assert.NotEmpty(Echo.Preview(s, option.Commands)!);
            Prompts.Take(s, option);
            Assert.Null(s.Abroad.Dare);
        }
    }

    [Theory]
    [InlineData("press"), InlineData("lure"), InlineData("truce")]
    public void EveryMoveAgainstARivalMovesTheEstates(string move)
    {
        var s = Made();
        Assert.NotEmpty(Echo.Preview(s, [new PlayerCommand("rival", "aleppo", Choice: move)])!);
    }

    [Fact]
    public void TreatiesWeighOnTheEstates()
    {
        var s = Made();
        s.Diplomacy.Influence["london"] = 90;
        foreach (var kind in ForeignMarkets.PactKinds) Assert.NotEmpty(Echo.Preview(s, [new PlayerCommand("abroad", "london", Choice: $"pact:{kind.Id}")])!);
    }

    [Theory]
    [InlineData(47, 47), InlineData(2, 12), InlineData(20, 20), InlineData(51, 64)]
    public void TheBalticSellsNothingInWinter(int asked, int sold)
    {
        var expected = asked is >= 48 or < 12 ? sold : asked;
        Assert.Equal(expected, ForeignMarkets.Thaw(ForeignMarkets.Get(ForeignMarkets.Baltic), asked));
    }

    [Fact]
    public void OnlyTheSeaCitiesReachTheBalticAndOldSavesGainIt()
    {
        Assert.NotNull(Made().Abroad.Of(ForeignMarkets.Baltic));
        Assert.Null(Made("isfahan_1600").Abroad.Of(ForeignMarkets.Baltic));
        var s = Made();
        // A game from before this version.
        s.Abroad.Partners.RemoveAll(p => p.Id == ForeignMarkets.Baltic);
        foreach (var p in s.Abroad.Partners) foreach (var t in s.Abroad.Towns) p.Rivals.Remove(s.Abroad.DefOf(t.Id).Name);
        (s.Abroad.Wide, s.Abroad.Home) = (false, "");
        s.Abroad.Towns.Clear();
        Run(s, 1);
        Assert.NotNull(s.Abroad.Of(ForeignMarkets.Baltic));
        Assert.Equal(3, s.Abroad.Towns.Count);
    }

    [Fact]
    public void ASaveKeepsTreatiesAndRivals()
    {
        var s = Made();
        Pact(s, "venice", "supply");
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal("supply", copy.Abroad.PactWith("venice")!.Kind);
        Assert.Equal(s.Abroad.Towns.Select(t => t.Strength), copy.Abroad.Towns.Select(t => t.Strength));
    }
}
