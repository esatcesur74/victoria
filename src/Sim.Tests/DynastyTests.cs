using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-71: dynastic marriage pacts with houses outside the city, tied to the sovereign's leave.
public class DynastyTests
{
    internal static SimState Governed(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        return s;
    }

    internal static Person Child(SimState s, string sex, int age = 20)
    {
        var h = s.Household;
        var p = new Person { Id = h.NextId++, Name = sex == "m" ? "Ali" : "Ayşe", Sex = sex, Born = s.Year - age, Father = h.Head, Mother = h.Governor!.Spouse };
        h.People.Add(p);
        return p;
    }

    [Fact]
    public void APactNeedsTheSovereignsLeaveAndAnUnmarriedChild()
    {
        var s = Governed();
        var son = Child(s, "m");
        s.Reputation = 50;
        Assert.Contains("Babıâli", s.Dynasty.Blocker(s, "giray", $"{son.Id}"));
        s.Reputation = 65;
        Assert.Null(s.Dynasty.Blocker(s, "giray", $"{son.Id}"));
        Assert.NotNull(s.Dynasty.Blocker(s, "nassau", $"{son.Id}"));      // not a house of this realm
        Assert.NotNull(s.Dynasty.Blocker(s, "giray", $"{s.Household.Head}"));
        var purse = s.Household.Purse;
        CommandHandler.Execute(s, new("dynasty", "giray", Choice: $"{son.Id}"));
        Assert.Equal(purse + Dynasty.Dowry, s.Household.Purse);
        var bride = s.Household.Get(son.Spouse)!;
        Assert.Equal("dis:giray", bride.House);
        Assert.Empty(s.Household.Ties);                                   // apart from local family ties
        Assert.NotNull(s.Dynasty.Blocker(s, "giray", $"{son.Id}"));
        Assert.NotNull(s.Dynasty.Blocker(s, "eflak", $"{son.Id}"));      // already married
    }

    [Fact]
    public void ADaughtersPactRaisesThePartnerAndBreakingCostsMore()
    {
        var s = Governed();
        var daughter = Child(s, "f");
        s.Reputation = 70;
        s.Household.Purse = 1000;
        var standing = s.Diplomacy.InfluenceWith("venice");
        CommandHandler.Execute(s, new("dynasty", "venedik_soylu", Choice: $"{daughter.Id}"));
        Assert.Equal(1000 - Dynasty.Dowry, s.Household.Purse);
        Assert.Equal(standing + Dynasty.Standing, s.Diplomacy.InfluenceWith("venice"));
        s = s.Copy();
        CommandHandler.Execute(s, new("dynasty", "venedik_soylu", Choice: "end"));
        Assert.Equal(standing - Dynasty.BreakStanding, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(70 - Dynasty.BreakReputation, s.Reputation);
        Assert.Empty(s.Dynasty.Live);
    }

    [Fact]
    public void ThePactEndsWithTheLeaveTheChildOrTheBloodline()
    {
        var s = Governed();
        s.Reputation = 70;
        var a = Child(s, "m"); var b = Child(s, "m", 22); var c = Child(s, "m", 24);
        CommandHandler.Execute(s, new("dynasty", "giray", Choice: $"{a.Id}"));
        CommandHandler.Execute(s, new("dynasty", "eflak", Choice: $"{b.Id}"));
        s.Week = 51;
        s.Dynasty.Step(s);
        Assert.Equal(Household.StartPurse + 2 * Dynasty.Dowry + 2 * Dynasty.Gift, s.Household.Purse);   // yearly gift
        a.Died = s.Year;
        s.Dynasty.Step(s);
        Assert.Equal("eş öldü", s.Dynasty.Pacts.Single(p => p.House == "giray").Reason);
        s.Reputation = 40;                                               // below the leave less the margin
        s.Dynasty.Step(s);
        Assert.Contains("izni geri aldı", s.Dynasty.Pacts.Single(p => p.House == "eflak").Reason);

        s.Reputation = 70;
        CommandHandler.Execute(s, new("dynasty", "venedik_soylu", Choice: $"{c.Id}"));
        s.Household.Head = c.Id;                                         // the son succeeds: the pact passes on
        s.Dynasty.Step(s);
        Assert.Single(s.Dynasty.Live);
        var outsider = new Person { Id = s.Household.NextId++, Name = "Mehmed", Born = s.Year - 40 };
        s.Household.People.Add(outsider);
        s.Household.Head = outsider.Id;                                  // an outsider takes the office
        s.Dynasty.Step(s);
        Assert.Empty(s.Dynasty.Live);
        Assert.Equal("veraset kesildi", s.Dynasty.Pacts.Last().Reason);
    }
}
