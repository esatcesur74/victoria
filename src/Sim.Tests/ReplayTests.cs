using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// INT-08: the same seed and commands give the same city whether the run is continuous or
// resumed from a save in between (game speed only changes how often Advance is called).
public class ReplayTests
{
    private static void Run(SimState s, int from, int to)
    {
        var runner = new TickRunner();
        while (s.Week < to && !s.GameOver)
        {
            if (s.PendingEvent != null) Sim.Events.EventEngine.Resolve(s, 0);
            if (s.Week == 30 && s.PendingEvent == null) CommandHandler.Execute(s, new("price_cap", "bread", 3));
            s.Paused = false;
            runner.Advance(s);
        }
    }

    private static string Snap(SimState s) => JsonSerializer.Serialize(s, Definitions.Json);

    [Theory]
    [InlineData("izmir_1600")]
    [InlineData("venice_1600")]
    public void ContinuousAndResumedRunsMatch(string city)
    {
        var defs = Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city);
        var a = SimState.Create(defs, 99);
        Run(a, 0, 156);
        var b = SimState.Create(defs, 99);
        Run(b, 0, 70);
        var path = Path.GetTempFileName();
        try { SaveGame.Write(b, path); b = SaveGame.Read(defs, path); }
        finally { File.Delete(path); }
        Run(b, 70, 156);
        Assert.Equal(a.Week, b.Week);
        Assert.Equal(Snap(a), Snap(b));
    }
}
