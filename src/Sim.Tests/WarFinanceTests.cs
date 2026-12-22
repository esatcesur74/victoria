using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-67: paying the city's war costs; wartime authority ends at peace.
public class WarFinanceTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");

    private static SimState Made(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Root, city), 42);
        s.Treasury = 50_000;
        s.Reputation = 60;
        return s;
    }

    private static void To(SimState s, int year, int weekOfYear = 0) => s.Week = (year - s.StartYear) * 52 + weekOfYear;

    private static void Weeks(SimState s, int weeks) { for (var i = 0; i < weeks; i++) { s.WarFinance.Step(s); s.Week++; } }

    private static SimState AtCost(string city = "izmir_1600", int year = 1650)
    {
        var s = Made(city);
        To(s, year, WarFinance.Offset - 1);
        Weeks(s, 2);
        Assert.True(s.WarFinance.Pending(s));
        return s;
    }

    [Fact]
    public void WarGrantsAuthorityAndPeaceEndsItAndTheForcedContribution()
    {
        var s = Made();
        To(s, 1644, 50);
        Weeks(s, 4);
        Assert.True(s.WarFinance.Authority);
        Assert.False(WarFinance.AtWar(Made()));
        var w = AtCost();
        CommandHandler.Execute(w, new("war_finance", Choice: "imdad"));
        Assert.Equal(-3, w.WarFinance.Opinion(w.Week, "loncalar"));
        Assert.Equal(-3, w.WarFinance.Opinion(w.Week, "koyluler"));
        To(w, 1669, 51);
        Weeks(w, 2);
        Assert.False(w.WarFinance.Authority);
        Assert.Equal(0, w.WarFinance.Opinion(w.Week, "loncalar"));
        Weeks(w, 104);
        Assert.False(w.WarFinance.Pending(w));
    }

    [Fact]
    public void TheFourWaysDrawDifferentEstateReactions()
    {
        var t = AtCost();
        var treasury = t.Treasury;
        var card = Prompts.All(t).Single(p => p.Key == "war_finance:1650");
        Assert.Equal(4, card.Options.Length);
        Prompts.Take(t, card.Options[0]);
        Assert.Equal(treasury - WarFinance.Cost, t.Treasury);
        Assert.Equal(61, t.Reputation);

        var l = AtCost();
        treasury = l.Treasury;
        CommandHandler.Execute(l, new("war_finance", Choice: "loan"));
        Assert.Equal(2, l.WarFinance.Opinion(l.Week, "tuccarlar"));
        Weeks(l, WarFinance.LoanWeeks + 2);
        Assert.InRange(l.Treasury, treasury - WarFinance.Cost * WarFinance.LoanRate - 2, treasury - WarFinance.Cost * WarFinance.LoanRate + 2);   // weekly rounding

        var e = AtCost();
        treasury = e.Treasury;
        CommandHandler.Execute(e, new("war_finance", Choice: "exempt"));
        Assert.Equal(treasury + WarFinance.Premium, e.Treasury);
        Assert.Equal(2, e.WarFinance.Opinion(e.Week, "tuccarlar"));
        Assert.Equal(-4, e.WarFinance.Opinion(e.Week, "koyluler"));
        Assert.Equal(59, e.Reputation);
        Assert.Equal("Bekleyen harp masrafı yok.", e.WarFinance.Blocker(e, "loan"));
    }

    [Fact]
    public void ForeignCitiesUseTheirOwnWarsAndEstates()
    {
        var v = Made("venice_1600");
        var span = WarFinance.Span(v)!.Value;
        var s = AtCost("venice_1600", span.From);
        CommandHandler.Execute(s, new("war_finance", Choice: "imdad"));
        Assert.Equal(-3, s.WarFinance.Opinion(s.Week, "arsenale"));
        Assert.Equal(-3, s.WarFinance.Opinion(s.Week, "popolani"));
    }

    [Fact]
    public void AnUnansweredCostIsRaisedByForceOnceAndMovesNoCityMoney()
    {
        var s = AtCost();
        var treasury = s.Treasury;
        Weeks(s, WarFinance.AnswerWeeks + 30);
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal(-3, s.WarFinance.Opinion(s.Week, "koyluler"));
        Assert.Equal(1, s.WarFinance.Chosen["imdad"]);
        Assert.Contains(1650, s.WarFinance.Done);
        Assert.False(s.WarFinance.Pending(s));
    }

    [Fact]
    public void WarFinanceSurvivesSaveAndLoad()
    {
        var s = AtCost();
        CommandHandler.Execute(s, new("war_finance", Choice: "loan"));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.WarFinance, Definitions.Json), JsonSerializer.Serialize(b.WarFinance, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
