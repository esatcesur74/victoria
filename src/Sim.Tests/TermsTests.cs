using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// The office is lent for three years at a time: a promise at every review, patience that runs out, and five kinds of city.
public class TermsTests
{
    private static SimState Asked(string city = "izmir_1600")
    {
        var s = EstateLoansTests.Started(city);
        s.Week = Terms.Length - 1;
        s.Reputation = 70;
        Assert.True(s.Terms.Review(s));
        return s;
    }

    private static void Do(SimState s, string choice) => CommandHandler.Execute(s, new("term", Choice: choice));

    // Ends the running term with the wish kept or not.
    private static bool Close(SimState s, bool met, bool bold = false)
    {
        s.Terms.Now = new() { Id = "name", Need = met ? 1 : 101, Bold = bold };
        s.Terms.Asking = "";
        s.Week = s.Terms.Ends - 1;
        return s.Terms.Review(s);
    }

    [Fact]
    public void EveryCityHasItsDifficultyAndTheFiveAreAllUsed()
    {
        Assert.Equal(20, Terms.Cities.Select(c => c.City).Distinct().Count());
        Assert.All(Terms.Cities, c => Assert.NotEqual("", c.Why));
        Assert.Equal([1, 2, 3, 4, 5], Terms.Cities.Select(c => c.Level).Distinct().Order());
        Assert.Equal(5, Terms.Levels.Length);
        for (var level = 2; level <= 5; level++) Assert.NotEqual(Terms.Demands(level - 1), Terms.Demands(level));
    }

    [Fact]
    public void AHarderCityIsAskedForMoreAndForgivenLess()
    {
        var (easy, hard) = (Asked(), Asked("london_1600"));
        Assert.True(easy.Terms.Patience(easy) > hard.Terms.Patience(hard));
        easy.Reputation = hard.Reputation = 70;
        (easy.Terms.Pace, hard.Terms.Pace) = (30, 30);
        Assert.True(easy.Terms.Need(easy, "works", false) < hard.Terms.Need(hard, "works", false));
    }

