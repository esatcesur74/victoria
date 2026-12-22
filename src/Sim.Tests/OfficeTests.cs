using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-69: merit against loyalty in appointments: agenda time, inspection, removal.
public class OfficeTests
{
    private static SimState Made(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        s.InspectionRisk = .1;
        return s;
    }

    private static void FillAll(SimState s, string kind) { foreach (var p in Offices.Posts) CommandHandler.Execute(s, new("office", p.Id, Choice: kind)); }

    [Fact]
    public void MeritShortensTheAgendaAndLowersRiskWhileLoyaltySlowsItAndPleasesThePatron()
    {
        var merit = Made(); var loyal = Made(); var empty = Made();
        FillAll(merit, Offices.Merit);
        FillAll(loyal, Offices.Loyal);
        Assert.Equal(20, empty.Offices.Weeks(20));
        Assert.Equal((int)Math.Round(20 * Math.Pow(Offices.MeritPace, 3)), merit.Offices.Weeks(20));
        Assert.Equal((int)Math.Round(20 * Math.Pow(Offices.LoyalPace, 3)), loyal.Offices.Weeks(20));
        Assert.True(merit.Offices.Weeks(20) < empty.Offices.Weeks(20) && empty.Offices.Weeks(20) < loyal.Offices.Weeks(20));
        merit.Offices.Step(merit); loyal.Offices.Step(loyal);
        Assert.Equal(.1 + 3 * Offices.MeritRisk, merit.InspectionRisk, 9);
        Assert.Equal(.1 + 3 * Offices.LoyalRisk, loyal.InspectionRisk, 9);
        var patron = loyal.Offices.Holders[0].Estate;
        Assert.Equal(3 * Offices.Patronage, loyal.Offices.Opinion(loyal.Week, patron));
        Assert.All(merit.Estates.Keys, e => Assert.Equal(0, merit.Offices.Opinion(merit.Week, e)));
    }

    [Fact]
    public void ALoyalOfficialComesFromTheFamilyTheGovernorMarriedInto()
    {
        var s = Made();
        s.Household.Ties.Clear();
        s.Household.Ties.Add(new() { Estate = "yeniceri", Amount = 4 });
        CommandHandler.Execute(s, new("office", "emin", Choice: Offices.Loyal));
        Assert.Equal("yeniceri", s.Offices.Holder("emin")!.Estate);
        Assert.Equal("Makam dolu; önce görevden al.", s.Offices.Blocker(s, "emin", Offices.Merit));
        Assert.Equal("Böyle bir makam yok.", s.Offices.Blocker(s, "vezir", Offices.Merit));
    }

    [Fact]
    public void DismissingALoyalOfficialAngersHisPatronAndAMeritOneDoesNot()
    {
        var s = Made();
        CommandHandler.Execute(s, new("office", "naib", Choice: Offices.Loyal));
        CommandHandler.Execute(s, new("office", "muhtesib", Choice: Offices.Merit));
        var patron = s.Offices.Holder("naib")!.Estate;
        CommandHandler.Execute(s, new("office", "naib", Choice: "dismiss"));
        Assert.Equal(-Offices.DismissAnger, s.Offices.Opinion(s.Week, patron));
        Assert.Equal(0, s.Offices.Opinion(s.Week + Offices.AngerWeeks, patron));
        CommandHandler.Execute(s, new("office", "muhtesib", Choice: "dismiss"));
        Assert.Single(s.Offices.Marks);
        Assert.Equal("Bu makam zaten boş.", s.Offices.Blocker(s, "muhtesib", "dismiss"));
    }

    [Fact]
    public void AnInspectionRemovesCorruptLoyalOfficialsOnceAndNeverMeritOnes()
    {
        var removed = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var s = Made(seed);
            CommandHandler.Execute(s, new("office", "naib", Choice: Offices.Loyal));
            CommandHandler.Execute(s, new("office", "emin", Choice: Offices.Loyal));
            CommandHandler.Execute(s, new("office", "muhtesib", Choice: Offices.Merit));
            s.Offices.Inspect(s);
            var gone = s.Offices.Removed;
            Assert.Equal(60 - gone * Offices.FoundReputation, s.Reputation);
            Assert.NotNull(s.Offices.Holder("muhtesib"));
            Assert.Equal(3 - gone, s.Offices.Holders.Count);
            removed += gone;
            var rep = s.Reputation;
            foreach (var h in s.Offices.Holders.Where(h => h.Kind == Offices.Loyal).ToList()) s.Offices.Holders.Remove(h);
            s.Offices.Inspect(s);
            Assert.Equal(rep, s.Reputation);
        }
        Assert.InRange(removed, 5, 35);
    }

    [Fact]
    public void TheAgendaUsesTheOfficesAndOfficialsSurviveSaveAndLoad()
    {
        var s = Made();
        FillAll(s, Offices.Merit);
        var focus = s.Focus.All.FirstOrDefault(f => s.Focus.Blocker(s, f) == null);
        Assert.NotNull(focus);
        s.Focus.Start(s, focus.Id);
        Assert.Equal(s.Offices.Weeks(s.Governor.AgendaWeeks(focus.Weeks)), s.Focus.DoneWeek - s.Week);
        Assert.True(s.Focus.DoneWeek - s.Week <= s.Governor.AgendaWeeks(focus.Weeks));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Offices, Definitions.Json), JsonSerializer.Serialize(b.Offices, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
