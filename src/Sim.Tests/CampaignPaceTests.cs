using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Xunit;

namespace Sim.Tests;

public class CampaignPaceTests
{
    [Fact]
    public void TenYearsAgreeAcrossSpeeds()
    {
        var control = Run(1, 1);
        Assert.Equal(control, Run(6, 1));
        Assert.Equal(control, Run(6, 2));
        Assert.Equal(control, Run(6, 4));
    }

    private static string Run(int period, int speed)
    {
        var s = SimState.Create(SimulationTests.Data(), 1);
        var policy = new HeadlessPolicy("caretaker");
        policy.Initialize(s);
        var runner = new TickRunner();
        var clock = new WeekClock(period);
        int frames = 0;
        while (frames < 13000 && s.Week < 520 && !s.GameOver)
        {
            frames++;
            if (!clock.Step(0.25, speed, true)) continue;
            policy.BeforeWeek(s);
            s.Paused = false;
            Assert.True(runner.Advance(s));
        }
        Assert.Equal(520, s.Week);
        Assert.Equal(520 * 4 * period / speed, frames);
        return JsonSerializer.Serialize(s, Definitions.Json);
    }
}
