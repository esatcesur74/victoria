using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-68: rumours, their reach, denial and forgetting; the same rumour is charged once.
public class RumourTests
{
    private static SimState Made(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        s.Rumours.Seeded = true;
        return s;
    }

    private static void Weeks(SimState s, int weeks) { for (var i = 0; i < weeks; i++) { s.Rumours.Step(s); s.Week++; } }

    [Fact]
    public void QuarterNewsReachesGuildsAndThePoorAndPortNewsTheMerchantsAndLastsLonger()
    {
        var s = Made();
        s.Rumours.Spread(s, "vergi");
        s.Rumours.Spread(s, "veba");
        Assert.Equal(-Rumours.Sting, s.Rumours.Opinion(s.Week, "loncalar"));
        Assert.Equal(-Rumours.Sting, s.Rumours.Opinion(s.Week, "koyluler"));
        Assert.Equal(-Rumours.Sting, s.Rumours.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(-Rumours.Sting, s.Rumours.Opinion(s.Week, "frenk_konsolosluklari"));
        Assert.Equal(0, s.Rumours.Opinion(s.Week, "ulema"));
        Assert.Equal(60 - 2 * Rumours.StartReputation, s.Reputation);
        Weeks(s, Rumours.QuarterWeeks);
        Assert.Equal(0, s.Rumours.Opinion(s.Week, "loncalar"));
        Assert.Equal(-Rumours.Sting, s.Rumours.Opinion(s.Week, "tuccarlar"));
        Weeks(s, Rumours.PortWeeks - Rumours.QuarterWeeks);
        Assert.Equal(0, s.Rumours.Opinion(s.Week, "tuccarlar"));
    }

    [Fact]
    public void TheSameRumourIsChargedOnceWhileItIsRemembered()
    {
        var s = Made();
        Assert.True(s.Rumours.Spread(s, "kitlik"));
        Weeks(s, Rumours.QuarterWeeks + 1);
        Assert.False(s.Rumours.Spread(s, "kitlik"));
        Assert.Equal(60 - Rumours.StartReputation, s.Reputation);
        Assert.Equal(1, s.Rumours.Charged);
        s.Week += Rumours.MemoryWeeks;
        Assert.True(s.Rumours.Spread(s, "kitlik"));
    }

    [Fact]
    public void DenyingAFalseRumourEndsItAndDenyingATrueOneBackfires()
    {
        var s = Made();
        s.Rumours.Spread(s, "veba");
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("rumour:veba:"));
        var treasury = s.Treasury;
        Prompts.Take(s, card.Options[0]);
        Assert.Equal(treasury - Rumours.DenyCost, s.Treasury);
        Assert.Empty(s.Rumours.Live);
        Assert.Equal(60 - Rumours.StartReputation + Rumours.DenyReputation, s.Reputation);
        Assert.Equal("Böyle bir söylenti dolaşmıyor.", s.Rumours.Blocker(s, "veba"));

        var t = Made();
        t.Bribes.Deals.Add(new() { Id = 1, Estate = "tuccarlar", Choice = "accept", Amount = 500, Week = 0, State = "hidden" });
        Assert.True(Rumours.True(t, "rusvet"));
        t.Rumours.Spread(t, "rusvet");
        var risk = t.InspectionRisk;
        CommandHandler.Execute(t, new("rumour", Choice: "rusvet"));
        Assert.Single(t.Rumours.Live);
        Assert.Equal(60 - Rumours.StartReputation - Rumours.BackfireReputation, t.Reputation);
        Assert.Equal(risk + Rumours.BackfireRisk, t.InspectionRisk, 6);
    }

    [Fact]
    public void RumoursComeByThemselvesWithoutTouchingTheCityRandom()
    {
        var plain = SimState.Create(SimulationTests.Data(), 5);
        for (var i = 0; i < 520; i++) { plain.Rumours.Step(plain); plain.Week++; }
        Assert.Empty(plain.Rumours.Remembered);

        var s = Made(5);
        s.Rumours.Seeded = false;
        var state = s.Random.State;
        Weeks(s, 52 * 10);
        Assert.Equal(state, s.Random.State);
        Assert.NotEmpty(s.Rumours.Remembered);
        Assert.True(s.Rumours.Remembered.Count <= Rumours.Stories.Length);
    }

    [Fact]
    public void RumoursSurviveSaveAndLoad()
    {
        var s = Made();
        s.Rumours.Spread(s, "komplo");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Rumours, Definitions.Json), JsonSerializer.Serialize(b.Rumours, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
