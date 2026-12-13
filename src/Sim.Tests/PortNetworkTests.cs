using Sim.Core;
using Sim.Trade;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PortNetworkTests
{
    private static SimState Petition()
    {
        var s = SimulationTests.City();
        for (int i = 0; i < 3; i++, s.Week++)
        {
            Assert.Null(s.Petition.Deadline);
            TradeSystem.Settle(s);
        }
        Assert.Equal(11, s.Petition.Deadline);
        return s;
    }

    [Theory]
    [InlineData("decline", 0)]
    [InlineData("accept", 3)]
    public void OnlyBrokenPromisesCostReputationAndRequestsHaveACooldown(string answer, int loss)
    {
        var s = Petition();
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("grain_petition", answer));
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("grain_petition", "accept")));
        for (; s.Week < 22; s.Week++) TradeSystem.Settle(s);
        Assert.Null(s.Petition.Deadline);
        Assert.Equal(reputation - loss, s.Reputation);
    }

    [Fact]
    public void RecoveryResetsTheShortageStreak()
    {
        var s = SimulationTests.City();
        for (; s.Week < 2; s.Week++) TradeSystem.Settle(s);
        s.IstanbulWheatStock = 100;
        TradeSystem.Settle(s);
        Assert.Equal(0, s.Petition.ShortWeeks);
        Assert.Null(s.Petition.Deadline);
    }
}
