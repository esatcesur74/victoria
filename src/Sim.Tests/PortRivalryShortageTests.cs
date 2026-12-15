using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-41: Chios' pull and a partner's demands meeting in the same week.
public class PortRivalryShortageTests
{
    private static SimState Strong()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 20000;
        s.Reputation = 50;
        s.Sakiz.Pull = 60;
        return s;
    }

    // Diplomacy runs before Chios inside the same governance step.
    private static void Week(SimState s)
    {
        s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week);
        s.Diplomacy.Step(s);
        s.Sakiz.Weekly(s);
        s.Week++;
    }

    private static void Breach(SimState s) =>
        s.Diplomacy.Treaties.Add(new Treaty { Partner = "amsterdam", Kind = "dutch_berth", State = "active",
            Start = s.Week + 1 - Diplomacy.Quarter, Until = s.Week + 90, Breaches = 1 });

    [Fact]
    public void ASanctionedRouteIsNotCutAgainByChios()
    {
        var s = Strong();
        s.Amsterdam.LastReceived = 0;
        Breach(s);
        Week(s);
        Assert.True(s.Diplomacy.Sanctioned("amsterdam", s.Week));
        Assert.Equal(Diplomacy.SanctionCapacity, s.Multiplier("route:amsterdam"), 6);
        Assert.Equal(s.Sakiz.Rivalry, s.Multiplier("route:venice"), 6);
    }

    [Fact]
    public void APactAndAVenetianGrainRequestInTheSameWeekBothHoldOnce()
    {
        var s = Strong();
        s.Venice.ShortWeeks = 14;
        s.Diplomacy.Influence["venice"] = 80;
        CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "sign"));
        var t = s.Diplomacy.Pitch(s, "venice", "grain_license");
        for (var i = 0; i < 2 * Diplomacy.TravelWeeks("venice") + 1; i++) Week(s);
        Assert.Equal("active", t.State);
        Assert.True(s.Sakiz.InPact(s.Week));
        Assert.Equal(1 - RivalPort.Band, s.Multiplier("route:venice"), 6);
        Assert.Single(s.Modifiers, m => m.Id == "rival:sakiz:venice");
        Assert.False(s.Diplomacy.Sanctioned("venice", s.Week));
    }

    [Fact]
    public void ChiosReturnsOnceTheSanctionIsLifted()
    {
        var s = Strong();
        s.Amsterdam.LastReceived = 0;
        Breach(s);
        Week(s);
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "compensate"));
        Week(s);
        Assert.Equal(s.Sakiz.Rivalry, s.Multiplier("route:amsterdam"), 6);
    }
}
