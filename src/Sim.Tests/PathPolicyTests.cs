using Sim.Cli;
using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class PathPolicyTests
{
    [Theory]
    [InlineData("grain", "strict")]
    [InlineData("trade", "strict")]
    [InlineData("craft", "strict")]
    [InlineData("smuggler", "lax")]
    public void PathsSetTheirPrioritiesThroughCommands(string path, string enforcement)
    {
        var s = SimulationTests.City();
        var treasury = s.Treasury;
        var policy = new HeadlessPolicy(path); policy.Initialize(s); policy.BeforeWeek(s);
        Assert.Equal(enforcement, s.Enforcement["memnu_meta"]);
        Assert.NotEmpty(s.CommandLog);
        if (path == "grain") Assert.True(s.Policies.PriceCaps.ContainsKey("bread"));
        if (path == "trade") Assert.Equal(.03, s.Policies.CustomsRate);
        if (path == "craft") Assert.Equal(.01, s.Policies.GuildRate);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.Equal(s.Treasury, replay.Treasury);
        Assert.Equal(s.Buildings.Count, replay.Buildings.Count);
        Assert.True(s.Treasury <= treasury);
    }
}
