using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-77: leaks around the governor's agents, detection, and the cost of a false accusation.
public class CounterIntelTests
{
    private static void Weeks(SimState s, int n) { for (var i = 0; i < n; i++) { s.Intel.Step(s); s.Week++; } }

    private static SimState Leaking(ulong seed = 42)
    {
        var s = DynastyTests.Governed(seed);
        s.Treasury = 10_000;
        s.Agents.Hired.Add("simsar");
        for (var i = 0; i < 3000 && !s.Intel.Pending(s); i++) { s.Intel.Step(s); s.Week++; }
        Assert.True(s.Intel.Pending(s));
        return s;
    }

    [Fact]
    public void NoAgentsNoLeakAndALeakSlowsTradeUntilItDriesUp()
    {
        var s = DynastyTests.Governed();
        Weeks(s, 520);
        Assert.Null(s.Intel.Active);
        s = Leaking();
        Assert.Equal(CounterIntel.TradeLoss, s.Multiplier("trade") / 1.0, 6);
        Weeks(s, CounterIntel.LeakWeeks + 1);
        Assert.False(s.Intel.Pending(s));
        Assert.Equal(1.0, s.Multiplier("trade"), 6);
    }

    [Fact]
    public void ARightAccusationEndsTheLeakAndAWrongOneCostsStanding()
    {
        var s = Leaking();
        var source = s.Intel.Active!.Source;
        var wrong = CounterIntel.Partners.First(p => p != source);
        var standing = s.Diplomacy.InfluenceWith(wrong);
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("intel", Choice: $"accuse:{wrong}"));
        Assert.Equal(standing - CounterIntel.WrongStanding, s.Diplomacy.InfluenceWith(wrong));
        Assert.Equal(Math.Max(0, reputation - CounterIntel.WrongReputation), s.Reputation);
        Assert.True(s.Intel.Pending(s));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("intel", Choice: $"accuse:{wrong}")));
        s = s.Copy();
        reputation = s.Reputation;
        CommandHandler.Execute(s, new("intel", Choice: $"accuse:{source}"));
        Assert.False(s.Intel.Pending(s));
        Assert.Equal(Math.Min(100, reputation + CounterIntel.RightReputation), s.Reputation);
        Assert.Equal(1, s.Intel.Caught);
        Assert.Equal(1, s.Intel.Wrong);
        Assert.Equal(1.0, s.Multiplier("trade"), 6);
    }

    [Fact]
    public void AnInvestigationIsUsuallyRightAndOnlyOnce()
    {
        var right = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var s = Leaking(seed);
            CommandHandler.Execute(s, new("intel", Choice: "investigate"));
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("intel", Choice: "investigate")));
            Weeks(s, CounterIntel.InvestigateWeeks + 1);
            var l = s.Intel.Active!;
            Assert.NotEqual("", l.Finding);
            if (l.Finding == l.Source) right++;
        }
        Assert.InRange(right, 9, 20);
    }
}
