using Sim.Core;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// The schools a city founds when a field holds nothing new: one of two, three ranks, and a master who is wanted elsewhere.
public class MasteriesTests
{
    private static SimState Learned(string city = "izmir_1600", params string[] fields)
    {
        var s = EstateLoansTests.Started(city);
        s.Works.Known = [.. CityWorks.Studies.Where(x => fields.Length == 0 || fields.Contains(x.Field)).Select(x => x.Id)];
        s.Works.Studying = "";
        return s;
    }

    private static void Do(SimState s, string target, string choice = "") => CommandHandler.Execute(s, new("mastery", target, Choice: choice));
    private static void Rank(SimState s, string id, int rank = 1) { s.Week = 300; (s.Masters.Founded[id], s.Masters.Next) = (rank, s.Week); }

    [Fact]
    public void AFieldMustBeLearntToTheEndFirst()
    {
        var s = Learned("izmir_1600", "land");
        Assert.NotNull(s.Masters.Blocker(s, "piece"));
        Assert.Throws<InvalidOperationException>(() => Do(s, "piece"));
        Do(s, "deep");
        Assert.Equal("deep", s.Masters.Now);
    }

    [Fact]
    public void EveryFieldHasTwoSchoolsAndOneShutsTheOtherForGood()
    {
        foreach (var (field, _, _) in CityWorks.Fields) Assert.Equal(2, Masteries.All.Count(x => x.Field == field));
        foreach (var m in Masteries.All)
        {
            Assert.Contains(m.Felt, f => f.Points > 0);
            Assert.Contains(m.Felt, f => f.Points < 0);
            var s = Learned();
            Do(s, m.Id);
            Assert.Throws<InvalidOperationException>(() => Do(s, Masteries.Other(m.Id).Id));
        }
    }

    [Fact]
    public void ASchoolGrowsInThreeRanksAndReachesTheCity()
    {
        var s = Learned();
        var (fields, mood) = (s.Multiplier("harvest"), EstateSystem.Target(s, "koyluler"));
        Do(s, "deep");
        for (var rank = 1; rank <= Masteries.Ranks; rank++)
        {
            Assert.True(s.Masters.Learn(s, Masteries.Cost[rank - 1] - 1));
            Assert.Equal(rank - 1, s.Masters.Rank("deep"));
            s.Masters.Learn(s, 1);
            Assert.Equal(rank, s.Masters.Rank("deep"));
            Assert.Equal(rank < Masteries.Ranks ? 8 * rank : -Masteries.Earns("deep"), s.Masters.Weekly);
        }
        Assert.Equal("", s.Masters.Now);
        Assert.False(s.Masters.Learn(s, 5));
        Assert.Equal(fields * 1.045, s.Multiplier("harvest"), 6);
        Assert.True(EstateSystem.Target(s, "koyluler") >= mood + 1);
        Assert.NotNull(s.Masters.Blocker(s, "deep"));
    }

    [Fact]
    public void TheYardTheCourtAndTheCoastFeelIt()
    {
        var plain = Learned();
        SimState With(string id) { var s = Learned(); Rank(s, id, 3); return s; }
        Assert.True(Statecraft.LawPace(With("code")) > Statecraft.LawPace(plain));
        Assert.True(Statecraft.WorkPace(With("news")) > Statecraft.WorkPace(plain));
        Assert.True(Statecraft.Danger(With("watch"), "raid") < Statecraft.Danger(plain, "raid"));
        Assert.True(With("hundred").Multiplier("production") > plain.Multiplier("production"));
    }

    [Fact]
    public void AnOrdinaryStudyAndASchoolShareTheScholars()
    {
        var s = Learned("izmir_1600", "land");
        Do(s, "gardens");
        CommandHandler.Execute(s, new("study", "spinning"));
        Assert.Equal("", s.Masters.Now);
        Assert.Equal("spinning", s.Works.Studying);
        Do(s, "gardens");
        s.Masters.Learn(s, Masteries.Cost[0]);
        // Books that are still unread come before the second rank.
        Assert.Equal("", s.Masters.Now);
    }

