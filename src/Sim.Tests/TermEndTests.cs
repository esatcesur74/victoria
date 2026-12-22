using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-42: what is open when the governor leaves is handed over once.
public class TermEndTests
{
    private static SimState WithOpenBusiness()
    {
        var s = SimulationTests.City();
        for (var i = 1; i <= 7; i++) { s.Relief.PortShortage = i; s.Petitions.Step(s); s.Week++; }
        CommandHandler.Execute(s, new("pledge", "", Choice: "pay"));
        Assert.Single(s.Petitions.Items, p => p.State == "open");
        return s;
    }

    private static void Dismiss(SimState s)
    {
        s.Reputation = 5;
        new GovernanceSystem().Step(s);
        Assert.True(s.Dismissed);
    }

    [Fact]
    public void DismissalHandsOverOpenPetitionsAndPledgesWithoutEffect()
    {
        var s = WithOpenBusiness();
        var effects = s.Petitions.Effects.Count;
        Dismiss(s);
        Assert.All(s.Petitions.Items, p => Assert.Equal(TermEnd.HandedOver, p.State));
        Assert.Equal(TermEnd.HandedOver, s.Pledge.Result);
        Assert.Equal(effects, s.Petitions.Effects.Count);
        Assert.Equal(0, s.Pledge.Opinion(s.Week, "yeniceri"));
        Assert.Equal(0, TermEnd.Close(s));
        Assert.Single(s.Notifications, n => n.Contains("halefe devredildi"));
    }

    [Fact]
    public void ThePeriodEndClosesOnceAndFreePlayKeepsOneLegacy()
    {
        var s = WithOpenBusiness();
        s.Week = (s.EndYear - s.StartYear) * 52;
        GovernanceSystem.FinishPeriod(s);
        var first = s.FinalScore!;
        Assert.Equal(TermEnd.HandedOver, s.Pledge.Result);
        CommandHandler.Execute(s, new("free_play"));
        Assert.False(s.GameOver);
        // Free play ends in dismissal: the score is recomputed and the legacy applied once.
        Dismiss(s);
        var ending = s.Focus.Ending!;
        Assert.Equal(1, CountOf(s.FinalScore!.Story, ending.Title));
        Assert.Equal(1, CountOf(first.Story, ending.Title));
        Assert.Equal((long)Math.Round(GovernanceSystem.Score(s).Total * ending.Multiplier), s.FinalScore.Total);
        Assert.Single(s.Notifications, n => n.Contains("halefe devredildi"));
    }

    [Fact]
    public void AHandedOverTermSurvivesAReload()
    {
        var a = WithOpenBusiness();
        Dismiss(a);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal(0, TermEnd.Close(b));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    private static int CountOf(string text, string part) => (text.Length - text.Replace(part, "").Length) / part.Length;
}
