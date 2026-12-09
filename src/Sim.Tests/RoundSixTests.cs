using Sim.Cli;
using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class RoundSixTests
{
    [Fact]
    public void GrainRestoresStandardTitheThroughReplayableCommand()
    {
        var s = SimulationTests.City();
        new HeadlessPolicy("grain").Initialize(s);
        Assert.Equal(.10, s.Policies.TitheRate);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.Equal(s.Policies.TitheRate, replay.Policies.TitheRate);
    }

    [Theory]
    [InlineData("lax", 4.875)]
    [InlineData("normal", 5)]
    [InlineData("strict", 5)]
    public void InspectionConcessionAppliesOnlyToLaxProhibitedExports(string enforcement, double loss)
    {
        var s = SimulationTests.City();
        s.Enforcement["memnu_meta"] = enforcement;
        s.Week = 51; s.InspectionRisk = 1;
        var random = s.Copy().Random;
        random.NextDouble();
        new RuleSystem().Step(s);
        Assert.Equal(60 - loss, s.Reputation);
        Assert.Equal(1, s.InspectionFindings);
        Assert.Equal(77, s.InspectionProbationUntil);
        Assert.Equal(random.NextDouble(), s.Random.NextDouble());
    }
}

