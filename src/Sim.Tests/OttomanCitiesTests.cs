using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// Bursa, Salonica, Cairo and Istanbul in the construction game: the estates of Izmir, but their own soil, neighbours,
// sovereign and affairs of state.
public class OttomanCitiesTests
{
    public static readonly TheoryData<string> Four = ["bursa_1600", "selanik_1600", "kahire_1600", "istanbul_1600"];

    private static SimState Started(string city, ulong seed = 1)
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

    [Theory, MemberData(nameof(Four))]
    public void TheCityStartsLikeIzmirButSpeaksOfItself(string city)
    {
        var s = Started(city);
        Assert.Equal(CityWorks.OpeningTreasury, s.Treasury);
        Assert.All(CityWorks.Styles[city].Parts, p => Assert.Contains(p.Value, s.Estates.Keys));
        var texts = CityWorks.Tasks.SelectMany(t => new[] { t.Title, t.How, t.Why }).Concat(CityWorks.Chapters.SelectMany(c => new[] { c.Title, c.Why, c.Reward }))
            .Concat(CityWorks.CityPaths.SelectMany(p => new[] { p.Title, p.Text })).Select(s.Works.Say).ToArray();
        Assert.All(texts, t => Assert.DoesNotContain("Izmir", t));
        Assert.All(texts, t => Assert.DoesNotMatch(@"[Tt]he the|(^|\. )\p{Ll}", t));
        Assert.Equal(city == "istanbul_1600" ? "The vakıf, the ulema and the palace" : "The vakıf, the ulema and the Porte", s.Works.Say("The vakıf, the ulema and the Porte"));
    }

    // Whatever the land does not bear and a building needs has to be on sale somewhere.
    [Theory, MemberData(nameof(Four))]
    public void EveryMaterialTheBuildersNeedCanBeHad(string city)
    {
        var s = Started(city);
        foreach (var (good, maker) in new[] { ("timber", "lumberyard"), ("stone", "quarry"), ("salt", "saltworks") })
            Assert.True(!s.Works.Lacks.Contains(maker) || s.Abroad.SellersOf(good).Any(), $"{city}: {good}");
        Assert.NotEmpty(s.Abroad.SellersOf("iron"));
        Assert.True(s.Abroad.Partners.Count >= 6);
    }

    [Fact]
    public void EgyptBuysItsWood()
    {
        var s = Started("kahire_1600");
        Assert.All(CityWorks.Funders, f => Assert.Contains("from abroad", s.Works.Blocker(s, "lumberyard", f)));
        Assert.Contains("taurus", s.Abroad.SellersOf("timber"));
        Assert.Null(Started("izmir_1600").Abroad.Of("taurus"));
    }

    // The khans ride against Persia: whoever is sworn to one cannot be sworn to the other.
    [Fact]
    public void SilkAndGrainPullBursaApart()
    {
        var s = Started("bursa_1600");
        Assert.NotNull(s.Abroad.Of("persia"));
        Assert.Equal("persia", ForeignMarkets.Get("crimea").Enemy);
        s.Diplomacy.Influence["crimea"] = s.Diplomacy.Influence["persia"] = 60;
        s.Treasury = 20_000;
        CommandHandler.Execute(s, new("abroad", "crimea", Choice: "gift"));
        Assert.True(s.Diplomacy.InfluenceWith("persia") < 60);
        Assert.Equal("Bursa has no sea.", s.Works.Blocker(s, "fishing_boat", "city"));
    }

    // Salonica owes the capital grain, as Izmir does; the other two are called on for money.
    [Fact]
    public void EachPaysTheCapitalInItsOwnWay()
    {
        Assert.Equal(0, Started("selanik_1600").Works.SovereignCall(Started("selanik_1600")));
        foreach (var city in new[] { "bursa_1600", "kahire_1600" }) { var s = Started(city); Assert.True(s.Works.SovereignCall(s) >= CityWorks.CallBase); }
        Assert.True(Started("kahire_1600").Works.SovereignCall(Started("kahire_1600")) > 3 * Started("bursa_1600").Works.SovereignCall(Started("bursa_1600")));
    }

