using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DiplomaticRepairTests
{
    // A Dutch berth treaty one quarter in, already breached once, with no cotton this quarter.
    private static SimState Revoked()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        Assert.True(s.Diplomacy.RepairOffers);
        s.Diplomacy.Treaties.Add(new Treaty { Partner = "amsterdam", Kind = "dutch_berth", State = "active",
            Start = s.Week + 1 - Diplomacy.Quarter, Until = s.Week + 90, Breaches = 1 });
        s.Amsterdam.LastReceived = 0;
        Step(s, 1);
        Assert.Equal("revoked", s.Diplomacy.Treaties.Single().State);
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Diplomacy.Step(s); s.Week++; }
    }

    [Fact]
    public void ARevokedTreatyLeavesATimedRepairOffer()
    {
        var s = Revoked();
        var r = DiplomaticRepair.Open(s, "amsterdam")!;
        Assert.Equal(s.Week + DiplomaticRepair.Window, r.Deadline);
        Assert.Null(DiplomaticRepair.Open(s, "venice"));
        Step(s, DiplomaticRepair.Window);
        Assert.Equal("lapsed", r.State);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "repair")));
    }

    [Fact]
    public void RepairRestoresOnlyThatPartnerInQuarterlySteps()
    {
        var s = Revoked();
        var amsterdam = s.Diplomacy.InfluenceWith("amsterdam");
        var venice = s.Diplomacy.InfluenceWith("venice");
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "repair"));
        Assert.Equal(treasury - DiplomaticRepair.Cost, s.Treasury);
        Step(s, Diplomacy.Quarter);
        Assert.Equal(amsterdam + DiplomaticRepair.Step, s.Diplomacy.InfluenceWith("amsterdam"));
        Step(s, 3 * Diplomacy.Quarter + 20);
        Assert.Equal(amsterdam + DiplomaticRepair.Installments * DiplomaticRepair.Step, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.Equal(venice, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal("done", s.Diplomacy.Repairs.Single().State);
    }

    [Fact]
    public void ReloadingDoesNotPayAnInstallmentTwice()
    {
        var a = Revoked();
        CommandHandler.Execute(a, new("diplomacy", "amsterdam", Choice: "repair"));
        Step(a, Diplomacy.Quarter);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal(1, b.Diplomacy.Repairs.Single().Paid);
            Step(a, 60); Step(b, 60);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Equal(DiplomaticRepair.Installments, b.Diplomacy.Repairs.Single().Paid);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OlderSavesRevokeWithoutAnOffer()
    {
        var s = SimulationTests.City();
        s.Diplomacy.RepairOffers = false;
        s.Week = (1612 - s.StartYear) * 52;
        s.Diplomacy.Treaties.Add(new Treaty { Partner = "amsterdam", Kind = "dutch_berth", State = "active",
            Start = s.Week + 1 - Diplomacy.Quarter, Until = s.Week + 90, Breaches = 1 });
        Step(s, 1);
        Assert.Empty(s.Diplomacy.Repairs);
    }
}
