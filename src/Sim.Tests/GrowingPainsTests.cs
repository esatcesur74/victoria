using Sim.Core;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// What a growing city outgrows: a dear choice at every size, a burden for whoever does nothing, and a sequel for each remedy.
public class GrowingPainsTests
{
    private static SimState Grown(int people = 7_200, string city = "izmir_1600")
    {
        var s = EstateLoansTests.Started(city);
        (s.Week, s.Treasury) = (GrowingPains.FirstWeek + 60, 5_000_000);
        s.Pops[0].Size += people - s.Population;
        s.Pains.Step(s);
        return s;
    }

    private static void Do(SimState s, string id, string choice) => CommandHandler.Execute(s, new("pain", id, Choice: choice));

    [Fact]
    public void ASmallTownIsLeftInPeaceAndABigOneIsNot()
    {
        Assert.False(Grown(6_900).Pains.Pending(Grown(6_900)));
        var s = Grown();
        var card = Assert.Single(Prompts.All(s), p => p.Key == "pain:streets");
        Assert.Equal(3, card.Options.Length);
        Assert.Null(card.Options[^1].Blocker);
        s.Treasury = 0;
        Assert.NotNull(s.Pains.Blocker(s, "streets", "wide"));
        Assert.Null(s.Pains.Blocker(s, "streets", "leave"));
    }

    [Fact]
    public void ARemedyIsDearAndStays()
    {
        var s = Grown();
        var (money, trade) = (s.Treasury, s.Multiplier("trade"));
        Do(s, "streets", "wide");
        Assert.InRange(money - s.Treasury, 7 * 7_200 - 500, 7 * 7_200 + 500);
        Assert.Equal(trade * 1.03, s.Multiplier("trade"), 6);
        Assert.Equal(trade * 1.03, s.Copy().Multiplier("trade"), 6);
        Assert.NotNull(s.Pains.Blocker(s, "streets", "night"));
        Assert.NotNull(s.Pains.Blocker(s, "streets", "mend"));
    }

    [Fact]
    public void ABurdenGrowsOldAndIsDearerToMend()
    {
        var s = Grown();
        var trade = s.Multiplier("trade");
        var early = GrowingPains.Cost(s, GrowingPains.Of("streets").Remedies[0]);
        Do(s, "streets", "leave");
        Assert.Equal(trade * .97, s.Multiplier("trade"), 6);
        Assert.Contains(Affairs.All(s), a => a.Id == "pain:streets" && a.Actions.Length == 1);
        var mood = s.Pains.Opinion(s, s.Works.Local("koyluler"));
        s.Week += GrowingPains.OldAfter;
        Assert.Equal(.97 * .97, s.Pains.Factor(s.Week, "trade"), 6);
        Assert.True(s.Pains.Opinion(s, s.Works.Local("koyluler")) < mood);
        Assert.True(GrowingPains.MendCost(s, GrowingPains.Of("streets")) > early * 1.4);
        Do(s, "streets", "mend");
        Assert.Equal(1.03, s.Pains.Factor(s.Week, "trade"), 6);
        Assert.DoesNotContain(Affairs.All(s), a => a.Id == "pain:streets");
    }

    [Fact]
    public void ServantsArePaidOnlyByABigCity()
    {
        Assert.Equal(0, GrowingPains.Servants(Grown(9_900)));
        var s = Grown(20_000);
        Assert.Equal(1_500, GrowingPains.Servants(s), 3);
        Assert.Equal(1_500, s.Pains.Weekly(s), 3);
        Assert.True(s.Pains.ServantsTold);
        Assert.Contains(Affairs.All(s), a => a.Id == "pain:size" && a.Lines.Any(l => l.Contains("8,500") || l.Contains("7,000")));
    }

    [Fact]
    public void SilenceLeavesItAsItIsAndCostsNoCoin()
    {
        var s = Grown();
        var money = s.Treasury;
        for (var i = 0; i <= GrowingPains.AnswerWeeks; i++) { s.Pains.Step(s); s.Week++; }
        Assert.Equal("leave", s.Pains.Answers["streets"]);
        Assert.Equal(money, s.Treasury);
    }

    [Fact]
    public void TheyComeInOrderWithTimeBetween()
    {
        var s = Grown(30_000);
        var weeks = new List<int>();
        for (var i = 0; i < 1_200 && s.Pains.Answers.Count < GrowingPains.All.Length; i++)
        {
            if (s.Pains.Asking is { Length: > 0 } id) { Assert.Equal(GrowingPains.All[s.Pains.Answers.Count].Id, id); weeks.Add(s.Week); Do(s, id, GrowingPains.Of(id).Remedies[1].Id); }
            s.Treasury = 5_000_000;
            s.Pains.Step(s);
            s.Week++;
        }
        Assert.Equal(GrowingPains.All.Length, s.Pains.Answers.Count);
        Assert.True(weeks.Zip(weeks.Skip(1)).All(x => x.Second - x.First >= GrowingPains.Rest));
        Assert.Contains(GrowingPains.All.SelectMany(p => p.Remedies), r => r.Weekly < 0);
        Assert.True(s.Pains.Weekly(s) > 0);
    }

    [Fact]
    public void EveryAnswerDividesTheEstatesAndEveryRemedyHasASequel()
    {
        foreach (var p in GrowingPains.All)
        {
            foreach (var choice in p.Remedies.Select(r => r.Id).Append("leave"))
            {
                var felt = GrowingPains.Heard(p.Id, choice);
                Assert.True(felt.Any(f => f.Item2 > 0) && felt.Any(f => f.Item2 < 0), $"{p.Id} {choice}");
            }
            foreach (var r in p.Remedies)
            {
                var later = Aftermath.Sequels.Single(q => q.Id == $"{p.Id}_{r.Id}");
                Assert.Contains(later.Outcomes, o => o.Money == 0);
                var s = Grown();
                Assert.False(later.When(s));
                s.Pains.Answers[p.Id] = r.Id;
                Assert.True(later.When(s));
            }
        }
        Assert.Equal(GrowingPains.All.OrderBy(p => p.People), GrowingPains.All);
    }

    [Theory]
    [InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("london_1600"), InlineData("agra_1600")]
    public void TheCardReadsWellEverywhere(string city)
    {
        var s = Grown(city: city);
        var card = Assert.Single(Prompts.All(s), p => p.Key == "pain:streets");
        Assert.DoesNotContain("Istanbul", card.Title + card.Text);
        Assert.All(card.Options, o => Assert.NotEmpty(Echo.Preview(s, o.Commands)!));
    }
}
