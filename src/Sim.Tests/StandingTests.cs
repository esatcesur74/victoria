using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Letters that come too often can be left to a clerk, who wants his pay and sooner or later more than that.
public class StandingTests
{
    private static SimState Old()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        (s.Week, s.Treasury) = (700, 300_000);
        return s;
    }

    private static void Do(SimState s, string kind, string choice) => CommandHandler.Execute(s, new("standing", kind, Choice: choice));

    private static void Whisper(SimState s) => s.Rumours.Live.Add(new() { Id = Rumours.Stories[1].Id, Started = s.Week, Until = s.Week + 10 });

    [Fact]
    public void AClerkLearnsInFiveYears()
    {
        var s = Old();
        s.Week = 100;
        Assert.Throws<InvalidOperationException>(() => Do(s, "rumour", "0"));
        s.Week = 700;
        Do(s, "rumour", "0");
        Assert.Throws<InvalidOperationException>(() => Do(s, "war", "0"));
        Assert.Throws<InvalidOperationException>(() => Do(s, "court", "0"));
        Assert.Throws<InvalidOperationException>(() => Do(s, "lawsuit", "leave"));
    }

    [Fact]
    public void HeAnswersTheLetterWithoutTheGovernor()
    {
        var s = Old();
        Whisper(s);
        var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("rumour"));
        Assert.True(Standing.Fits(card));
        Do(s, "rumour", "0");
        var (log, cash) = (s.CommandLog.Count, s.Treasury);
        s.Standing.Step(s);
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("rumour"));
        Assert.Equal(1, s.Standing.Handled);
        Assert.Equal(log, s.CommandLog.Count);
        Assert.True(s.Treasury < cash - Rumours.DenyCost);
        Assert.Equal(-1, s.Standing.Opinion);
    }

    [Fact]
    public void WhatIsLeftAloneDoesNotComeToTheTable()
    {
        var s = Old();
        var court = new Prompt("court:venice:arsenal:1610", "", "", 0, []);
        var offer = new Prompt("court:surat:concession", "", "", 0, []);
        Assert.False(s.Standing.Hides(court));
        Do(s, "court", "leave");
        Assert.True(s.Standing.Hides(court));
        Assert.False(s.Standing.Hides(offer));
        Assert.False(Standing.Fits(offer));
        Do(s, "court", "back");
        Assert.False(s.Standing.Hides(court));
        Assert.Equal(0, s.Standing.Opinion);
    }

    [Fact]
    public void EveryClerkIsFoundOutAndEveryAnswerWorks()
    {
        foreach (var letter in Standing.Letters)
            foreach (var way in letter.Ways)
            {
                var s = Old();
                Do(s, letter.Kind, letter.Leave == "" ? "0" : "leave");
                s.Standing.Step(s);
                Assert.False(s.Standing.Pending(s));
                s.Week = s.Standing.Next;
                s.Standing.Step(s);
                var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("standing:"));
                Assert.All(card.Options, o => Assert.NotEmpty(Echo.Preview(s, o.Commands)!));
                Prompts.Take(s, card.Options.Single(o => o.Commands[0].Choice == $"tale:{way.Id}"));
                Assert.Equal(way.Id != "out", s.Standing.Orders.ContainsKey(letter.Kind));
                Assert.False(s.Standing.Pending(s));
                Assert.True(s.Standing.Next >= s.Week + (way.Id == "pay" ? Standing.Honest : Standing.Gap));
            }
    }

    [Fact]
    public void SilenceLetsHimGoOnAndTheAffairsPageTakesItBack()
    {
        var s = Old();
        Do(s, "lawsuit", "0");
        s.Week = s.Standing.Next;
        s.Standing.Step(s);
        var name = s.Reputation;
        s.Week = s.Standing.Deadline;
        s.Standing.Step(s);
        Assert.True(s.Reputation < name);
        var action = Assert.Single(Affairs.All(s).Single(a => a.Id == "standing").Actions);
        CommandHandler.Execute(s, action.Command);
        Assert.Empty(s.Standing.Orders);
    }

    [Fact]
    public void ASaveKeepsTheOrders()
    {
        var s = Old();
        Do(s, "bribe", "1");
        s.Standing.Step(s);
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal(JsonSerializer.Serialize(s.Standing), JsonSerializer.Serialize(copy.Standing));
    }
}
