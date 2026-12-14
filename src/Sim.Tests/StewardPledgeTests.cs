using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class StewardPledgeTests
{
    private static SimState Term(string pledge, double volume)
    {
        var s = SimulationTests.City();
        s.Steward.Decisions = false;
        s.Treasury = 5000;
        s.Reputation = 50;
        CommandHandler.Execute(s, new("appoint_steward", "tuccarlar", Choice: pledge));
        for (; s.Week < Stewardship.Duration; s.Week++)
        {
            foreach (var r in s.Routes) r.SettledVolumes.Clear();
            s.Routes[0].SettledVolumes["wheat"] = volume;
            s.Steward.Review(s);
        }
        return s;
    }

    [Fact]
    public void AmbitiousPledgeDoublesTheStakes()
    {
        Assert.Equal(56, Term("ambitious", 100).Reputation);
        // Eighty units meet the usual promise but not the ambitious one.
        Assert.Equal(53, Term("standard", 80).Reputation);
        var failed = Term("ambitious", 80);
        Assert.Equal(44, failed.Reputation);
        Assert.Contains("Tutulmayan vaat", failed.Steward.Blocker(failed, "tuccarlar"));
        Assert.Null(failed.Steward.Blocker(failed, "loncalar"));
        failed.Week += Stewardship.BarWeeks;
        Assert.Null(failed.Steward.Blocker(failed, "tuccarlar"));
    }

    [Fact]
    public void KeptPromiseOpensACheapRenewal()
    {
        var s = Term("standard", 75);
        s.Estates["tuccarlar"].Satisfaction = 30;
        Assert.Equal(Stewardship.RenewalCost, s.Steward.Price(s, "tuccarlar"));
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("appoint_steward", "tuccarlar", Choice: "ambitious"));
        Assert.Equal(cash - Stewardship.RenewalCost, s.Treasury);
        Assert.Equal("ambitious", s.Steward.Pledge);
        var late = Term("standard", 75);
        late.Week += Stewardship.RenewalWindow;
        Assert.Equal(Stewardship.Cost, late.Steward.Price(late, "tuccarlar"));
    }

    [Fact]
    public void TermIsJudgedOnce()
    {
        var s = Term("ambitious", 100);
        var reputation = s.Reputation;
        var result = s.Steward.LastResult;
        for (var i = 0; i < 3; i++) s.Steward.Review(s);
        Assert.Equal(reputation, s.Reputation);
        Assert.Equal(result, s.Steward.LastResult);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("appoint_steward", "loncalar", Choice: "reckless")));
    }
}
