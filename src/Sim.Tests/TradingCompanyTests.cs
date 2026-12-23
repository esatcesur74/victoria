using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TradingCompanyTests
{
    [Fact]
    public void SaleTransfersFutureProfitsAndLeavesCapitalIntact()
    {
        var s = SimulationTests.City();
        long Total() => s.Owners.Sum(o => o.Cash) + s.Network.Companies.Values.Sum(c => c.Cash);
        var opening = Total();
        s.Network.Incorporate(s, "silk", new() { ["merchant"] = 75, ["armenian"] = 25 });
        var firm = s.Network.Companies["silk"];
        Assert.Throws<InvalidOperationException>(() => firm.Sell(s, "merchant", "armenian", 76, 20));
        firm.Sell(s, "merchant", "armenian", 25, 20);
        firm.Receive(s, "merchant", 101);
        s = s.Copy();
        firm = s.Network.Companies["silk"];
        var owner = s.Owners.Single(o => o.Id == "armenian");
        var before = owner.Cash;
        Assert.Equal(100, firm.Distribute(s));
        Assert.Equal(before + 50, owner.Cash);
        Assert.Equal(0, firm.Distribute(s));
        Assert.Equal(101, firm.Cash);
        Assert.Equal(100, firm.Shares.Values.Sum());
        Assert.Equal(opening, Total());
    }
}
