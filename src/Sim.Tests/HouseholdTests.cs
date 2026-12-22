using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-59: the governor's family.
public class HouseholdTests
{
    private static SimState Made(ulong seed = 42, string background = "medrese")
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: background));
        CommandHandler.Execute(s, new("governor", "confirm"));
        return s;
    }

    private static void Years(SimState s, int years, Action<SimState>? each = null)
    {
        for (var i = 0; i < years * 52 && !s.GameOver; i++)
        {
            each?.Invoke(s);
            s.Governor.Step(s);
            s.Week++;
        }
    }

    [Fact]
    public void AGovernorArrivesWithTheFamilyHeAlreadyHas()
    {
        var s = Made();
        var h = s.Household;
        var head = h.Governor!;
        Assert.Equal(s.Governor.Name, head.Name);
        Assert.Equal(s.Governor.Age, head.Age(s.Year));
        var wife = h.Get(head.Spouse)!;
        Assert.Equal("f", wife.Sex);
        Assert.NotEqual("", wife.House);
        Assert.All(h.Children(head.Id), c => Assert.Equal(wife.Id, c.Mother));
        Assert.Equal(Household.StartPurse, h.Purse);
        Assert.Equal(Household.MerchantPurse, Made(42, "tuccar_ailesi").Household.Purse);
    }

    [Fact]
    public void TheSameSeedMakesTheSameFamilyAndTheCityDrawsNothingFromIt()
    {
        var a = Made(7); var b = Made(7);
        Years(a, 30); Years(b, 30);
        Assert.Equal(JsonSerializer.Serialize(a.Household, Definitions.Json), JsonSerializer.Serialize(b.Household, Definitions.Json));
        var plain = SimState.Create(SimulationTests.Data(), 7);
        Assert.Equal(plain.Random.State, a.Random.State);
    }

    [Fact]
    public void FamiliesGrowAndChildrenDieOverACentury()
    {
        var born = 0; var died = 0;
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var s = Made(seed);
            Years(s, 60);
            born += s.Household.People.Count(p => p.Mother != 0);
            died += s.Household.People.Count(p => p.Mother != 0 && !p.Alive && p.Age(s.Year) < 5);
        }
        Assert.InRange(born, 30, 400);
        Assert.InRange(died, 3, born / 2);
    }

    [Fact]
    public void ADaughtersSuitorIsAcceptedOnceAndTiesTheFamily()
    {
        var found = false;
        for (ulong seed = 1; seed <= 20 && !found; seed++)
        {
            var c = Made(seed);
            for (var w = 0; w < 52 * 30 && !found; w++)
            {
                c.Governor.Step(c); c.Week++;
                if (c.Household.Proposal is not { } bid) continue;
                found = true;
                var suitor = bid.Suitors[0];
                var purse = c.Household.Purse;
                var before = c.Household.Opinion(c, suitor.Estate);
                CommandHandler.Execute(c, new("family", "accept", Choice: suitor.Estate));
                Assert.Null(c.Household.Proposal);
                Assert.Equal(purse + suitor.Gift, c.Household.Purse);
                Assert.Equal(before + Household.TieAmount, c.Household.Opinion(c, suitor.Estate));
                Assert.ThrowsAny<Exception>(() => CommandHandler.Execute(c, new("family", "accept", Choice: suitor.Estate)));
            }
        }
        Assert.True(found);
    }

    [Fact]
    public void ASonsProposalIsScoredAndAGiftOnlyPaidOnAcceptance()
    {
        var s = Made();
        var h = s.Household;
        var head = h.Governor!;
        // a widower governor looks for a new wife
        h.Get(head.Spouse)!.Died = s.Year;
        head.Spouse = 0;
        var estate = s.Estates.Keys.First();
        Assert.True(h.Acceptance(s, head, estate, 1500) > h.Acceptance(s, head, estate, 500));
        s.Reputation = 90;
        var high = h.Acceptance(s, head, estate, 500);
        s.Reputation = 20;
        Assert.True(h.Acceptance(s, head, estate, 500) < high);
        Assert.Equal("Geçersiz hediye.", h.Blocker(s, "propose", $"{head.Id}:{estate}", 777));
        s.Reputation = 100;
        h.Purse = 10_000;
        CommandHandler.Execute(s, new("family", "propose", 1500, $"{head.Id}:{estate}"));
        if (head.Spouse != 0)
        {
            Assert.Equal(10_000 - 1500, h.Purse);
            Assert.Equal(estate, h.Get(head.Spouse)!.House);
        }
        else
        {
            Assert.Equal(10_000, h.Purse);
            Assert.NotNull(h.Blocker(s, "propose", $"{head.Id}:{estate}", 500));
        }
    }

    [Fact]
    public void BetterTreatmentSavesMoreAndCostsOnce()
    {
        int Survivors(int level)
        {
            var alive = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var s = Made(seed);
                var h = s.Household;
                var kid = h.Children(h.Head).FirstOrDefault(c => c.Alive) ?? h.Get(h.Governor!.Spouse)!;
                h.Illnesses.Add(new() { Person = kid.Id, Name = "humma", Deadline = s.Week + 4 });
                h.Purse = 5000;
                CommandHandler.Execute(s, new("family", "treat", Choice: $"{kid.Id}:{level}"));
                Assert.Equal(5000 - Household.Treatments[level].Cost, h.Purse);
                Assert.Empty(h.Illnesses);
                if (kid.Alive) alive++;
            }
            return alive;
        }
        Assert.True(Survivors(2) > Survivors(0));
    }

    [Fact]
    public void UpbringingGivesTheChosenTrait()
    {
        var s = Made();
        var h = s.Household;
        var kid = h.People.First(p => p.Id != h.Head && p.House == "") ;
        h.Growing.Add(new() { Person = kid.Id, Event = "hoca", Deadline = s.Week + 8 });
        h.Purse = 1000;
        CommandHandler.Execute(s, new("family", "raise", Choice: $"{kid.Id}:A"));
        Assert.Contains("zeki", kid.Traits);
        Assert.Equal(700, h.Purse);
        Assert.Empty(h.Growing);
    }

    [Fact]
    public void TiesHalveForASonAndEndForAnAppointeeAndDutiesNeverPass()
    {
        foreach (var choice in new[] { "ogul", "atama" })
        {
            var s = Made(11);
            var h = s.Household;
            var estate = s.Estates.Keys.First();
            h.Ties.Add(new() { Estate = estate, Amount = 4, Person = h.Head });
            s.Governor.Mediations = 4;
            s.Governor.Age = 75;
            Years(s, 1);
            for (var i = 0; i < 52 * 60 && s.Governor.Generation == 0; i++) { s.Governor.Step(s); s.Week++; }
            Assert.Equal(1, s.Governor.Generation);
            if (choice == "ogul" && s.Governor.Blocker(s, "heir", "ogul") != null) continue;
            CommandHandler.Execute(s, new("governor", "heir", Choice: choice));
            if (choice == "atama" || s.Governor.Background == "") CommandHandler.Execute(s, new("governor", "background", Choice: "sipahi"));
            CommandHandler.Execute(s, new("governor", "confirm"));
            Assert.Equal(0, s.Governor.Mediations);
            var tie = h.Ties.Where(t => t.Estate == estate).Sum(t => t.Amount);
            Assert.Equal(choice == "ogul" ? 2 : 0, tie);
            if (choice == "atama") Assert.Equal(s.Governor.Name, h.Governor!.Name);
        }
    }

    [Fact]
    public void TheFamilySurvivesSaveAndLoad()
    {
        var s = Made(5);
        Years(s, 20);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Household, Definitions.Json), JsonSerializer.Serialize(b.Household, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }

    [Fact]
    public void AnUnconfirmedGovernorHasNoFamily()
    {
        var s = SimulationTests.City();
        Assert.False(s.Household.Active);
        Assert.Equal(0, s.Household.Opinion(s, "ulema"));
    }
}
