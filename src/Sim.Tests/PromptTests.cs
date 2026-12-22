using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// INT-10/25: every waiting political decision is reachable through Prompts, and an option runs
// exactly its commands; a blocked one changes nothing.
public class PromptTests
{
    private static string Snap(SimState s) => JsonSerializer.Serialize(s, Definitions.Json);

    [Fact]
    public void ACenturyOfPromptsIsAlwaysAnswerable()
    {
        var s = SimulationTests.City();
        s.Treasury = 5_000_000;
        var runner = new TickRunner();
        var seen = new HashSet<string>();
        for (var i = 0; i < 52 * 100 && !s.GameOver; i++)
        {
            if (s.PendingEvent != null) Sim.Events.EventEngine.Resolve(s, 0);
            foreach (var p in Prompts.All(s))
            {
                Assert.NotEmpty(p.Options);
                seen.Add(p.Key.Split(':')[0]);
                if (p.Options.FirstOrDefault(o => o.Blocker == null) is { } open)
                {
                    Prompts.Take(s, open);
                    Assert.False(Prompts.All(s).Any(x => x.Key == p.Key), p.Key + " / " + open.Label);
                }
            }
            // Keeps the city alive so the whole century of prompts is reached; this test is about plumbing.
            s.Treasury = Math.Max(s.Treasury, 5_000_000);
            s.Reputation = Math.Max(s.Reputation, 60);
            s.Paused = false;
            runner.Advance(s);
        }
        Assert.True(s.Week > 52 * 60, $"week {s.Week} over {s.GameOver} seen {string.Join(",", seen)}");
        Assert.Contains("war", seen);
        Assert.Contains("chain", seen);
        Assert.Contains("court", seen);
    }

    [Fact]
    public void ABlockedOptionChangesNothing()
    {
        var s = SimulationTests.City();
        var option = new PromptOption("x", [new("pause", Value: 1)], "Hazine yetersiz.");
        var before = Snap(s);
        Assert.Equal("Hazine yetersiz.", Assert.Throws<InvalidOperationException>(() => Prompts.Take(s, option)).Message);
        Assert.Equal(before, Snap(s));
    }

    [Fact]
    public void TheSuccessorIsChosenThroughOnePrompt()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "enderun"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Governor.Age = 80;
        for (var i = 0; i < 52 * 120 && s.Governor.Generation == 0; i++) { s.Governor.Step(s); s.Week++; }
        var heir = Assert.Single(Prompts.All(s), p => p.Key == "governor:heir");
        Prompts.Take(s, heir.Options.First(o => o.Blocker == null));
        Assert.NotEqual("pending", s.Governor.Succession);
        Assert.DoesNotContain(Prompts.All(s), p => p.Key == "governor:heir");
    }
}