    [Fact]
    public void AChoiceOnTheCardWaitsUntilTheOtherBooksAreRead()
    {
        var s = Learned("izmir_1600", "land");
        s.Masters.Step(s);
        Do(s, "found:land", "deep");
        Assert.True(s.Masters.Founded.ContainsKey("deep"));
        Assert.Equal("", s.Masters.Now);
        s.Works.Known = [.. CityWorks.Studies.Select(x => x.Id)];
        s.Masters.Offered = [.. CityWorks.Fields.Select(f => f.Id)];
        s.Masters.Step(s);
        Assert.Equal("deep", s.Masters.Now);
    }

    [Fact]
    public void EachFieldAsksOnceAndSilenceLeavesItOpen()
    {
        var s = Learned("izmir_1600", "sea");
        s.Masters.Step(s);
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("mastery:"));
        Assert.Equal(3, card.Options.Length);
        s.Week = s.Masters.Deadline;
        s.Masters.Step(s);
        Assert.False(s.Masters.Pending(s));
        Assert.Empty(s.Masters.Founded);
        s.Masters.Step(s);
        Assert.False(s.Masters.Pending(s));
        Assert.Null(s.Masters.Blocker(s, "pilots"));
    }

    [Theory]
    [InlineData("izmir_1600")]
    [InlineData("venice_1600")]
    [InlineData("london_1600")]
    public void EveryStoryCanBeAnsweredInEveryWay(string city)
    {
        var met = new HashSet<string>();
        foreach (var m in Masteries.All)
            for (var turn = 0; turn < 40; turn++)
            {
                var s = Learned(city);
                s.Masters.Offered = [.. CityWorks.Fields.Select(f => f.Id)];
                s.Treasury = 100_000;
                Rank(s, m.Id, 2);
                (s.Masters.Rolled, s.Masters.Dice) = (true, new((ulong)(turn * 7919 + 1)));
                s.Masters.Step(s);
                var answers = s.Masters.Answers(s);
                Assert.Equal(3, answers.Length);
                var card = Prompts.All(s).Single(p => p.Key.StartsWith("mastery:"));
                Assert.DoesNotContain("{", card.Title + card.Text + string.Concat(card.Options.Select(o => o.Label)));
                var pick = answers[turn % 3];
                var asked = s.Masters.Asking;
                Assert.NotEmpty(Echo.Says(s, new("mastery", asked, Choice: pick.Id)));
                Do(s, asked, pick.Id);
                Assert.False(s.Masters.Pending(s));
                Assert.InRange(s.Masters.Rank(m.Id), 1, 2);
                met.Add(asked.Split(':')[0]);
            }
        Assert.Equal(8, met.Count);
    }

    [Fact]
    public void LettingTheMasterGoCostsARankAndKeepingHimCostsMoneyForGood()
    {
        var s = Learned();
        Rank(s, "piece", 2);
        (s.Masters.Asking, s.Masters.Deadline) = ("offer:piece", s.Week + 10);
        var before = s.Masters.Weekly;
        Do(s, "offer:piece", "raise");
        Assert.Equal(before + 20, s.Masters.Weekly);
        s.Masters.Asking = "offer:piece";
        Do(s, "offer:piece", "go");
        Assert.Equal(1, s.Masters.Rank("piece"));
        Assert.Equal("piece", s.Masters.Now);
        Assert.Throws<InvalidOperationException>(() => Do(s, "offer:piece", "go"));
    }

    [Fact]
    public void APoorCityCanMakeASchoolSmaller()
    {
        var s = Learned();
        Rank(s, "code", 2);
        s.Masters.Next = 0;
        var before = s.Masters.Weekly;
        Do(s, "code", "shrink");
        Assert.True(s.Masters.Weekly < before);
        s.Masters.Step(s);
        Assert.NotEqual("code", s.Masters.Now);
        Do(s, "code", "shrink");
        Assert.Throws<InvalidOperationException>(() => Do(s, "code", "shrink"));
        // The choice stands even when the house is empty.
        Assert.Throws<InvalidOperationException>(() => Do(s, "news"));
        Do(s, "code");
        Assert.Equal("code", s.Masters.Now);
    }
}
