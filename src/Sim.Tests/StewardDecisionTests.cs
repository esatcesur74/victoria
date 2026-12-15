using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class StewardDecisionTests
{
    // A merchants' term with no sea trade fails; the governor then has to decide.
    private static SimState Failed()
    {
        var s = SimulationTests.City();
        s.Steward.Decisions = true;
        s.Treasury = 5000;
        s.Reputation = 50;
        CommandHandler.Execute(s, new("appoint_steward", "tuccarlar", Choice: "standard"));
        for (; s.Week < Stewardship.Duration; s.Week++)
        {
            foreach (var r in s.Routes) r.SettledVolumes.Clear();
            s.Steward.Review(s);
        }
        return s;
    }

    [Fact]
    public void FailureWaitsForADecision()
    {
        var s = Failed();
        Assert.Equal("tuccarlar", s.Steward.Failed);
        Assert.Equal(50, s.Reputation);
        Assert.Equal("Önce başarısız temsilci hakkında karar ver.", s.Steward.Blocker(s, "loncalar"));
    }

    [Fact]
    public void KeepingTradesCentralStandingForLocalTrust()
    {
        var keep = Failed();
        CommandHandler.Execute(keep, new("steward_decision", "", Choice: "keep"));
        var replace = Failed();
        CommandHandler.Execute(replace, new("steward_decision", "", Choice: "replace"));

        Assert.Equal(50 - 3 - Stewardship.KeepExtra, keep.Reputation);
        Assert.Equal(47, replace.Reputation);
        Assert.Equal(Stewardship.Loyalty, keep.Steward.Trust(keep.Week, "tuccarlar"));
        Assert.Equal(-Stewardship.Loyalty, replace.Steward.Trust(replace.Week, "tuccarlar"));
        Assert.Equal(0, keep.Steward.Trust(keep.Week + Stewardship.LoyaltyWeeks, "tuccarlar"));
        Assert.Equal("tuccarlar", keep.Steward.Patron);
        Assert.Equal("", replace.Steward.Patron);
        Assert.NotNull(replace.Steward.Blocker(replace, "tuccarlar"));
    }

    [Fact]
    public void UndecidedFailureDefaultsToReplacement()
    {
        var s = Failed();
        for (var i = 0; i < Stewardship.DecisionWeeks; i++, s.Week++) s.Steward.Review(s);
        Assert.Equal("", s.Steward.Failed);
        Assert.Equal(47, s.Reputation);
        Assert.Equal(-Stewardship.Loyalty, s.Steward.Trust(s.Week, "tuccarlar"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("steward_decision", "", Choice: "keep")));
    }

    [Fact]
    public void KeptTermStartsFromZeroAndIsJudgedOnItsOwn()
    {
        var s = Failed();
        CommandHandler.Execute(s, new("steward_decision", "", Choice: "keep"));
        var after = s.Reputation;
        var end = s.Steward.EndWeek;
        Assert.Equal(0, s.Steward.SuccessfulWeeks);
        for (; s.Week < end; s.Week++)
        {
            foreach (var r in s.Routes) r.SettledVolumes.Clear();
            s.Routes[0].SettledVolumes["wheat"] = 100;
            s.Steward.Review(s);
        }
        // The new term succeeds and pays its own reward once; the old failure is not charged again.
        Assert.Equal(after + 3, s.Reputation);
        Assert.Equal("", s.Steward.Failed);
    }

    [Fact]
    public void AKeptRepresentativeGetsOnlyOneSecondChance()
    {
        var s = Failed();
        CommandHandler.Execute(s, new("steward_decision", "", Choice: "keep"));
        var after = s.Reputation;
        var end = s.Steward.EndWeek;
        for (; s.Week < end; s.Week++)
        {
            foreach (var r in s.Routes) r.SettledVolumes.Clear();
            s.Steward.Review(s);
        }
        Assert.Equal("", s.Steward.Failed);
        Assert.Equal(after - 3, s.Reputation);
        Assert.NotNull(s.Steward.Blocker(s, "tuccarlar"));
    }

    [Fact]
    public void PendingDecisionSurvivesSave()
    {
        var a = Failed();
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal(a.Steward.DecisionUntil, b.Steward.DecisionUntil);
            CommandHandler.Execute(a, new("steward_decision", "", Choice: "keep"));
            CommandHandler.Execute(b, new("steward_decision", "", Choice: "keep"));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
