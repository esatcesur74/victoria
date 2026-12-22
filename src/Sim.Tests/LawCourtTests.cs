using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-73: competent court, reform and appeal; the property judgement applies once.
public class LawCourtTests
{
    private static SimState WithCase()
    {
        var s = DynastyTests.Governed();
        s.Treasury = 10_000;
        for (var i = 0; i < 5000 && !s.Law.Pending(s); i++) { s.Law.Step(s); s.Week++; }
        Assert.True(s.Law.Pending(s));
        return s;
    }

    private static void Weeks(SimState s, int n) { for (var i = 0; i < n; i++) { s.Law.Step(s); s.Week++; } }

    [Fact]
    public void TheCompetentCourtRulesAndTheJudgementAppliesOnceEvenAfterAppeal()
    {
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var s = DynastyTests.Governed(seed);
            for (var i = 0; i < 5000 && !s.Law.Pending(s); i++) { s.Law.Step(s); s.Week++; }
            var c = s.Law.Open!;
            CommandHandler.Execute(s, new("court", Choice: "court"));
            Assert.Equal("court", c.Stage);
            s = s.Copy();
            c = s.Law.Cases.Single();
            Weeks(s, LawCourts.CourtWeeks + LawCourts.AppealWindow + LawCourts.AppealWeeks + 2);
            Assert.Equal("final", c.Stage);
            Assert.True(c.Applied);
            var loser = c.Winner == c.Plaintiff ? c.Defendant : c.Plaintiff;
            Assert.Equal(LawCourts.WinOpinion, s.Law.Opinion(s.Week, c.Winner));
            Assert.Equal(-LawCourts.LoseOpinion, s.Law.Opinion(s.Week, loser));
            Assert.Equal(2, s.Law.Marks.Count);                           // one judgement, never twice
        }
    }

    [Fact]
    public void TheGovernorsDivanRulesAtOnceWithoutAppealAtACost()
    {
        var s = WithCase();
        var c = s.Law.Open!;
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("court", Choice: $"divan:{c.Defendant}"));
        Assert.Equal("final", c.Stage);
        Assert.Equal(c.Defendant, c.Winner);
        Assert.Equal(Math.Max(0, reputation - LawCourts.DivanReputation), s.Reputation);
        Weeks(s, 30);
        Assert.Equal(2, s.Law.Marks.Count);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("court", Choice: "divan:nobody")));
    }

    [Fact]
    public void AfterTheReformTheDeedDecidesWithoutAppeal()
    {
        var s = DynastyTests.Governed();
        s.Treasury = 10_000;
        CommandHandler.Execute(s, new("court", Choice: "reform"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("court", Choice: "reform")));
        Weeks(s, LawCourts.ReformWeeks);
        Assert.True(s.Law.Reformed(s));
        for (var i = 0; i < 5000 && !s.Law.Pending(s); i++) { s.Law.Step(s); s.Week++; }
        var c = s.Law.Open!;
        CommandHandler.Execute(s, new("court", Choice: "court"));
        Weeks(s, LawCourts.CourtWeeks + LawCourts.AppealWindow + 2);
        Assert.Equal("final", c.Stage);
        Assert.Equal(c.Deed, c.Winner);
    }

    [Fact]
    public void AnUnansweredCaseGoesToTheCourtWithoutMoney()
    {
        var s = WithCase();
        var treasury = s.Treasury;
        Weeks(s, LawCourts.AnswerWeeks + LawCourts.CourtWeeks + LawCourts.AppealWindow + LawCourts.AppealWeeks + 2);
        Assert.Equal("final", s.Law.Cases.First().Stage);
        Assert.Equal(treasury, s.Treasury);
    }
}
