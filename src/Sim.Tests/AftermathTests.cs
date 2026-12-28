using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// The later years: old choices come back, and nothing is asked every year in the same words.
public class AftermathTests
{
    private static SimState Started(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 100_000;
        return s;
    }

    /// A city that chose to be a granary long ago.
    private static SimState Asked()
    {
        var s = Started();
        s.Works.Path = "granary";
        s.Week = Aftermath.FirstWeek - Aftermath.Ripe;
        while (s.Aftermath.Pending(s) is null) { s.Aftermath.Step(s); s.Week++; }
        return s;
    }

    [Fact]
    public void AnOldChoiceComesBackOnceAndItsAnswerStays()
    {
        var s = Asked();
        Assert.InRange(s.Week, Aftermath.FirstWeek, Aftermath.FirstWeek + 2);
        var card = Prompts.All(s).Single(p => p.Key == "aftermath:granary");
        Assert.Equal(3, card.Options.Length);
        var harvest = s.Multiplier("harvest");
        CommandHandler.Execute(s, new("aftermath", "granary", Choice: "refuse"));
        Assert.Equal(harvest * 1.02, s.Multiplier("harvest"), 6);
        Assert.Equal(harvest * 1.02, s.Copy().Multiplier("harvest"), 6);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("aftermath", "granary", Choice: "give")));
        for (var i = 0; i < 300; i++) { s.Aftermath.Step(s); s.Week++; }
        Assert.Null(s.Aftermath.Pending(s));
    }

    [Fact]
    public void SilenceNeverCostsTheTreasury()
    {
        var s = Asked();
        s.Treasury = 0;
        for (var i = 0; i <= Aftermath.AnswerWeeks; i++) { s.Aftermath.Step(s); s.Week++; }
        Assert.Equal("refuse", s.Aftermath.Told["granary"]);
        Assert.Equal(0, s.Treasury);
        Assert.NotEmpty(s.Echo.Marks);
    }

    [Fact]
    public void EverySequelHasThreeWaysNoneOfThemPleasesEverybody()
    {
        Assert.Equal(Aftermath.Sequels.Length, Aftermath.Sequels.Select(x => x.Id).Distinct().Count());
        foreach (var x in Aftermath.Sequels)
        {
            Assert.Equal(3, x.Outcomes.Select(o => o.Id).Distinct().Count());
            Assert.Contains(x.Outcomes, o => o.Money == 0);
            Assert.All(x.Outcomes, o => Assert.NotEmpty(o.Felt));
            // Whoever is not angered must at least be paid for.
            Assert.All(x.Outcomes, o => Assert.True(o.Felt.Any(f => f.Points < 0) || o.Money < 0 || o.Factor < 1 || o.Reputation < 0, $"{x.Id} {o.Id}"));
        }
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EverySequelCanBeAskedAndAnsweredInEveryCity(string city)
    {
        foreach (var x in Aftermath.Sequels)
            foreach (var o in x.Outcomes)
            {
                var s = Started(city);
                (s.Aftermath.Asking, s.Aftermath.Deadline) = (x.Id, 8);
                var card = Prompts.All(s).Single(p => p.Key == $"aftermath:{x.Id}");
                Assert.NotEmpty(Echo.Says(s, card.Options.First(c => c.Commands[0].Choice == o.Id).Commands[0]));
                CommandHandler.Execute(s, new("aftermath", x.Id, Choice: o.Id));
                Assert.Null(s.Aftermath.Pending(s));
            }
    }

    [Fact]
    public void FameFadesTowardsItsRestInALongTerm()
    {
        var s = Started();
        s.Reputation = 100;
        s.Aftermath.Step(s);
        Assert.Equal(100, s.Reputation);
        s.Week = Aftermath.FameFrom;
        for (var i = 0; i < 52; i++) { s.Aftermath.Step(s); s.Week++; }
        Assert.InRange(s.Reputation, 85, 94);
        s.Reputation = 60;
        s.Aftermath.Step(s);
        Assert.Equal(60, s.Reputation);
    }

    [Fact]
    public void AStandingOrderIsNotAskedForEveryYear()
    {
        var s = Started("isfahan_1600");
        s.Week = 52;
        var asked = 0;
        for (var i = 0; i < 52 * 10; i++)
        {
            s.Treasury = 200_000;
            s.Ground.Step(s);
            if (s.Ground.Pending(s)) { asked++; CommandHandler.Execute(s, new("ground", Choice: "whole")); }
            s.Week++;
        }
        Assert.Equal(4, asked);
        Assert.Equal(1, s.Ground.State);
        // A poor city is asked again.
        while (s.WeekOfYear != Ground.AskWeek) s.Week++;
        s.Treasury = 0;
        s.Ground.Step(s);
        Assert.True(s.Ground.Pending(s));
    }

    [Fact]
    public void NoQuarrelReturnsBeforeTheOthersHadTheirTurn()
    {
        var s = Started();
        s.Week = 52 * 6;
        var kinds = new List<string>();
        for (var i = 0; i < 52 * 12 && kinds.Count < 10; i++)
        {
            s.Abroad.Step(s);
            if (s.Abroad.Quarrel is { } q) { kinds.Add(q.Id); s.Abroad.Quarrel = null; }
            s.Week++;
        }
        Assert.Equal(10, kinds.Count);
        for (var i = 1; i < kinds.Count; i++) Assert.DoesNotContain(kinds[i], kinds.Skip(Math.Max(0, i - 6)).Take(Math.Min(i, 6)));
    }

    [Fact]
    public void TheCouncilFillsEveryPostAndThenLeavesItAlone()
    {
        var s = Started();
        s.Governor.Locked = true;
        for (var i = 0; i < 3; i++)
        {
            var offices = Affairs.All(s).Single(a => a.Id == "offices");
            var merit = Divan.Answers(offices).First(a => a.Command.Choice == Offices.Merit);
            CommandHandler.Execute(s, merit.Command);
        }
        Assert.Equal(3, s.Offices.Holders.Count);
        Assert.Empty(Divan.Answers(Affairs.All(s).Single(a => a.Id == "offices")));
    }
}
