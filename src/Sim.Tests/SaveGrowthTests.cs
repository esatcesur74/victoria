using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class SaveGrowthTests
{
    private static SimState Busy(int commands)
    {
        var s = SimulationTests.City();
        for (var i = 0; i < commands; i++) s.CommandLog.Add(new(0, new("price_cap", "bread", i)));
        return s;
    }

    private static string Text(SimState s) => JsonSerializer.Serialize(s, Definitions.Json);

    [Fact]
    public void SaveKeepsTheNewestCommandsAndLeavesTheCityAlone()
    {
        var s = Busy(5000);
        GovernanceSystem.Checkpoint(s);
        var before = Text(s);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(s, path);
            Assert.Equal(before, Text(SaveGame.Read(s.Defs, path)));
            SaveGame.Write(s, path, SaveGame.CommandsKept);
            Assert.Equal(before, Text(s));
            var loaded = SaveGame.Read(s.Defs, path);
            Assert.Equal(s.CommandLog.TakeLast(SaveGame.CommandsKept), loaded.CommandLog);
            Assert.Equal(s.ReviewCheckpointJson, loaded.ReviewCheckpointJson);
            loaded.CommandLog = s.CommandLog;
            Assert.Equal(before, Text(loaded));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CopyIsWholeAndSeparate()
    {
        var s = Busy(50);
        GovernanceSystem.Checkpoint(s);
        var before = Text(s);
        var copy = s.Copy();
        Assert.Equal(before, Text(copy));
        copy.CommandLog.Clear();
        Assert.Equal(before, Text(s));
    }

    [Fact]
    public void ReviewCheckpointDoesNotCarryTheLogButReturningKeepsIt()
    {
        var s = Busy(300);
        GovernanceSystem.Checkpoint(s);
        var length = s.ReviewCheckpointJson!.Length;
        s.CommandLog.AddRange(Busy(3000).CommandLog);
        GovernanceSystem.Checkpoint(s);
        Assert.Equal(length, s.ReviewCheckpointJson!.Length);
        var kept = s.CommandLog.Count;
        s.CommandLog.Add(new(s.Week + 5, new("pause", Value: 1)));
        s.Mode = "normal"; s.Dismissed = true;
        GovernanceSystem.RestoreReview(s);
        Assert.Equal(kept, s.CommandLog.Count);
        Assert.False(s.Dismissed);
    }
}
