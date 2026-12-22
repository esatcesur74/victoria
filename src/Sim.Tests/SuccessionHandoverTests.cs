using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-49: after a governor's death (f3d647b) open business passes to the successor once,
// city debts stay, and the result is the same after a save and reload.
public class SuccessionHandoverTests
{
    private static SimState WithBusiness()
    {
        var s = SimulationTests.City();
        s.Reputation = 60;
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        for (var i = 1; i <= 7; i++) { s.Relief.PortShortage = i; s.Petitions.Step(s); s.Week++; }
        CommandHandler.Execute(s, new("pledge", "", Choice: "pay"));
        s.Debt = 1234;
        return s;
    }

    private static void Kill(SimState s)
    {
        s.Governor.Age = 95;
        for (var i = 0; i < 52 * 20 && s.Governor.Generation == 0; i++) { s.Governor.Step(s); s.Week++; }
        Assert.Equal(1, s.Governor.Generation);
    }

    [Fact]
    public void DeathHandsOverThePledgeButKeepsCityBusinessAndDebt()
    {
        var s = WithBusiness();
        var petitions = s.Petitions.Items.Count(p => p.State == "open");
        Kill(s);
        Assert.Equal(TermEnd.HandedOver, s.Pledge.Result);
        Assert.Equal(petitions, s.Petitions.Items.Count(p => p.State == "open"));
        Assert.Equal(1234, s.Debt);
        var rep = s.Reputation;
        s.Pledge.Step(s);
        Assert.Equal(rep, s.Reputation);
        Assert.Equal(TermEnd.HandedOver, s.Pledge.Result);
    }

    [Fact]
    public void AWarPromptDoesNotLapseWhileTheOfficeIsEmpty()
    {
        var s = WithBusiness();
        Kill(s);
        s.War.Pending = new() { Key = "levy:1645", Event = "levy", Deadline = s.Week + 1, Cost = 400 };
        Assert.Equal(1, TermEnd.Succession(s, s.Governor.SetupUntil));
        Assert.True(s.War.Pending.Deadline > s.Governor.SetupUntil);
        for (var i = 0; i < Governor.SetupWeeks; i++) { s.War.Step(s); s.Governor.Step(s); s.Week++; }
        Assert.NotNull(s.War.Pending);
        Assert.True(s.Governor.Locked);
        CommandHandler.Execute(s, new("war_event", "", Choice: "spread"));
        Assert.Contains("levy:1645", s.War.Done);
    }

    [Fact]
    public void HandoverSurvivesReloadAndADismissalLaterClosesOnce()
    {
        var s = WithBusiness();
        Kill(s);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(TermEnd.HandedOver, b.Pledge.Result);
            Assert.Equal(1234, b.Debt);
            for (var i = 0; i < 10; i++) { s.Governor.Step(s); s.Week++; b.Governor.Step(b); b.Week++; }
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            var closed = TermEnd.Close(b);
            Assert.Equal(0, TermEnd.Close(b));
            Assert.True(closed >= 1);
        }
        finally { File.Delete(path); }
    }
}
