using Sim.Cli;
using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class LegacyTests
{
    private static SimState With(params string[] completed)
    {
        var s = SimulationTests.City();
        s.Reputation = 60;
        s.Focus.Completed.AddRange(completed);
        return s;
    }

    [Fact]
    public void EachCapstoneGivesItsOwnEnding()
    {
        foreach (var (capstone, id) in new[] { ("liman_levant", "liman"), ("iase_ambari", "iase"), ("lonca_zanaat", "lonca") })
        {
            var e = Legacy.Decide(With(capstone))!;
            Assert.Equal(id, e.Id);
            Assert.Equal(Legacy.CapstoneMultiplier, e.Multiplier);
        }
    }

    [Fact]
    public void LowReputationDimsTheCapstone()
    {
        var s = With("liman_levant");
        s.Reputation = 25;
        var e = Legacy.Decide(s)!;
        Assert.Equal("liman_golge", e.Id);
        Assert.Equal(Legacy.FadedMultiplier, e.Multiplier);
    }

    [Fact]
    public void ALeaningNeedsThreeFocusesAndAClearLead()
    {
        Assert.Equal("iase_egilim", Legacy.Decide(With("iase_ambar", "iase_narh", "iase_asevi"))!.Id);
        Assert.Equal("siradan", Legacy.Decide(With("iase_ambar", "iase_narh"))!.Id);
        Assert.Equal("siradan", Legacy.Decide(With("iase_ambar", "iase_narh", "iase_asevi", "lonca_usta", "lonca_gedik", "lonca_esnaf"))!.Id);
    }

    [Fact]
    public void TheEndingIsAppliedOnceAtTheEndOfTheTerm()
    {
        var s = With("lonca_zanaat");
        var raw = GovernanceSystem.Score(s).Total;
        GovernanceSystem.FinishPeriod(s);
        Assert.Equal("lonca", s.Focus.Ending!.Id);
        Assert.Equal((long)Math.Round(raw * 1.25), s.FinalScore!.Total);
        Assert.Contains("Zanaatkârlar şehri", s.FinalScore.Story);
        s.Focus.Completed.Clear();
        GovernanceSystem.FinishPeriod(s);
        Assert.Equal("lonca", s.Focus.Ending!.Id);
        Assert.Equal((long)Math.Round(raw * 1.25), s.FinalScore!.Total);
    }

    [Fact]
    public void DismissalAndADisabledAgendaKeepTheScore()
    {
        var s = With("liman_levant");
        s.Dismissed = true;
        Assert.Equal(1, Legacy.Decide(s)!.Multiplier);
        var off = SimulationTests.City();
        PoliticalLayer.Disable(off);
        Assert.Null(Legacy.Decide(off));
        var score = GovernanceSystem.Score(off);
        Assert.Equal(score, Legacy.Apply(off, score));
    }

    [Fact]
    public void TheAgendaPlayerFollowsItsBranchAndKeepsAReserve()
    {
        var s = SimulationTests.City();
        s.Treasury = 2300;
        PoliticsReport.Agenda(s, "lonca");
        Assert.Equal("lonca_gedik", s.Focus.Active);
        s.Focus.Active = null;
        s.Treasury = 2100;
        PoliticsReport.Agenda(s, "lonca");
        Assert.Null(s.Focus.Active);
    }

    [Fact]
    public void EachStrategyKeepsItsOwnAgents()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        PoliticsReport.Agenda(s, "liman");
        Assert.Equal(["simsar", "tercuman"], s.Agents.Hired);
        Assert.Equal("liman_iskele", s.Focus.Active);
        Assert.DoesNotContain("kacakci", PoliticsReport.AgentsFor("liman").Concat(PoliticsReport.AgentsFor("iase")).Concat(PoliticsReport.AgentsFor("lonca")));
        var poor = SimulationTests.City();
        poor.Treasury = 2100;
        PoliticsReport.Agenda(poor, "iase");
        Assert.Empty(poor.Agents.Hired);
    }

    [Fact]
    public void EachStrategyAnswersTheNewDecisionsItsOwnWay()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        s.Reputation = 50;
        PoliticsReport.Decide(s, "liman");
        Assert.Equal("trade", s.Pledge.Id);
        Assert.Equal("tuccarlar", s.Steward.Patron);
        var lonca = SimulationTests.City();
        lonca.Treasury = 10000;
        lonca.Reputation = 50;
        PoliticsReport.Decide(lonca, "lonca");
        Assert.Equal("guild_rate", lonca.Pledge.Id);
        Assert.Equal("loncalar", lonca.Steward.Patron);
        var plain = SimulationTests.City();
        plain.Treasury = 10000;
        PoliticsReport.Decide(plain, null);
        Assert.Equal("pay", plain.Pledge.Id);
        Assert.Equal("", plain.Steward.Patron);
        // A second call changes nothing: every choice is taken once.
        var log = s.CommandLog.Count;
        PoliticsReport.Decide(s, "liman");
        Assert.Equal(log, s.CommandLog.Count);
    }

    [Fact]
    public void DecadeLoadCountsOnlyPoliticalDecisionsAndRepeats()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        CommandHandler.Execute(s, new("pledge", "", Choice: "pay"));
        CommandHandler.Execute(s, new("tithe", Value: 0.0995));
        s.Week = 520;
        var rows = PoliticsReport.Decades(s, 1, "active").ToList();
        Assert.Equal("1,active,1600,1,0,seyrek,0,0,0", rows[0]);
        Assert.Equal(2, rows.Count);
        Assert.EndsWith(",0,0,seyrek,0,0,0", rows[1]);
    }
}
