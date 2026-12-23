using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class WeekClockTests
{
    [Theory]
    [InlineData(1, 6)]
    [InlineData(2, 3)]
    [InlineData(4, 1.5)]
    public void ExactWeek(int speed, double seconds)
    {
        var clock = new WeekClock(6);
        Assert.False(clock.Step(seconds / 2, speed, true));
        Assert.True(clock.Step(seconds / 2, speed, true));
        Assert.False(clock.Step(0, speed, true));
    }

    [Fact]
    public void PauseKeepsProgressAndLoadClearsIt()
    {
        var clock = new WeekClock(6);
        Assert.False(clock.Step(2, 1, true));
        Assert.False(clock.Step(90, 4, false));
        Assert.True(clock.Step(1, 4, true));
        Assert.False(clock.Step(5, 1, true));
        clock.Reset();
        Assert.False(clock.Step(1, 1, true));
    }

    [Fact]
    public void LargeFrameDoesNotSkipAnInterveningDecision()
    {
        var clock = new WeekClock(6);
        Assert.True(clock.Step(3, 4, true));
        Assert.False(clock.Step(5, 4, false));
        Assert.True(clock.Step(0, 4, true));
        Assert.False(clock.Step(0, 4, true));
    }

    [Fact]
    public void ProgressFollowsTheWeekAndStopsWithThePause()
    {
        var clock = new WeekClock(6);
        clock.Step(3, 1, true);
        Assert.Equal(.5, clock.Progress, 9);
        clock.Step(3, 1, false);
        Assert.Equal(.5, clock.Progress, 9);
        clock.Step(3, 1, true);
        Assert.Equal(0, clock.Progress, 9);
        clock.Step(1, 1, true);
        clock.Reset();
        Assert.Equal(0, clock.Progress);
    }
}
