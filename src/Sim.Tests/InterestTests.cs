using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-70: declaration of wealth, recusal and review; the purse stays apart from the treasury.
public class InterestTests
{
    private static SimState Made(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        s.Household.Ties.Clear();
        s.Household.Purse = 5000;
        return s;
    }

    private static void ToDeclaration(SimState s)
    {
        while (!s.Interests.Pending(s)) { s.Interests.Step(s); s.Week++; }
    }

    private static void Bribe(SimState s, string estate, long amount) =>
        s.Bribes.Deals.Add(new() { Id = s.Bribes.Deals.Count + 1, Estate = estate, Choice = "accept", Amount = amount, Week = s.Week, State = "hidden" });

    [Fact]
    public void ACleanFullDeclarationEarnsReputationAndTouchesNoMoney()
    {
        var s = Made();
        ToDeclaration(s);
        var treasury = s.Treasury;
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("declare:"));
        Assert.Equal(2, card.Options.Length);
        Prompts.Take(s, card.Options[0]);
        Assert.Equal(60 + Interests.HonestReputation, s.Reputation);
        Assert.Equal(5000, s.Interests.LastDeclared);
        Assert.Equal(5000, s.Household.Purse);
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal("Bekleyen mal bildirimi yok.", s.Interests.Blocker(s, "full"));
    }

    [Fact]
    public void ConfessingHiddenBribesReturnsTheMoneyFromThePurseAndEndsTheirExposure()
    {
        var s = Made();
        Bribe(s, "tuccarlar", 800);
        ToDeclaration(s);
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("declare", Choice: "full"));
        Assert.Equal(4200, s.Household.Purse);
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal(0, s.Bribes.Hidden);
        s.Bribes.Expose(s);
        Assert.Equal(0, s.Bribes.Strikes);
        Assert.Equal(60, s.Reputation);
    }

    [Fact]
    public void AShortDeclarationCostsMoreWhenTheInspectorFindsTheBribes()
    {
        var s = Made();
        Bribe(s, "tuccarlar", 800);
        ToDeclaration(s);
        CommandHandler.Execute(s, new("declare", Choice: "short"));
        Assert.Equal(4200, s.Interests.LastDeclared);
        s.Interests.Review(s);
        Assert.Equal(60 - Interests.ConcealReputation, s.Reputation);
        s.Interests.Review(s);
        Assert.Equal(60 - Interests.ConcealReputation, s.Reputation);   // charged once

        var t = Made();
        ToDeclaration(t);
        for (var i = 0; i < Interests.AnswerWeeks; i++) { t.Interests.Step(t); t.Week++; }
        Assert.False(t.Interests.Pending(t));
        Assert.Equal(60, t.Reputation);   // unanswered: filed as recorded, no penalty without bribes
    }

    [Fact]
    public void RulingForAFamilyTiedEstateLeavesAMarkUnlessTheGovernorRecuses()
    {
        var s = Made();
        s.Household.Ties.Add(new() { Estate = "tuccarlar", Amount = 4 });
        s.Bribes.Seeded = true;
        s.Bribes.Pending = new() { Id = 1, Estate = "tuccarlar", Favour = "ihale", Amount = 500, Deadline = s.Week + 8 };
        var card = Prompts.All(s).Single(p => p.Key == "bribe:1");
        Assert.Equal(4, card.Options.Length);
        Prompts.Take(s, card.Options[3]);   // recuse
        Assert.Equal("refuse", s.Bribes.Deals.Single().Choice);
        Assert.Empty(s.Interests.Conflicts);
        Assert.Equal(1, s.Interests.Recusals);

        s.Bribes.Pending = new() { Id = 2, Estate = "tuccarlar", Favour = "ihale", Amount = 500, Deadline = s.Week + 8 };
        CommandHandler.Execute(s, new("bribe", Choice: "accept"));
        CommandHandler.Execute(s, new("office", "emin", Choice: Offices.Loyal));
        Assert.Equal(2, s.Interests.Conflicts.Count);
        s.Interests.Review(s);
        Assert.Equal(60 - 2 * Interests.ConflictReputation, s.Reputation);
        s.Interests.Review(s);
        Assert.Equal(60 - 2 * Interests.ConflictReputation, s.Reputation);

        var x = Made();
        x.Bribes.Pending = new() { Id = 3, Estate = "ulema", Favour = "ihale", Amount = 500, Deadline = x.Week + 8 };
        Assert.Equal("Bu kararda çıkar çatışması yok.", x.Interests.RecuseBlocker(x, "bribe"));
    }

    [Fact]
    public void RecusingAnAutonomyDemandLetsTheKadiBargain()
    {
        var s = Made();
        s.Household.Ties.Add(new() { Estate = "tuccarlar", Amount = 4 });
        s.Autonomy.Seeded = true;
        s.Autonomy.Open = new() { Id = 1, Estate = "tuccarlar", Kind = "vergi", Deadline = s.Week + 8 };
        CommandHandler.Execute(s, new("recuse", Choice: "autonomy"));
        Assert.Equal("bargain", s.Autonomy.History.Single().Answer);
        Assert.Empty(s.Interests.Conflicts);
    }

    [Fact]
    public void DeclarationsSurviveSaveAndLoad()
    {
        var s = Made();
        Bribe(s, "ulema", 300);
        ToDeclaration(s);
        CommandHandler.Execute(s, new("declare", Choice: "short"));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Interests, Definitions.Json), JsonSerializer.Serialize(b.Interests, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
