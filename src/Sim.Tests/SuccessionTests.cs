using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class SuccessionTests
{
    private static SimState Made(string background = "medrese", params string[] traits)
    {
        var s = SimulationTests.City();
        s.Reputation = 50;
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: background));
        foreach (var t in traits) CommandHandler.Execute(s, new("governor", "add", Choice: t));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        return s;
    }

    // Runs governor years until the first death (deterministic for a given seed).
    private static void UntilDeath(SimState s)
    {
        for (var i = 0; i < 52 * 120 && s.Governor.Generation == 0; i++) { s.Governor.Step(s); s.Week++; }
        Assert.Equal(1, s.Governor.Generation);
    }

    [Fact]
    public void BackgroundSetsAgeAndDeathGetsLikelierWithAge()
    {
        Assert.Equal(40, Made("medrese").Governor.Age);
        Assert.Equal(30, Made("sipahi").Governor.Age);
        Assert.Equal(.01, Governor.DeathChance(40), 9);
        Assert.True(Governor.DeathChance(60) > 4 * Governor.DeathChance(40));
        var s = Made("medrese");
        for (var i = 0; i < 52; i++) { s.Governor.Step(s); s.Week++; }
        Assert.True(s.Governor.Generation == 1 || s.Governor.Age == 41);
    }

    [Fact]
    public void DeathOpensTheOfficeAndAnAdultSonInheritsWithFewerPoints()
    {
        var s = Made("enderun", "comert", "gozupek");
        s.Governor.Age = 70;
        var h = s.Household;
        h.People.Add(new() { Id = h.NextId++, Name = "Osman", Sex = "m", Born = s.Year - 40, Father = h.Head, Traits = ["saglam"] });
        UntilDeath(s);
        var g = s.Governor;
        Assert.False(g.Locked);
        Assert.Empty(g.Picks);
        Assert.DoesNotContain(s.Modifiers, m => m.Id.StartsWith("governor:"));
        Assert.Single(g.Line);
        Assert.Contains(s.Notifications, n => n.Contains("öldü"));
        var fresh = SimulationTests.City();
        Assert.Equal("Halef yalnız vali öldüğünde seçilir.", fresh.Governor.Blocker(fresh, "heir", "ogul"));
        CommandHandler.Execute(s, new("governor", "heir", Choice: "ogul"));
        Assert.Equal(Governor.HeirBudget, g.PointsLeft);
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "diplomat"));
        Assert.NotNull(g.Blocker(s, "add", "comert"));
        var rep = s.Reputation;
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        Assert.True(g.Locked);
        // POL-59: the heir is a recorded son and keeps his own age.
        Assert.Equal(s.Household.Get(g.Heir)!.Age(s.Year), g.Age);
        Assert.Equal(rep + Governor.HeirReputation, s.Reputation);
    }

    [Fact]
    public void AYoungDeathLeavesNoHeirAndIstanbulAppointsIfNobodyChooses()
    {
        var s = Made("sipahi");
        s.Household = new();   // no family record: the rule before POL-59 (a young father has no grown son)
        s.Governor.Age = 20;
        s.Governor.Fate = new(7);
        for (var i = 0; i < 52 * 400 && s.Governor.Generation == 0; i++) { s.Governor.Age = Math.Min(s.Governor.Age, 36); s.Governor.Step(s); s.Week++; }
        Assert.Equal(1, s.Governor.Generation);
        Assert.Contains("yetişkin oğlu yok", s.Governor.Blocker(s, "heir", "ogul"));
        for (var i = 0; i < Governor.SetupWeeks; i++) { s.Governor.Step(s); s.Week++; }
        Assert.True(s.Governor.Locked);
        Assert.Equal("atama", s.Governor.Succession);
        Assert.Equal(Governor.AppointedAge, s.Governor.Age);
        Assert.Single(s.Governor.Picks);
    }

    [Fact]
    public void EarnedTitlesDieWithTheGovernor()
    {
        var s = Made("medrese");
        s.Pledge.Id = "pay"; s.Pledge.Result = "kept";
        s.War.Paid = 5;
        s.Governor.Step(s);
        Assert.Equal(["sozunun_eri", "savas_gazisi"], s.Governor.Gained);
        s.Governor.Age = 75;
        UntilDeath(s);
        CommandHandler.Execute(s, new("governor", "background", Choice: "levent"));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        s.Governor.Step(s);
        Assert.Empty(s.Governor.Gained);
        s.War.Paid += 5;
        s.Governor.Step(s);
        Assert.Equal(["savas_gazisi"], s.Governor.Gained);
    }

    [Fact]
    public void SuccessionSurvivesSaveAndDoesNotTouchTheSharedRandom()
    {
        var s = Made("medrese");
        var shared = s.Random.State;
        s.Governor.Age = 70;
        UntilDeath(s);
        Assert.Equal(shared, s.Random.State);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            for (var i = 0; i < 60; i++) { s.Governor.Step(s); s.Week++; b.Governor.Step(b); b.Week++; }
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.True(b.Governor.Locked);
        }
        finally { File.Delete(path); }
    }
}