    [Theory]
    [InlineData("bursa_1600", "kalenderoglu", 1607), InlineData("selanik_1600", "covo", 1636), InlineData("kahire_1600", "tulba", 1607), InlineData("istanbul_1600", "atmeydani", 1603), InlineData("london_1600", "essex", 1601), InlineData("lisbon_1600", "sebastiao", 1601), InlineData("seville_1600", "resello", 1603), InlineData("paris_1600", "rentes", 1605), InlineData("agra_1600", "khusrau", 1606), InlineData("beijing_1600", "komur", 1603), InlineData("osaka_1600", "iplik", 1604), InlineData("malacca_1600", "altin", 1601)]
    public void ItsOwnAffairOfStateComesAndEnds(string city, string chain, int year)
    {
        var s = Started(city);
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 5_000;
        s.Chains.Step(s);
        var first = EventChains.Find(city, chain).Stages[0];
        Assert.Equal(first.Id, s.Chains.Chains[chain].Stage);
        foreach (var stage in EventChains.Find(city, chain).Stages)
        {
            Assert.All(stage.Options, o => Assert.All(o.Moods ?? [], m => Assert.Contains(m.Estate, s.Estates.Keys)));
            Assert.Contains(stage.Options, o => o.Id == stage.Default);
        }
        CommandHandler.Execute(s, new("event_chain", chain, Choice: first.Options[0].Id));
        s.Week += 60; s.Chains.Step(s);
        Assert.Equal(EventChains.Find(city, chain).Stages[1].Id, s.Chains.Chains[chain].Stage);
        s.Week += 20; s.Chains.Step(s);
        s.Week += 60; s.Chains.Step(s);
        Assert.True(s.Chains.Chains[chain].Done);
    }

    // Four hundred akçe would be nothing to a treasury that builds: there the amounts are ten times as high.
    [Fact]
    public void AnAffairOfStateCostsAsMuchAsABuilding()
    {
        var street = EventChains.Find("bursa_1600", "kalenderoglu").Stages[0].Options.First(o => o.Id == "street");
        var s = Started("bursa_1600");
        s.Week = 7 * 52;
        s.Chains.Step(s);
        s.Treasury = 3_999;
        Assert.NotNull(s.Chains.AnswerBlocker(s, "kalenderoglu", "street"));
        s.Treasury = 10_000;
        CommandHandler.Execute(s, new("event_chain", "kalenderoglu", Choice: "street"));
        Assert.Equal(6_000, s.Treasury);
        var plain = SimState.Create(s.Defs, 1);
        Assert.Equal(400, EventChains.Price(plain, "gate", street));
    }

    // The sultan lives here: four times a year the bread of the street is weighed against the governor's name.
    [Fact]
    public void TheSultanLooksIntoTheOvens()
    {
        SimState Hungry(string city)
        {
            var s = Started(city);
            Run(s, 3 * CityWorks.OvenWeeks - 1);
            (s.Market["bread"].Buy, s.Market["bread"].Fulfillment) = (100, .3);
            s.Reputation = 60;
            s.Works.StepOvens(s);
            return s;
        }
        var capital = Hungry("istanbul_1600");
        Assert.Equal(60 - CityWorks.OvenHarm, capital.Reputation);
        Assert.Contains(capital.Chains.Effects, e => e is { Estate: "yeniceri", Amount: < 0 });
        Assert.Equal(60, Hungry("kahire_1600").Reputation);
    }

    // A baker who must pay the lowest wage may ask a little more, or the ceiling would close the ovens.
    [Fact]
    public void ALowestWageLiftsTheBreadCeiling()
    {
        double Cap(bool floor)
        {
            var s = Started("selanik_1600");
            s.Works.BreadCeiling = true;
            if (floor) s.Works.InForce["wages"] = "floor";
            Run(s, 1);
            return s.Policies.PriceCaps["bread"];
        }
        Assert.Equal(Cap(false) * CityWorks.FloorBread, Cap(true), 6);
    }

    [Theory, MemberData(nameof(Four))]
    public void AnIdleGovernorIsSentHome(string city)
    {
        var s = Started(city);
        Run(s, 52 * 16);
        Assert.True(s.GameOver, $"{city}: reputation {s.Reputation}");
    }

    [Theory, MemberData(nameof(Four))]
    public void ASavedGameGoesOnTheSame(string city)
    {
        var s = Started(city);
        Run(s, 60);
        var copy = s.Copy();
        Run(s, 30); Run(copy, 30);
        Assert.Equal(s.Treasury, copy.Treasury);
        Assert.Equal(s.Population, copy.Population);
        Assert.Equal(s.Abroad.Partners.Select(p => p.Id), copy.Abroad.Partners.Select(p => p.Id));
    }
}
