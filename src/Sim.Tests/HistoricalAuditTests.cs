using Sim.Core;
using Sim.Events;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// QA-04: in alternative history events stay in their windows, shifted only by their own schedule,
// and the decisions that rest on an event (the Cretan War calendar) move with it.
public class HistoricalAuditTests
{
    private static SimState Alternative(ulong seed, int years)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("event_mode", Choice: "alternative", Value: years));
        EventEngine.PrepareSchedules(s);
        return s;
    }

    [Fact]
    public void EventsFireOnlyInsideTheirShiftedWindows()
    {
        for (ulong seed = 1; seed <= 4; seed++)
        {
            var s = Alternative(seed, 10);
            var runner = new TickRunner();
            while (s.Year < s.EndYear && !s.GameOver)
            {
                if (s.PendingEvent is { } id)
                {
                    var e = s.Defs.Events[id];
                    var shift = e.Historical && s.EventSchedules.TryGetValue(id, out var sc) ? sc.YearShift : 0;
                    Assert.False(e.Historical && s.EventSchedules[id].Skipped, $"{id} was skipped but fired");
                    Assert.InRange(Math.Abs(shift), 0, 10);
                    if (e.DateWindow.Length == 2)
                        Assert.InRange(s.Year - shift, int.Parse(e.DateWindow[0][..4]), int.Parse(e.DateWindow[1][..4]));
                    s.PendingEvent = null;
                }
                s.Paused = false;
                if (!runner.Advance(s) && s.PendingEvent == null) break;
            }
        }
    }

    [Fact]
    public void TheCretanWarDecisionsMoveWithTheWar()
    {
        var s = Enumerable.Range(1, 40).Select(i => Alternative((ulong)i, 10))
            .First(x => x.EventSchedules.TryGetValue("crete_war", out var c) && !c.Skipped && c.YearShift >= 3);
        var shift = s.EventSchedules["crete_war"].YearShift;
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Week = (WarYears.FromYear - s.StartYear) * 52;
        for (var i = 0; i < 52 * shift - 1; i++, s.Week++) { s.War.Step(s); Assert.Null(s.War.Pending); }   // no war before the war
        for (var i = 0; i < 104 && s.War.Pending == null; i++, s.Week++) s.War.Step(s);
        Assert.NotNull(s.War.Pending);
        Assert.True(s.Year >= WarYears.FromYear + shift);
    }
}
