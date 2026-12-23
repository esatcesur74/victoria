using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// Idle gold makes hands dearer and brings visitors; two pairs of foundations bind it for ever.
public class CoffersTests
{
    private static SimState Made(string city = "izmir_1600", long treasury = 200_000)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = treasury;
        s.Works.ChaptersDone = 1;
        s.Reputation = 60;
        return s;
    }

    private static void Found(SimState s, string id) => CommandHandler.Execute(s, new("coffers", "found", Choice: id));
    private static void Say(SimState s, string answer) => CommandHandler.Execute(s, new("coffers", "answer", Choice: $"{s.Coffers.Asking}:{answer}"));

    private static void Ask(SimState s, string who, string country = "", long sum = 20_000) =>
        (s.Coffers.Asking, s.Coffers.Who, s.Coffers.Sum, s.Coffers.Deadline) = (who, country, sum, s.Week + Coffers.AnswerWeeks);

    [Fact]
    public void IdleGoldMakesWorksAndHandsDearer()
    {
        var s = Made(treasury: 30_000);
        Statecraft.Refresh(s);
        var cost = s.Works.CostOf(CityWorks.Plan("bakery")!);
        Assert.Equal((0.0, 0.0), (Coffers.Glut(s), Coffers.WeeklyWages(s)));
        s.Treasury = 200_000;
        Statecraft.Refresh(s);
        Assert.True(s.Works.CostOf(CityWorks.Plan("bakery")!) > cost * 1.3);
        new TickRunner().Advance(s);
        s.Treasury = 200_000;
        Assert.True(Coffers.WeeklyWages(s) > 0);
        s.Treasury = 5_000_000;
        Assert.Equal(Coffers.MostGlut, Coffers.Glut(s));
    }

    [Theory]
    [InlineData("hospital", "palace")]
    [InlineData("bank", "freedom")]
    public void AFoundationClosesTheOtherForEver(string one, string other)
    {
        var s = Made();
        Found(s, one);
        Assert.True(s.Treasury < 200_000);
        s.Treasury = 500_000;
        Assert.Contains("cannot be undone", Assert.Throws<InvalidOperationException>(() => Found(s, other)).Message);
        Assert.Throws<InvalidOperationException>(() => Found(s, one));
    }

    [Fact]
    public void EachFoundationKeepsItsPromise()
    {
        var s = Made();
        var (living, plague, levy) = (s.Works.LivingNow(s, "hands"), s.Dangers.Through(s, "plague"), CityWorks.IdleLevy(s));
        Found(s, "hospital");
        Assert.True(s.Works.LivingNow(s, "hands") > living);
        Assert.True(s.Dangers.Through(s, "plague") < plague);
        Found(s, "freedom");
        s.Treasury = 200_000;
        Assert.Equal(levy / 2, CityWorks.IdleLevy(s));
        for (var i = 0; i < 40; i++) { s.Coffers.Asking = ""; s.Coffers.Knock(s); Assert.NotEqual("crown", s.Coffers.Asking); }

        var t = Made();
        var (name, grudges) = (t.Reputation, Statecraft.Grudges(t));
        Found(t, "palace");
        Assert.Equal((name + Coffers.PalaceName, grudges + 1), (t.Reputation, Statecraft.Grudges(t)));
    }

    [Fact]
    public void VisitorsComeOnlyToARichCityAndGoUnansweredInTheEnd()
    {
        var s = Made(treasury: 20_000);
        s.Week = Coffers.FirstWeek + 10;
        s.Coffers.Step(s);
        Assert.False(s.Coffers.Pending(s));
        s.Treasury = 300_000;
        s.Coffers.Step(s);
        Assert.True(s.Coffers.Pending(s));
        Assert.Single(Prompts.All(s), p => p.Key.StartsWith("coffers"));
        s.Week = s.Coffers.Deadline;
        s.Coffers.Step(s);
        Assert.False(s.Coffers.Pending(s));
        Assert.True(s.Coffers.Next >= s.Week + Coffers.Quiet);
    }

    [Fact]
    public void ACountryPaysWithInterestOnlyWhileItTrustsTheCity()
    {
        var s = Made();
        var id = s.Abroad.Partners.First(p => s.Abroad.IsOpen(s, p.Id)).Id;
        s.Diplomacy.Influence[id] = 60;
        Ask(s, "country", id);
        Say(s, "lend");
        Assert.Equal(180_000, s.Treasury);
        var loan = Assert.Single(s.Coffers.Loans);
        Assert.Equal(25_000, s.Coffers.Owed);
        s.Week = loan.Next;
        s.Coffers.Step(s);
        Assert.Equal((loan.Part, 0), (loan.Back, loan.Missed));
        s.Diplomacy.Influence[id] = 10;
        s.Week = loan.Next;
        s.Coffers.Step(s);
        Assert.Equal((loan.Part, 1, 2), (loan.Back, loan.Missed, loan.Left));
    }

    [Fact]
    public void EveryAnswerMovesEstatesAndSomethingElse()
    {
        foreach (var who in new[] { "crown", "country", "soldiers", "poor" })
            foreach (var answer in new[] { 0, 1, 2 })
            {
                var s = Made();
                s.Dangers.Levels.Clear();
                Ask(s, who, who == "country" ? s.Abroad.Partners[0].Id : "");
                var card = Prompts.All(s).Single(p => p.Key.StartsWith("coffers"));
                Assert.Null(card.Options[answer].Blocker);
                var before = (s.Treasury, s.Reputation, ForeignMarkets.Standing(s, s.Abroad.Partners[0].Id));
                var felt = Echo.Of(s, card.Options[answer].Commands[0]);
                Assert.Contains(felt, f => f.Points > 0);
                Assert.Contains(felt, f => f.Points < 0);
                Prompts.Take(s, card.Options[answer]);
                Assert.NotEqual(before, (s.Treasury, s.Reputation, ForeignMarkets.Standing(s, s.Abroad.Partners[0].Id)));
                Assert.Contains(s.Echo.Marks, m => m.Key == $"coffers:{who}");
                Assert.False(s.Coffers.Pending(s));
            }
    }

    [Fact]
    public void AnAnswerForAnotherVisitorIsRefused()
    {
        var s = Made();
        Ask(s, "poor");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("coffers", "answer", Choice: "crown:lend")));
        s.Treasury = 100;
        Assert.Throws<InvalidOperationException>(() => Say(s, "pay"));
    }

    [Fact]
    public void ABankPaysAndCanBeEmptied()
    {
        var s = Made();
        Found(s, "bank");
        s.Treasury = 100_000;
        s.Coffers.Next = int.MaxValue;
        var cash = s.Treasury + s.TreasuryRemainder - Coffers.WeeklyWages(s) + Coffers.BankIncome;
        s.Coffers.Step(s);
        Assert.Equal(cash, s.Treasury + s.TreasuryRemainder, 3);
        var runs = 0;
        for (var i = 0; i < 200; i++)
        {
            (s.Week, s.Treasury) = (29 + 52 * i, 40_000);
            s.Coffers.Step(s);
            if (s.Treasury < 30_000) runs++;
        }
        Assert.InRange(runs, 5, 60);
    }

    [Fact]
    public void TheTreasuryIsKeptInASave()
    {
        var s = Made();
        Found(s, "hospital");
        Ask(s, "crown");
        Say(s, "lend");
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal(JsonSerializer.Serialize(s.Coffers), JsonSerializer.Serialize(copy.Coffers));
    }

    [Fact]
    public void AnOlderGameKnowsNothingOfIt()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        s.Treasury = 900_000;
        s.Week = 300;
        s.Coffers.Step(s);
        Assert.Equal((0.0, false, 900_000L), (Coffers.Glut(s), s.Coffers.Pending(s), s.Treasury));
        Assert.NotNull(s.Coffers.DeedBlocker(s, "bank"));
    }
}
