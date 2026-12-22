using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class MigrationMoodTests
{
    private static void StepAll(SimState s)
    {
        foreach (var (_, city) in s.Cities) city.Estates!.Step(s, city);
        s.Week++;
    }

    [Fact]
    public void RecordedMoveStirsBothCitiesOnceWithoutMovingPeople()
    {
        var s = SimulationTests.City();
        s.Network.Moves.Add(new Migration(s.Week, "bursa", "selanik", 20));
        var residents = s.Cities.ToDictionary(c => c.Key, c => c.Value.Residents);
        s.Week++;
        StepAll(s);
        var selanik = s.Cities["selanik"].Estates!.Migration;
        var bursa = s.Cities["bursa"].Estates!.Migration;
        Assert.Equal(-8, selanik["loncalar"], 9);
        Assert.Equal(4, selanik["tuccarlar"], 9);
        Assert.Equal(-8, bursa["ulema"], 9);
        Assert.Equal(-5, bursa["loncalar"], 9);
        Assert.False(s.Cities["istanbul"].Estates!.Migration.Any());
        Assert.Equal(residents, s.Cities.ToDictionary(c => c.Key, c => c.Value.Residents));
        var before = selanik["loncalar"];
        StepAll(s);
        Assert.Equal(before * LocalEstates.MigrationDecay, selanik["loncalar"], 9);
        Assert.True(LocalEstates.Reaction("loncalar", s.Cities["selanik"], "balanced", 20) < 0);
    }

    [Fact]
    public void MoodFadesOnceMigrationStops()
    {
        var s = SimulationTests.City();
        s.Network.Moves.Add(new Migration(s.Week, "bursa", "selanik", 25));
        s.Week++;
        for (var i = 0; i < 26; i++) StepAll(s);
        Assert.True(Math.Abs(s.Cities["selanik"].Estates!.Migration["loncalar"]) < 3);
        for (var i = 0; i < 100; i++) StepAll(s);
        Assert.Empty(s.Cities["selanik"].Estates!.Migration);
        Assert.Empty(s.Cities["bursa"].Estates!.Migration);
    }

    [Fact]
    public void SmallMovesStayQuiet()
    {
        var s = SimulationTests.City();
        for (var q = 0; q < 6; q++)
        {
            s.Network.Moves.Add(new Migration(s.Week, "bursa", "selanik", LocalEstates.SmallMove - 1));
            for (var i = 0; i < 13; i++) StepAll(s);
        }
        Assert.Empty(s.Cities["selanik"].Estates!.Migration);
        Assert.DoesNotContain(s.Notifications, n => n.Contains("kişi geldi"));
    }
}
