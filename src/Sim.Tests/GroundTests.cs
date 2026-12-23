using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// What each city must keep up, and the penalties that used to fall on a governor twice or without a warning.
public class GroundTests
{
    private static Definitions Defs(string city) => Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city);

    private static SimState Started(string city)
    {
        var s = SimState.Create(Defs(city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    /// Stands in the autumn of the second year, with the first bill on the table.
    private static SimState Asked(string city)
    {
        var s = Started(city);
        s.Week = s.Works.Began + 52;
        while (s.WeekOfYear != Ground.AskWeek) s.Week++;
        s.Treasury = 100_000;
        s.Ground.Step(s);
        Assert.True(s.Ground.Pending(s));
        return s;
    }

    [Theory]
    [InlineData("izmir_1600", "trade"), InlineData("venice_1600", "trade"), InlineData("amsterdam_1600", "harvest"), InlineData("isfahan_1600", "harvest"), InlineData("surat_1600", "harvest")]
    public void EveryCityHasItsOwnGroundAndNeglectIsFeltThere(string city, string target)
    {
        var s = Asked(city);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("ground:") && p.Options.Length == 4);
        Assert.Equal(1, s.Ground.Factor(s, target));
        CommandHandler.Execute(s, new("ground", Choice: "none"));
        Assert.False(s.Ground.Pending(s));
        Assert.Equal(1 - Ground.NoneLoss, s.Ground.State, 6);
        Assert.InRange(s.Ground.Factor(s, target), .5, .99);
        Assert.Equal(1, s.Ground.Factor(s, target == "trade" ? "harvest" : "trade"));
    }

    [Fact]
    public void MissingTimberAndStoneAreBoughtInHaste()
    {
        long Paid(double yard)
        {
            var s = Asked("isfahan_1600");
            (s.Works.Yard["timber"], s.Works.Yard["stone"]) = (yard, yard);
            var before = s.Treasury;
            CommandHandler.Execute(s, new("ground", Choice: "whole"));
            Assert.Equal(Math.Max(0, yard - Ground.Timber), s.Works.YardOf("timber"), 6);
            return before - s.Treasury;
        }
        Assert.Equal(Ground.Least, Paid(100));
        Assert.True(Paid(0) > Ground.Least);
    }

    [Fact]
    public void SilenceMendsNothingAndTheStateSurvivesASave()
    {
        var s = Asked("surat_1600");
        for (var i = 0; i < Ground.AnswerWeeks + 1; i++) { s.Ground.Step(s); s.Week++; }
        Assert.Equal(1 - Ground.NoneLoss, s.Ground.State, 6);
        Assert.Equal(s.Ground.State, s.Copy().Ground.State);
        Assert.False(s.Ground.Pending(s));
    }

    [Fact]
    public void AChokedHarbourMakesForeignGoodsDearer()
    {
        var s = Started("venice_1600");
        var seller = s.Abroad.Partners.First(p => p.Lots.Count > 0);
        var good = seller.Lots[0].Good;
        var before = s.Abroad.Price(s, seller.Id, good);
        s.Ground.State = .2;
        Assert.True(s.Abroad.Price(s, seller.Id, good) > before);
    }

    [Fact]
    public void OneInspectionOpensOneFile()
    {
        var s = Started("izmir_1600");
        s.Reputation = 80;
        for (var i = 1; i <= 2; i++) s.Bribes.Deals.Add(new() { Id = i, Estate = "tuccarlar", Choice = "accept", Amount = 1_000, State = "hidden" });
        s.Bribes.Expose(s);
        Assert.False(s.GameOver);
        Assert.Equal(1, s.Bribes.Strikes);
        Assert.All(s.Bribes.Deals, d => Assert.Equal("exposed", d.State));
        s.Bribes.Deals.Add(new() { Id = 3, Estate = "tuccarlar", Choice = "accept", Amount = 1_000, State = "hidden" });
        s.Bribes.Expose(s);
        Assert.True(s.GameOver);
    }

    [Fact]
    public void AnEmptyChestIsPunishedOnceAndInProportion()
    {
        double Lost(double share, bool already)
        {
            var s = Started("venice_1600");
            s.Reputation = 60;
            s.Treasury = (long)(s.Works.SovereignCall(s) * share);
            if (already) s.Flags.Add("remittance_unpaid");
            var owed = s.DeferredRemittance;
            s.Works.StepSovereign(s);
            Assert.Equal(0, s.Treasury);
            Assert.True(s.DeferredRemittance > owed);
            return 60 - s.Reputation;
        }
        Assert.Equal(CityWorks.CallReputation, Lost(0, false), 3);
        Assert.Equal(CityWorks.CallReputation / 2, Lost(.5, false), 1);
        Assert.Equal(0, Lost(0, true), 6);
    }

    [Theory]
    [InlineData("izmir_1600", "sunni"), InlineData("istanbul_1600", "sunni"), InlineData("venice_1600", "katolik"), InlineData("amsterdam_1600", "reformist"), InlineData("isfahan_1600", "sii"), InlineData("surat_1600", "sunni")]
    public void AGovernorCanTakeOfficeInEveryCity(string city, string faith)
    {
        var s = SimState.Create(Defs(city), 1);
        Assert.Null(s.Governor.Blocker(s, "faith", faith));
        Assert.True(Religion.Share(s, faith) > .3, $"{Religion.Share(s, faith):0.00} of {city} share the faith of its governor");
    }

    [Fact]
    public void ASecondBillAsksForMoreThanTheFirst()
    {
        var s = Started("izmir_1600");
        for (var i = 0; i < 2; i++)
        {
            s.Works.Claims.Add(new() { Funder = "vakif", Opens = s.Week, Deadline = s.Week + 8 });
            var card = Prompts.All(s).Single(p => p.Key.StartsWith("works-claim:"));
            Assert.Equal(i == 0 ? "The vakıf asks for a promise" : "The vakıf wants cheaper bread", card.Title);
            CommandHandler.Execute(s, new("works_claim", "vakif", Choice: "concede"));
        }
        Assert.Equal(s.Defs.Goods["bread"].BasePrice * CityWorks.SecondCeilingFactor, s.Policies.PriceCaps["bread"]);
    }

    [Fact]
    public void NobodyIsAccusedOfSpyingForTheirOwnCity()
    {
        Assert.DoesNotContain("venice", CounterIntel.Suspects(Started("venice_1600")));
        Assert.Contains("venice", CounterIntel.Suspects(Started("izmir_1600")));
    }

    private static SimState Harbour()
    {
        var s = Asked("amsterdam_1600");
        while (s.WeekOfYear != Convoys.AskWeek) s.Week++;
        s.Convoys.Step(s);
        Assert.True(s.Convoys.Pending(s));
        return s;
    }

    [Fact]
    public void ThePassingShipsPayEveryQuarterAndFriendsBringMore()
    {
        var s = Harbour();
        CommandHandler.Execute(s, new("convoy", Choice: "high"));
        var full = Convoys.Yearly(s, "high");
        var before = s.Treasury;
        for (var i = 0; i < 52; i++) { s.Convoys.Step(s); s.Week++; }
        Assert.InRange(s.Treasury - before, full * .99, full * 1.01);
        foreach (var p in s.Abroad.Partners.Take(4)) p.Closed = true;
        Assert.True(Convoys.Yearly(s, "high") < full);
    }

    [Fact]
    public void AnOpenHarbourEarnsFriendsAndCheaperGoodsButNoMoney()
    {
        var s = Harbour();
        var seller = s.Abroad.Partners.First(p => p.Lots.Count > 0);
        var (price, standing) = (s.Abroad.Price(s, seller.Id, seller.Lots[0].Good), ForeignMarkets.Standing(s, seller.Id));
        CommandHandler.Execute(s, new("convoy", Choice: "open"));
        Assert.Equal(0, Convoys.Yearly(s, "open"));
        Assert.True(ForeignMarkets.Standing(s, seller.Id) > standing);
        Assert.True(s.Abroad.Price(s, seller.Id, seller.Lots[0].Good) < price);
        Assert.Equal("open", s.Copy().Convoys.Rate);
    }

    [Fact]
    public void SilenceKeepsTheUsualDuesAndOnlyAmsterdamHasThem()
    {
        var s = Harbour();
        for (var i = 0; i <= Convoys.AnswerWeeks; i++) { s.Convoys.Step(s); s.Week++; }
        Assert.Equal("usual", s.Convoys.Rate);
        Assert.False(Convoys.Here(Started("venice_1600")));
    }

    [Theory]
    [InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600")]
    public void TheGovernorsPastIsRememberedByTheEstatesOfEveryCity(string city)
    {
        var s = SimState.Create(Defs(city), 1);
        CommandHandler.Execute(s, new("governor", "background", Choice: "tuccar_ailesi"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "gozupek"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        CommandHandler.Execute(s, new("construction_start"));
        Assert.True(s.Governor.Opinion(s, s.Works.Local("tuccarlar")) >= 5);
        Assert.Equal(3, s.Governor.Opinion(s, s.Works.Local("yeniceri")));
    }

    [Fact]
    public void EveryCityNamesItsPeopleFromItsOwnLists()
    {
        var lists = new[] { "izmir_1600", "venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600" }.Select(Names.Men).ToArray();
        Assert.Equal(5, lists.Select(l => l[0]).Distinct().Count());
        Assert.Same(lists[0], Names.Men("bursa_1600"));
        Assert.Contains(Names.Pick("surat_1600", "m", new(3)), lists[4]);
    }
}
