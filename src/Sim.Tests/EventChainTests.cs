using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class EventChainTests
{
    private static SimState At(int year)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 5000;
        Assert.True(s.Chains.Enabled);
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Chains.Step(s); s.Week++; }
    }

    private static ChainState Chain(SimState s, string id) => s.Chains.Chains[id];

    [Fact]
    public void ConsulChainRunsTwoChoicesAndADelayedOutcome()
    {
        var s = At(1619);
        Step(s, 1);
        Assert.Equal("house", Chain(s, "consuls").Stage);
        var trust = s.Amsterdam.Trust;
        CommandHandler.Execute(s, new("event_chain", "consuls", Choice: "grant"));
        Assert.Equal(4800, s.Treasury);
        Assert.Equal(trust + 5, s.Amsterdam.Trust);
        Assert.Equal(6, s.Chains.Opinion(s.Week, "frenk_konsolosluklari"));
        Step(s, 26);
        Assert.Equal("bailo", Chain(s, "consuls").Stage);
        CommandHandler.Execute(s, new("event_chain", "consuls", Choice: "gifts"));
        Assert.Equal(4500, s.Treasury);
        Assert.Equal(1, s.Multiplier("route:amsterdam"), 9);
        Step(s, 52);
        Assert.True(Chain(s, "consuls").Done);
        Assert.Equal(1.15, s.Multiplier("route:amsterdam"), 9);
        Assert.Equal(s.Week + 52, s.Modifiers.Single(m => m.Id == "chain_consuls").ExpiresWeek);
    }

    [Fact]
    public void UnansweredStagesTakeTheDefaultAndTheCenterFindsOutLater()
    {
        var s = At(1683);
        var reputation = s.Reputation;
        Step(s, 1 + EventChains.AnswerWeeks);
        Assert.Equal("estates", Chain(s, "holy_league").Choices["levy"]);
        Assert.Equal(-6, s.Chains.Opinion(s.Week, "tuccarlar"));
        Step(s, 52 + EventChains.AnswerWeeks);
        Assert.Equal("quiet", Chain(s, "holy_league").Choices["league"]);
        Assert.Equal(reputation, s.Reputation);
        Step(s, 26);
        Assert.True(Chain(s, "holy_league").Done);
        Assert.Equal(reputation - 4, s.Reputation);
    }

    [Fact]
    public void PayingTheLevyEarnsCreditThatSoftensTheLaterReckoning()
    {
        var s = At(1683);
        var reputation = s.Reputation;
        Step(s, 1);
        CommandHandler.Execute(s, new("event_chain", "holy_league", Choice: "treasury"));
        Assert.Equal(3800, s.Treasury);
        Step(s, 52 + EventChains.AnswerWeeks + 26);
        Assert.Equal(reputation + 2 - 1, s.Reputation);
    }

    [Fact]
    public void CuttingVeniceHurtsTheRouteAndTheRelationship()
    {
        var s = At(1683);
        Step(s, 1 + EventChains.AnswerWeeks + 52);
        Assert.Equal("league", Chain(s, "holy_league").Stage);
        CommandHandler.Execute(s, new("event_chain", "holy_league", Choice: "cut"));
        Assert.Equal(.3, s.Multiplier("route:venice"), 9);
        Assert.Equal(35, s.Diplomacy.InfluenceWith("venice"));
        Step(s, 26);
        Assert.Equal(30, s.Diplomacy.InfluenceWith("venice"));
        Assert.Throws<InvalidOperationException>(() =>
            CommandHandler.Execute(s, new("event_chain", "holy_league", Choice: "cut")));
    }

    [Theory]
    [InlineData("historical", 0)]
    [InlineData("alternative", 5)]
    [InlineData("alternative", 30)]
    public void EachChainStartsOnceWhateverTheTiming(string mode, int shift)
    {
        var s = SimulationTests.City();
        s.EventMode = mode;
        s.HistoricalShiftYears = shift;
        s.Treasury = 100000;
        Step(s, (s.EndYear - s.StartYear) * 52);
        foreach (var chain in EventChains.All)
        {
            Assert.True(Chain(s, chain.Id).Done);
            Assert.Single(s.Notifications, n => n.StartsWith($"{chain.Title}: {chain.Stages[0].Text}"));
        }
        if (mode == "historical") Assert.All(s.Chains.Chains.Values, c => Assert.Equal(0, c.Shift));
    }

    [Fact]
    public void APendingChoiceSurvivesASaveAndResolvesOnce()
    {
        var a = At(1619);
        Step(a, 3);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal("house", Chain(b, "consuls").Stage);
            Step(a, 100); Step(b, 100);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.True(Chain(b, "consuls").Done);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OlderSavesHaveNoChains()
    {
        var s = At(1619);
        s.Chains = new();
        Step(s, 60);
        Assert.Empty(s.Chains.Chains);
    }
}
