using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PetitionTests
{
    private static void Week(SimState s, int portShortage)
    {
        s.Relief.PortShortage = portShortage;
        s.Petitions.Step(s);
        s.Week++;
    }

    [Fact]
    public void LongShortageRaisesOnePetitionNotOneAWeek()
    {
        var s = SimulationTests.City();
        for (var i = 1; i <= 7; i++) Week(s, i);
        Assert.Single(s.Petitions.Items);
        var p = s.Petitions.Items[0];
        Assert.Equal(("port", "bread", "open"), (p.District, p.Kind, p.State));
        Assert.DoesNotContain(s.Petitions.Items, x => x.District == "inland");
    }

    [Fact]
    public void PetitionClosesByItselfWhenBreadReturns()
    {
        var s = SimulationTests.City();
        for (var i = 1; i <= 4; i++) Week(s, i);
        Week(s, 0);
        Week(s, 0);
        Assert.Equal("resolved", s.Petitions.Items.Single().State);
        Assert.Equal(0, s.Petitions.Opinion(s.Week, "ulema"));
        // The same grievance waits out a quiet period before it can be raised again.
        for (var i = 1; i <= 6; i++) Week(s, i);
        Assert.Single(s.Petitions.Items);
    }

    [Fact]
    public void PromisesAndSilenceMoveUlemaOpinion()
    {
        var kept = SimulationTests.City();
        for (var i = 1; i <= 4; i++) Week(kept, i);
        var broken = kept.Copy();
        var silent = kept.Copy();
        CommandHandler.Execute(kept, new("petition", "port:bread", Choice: "promise"));
        CommandHandler.Execute(broken, new("petition", "port:bread", Choice: "promise"));
        Week(kept, 0); Week(kept, 0);
        for (var i = 0; i < Petitions.Window; i++) { Week(broken, 5 + i); Week(silent, 5 + i); }
        Assert.Equal(3, kept.Petitions.Opinion(kept.Week, "ulema"));
        Assert.Equal(-6, broken.Petitions.Opinion(broken.Week, "ulema"));
        Assert.Equal(-4, silent.Petitions.Opinion(silent.Week, "ulema"));
        Assert.Equal("lapsed", silent.Petitions.Items.Single().State);
        silent.Week += Petitions.Memory;
        Assert.Equal(0, silent.Petitions.Opinion(silent.Week, "ulema"));
    }

    [Fact]
    public void JobLossesRaiseAGuildPetition()
    {
        var s = SimulationTests.City();
        for (var i = 0; i < 13; i++) Week(s, 0);
        foreach (var pop in s.Pops.Where(p => p.District == "port")) pop.WorkerRatio = 0;
        for (var i = 0; i < 4; i++) Week(s, 0);
        var p = s.Petitions.Open("port", "jobs");
        Assert.NotNull(p);
        CommandHandler.Execute(s, new("petition", "port:jobs", Choice: "dismiss"));
        Assert.Equal(-4, s.Petitions.Opinion(s.Week, "loncalar"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("petition", "port:jobs", Choice: "dismiss")));
    }

    [Fact]
    public void OlderSavesRaiseNoPetitionsAndOpenOnesSurviveSave()
    {
        var old = SimulationTests.City();
        old.Petitions = new();
        for (var i = 1; i <= 6; i++) Week(old, i);
        Assert.Empty(old.Petitions.Items);
        var a = SimulationTests.City();
        for (var i = 1; i <= 4; i++) Week(a, i);
        var path = Path.Combine(Path.GetTempPath(), "petition-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            foreach (var s in new[] { a, b }) { CommandHandler.Execute(s, new("petition", "port:bread", Choice: "promise")); for (var i = 0; i < 9; i++) Week(s, 5); }
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    private static void Both(SimState s, int port, int inland)
    {
        s.Relief.PortShortage = port; s.Relief.InlandShortage = inland;
        s.Petitions.Step(s); s.Week++;
    }

    [Fact]
    public void TwoDistrictsWithTheSameShortageSendOneJointPetition()
    {
        var s = SimulationTests.City();
        for (var i = 1; i <= 6; i++) Both(s, i, i);
        var open = s.Petitions.Items.Where(p => p.State == "open").ToList();
        Assert.Equal(("both", "bread"), (open.Single().District, open.Single().Kind));
        Assert.Contains(s.Notifications, n => n.Contains("ortak dilekçe"));
    }

    [Fact]
    public void AnOpenDistrictPetitionFoldsIntoTheJointOneWithoutAPenalty()
    {
        var s = SimulationTests.City();
        for (var i = 1; i <= 4; i++) Both(s, i, 0);
        CommandHandler.Execute(s, new("petition", "port:bread", Choice: "promise"));
        for (var i = 1; i <= 4; i++) Both(s, 4 + i, i);
        Assert.Equal("merged", s.Petitions.Items.Single(p => p.District == "port").State);
        var joint = s.Petitions.Open("both", "bread")!;
        Assert.True(joint.Promised);
        Assert.Equal(0, s.Petitions.Opinion(s.Week, "ulema"));
    }

    [Fact]
    public void EarlyReliefAndALapsedJointPetitionDifferAndPenaliseOnce()
    {
        var early = SimulationTests.City();
        for (var i = 1; i <= 4; i++) Both(early, i, i);
        var late = early.Copy();
        CommandHandler.Execute(early, new("petition", "both:bread", Choice: "promise"));
        Both(early, 0, 0); Both(early, 0, 0);
        Assert.Equal("resolved", early.Petitions.Items.Single(p => p.District == "both").State);
        Assert.Equal(5, early.Petitions.Opinion(early.Week, "ulema"));

        for (var i = 0; i < Petitions.JointWindow; i++) Both(late, 5 + i, 5 + i);
        Assert.Equal("lapsed", late.Petitions.Items.Single(p => p.District == "both").State);
        Assert.Equal(-6, late.Petitions.Opinion(late.Week, "ulema"));
        Assert.Single(late.Petitions.Effects);
        // The districts stay quiet after the joint petition, so no second penalty follows.
        Both(late, 20, 20);
        Assert.DoesNotContain(late.Petitions.Items, p => p.State == "open");
    }
}
