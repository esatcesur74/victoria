using Sim.Core;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// The ages: what they do to the city, what the governor may answer, and what stays when they are over.
public class AgesTests
{
    private static SimState In(string age, string stance = "", string city = "izmir_1600")
    {
        var s = EstateLoansTests.Started(city);
        s.Week = Ages.FirstWeek;
        (s.Ages.Now, s.Ages.Began, s.Ages.Asking, s.Ages.Deadline, s.Ages.Start) = (age, s.Week, "begin", s.Week + 8, s.Population);
        if (stance != "") Say(s, stance);
        return s;
    }

    private static void Say(SimState s, string answer) => CommandHandler.Execute(s, new("age", s.Ages.Now, Choice: answer));
    public static TheoryData<string> Every => [.. Ages.All.Select(a => a.Id)];

    [Fact]
    public void NoAgeComesInTheFirstYearsAndEachComesOnceBeforeAnyReturns()
    {
        var s = EstateLoansTests.Started();
        var seen = new List<string>();
        while (seen.Count < Ages.All.Length + 3)
        {
            var before = s.Ages.Now;
            s.Ages.Step(s);
            s.Week++;
            if (s.Ages.Now != before && s.Ages.Now != "") { Assert.True(s.Week >= Ages.FirstWeek); seen.Add(s.Ages.Now); }
        }
        Assert.Equal(Ages.All.Length, seen.Take(Ages.All.Length).Distinct().Count());
        Assert.NotEqual(seen[Ages.All.Length - 1], seen[Ages.All.Length]);
    }

    [Theory, MemberData(nameof(Every))]
    public void EveryAgeHurtsAndEveryStanceIsAWayOfItsOwn(string id)
    {
        var age = Ages.Of(id);
        Assert.Equal(3, age.Stances.Length);
        Assert.NotEmpty(age.Harm);
        Assert.All(age.Stances, x => { Assert.Contains(x.Felt, f => f.Points > 0); Assert.Contains(x.Felt, f => f.Points < 0 || x.Weekly < 0); });
        var marks = age.Stances.Select(x =>
        {
            var s = In(id, x.Id);
            Assert.False(s.Ages.Pending(s));
            return string.Join(",", new[] { "harvest", "trade", "production", "laws", "price", "work", "raid", "plague" }.Select(t => s.Ages.Factor(t).ToString("0.000"))) + s.Ages.Weekly(s);
        }).ToArray();
        Assert.Equal(3, marks.Distinct().Count());
    }

    [Fact]
    public void TheTimesReachTheFieldsTheYardAndTheCourt()
    {
        var plain = EstateLoansTests.Started();
        Assert.True(In("cold").Multiplier("harvest") < plain.Multiplier("harvest"));
        Assert.True(Statecraft.WorkPrice(In("silver")) > Statecraft.WorkPrice(plain));
        Assert.True(Statecraft.LawPace(In("smoke")) < Statecraft.LawPace(plain));
        Assert.True(Statecraft.Danger(In("corsairs"), "raid") > Statecraft.Danger(plain, "raid"));
    }

    [Fact]
    public void HalfWayTheGovernorMayChangeOnceOrPay()
    {
        var s = In("cold", "prayers");
        var mood = EstateSystem.Target(s, "ulema");
        s.Week = s.Ages.Began + Ages.Length / 2;
        s.Ages.Step(s);
        Assert.Equal(["hold", "ease", "barns", "ships"], s.Ages.Answers(s).Select(a => a.Id));
        var name = s.Reputation;
        Say(s, "barns");
        Assert.Equal(name - 1, s.Reputation, 3);
        Assert.True(EstateSystem.Target(s, "ulema") < mood);
        s.Ages.Step(s);
        Assert.False(s.Ages.Pending(s));

        s = In("cold", "prayers");
        s.Week = s.Ages.Began + Ages.Length / 2;
        s.Ages.Step(s);
        s.Treasury = 60_000;
        var harvest = s.Multiplier("harvest");
        Say(s, "ease");
        Assert.True(s.Multiplier("harvest") > harvest);
        Assert.True(s.Treasury < 60_000);
    }

    [Theory, MemberData(nameof(Every))]
    public void WhatTheCityMadeOfItStays(string id)
    {
        foreach (var met in new[] { true, false })
        {
            var age = Ages.Of(id);
            var s = In(id, age.Stances[0].Id);
            s.Ages.Turned = true;
            s.Week = s.Ages.Ends - 1;
            (s.Reputation, s.Treasury) = met ? (90, 200_000) : (20, 100);
            foreach (var e in s.Estates.Values) e.Satisfaction = met ? 80 : 20;
            s.Dangers.Levels["raid"] = met ? 3 : 0;
            s.Ages.Start = age.Aim.Kind == "people" ? s.Population * (met ? .5 : 2) : met ? -20 : 0;
            (s.Ages.Fed, s.Ages.Weeks) = (met ? 200 : 100, 200);
            foreach (var p in s.Abroad.Partners) s.Diplomacy.Adjust(p.Id, met ? 100 : -100);
            s.Ages.Step(s);
            Assert.Null(s.Ages.Current);
            Assert.Equal(met, Assert.Single(s.Ages.Past).Met);
            var legacy = met ? age.Good : age.Bad;
            Assert.Equal(legacy.Factor, s.Ages.Factor(legacy.Target), 6);
        }
    }

    [Theory, MemberData(nameof(EstateLoansTests.Cities), MemberType = typeof(EstateLoansTests))]
    public void TheCardsReadWellInEveryCity(string city)
    {
        foreach (var age in Ages.All)
        {
            var s = In(age.Id, "", city);
            var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("age:"));
            Assert.Equal(3, card.Options.Length);
            Assert.InRange(card.Text.Length, 120, 420);
            Assert.All(card.Options, o => Assert.InRange(o.Label.Split(" (")[0].Length, 5, 60));
            Prompts.Take(s, card.Options[1]);
            Assert.Equal(age.Stances[1].Id, s.Ages.Stance);
        }
    }

    [Fact]
    public void SilenceTakesTheCheapestWay()
    {
        var s = In("war");
        s.Week = s.Ages.Deadline - 1;
        s.Ages.Step(s);
        Assert.Equal("neutral", s.Ages.Stance);
    }
}
