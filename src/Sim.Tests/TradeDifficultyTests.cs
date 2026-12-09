using Sim.Cli;
using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class TradeDifficultyTests
{
    [Theory]
    [InlineData("trade", 117)]
    [InlineData("grain", 40)]
    [InlineData("craft", 45)]
    [InlineData("smuggler", 0)]
    public void WeeklyOfficeCostsFollowChosenEnforcementWithoutChangingTreatyRates(string policy, long cost)
    {
        var s = SimulationTests.City();
        new HeadlessPolicy(policy).Initialize(s);
        var treasury = s.Treasury;
        var random = s.Random.State;
        for (var week = 0; week < 3; week++) new RuleSystem().Step(s);
        Assert.Equal(treasury - cost * 3, s.Treasury);
        Assert.Equal(random, s.Random.State);
        CommandHandler.Execute(s, new("customs", Value: .2));
        Assert.Equal(.03, TradeSystem.CustomsRate(s, s.Routes.First(r => r.Id == "venice")));
    }
}