    [Fact]
    public void TheFirstThreeYearsAreFreeAndThenThreeWishesAreOnTheTable()
    {
        var s = EstateLoansTests.Started();
        Assert.False(s.Terms.Pending(s));
        s = Asked();
        var offers = s.Terms.Offers;
        Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
        Assert.True(offers[2].Bold);
        Assert.False(offers[0].Bold || offers[1].Bold);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("term:choose") && p.Options.Count() == 3);
        Do(s, offers[1].Id);
        Assert.Equal(offers[1].Id, s.Terms.Now!.Id);
        Assert.Throws<InvalidOperationException>(() => Do(s, offers[0].Id));
    }

    [Fact]
    public void SilenceTakesTheFirstWish()
    {
        var s = Asked();
        var first = s.Terms.Offers[0].Id;
        s.Week = s.Terms.Deadline - 1;
        s.Terms.Step(s);
        Assert.Equal(first, s.Terms.Now!.Id);
        Assert.False(s.Terms.Pending(s));
    }

    [Fact]
    public void PatienceRunsOutAndTheOfficeWithIt()
    {
        var s = Asked("london_1600");
        for (var left = Terms.Most(s) - 1; left > 0; left--)
        {
            var name = s.Reputation;
            Assert.True(Close(s, false));
            Assert.Equal(left, s.Terms.Patience(s));
            Assert.Equal(name - Terms.MissReputation, s.Reputation);
        }
        Assert.False(Close(s, false));
    }

    [Fact]
    public void ABoldPromiseOrThreeInARowBringPatienceBack()
    {
        var s = Asked();
        Close(s, false);
        Close(s, false);
        Assert.Equal(2, s.Terms.Lost);
        Close(s, true, bold: true);
        Assert.Equal(1, s.Terms.Lost);
        Close(s, true);
        Assert.Equal(1, s.Terms.Lost);
        Close(s, true);
        Assert.Equal(0, s.Terms.Lost);
    }

    [Fact]
    public void HalfWayTheWishCanBeMadeSmallerAtAPrice()
    {
        foreach (var id in new[] { "coin", "press" })
        {
            var s = Asked();
            s.Terms.Now = new() { Id = "works", Need = 20 };
            s.Terms.Asking = "";
            s.Week = s.Terms.Began + Terms.Half - 1;
            s.Terms.Step(s);
            Assert.Equal("half", s.Terms.Asking);
            s.Treasury = 100_000;
            var (chest, mood) = (s.Treasury, EstateSystem.Target(s, "ulema"));
            Do(s, id);
            Assert.True(s.Terms.Now.Need < 20);
            Assert.Equal(id == "coin", s.Treasury < chest);
            if (id == "press") Assert.True(EstateSystem.Target(s, "ulema") < mood);
        }
    }

    [Theory]
    [InlineData("people", 5_000, 5_291, true), InlineData("people", 5_000, 5_270, true), InlineData("people", 5_000, 5_269, false)]
    [InlineData("works", 0, 14, true), InlineData("works", 0, 13, false)]
    public void AHairIsForgivenAndNoMore(string wish, int start, int have, bool forgiven)
    {
        var s = Asked();
        s.Terms.Now = new() { Id = wish, Need = wish == "people" ? 5_300 : 15 };
        (s.Terms.Asking, s.Terms.Row, s.Terms.People, s.Reputation) = ("", 2, start, 50);
        if (wish == "people") s.Pops[0].Size += have - s.Population; else s.Terms.Built = s.Works.Projects.Count(p => p.Done) - have;
        s.Week = s.Terms.Ends - 1;
        Assert.Equal(forgiven, s.Terms.Nearly(s));
        s.Terms.Review(s);
        Assert.Equal((forgiven ? 0 : 1, 0), (s.Terms.Lost, s.Terms.Row));
        var strict = Asked("london_1600");
        strict.Terms.Now = new() { Id = "name", Need = 60 };
        strict.Reputation = 59;
        Assert.False(strict.Terms.Nearly(strict));
        Assert.Equal(50 - (forgiven ? Terms.NearReputation : Terms.MissReputation), s.Reputation);
    }

    // Eight people too few ended a term of 54 years. A city that counts lets it pass once it knows the governor, never twice running.
    [Fact]
    public void AStrictCityForgivesAnOldGovernorEverySecondHair()
    {
        var s = Asked("venice_1600");
        s.Terms.Number = Terms.KnownAfter;
        foreach (var lost in new[] { 0, 1, 1 })
        {
            s.Terms.Now = new() { Id = "name", Need = 60 };
            (s.Terms.Asking, s.Reputation) = ("", 59);
            s.Week = s.Terms.Ends - 1;
            Assert.True(s.Terms.Review(s));
            Assert.Equal(lost, s.Terms.Lost);
        }
        s.Terms.Now = new() { Id = "name", Need = 60 };
        (s.Terms.Asking, s.Reputation, s.Terms.Spared) = ("", 50, false);
        Assert.False(s.Terms.Nearly(s));
        // The hardest cities count to the end.
        var london = Asked("london_1600");
        london.Terms.Number = Terms.KnownAfter;
        london.Terms.Now = new() { Id = "name", Need = 60 };
        london.Reputation = 59;
        Assert.False(london.Terms.Nearly(london));
    }

    [Fact]
    public void MoneyThatWasPromisedIsSent()
    {
        var s = Asked();
        s.Terms.Now = new() { Id = "purse", Need = 30_000 };
        s.Terms.Asking = "";
        (s.Week, s.Treasury) = (s.Terms.Ends - 1, 50_000);
        Assert.True(s.Terms.Review(s));
        Assert.Equal(20_000, s.Treasury);
        Assert.Equal(0, s.Terms.Lost);
        s.Terms.Now = new() { Id = "purse", Need = 30_000 };
        s.Week = s.Terms.Ends - 1;
        s.Terms.Review(s);
        Assert.Equal(10_000, s.Treasury);
        Assert.Equal(1, s.Terms.Lost);
    }

    [Fact]
    public void EveryWishCanBeReadAndFeltByTheEstates()
    {
        var s = Asked("venice_1600");
        foreach (var c in Terms.All)
        {
            Assert.Contains(c.Felt, f => f.Points > 0);
            Assert.Contains(c.Felt, f => f.Points < 0);
            s.Terms.Now = new() { Id = c.Id, Need = 10 };
            Assert.NotEqual("", s.Terms.Told(s));
            Assert.NotEmpty(Terms.Wants(c.Id, 10));
        }
    }

    [Fact]
    public void ThePromiseSurvivesASave()
    {
        var s = Asked();
        Do(s, s.Terms.Offers[2].Id);
        var back = System.Text.Json.JsonSerializer.Deserialize<SimState>(System.Text.Json.JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal((s.Terms.Now!.Id, s.Terms.Now.Need, true), (back.Terms.Now!.Id, back.Terms.Now.Need, back.Terms.Now.Bold));
    }

    [Fact]
    public void AHungryCityIsAskedForAStepAndNotForTheMoon()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "agra_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        var usual = s.Terms.Need(s, "food", false)!.Value;
        s.Terms.FedBefore = 78;
        Assert.Equal(80.5, s.Terms.Need(s, "food", false)!.Value, 6);
        Assert.Equal(81, s.Terms.Need(s, "food", true)!.Value, 6);
        s.Terms.FedBefore = 97;
        Assert.Equal(usual, s.Terms.Need(s, "food", false)!.Value, 6);
        s.Terms.FedBefore = 20;
        Assert.Equal(Terms.LeastFed, s.Terms.Need(s, "food", false)!.Value, 6);
    }

    [Fact]
    public void AGrowingCityIsAskedToKeepItsPaceAndNotToBeatIt()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "istanbul_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        var usual = s.Terms.Need(s, "people", false)!.Value;
        s.Terms.GrewBefore = .02;
        Assert.Equal(Math.Ceiling(s.Population * (1 + .02 * Terms.GrowthHeld)), s.Terms.Need(s, "people", false)!.Value, 6);
        s.Terms.GrewBefore = -.2;
        Assert.Equal(Math.Ceiling(s.Population * (1 + Terms.LeastGrowth)), s.Terms.Need(s, "people", false)!.Value, 6);
        s.Terms.GrewBefore = .3;
        Assert.Equal(usual, s.Terms.Need(s, "people", false)!.Value, 6);
    }

    [Fact]
    public void AGreatNameHasToBeHeldAndNotDoubled()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "agra_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Reputation = 60;
        Assert.Equal(68, s.Terms.Need(s, "name", false)!.Value, 6);
        // Fame fades by itself above this line, so holding half of what is above it is the whole promise.
        s.Reputation = 75;
        Assert.Equal(74, s.Terms.Need(s, "name", false)!.Value, 6);
        s.Reputation = 92;
        Assert.Equal(81, s.Terms.Need(s, "name", false)!.Value, 6);
        s.Terms.Reading = 8;
        Assert.Equal(6, s.Terms.Need(s, "learning", false)!.Value, 6);
    }
}
