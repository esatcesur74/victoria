using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PoliticsReportTests
{
    [Fact]
    public void SwitchingTheLayerOffMatchesAnOlderSave()
    {
        var s = SimulationTests.City();
        Assert.True(PoliticalLayer.Enabled(s));
        PoliticalLayer.Disable(s);
        Assert.False(PoliticalLayer.Enabled(s));
        Assert.All(s.Cities.Values, c => Assert.Null(c.Estates));
        Assert.Null(s.Venice.Estates);
        Assert.False(s.Diplomacy.Envoys);
    }

    [Fact]
    public void ARowHasOneValuePerColumnInBothModes()
    {
        foreach (var on in new[] { true, false })
        {
            var policy = new HeadlessPolicy("regional");
            var s = PoliticsReport.Start(SimulationTests.City().Defs, 7, on, policy);
            var tally = new PoliticsReport.Tally();
            var runner = new TickRunner();
            for (var i = 0; i < 26; i++) PoliticsReport.Week(s, runner, policy, on, tally);
            Assert.Equal(PoliticsReport.Header.Split(',').Length, PoliticsReport.Row(s, 7, on, tally).Split(',').Length);
        }
    }

    [Fact]
    public void ResumingFromAMidRunSaveMatchesTheUninterruptedRun()
    {
        var defs = SimulationTests.City().Defs;
        var policy = new HeadlessPolicy("regional");
        var straight = PoliticsReport.Start(defs, 3, true, policy);
        var resumed = PoliticsReport.Start(defs, 3, true, policy);
        var tally = new PoliticsReport.Tally();
        var runner = new TickRunner();
        for (var i = 0; i < 52; i++) PoliticsReport.Week(resumed, runner, policy, true, tally);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(resumed, path);
            resumed = SaveGame.Read(defs, path);
        }
        finally { File.Delete(path); }
        runner = new TickRunner();
        for (var i = 0; i < 52; i++) PoliticsReport.Week(resumed, runner, policy, true, tally);
        runner = new TickRunner();
        for (var i = 0; i < 104; i++) PoliticsReport.Week(straight, runner, policy, true, tally);
        Assert.Equal(JsonSerializer.Serialize(straight, Definitions.Json), JsonSerializer.Serialize(resumed, Definitions.Json));
    }
}
