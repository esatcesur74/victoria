using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// The quarrels and challenges that only an older city hears.
public class LateCardsTests
{
    private static SimState Made()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 200_000;
        return s;
    }

    private static void Raise(SimState s, LateCard card, bool dare)
    {
        if (dare) s.Abroad.Dare = new() { Id = card.Id, Town = "aleppo", Country = "venice", Deadline = s.Week + 6 };
        else s.Abroad.Quarrel = new() { Id = card.Id, A = "venice", B = "marseille", Deadline = s.Week + 8, Title = card.Title, Text = card.Text };
    }

    [Theory, InlineData(true), InlineData(false)]
    public void EveryAnswerOfEveryLateCardMovesTheEstatesAndSaysWhatItDoes(bool dare)
    {
        foreach (var card in dare ? ForeignMarkets.LateDares : ForeignMarkets.LateQuarrels)
            foreach (var answer in card.Answers)
            {
                var s = Made();
                Raise(s, card, dare);
                var prompt = Prompts.All(s).Single(p => p.Key.StartsWith(dare ? "rival-town" : "abroad-dispute"));
                Assert.DoesNotContain("{", prompt.Title + (dare ? prompt.Text : "") + string.Concat(prompt.Options.Select(o => o.Label)));
                Assert.Equal(["a", "b", "none"], prompt.Options.Select(o => o.Commands[0].Choice.Split(':')[1]));
                var option = prompt.Options.Single(o => o.Commands[0].Choice == $"answer:{answer.Id}");
                var felt = Echo.Preview(s, option.Commands)!;
                Assert.NotEmpty(felt);
                var (money, venice) = (s.Treasury, ForeignMarkets.Standing(s, "venice"));
                Prompts.Take(s, option);
                Assert.Equal(money + ForeignMarkets.LateSum(s, answer), s.Treasury);
                if (!dare && answer.A != 0) Assert.NotEqual(venice, ForeignMarkets.Standing(s, "venice"));
                Assert.Equal(answer.Target != "", s.Modifiers.Any(m => m.Id == $"late_{card.Id}"));
                Assert.Null(s.Abroad.Dare);
                Assert.Null(s.Abroad.Quarrel);
            }
    }

    [Fact]
    public void SilenceNeverCostsMoneyTheCityDoesNotHave()
    {
        foreach (var card in ForeignMarkets.LateDares.Concat(ForeignMarkets.LateQuarrels)) Assert.True(card.Answers.Single(a => a.Id == "none").Money >= 0, card.Id);
        var s = Made();
        s.Treasury = 10;
        foreach (var card in ForeignMarkets.LateQuarrels)
        {
            Raise(s, card, false);
            Assert.Contains(s.Abroad.Answers(s), a => a.Blocker is null);
        }
    }

    [Fact]
    public void ALongGameHearsThemAllBeforeAnyComesBackSoon()
    {
        var s = Made();
        var heard = new List<string>();
        for (var i = 0; i < 60; i++)
        {
            s.Week = 2_000 + i;
            s.Abroad.Quarrel = null;
            s.Abroad.NextQuarrel = s.Week;
            s.Abroad.Step(s);
            if (s.Abroad.Quarrel is { } q) heard.Add(q.Id);
        }
        Assert.True(heard.Count >= 40, heard.Count.ToString());
        Assert.All(ForeignMarkets.LateQuarrels, c => Assert.Contains(c.Id, heard));
        for (var i = 1; i < heard.Count; i++) Assert.DoesNotContain(heard[i], heard.Skip(Math.Max(0, i - 15)).Take(Math.Min(i, 15)));
    }
}
