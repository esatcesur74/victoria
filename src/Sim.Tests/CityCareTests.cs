using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Fewer letters, and a city that wears out when its governor never opens the Build and Council pages.
public class CityCareTests
{
    private static SimState Started(string city = "izmir_1600", ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("governor", "background", Choice: Governor.Backgrounds[0].Id));
        CommandHandler.Execute(s, new("governor", "name", Choice: "Ahmed"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static void Weeks(SimState s, int weeks)
    {
        for (var i = 0; i < weeks && !s.GameOver; i++)
        {
            s.Paused = false;
            if (s.PendingEvent is not null) CommandHandler.Execute(s, new("event_option", Value: 0));
            new TickRunner().Advance(s);
        }
    }

    [Fact]
    public void AYearWithoutBuildingTakesAPartOfTheHarvestAndAnOrderMendsIt()
    {
        var s = Started();
        Weeks(s, 1);
        Assert.Equal(1, s.Care.Factor("harvest"));
        Weeks(s, 52 - CityCare.Notice);
        Assert.InRange(s.Care.WorkDue(s)!.Value, 1, CityCare.Notice);
        Assert.Equal(0, s.Care.Worn);
        Weeks(s, CityCare.Notice);
        Assert.Equal(1, s.Care.Worn);
        Assert.Equal(1 - CityCare.Wear, s.Care.Factor("harvest"), 6);
        Assert.Equal(1, s.Care.Factor("trade"));
        s.Treasury = 200_000;
        var def = s.Works.Shortages(s).First(x => Sim.Economy.CityWorks.Funders.Any(f => s.Works.Blocker(s, x.DefId, f) is null)).DefId;
        CommandHandler.Execute(s, new("build", def, Choice: Sim.Economy.CityWorks.Funders.First(f => s.Works.Blocker(s, def, f) is null)));
        Assert.Equal(0, s.Care.Worn);
        Assert.Equal(1, s.Care.Factor("harvest"));
    }

    [Fact]
    public void ACouncilWithNothingToDoIsFeltByEveryEstateUntilItIsUsed()
    {
        var s = Started();
        Weeks(s, 54);
        Assert.Equal(1, s.Care.Unheard);
        Assert.Equal(CityCare.Forgotten, s.Care.Opinion);
        var before = EstateSystem.Target(s, s.Estates.Keys.First());
        var topic = Sim.Economy.CityWorks.Studies.First(x => s.Works.StudyBlocker(s, x.Id) is null).Id;
        CommandHandler.Execute(s, new("study", topic));
        Assert.Equal(0, s.Care.Opinion);
        Assert.NotEqual(before, EstateSystem.Target(s, s.Estates.Keys.First()));
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("istanbul_1600"), InlineData("london_1600")]
    public void LettersComeAtMostAboutEveryMonth(string city)
    {
        var s = Started(city);
        var seen = new HashSet<string>();
        for (var i = 0; i < 156 && !s.GameOver; i++)
        {
            Weeks(s, 1);
            foreach (var p in Prompts.All(s)) if (p.Key.Split(':')[0] is not ("venture" or "family")) seen.Add(p.Key);
        }
        Assert.InRange(seen.Count / (s.Week / 52.0), 2, 13);
    }

    [Fact]
    public void WithoutTheConstructionStartNothingWearsOut()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        Weeks(s, 110);
        Assert.Equal(0, s.Care.Worn + s.Care.Unheard);
        Assert.True(s.Docket.Free(s));
    }
}
