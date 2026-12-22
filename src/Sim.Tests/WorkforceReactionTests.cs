using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-46: graduation inside a district and migration across the city wall are told apart.
public class WorkforceReactionTests
{
    [Fact]
    public void GraduationAndArrivalOfTheSameSizeMoveSupportDifferently()
    {
        var grad = SimulationTests.City();
        grad.Labour.React(grad, new("w1-port-grad", "graduation", "port", 20));
        var arr = SimulationTests.City();
        arr.Labour.React(arr, new("w1-port-arr", "arrival", "port", 20));
        Assert.Equal(4, grad.Labour.Opinion(grad.Week, "loncalar"));
        Assert.Equal(0, grad.Labour.Opinion(grad.Week, "tuccarlar"));
        Assert.Equal(-4, arr.Labour.Opinion(arr.Week, "loncalar"));
        Assert.Equal(2, arr.Labour.Opinion(arr.Week, "tuccarlar"));
        Assert.Equal(0, grad.Labour.Opinion(grad.Week + 1 + WorkforceReactions.Weeks, "loncalar"));
    }

    [Fact]
    public void ANewWorkerIsNotCountedTwiceByPolitics()
    {
        var s = SimulationTests.City();
        var pops = JsonSerializer.Serialize(s.Pops, Definitions.Json);
        var population = s.Population;
        var e = new WorkforceEvent("w1-port-grad", "graduation", "port", 12);
        Assert.True(s.Labour.React(s, e));
        Assert.False(s.Labour.React(s, e));
        new EstateSystem().Step(s);
        Assert.Equal(population, s.Population);
        Assert.Equal(pops, JsonSerializer.Serialize(s.Pops, Definitions.Json));
        Assert.Equal(2, s.Labour.Opinion(s.Week, "loncalar"));
    }

    [Fact]
    public void SmallMovesAndOlderSavesStayQuiet()
    {
        var s = SimulationTests.City();
        s.Labour.React(s, new("w1", "arrival", "inland", WorkforceReactions.Small - 1));
        Assert.Equal(0, s.Labour.Opinion(s.Week, "loncalar"));
        s.Labour.Enabled = false;
        Assert.False(s.Labour.React(s, new("w2", "arrival", "inland", 50)));
    }

    [Fact]
    public void AnsweredMovesSurviveAReload()
    {
        var a = SimulationTests.City();
        a.Labour.React(a, new("w1", "departure", "inland", 30));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.False(b.Labour.React(b, new("w1", "departure", "inland", 30)));
            Assert.Equal(-4, b.Labour.Opinion(b.Week, "ulema"));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
