using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Xunit;

namespace Sim.Tests;

// The affairs register: every command it offers is a real command, every action either runs or
// is refused with the simulation's own refusal, and no command is left without a way to reach it.
public class AffairsTests
{
    private static void Exercise(SimState s)
    {
        var affairs = Affairs.All(s);
        Assert.NotEmpty(affairs);
        Assert.Equal(affairs.Count, affairs.Select(a => a.Id).Distinct().Count());
        foreach (var a in affairs)
            foreach (var act in a.Actions)
            {
                var copy = s.Copy();
                try { CommandHandler.Execute(copy, act.Command); }
                catch (InvalidOperationException e) { Assert.DoesNotContain("Bilinmeyen komut", e.Message); }
            }
    }

    [Theory]
    [InlineData("izmir_1600")]
    [InlineData("venice_1600")]
    [InlineData("amsterdam_1600")]
    [InlineData("london_1600")]
    [InlineData("lisbon_1600")]
    [InlineData("seville_1600")]
    [InlineData("paris_1600")]
    [InlineData("agra_1600")]
    [InlineData("beijing_1600")]
    [InlineData("osaka_1600")]
    [InlineData("malacca_1600")]
    [InlineData("manila_1600")]
    [InlineData("timbuktu_1600")]
    [InlineData("mexico_1600")]
    [InlineData("isfahan_1600")]
    [InlineData("surat_1600")]
    public void EveryActionRunsOrIsRefusedAtTheStartAndAfterTwoYears(string city)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 42);
        Exercise(s);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        var runner = new TickRunner();
        for (var i = 0; i < 104 && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
        Assert.True(s.Week >= 100 || s.GameOver);
        Exercise(s);
    }

    [Fact]
    public void EveryCommandHasAWayIntoTheGame()
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "src", "Sim"))) root = Path.GetDirectoryName(root)!;
        string Read(string dir) => string.Join("\n", Directory.GetFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var handler = File.ReadAllText(Path.Combine(root, "src", "Sim", "Core", "CommandHandler.cs"));
        var reached = Read("game") + File.ReadAllText(Path.Combine(root, "src", "Sim", "Politics", "Prompts.cs")) + File.ReadAllText(Path.Combine(root, "src", "Sim", "Integration", "Affairs.cs"));
        var missing = Regex.Matches(handler, "case \"([a-z_-]+)\"").Select(m => m.Groups[1].Value).Distinct()
            .Where(c => !reached.Contains($"\"{c}\"")).ToList();
        Assert.Empty(missing);
    }
}
