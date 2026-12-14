using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class EstateAllianceTests
{
    // A grain consultation that falls just short of 60 without help.
    private static SimState Close()
    {
        var s = SimulationTests.City();
        s.Treasury = 5000;
        CommandHandler.Execute(s, new("compact", "grain"));
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        var gap = 59.5 - s.Compact.Support(s, "grain");
        foreach (var e in s.Estates.Values) e.Satisfaction += gap;
        Assert.Equal(59.5, s.Compact.Support(s, "grain"), 6);
        return s;
    }

    private static void Decide(SimState s)
    {
        s.Week = s.Compact.DecisionWeek - 1;
        s.Compact.Review(s);
    }

    [Fact]
    public void GuildsBringMerchantsAroundAndTheProjectPasses()
    {
        var alone = Close();
        var allied = alone.Copy();
        CommandHandler.Execute(allied, new("estate_alliance", "loncalar", Choice: "tuccarlar"));
        Assert.Equal(alone.Treasury - EstateAlliance.Cost, allied.Treasury);
        Assert.True(allied.Compact.Support(allied, "grain") >= 60);
        Decide(alone);
        Decide(allied);
        Assert.Empty(alone.Compact.Approved);
        Assert.Equal("grain", allied.Compact.Approved);
        Assert.Null(allied.Compact.Alliance);
    }

    [Fact]
    public void MerchantsWithdrawingTurnTheVoteBack()
    {
        var s = Close();
        CommandHandler.Execute(s, new("estate_alliance", "loncalar", Choice: "tuccarlar"));
        s.Estates["tuccarlar"].Satisfaction = 30;
        s.Compact.Review(s);
        Assert.Null(s.Compact.Alliance);
        s.Estates["tuccarlar"].Satisfaction = s.Estates["ulema"].Satisfaction;
        Decide(s);
        Assert.Empty(s.Compact.Approved);
    }

    [Fact]
    public void AllianceChangesPositionsNotPower()
    {
        var s = Close();
        var powers = s.Estates.ToDictionary(e => e.Key, e => e.Value.Power);
        CommandHandler.Execute(s, new("estate_alliance", "loncalar", Choice: "tuccarlar"));
        Assert.Equal(powers, s.Estates.ToDictionary(e => e.Key, e => e.Value.Power));
        // Only the two partners move; their combined shift is the merchants' interest plus solidarity.
        var a = s.Compact.Alliance!;
        Assert.Equal(16, a.Position("tuccarlar"));
        Assert.Equal(-4, a.Position("loncalar"));
        Assert.Equal(0, a.Position("ulema"));
    }

    [Fact]
    public void AllianceNeedsOneSupporterAndOneOpponent()
    {
        var s = Close();
        Assert.NotNull(EstateAlliance.Blocker(s, "tuccarlar", "loncalar"));
        Assert.NotNull(EstateAlliance.Blocker(s, "loncalar", "koyluler"));
        s.Estates["tuccarlar"].Satisfaction = 39;
        Assert.NotNull(EstateAlliance.Blocker(s, "loncalar", "tuccarlar"));
    }
}
