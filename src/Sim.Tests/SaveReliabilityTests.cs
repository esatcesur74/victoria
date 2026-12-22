using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// INT-07: half writes, corrupt files and the backup.
public class SaveReliabilityTests
{
    private static (SimState S, string Path) Saved(int weeks)
    {
        var s = SimulationTests.City();
        var runner = new TickRunner();
        for (var i = 0; i < weeks; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "int07-" + Guid.NewGuid().ToString("N"), "save.json");
        SaveGame.Write(s, path);
        return (s, path);
    }

    [Fact]
    public void TheSecondWriteKeepsTheFirstAsBackup()
    {
        var (s, path) = Saved(5);
        var first = File.ReadAllText(path);
        Assert.False(File.Exists(SaveGame.Backup(path)));
        s.Week += 1;
        SaveGame.Write(s, path);
        Assert.Equal(first, File.ReadAllText(SaveGame.Backup(path)));
    }

    [Theory]
    [InlineData("truncated")]
    [InlineData("garbage")]
    [InlineData("missing")]
    public void ACorruptSaveFallsBackToThePreviousOne(string damage)
    {
        var (s, path) = Saved(5);
        var week = s.Week;
        s.Week += 3;
        SaveGame.Write(s, path);
        var text = File.ReadAllText(path);
        if (damage == "truncated") File.WriteAllText(path, text[..(text.Length / 2)]);
        else if (damage == "garbage") File.WriteAllText(path, "{ not json");
        else File.Delete(path);
        var back = SaveGame.ReadOrBackup(SimulationTests.Data(), path, out var fromBackup);
        Assert.True(fromBackup);
        Assert.Equal(week, back.Week);
    }

    [Fact]
    public void AnUnfinishedTemporaryFileNeverReplacesTheSave()
    {
        var (s, path) = Saved(5);
        File.WriteAllText(path + ".tmp", "{ half");
        var back = SaveGame.ReadOrBackup(SimulationTests.Data(), path, out var fromBackup);
        Assert.False(fromBackup);
        Assert.Equal(s.Week, back.Week);
    }

    [Fact]
    public void AnotherCitysSaveIsRefusedNotReplaced()
    {
        var (s, path) = Saved(2);
        SaveGame.Write(s, path);
        var venice = Definitions.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "data"), "venice_1600");
        Assert.Throws<InvalidDataException>(() => SaveGame.ReadOrBackup(venice, path, out _));
    }

    [Fact]
    public void TheSavesCityIsKnownBeforeLoading()
    {
        var (_, path) = Saved(1);
        Assert.Equal("izmir_1600", SaveGame.CityOf(path));
        var root = System.IO.Path.Combine(AppContext.BaseDirectory, "data");
        var venice = SimState.Create(Definitions.Load(root, "venice_1600"), 3);
        SaveGame.Write(venice, path);
        Assert.Equal("venice_1600", SaveGame.CityOf(path));
        Assert.Equal("venice_1600", SaveGame.Read(Definitions.Load(root, SaveGame.CityOf(path)), path).CityId);
    }

    [Fact]
    public void IronModeSurvivesSaveAndLoad()
    {
        var (s, path) = Saved(0);
        CommandHandler.Execute(s, new("mode", Choice: "iron"));
        SaveGame.Write(s, path);
        Assert.Equal("iron", SaveGame.Read(SimulationTests.Data(), path).Mode);
    }
}
