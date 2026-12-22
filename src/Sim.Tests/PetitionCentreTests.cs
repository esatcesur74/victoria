using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-58: a joint petition that ends badly goes to the centre; settling or easing closes it,
// and no step draws a second estate penalty for the same grievance.
public class PetitionCentreTests
{
    private static SimState Escalated()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000; s.Reputation = 50;
        for (var i = 0; i < 40 && s.Petitions.Complaint("bread") == null; i++)
        {
            s.Relief.PortShortage = s.Relief.InlandShortage = 5;
            s.Petitions.Step(s); s.Week++;
        }
        Assert.NotNull(s.Petitions.Complaint("bread"));
        Assert.Contains(s.Petitions.Items, p => p.District == Petitions.Joint && p.State == "lapsed");
        return s;
    }

    [Fact]
    public void ALapsedJointPetitionGoesToTheCentreWithOnePenaltyOnly()
    {
        var s = Escalated();
        Assert.Single(s.Petitions.Effects);
        Assert.Single(s.Petitions.Escalations);
    }

    [Fact]
    public void SettlingClosesWithoutAnyNewPenalty()
    {
        var s = Escalated();
        var rep = s.Reputation; var effects = s.Petitions.Effects.Count; var cash = s.Treasury;
        CommandHandler.Execute(s, new("petition_centre", "bread"));
        Assert.Equal("settled", s.Petitions.Escalations.Single().State);
        Assert.Equal(Petitions.SettleCost, cash - s.Treasury);
        Assert.Equal(rep, s.Reputation);
        Assert.Equal(effects, s.Petitions.Effects.Count);
        Assert.Equal("Merkezde bekleyen şikâyet yok.", s.Petitions.CentreBlocker(s, "bread"));
    }

    [Fact]
    public void EasingClosesItAndSilenceDrawsOneReprimand()
    {
        var eased = Escalated();
        for (var i = 0; i < Petitions.CalmToClose; i++) { eased.Relief.PortShortage = eased.Relief.InlandShortage = 0; eased.Petitions.Step(eased); eased.Week++; }
        Assert.Equal("resolved", eased.Petitions.Escalations.Single().State);

        var silent = Escalated();
        var rep = silent.Reputation; var effects = silent.Petitions.Effects.Count;
        for (var i = 0; i < Petitions.CentreWeeks + 30; i++)
        {
            silent.Relief.PortShortage = silent.Relief.InlandShortage = 5;
            silent.Petitions.Step(silent); silent.Week++;
            if (silent.Petitions.Escalations[0].State != "open") break;
        }
        Assert.Equal("reprimanded", silent.Petitions.Escalations[0].State);
        Assert.Equal(rep - Petitions.Reprimand, silent.Reputation);
        // The petition's quiet period outlasts the centre's deadline, so no new estate penalty appears.
        Assert.Equal(effects, silent.Petitions.Effects.Count);
    }

    [Fact]
    public void DistrictPetitionsAndOldSavesNeverEscalate()
    {
        var s = SimulationTests.City();
        s.Petitions.Escalate = false;
        for (var i = 0; i < 40; i++) { s.Relief.PortShortage = s.Relief.InlandShortage = 5; s.Petitions.Step(s); s.Week++; }
        Assert.Empty(s.Petitions.Escalations);
        var d = SimulationTests.City();
        for (var i = 0; i < 30; i++) { d.Relief.PortShortage = 5; d.Petitions.Step(d); d.Week++; }
        Assert.Empty(d.Petitions.Escalations);
    }
}
