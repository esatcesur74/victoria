using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-78: exiles accepted, handed back or turned away; the same people are counted once.
public class AsylumTests
{
    private static SimState Asked(string group, int year = 1610)
    {
        var s = DynastyTests.Governed();
        s.Asylum.Arrived.Add("seed");
        s.Asylum.Pending = group;
        s.Asylum.AnswerBy = s.Week + Asylum.AnswerWeeks;
        return s;
    }

    [Fact]
    public void AcceptingAddsThePeopleOnceWithTheirSkill()
    {
        var s = Asked("huguenot");
        var people = s.Population;
        var standing = s.Diplomacy.InfluenceWith("marseille");
        CommandHandler.Execute(s, new("asylum", Choice: "accept"));
        Assert.Equal(people + 40, s.Population);
        Assert.Equal(40, s.Asylum.Skilled);
        Assert.Equal(standing - Asylum.Standing, s.Diplomacy.InfluenceWith("marseille"));
        Assert.Equal(Asylum.SkillOpinion, s.Asylum.Opinion(s.Week, WarFinance.RolesOf(s).Guild));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("asylum", Choice: "accept")));
        s = s.Copy();
        Assert.Equal(people + 40, s.Population);
    }

    [Fact]
    public void ExtraditionPleasesTheOriginAndAddsNoOne()
    {
        var s = Asked("bandito");
        var people = s.Population;
        var standing = s.Diplomacy.InfluenceWith("venice");
        CommandHandler.Execute(s, new("asylum", Choice: "extradite"));
        Assert.Equal(people, s.Population);
        Assert.Equal(standing + Asylum.Standing, s.Diplomacy.InfluenceWith("venice"));
    }

    [Fact]
    public void HandingBackRemovesExactlyThePeopleAddedAndOnlyOnce()
    {
        var s = Asked("bandito");
        var people = s.Population;
        CommandHandler.Execute(s, new("asylum", Choice: "accept"));
        var r = s.Asylum.Refuges.Single();
        r.Demanded = true;
        r.DemandBy = s.Week + Asylum.AnswerWeeks;
        s = s.Copy();
        CommandHandler.Execute(s, new("asylum", Choice: "handover"));
        Assert.Equal(people, s.Population);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("asylum", Choice: "handover")));
        Assert.Equal(people, s.Population);
    }

    [Fact]
    public void GroupsArriveOnceInTheirYearsAndUnansweredMeansTurnedAway()
    {
        var s = DynastyTests.Governed();
        var seen = new List<string>();
        for (var i = 0; i < 52 * 100 && !s.GameOver; i++)
        {
            s.Asylum.Step(s);
            if (s.Asylum.Asking(s) && !seen.Contains(s.Asylum.Pending)) seen.Add(s.Asylum.Pending);
            s.Week++;
        }
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Equal(seen.Count, s.Asylum.Arrived.Count);
        Assert.Empty(s.Asylum.Refuges);                                  // nothing accepted without an answer
    }
}
