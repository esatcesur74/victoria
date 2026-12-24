using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// Shares of mines, fields and workshops in other countries: a safe place in the queue, bought in a land the city does not rule.
public class HoldingsTests
{
    private static SimState Made(string city = "izmir_1600", int week = ForeignMarkets.HoldingWeek)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        (s.Week, s.Treasury) = (week, 2_000_000);
        foreach (var p in s.Abroad.Partners) { s.Diplomacy.Influence[p.Id] = 80; p.NextSale = week + 1; }
        return s;
    }

    private static void Do(SimState s, string land, string choice) => CommandHandler.Execute(s, new("abroad", land, Choice: choice));
    private static void Step(SimState s, int weeks) { for (var i = 0; i < weeks; i++) { s.Abroad.Step(s); s.Week++; } }
    private static Holding Bought(SimState s, string land = "venice", string good = "iron") { Do(s, land, $"hold:{good}"); return s.Abroad.HoldingIn(land)!; }

    [Fact]
    public void OnlyAKnownAndLikedCityMayBuy()
    {
        Assert.Contains("know", Made(week: 100).Abroad.Blocker(Made(week: 100), "venice", "hold:iron"));
        var s = Made();
        s.Diplomacy.Influence["venice"] = 50;
        Assert.Contains("friends", s.Abroad.Blocker(s, "venice", "hold:iron"));
        s.Diplomacy.Influence["venice"] = 80;
        Assert.NotNull(s.Abroad.Blocker(s, "venice", "hold:wheat"));
        var before = s.Treasury;
        var cost = s.Abroad.HoldingCost(s, "venice", "iron");
        Bought(s);
        Assert.Equal(before - cost, s.Treasury);
        Assert.NotNull(s.Abroad.Blocker(s, "venice", "hold:glass"));
        var land = s.Abroad.Partners.First(p => p.Id != "venice").Id;
        Bought(s, land, ForeignMarkets.Get(land).Goods[0].Good);
        Assert.True(s.Abroad.HoldingCost(s, "venice", "iron") > cost);
    }

    [Fact]
    public void ItsGoodsNeedNoOrderAndNoPlaceInTheQueue()
    {
        var s = Made();
        var h = Bought(s);
        s.Diplomacy.Influence["venice"] = 40;
        var ready = h.Ready;
        Assert.True(ready > 0);
        Step(s, 1);
        Assert.Contains(s.Abroad.AtSea, f => f.From == "venice" && f.Good == "iron" && f.Quantity > ready * .8);
        Assert.True(h.Ready > 0);
        Do(s, "venice", "vend:share");
        var (money, sale) = (s.Treasury, s.Abroad.Of("venice")!.NextSale);
        s.Abroad.AtSea.Clear();
        Step(s, sale - s.Week);
        Assert.True(s.Treasury > money);
        Assert.DoesNotContain(s.Abroad.AtSea, f => f.From == "venice" && f.Good == "iron");
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("london_1600"), InlineData("seville_1600")]
    public void AShareIsNoGoldMine(string city)
    {
        var s = Made(city);
        var offers = 0;
        foreach (var p in s.Abroad.Partners)
            foreach (var lot in p.Lots.Where(l => s.Abroad.Blocker(s, p.Id, $"hold:{l.Good}") is null))
            {
                offers++;
                var worth = s.Abroad.WorthOf(s, p.Id, lot.Good);
                Assert.InRange(s.Abroad.HoldingCost(s, p.Id, lot.Good) / worth, 9.5, 13);
                Assert.InRange(s.Abroad.ShareOf(s, p.Id, lot.Good), .001, ForeignMarkets.LargestShare);
            }
        Assert.True(offers > 5, $"{offers}");
    }

    [Fact]
    public void ARulerWhoStopsLikingTheCityTakesItAndSaysSoFirst()
    {
        var s = Made();
        var h = Bought(s);
        s.Diplomacy.Influence["venice"] = 25;
        Step(s, 1);
        Assert.True(h.TakenAt > s.Week);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("holding-threat") && p.Options.Length == 3);
        Do(s, "venice", "calm:share");
        Assert.Equal(25 + ForeignMarkets.CalmingStanding, ForeignMarkets.Standing(s, "venice"));
        Step(s, 1);
        Assert.Equal(0, h.TakenAt);
        s.Diplomacy.Influence["venice"] = 25;
        Step(s, 1);
        Do(s, "venice", "brave:share");
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("holding-threat"));
        for (var i = 0; i <= ForeignMarkets.TakeWeeks; i++) { s.Diplomacy.Influence["venice"] = 25; Step(s, 1); }
        Assert.Null(s.Abroad.HoldingIn("venice"));
    }

    [Fact]
    public void SellingBringsBackLessThanItCost()
    {
        var s = Made();
        var h = Bought(s);
        var before = s.Treasury;
        Do(s, "venice", "quit:share");
        Assert.Equal(ForeignMarkets.SellsFor(h), s.Treasury - before);
        Assert.True(ForeignMarkets.SellsFor(h) < h.Paid * .61);
        Assert.Empty(s.Abroad.Holdings);
    }

    [Fact]
    public void EveryLetterDividesTheEstatesAndCanBeAnsweredWithoutCoins()
    {
        foreach (var story in ForeignMarkets.Stories)
        {
            Assert.Equal(0, story.Answers[^1].Pay is < 0 ? 1 : 0);
            foreach (var answer in story.Answers)
            {
                Assert.True(answer.Felt.Any(f => f.Points > 0) || answer.Felt.Any(f => f.Points < 0), $"{story.Id} {answer.Id}");
                var s = Made();
                var h = Bought(s);
                s.Abroad.Tale = new() { Id = story.Id, Land = "venice", Deadline = s.Week + 8 };
                var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("holding:"));
                Assert.DoesNotContain("{", card.Title + card.Text + string.Concat(card.Options.Select(o => o.Label)));
                CommandHandler.Execute(s, card.Options[Array.IndexOf(story.Answers, answer)].Commands[0]);
                Assert.Null(s.Abroad.Tale);
                Assert.Equal(answer.Gone, s.Abroad.HoldingIn("venice") is null);
                Assert.Contains(s.Echo.Marks, m => m.Key.Contains($"tale:{story.Id}"));
            }
        }
    }

    [Fact]
    public void LettersComeByThemselvesAndDoNotRepeatSoon()
    {
        var s = Made();
        Bought(s);
        var seen = new List<string>();
        for (var i = 0; i < 520; i++)
        {
            s.Diplomacy.Influence["venice"] = 80;
            var before = s.Abroad.Tale;
            Step(s, 1);
            if (s.Abroad.Tale is { } t && t != before) seen.Add(t.Id);
            if (s.Abroad.Holdings.Count == 0) Bought(s);
        }
        Assert.InRange(seen.Count, 8, 20);
        Assert.Equal(8, seen.Take(8).Distinct().Count());
    }

    [Fact]
    public void ASavedShareComesBackWhole()
    {
        var s = Made();
        Bought(s);
        s.Abroad.Tale = new() { Id = "law", Land = "venice", Deadline = s.Week + 8 };
        var again = JsonSerializer.Deserialize<ForeignMarkets>(JsonSerializer.Serialize(s.Abroad))!;
        Assert.Equal(JsonSerializer.Serialize(s.Abroad), JsonSerializer.Serialize(again));
        Assert.Single(again.Holdings);
    }
}
