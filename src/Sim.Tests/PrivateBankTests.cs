using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class PrivateBankTests
{
    [Fact]
    public void RiskOffsetsHigherRate()
    {
        var s = SimulationTests.City();
        var offers = RegionalCredit.Compare(1, false, true, false);
        var founder = s.Owners.Single(x => x.Id == "merchant");
        var saver = s.Owners.First(x => x.Id != "merchant" && x.Id != "armenian");
        saver.Cash = 1000;
        var cash = founder.Cash;
        Assert.Throws<InvalidOperationException>(() => s.Network.Charter(s, "bursa", founder.Id, 5, 100, []));
        Assert.Equal(cash, founder.Cash);
        s.Network.Charter(s, "bursa", founder.Id, 5, 100, offers);
        s.Network.Charter(s, "bursa", "armenian", 3, 100, offers);
        Assert.Equal(cash - 100, founder.Cash);
        Assert.Equal("merchant", s.Network.PlaceDeposit(s, "bursa", saver.Id, 500));
        s.Network.PrivateBanks["merchant"].Book.Advance(founder, 400);
        s = s.Copy();
        Assert.Equal("armenian", s.Network.PlaceDeposit(s, "bursa", saver.Id, 100));
        Assert.Equal(400, s.Owners.Single(x => x.Id == saver.Id).Cash);
    }
}
