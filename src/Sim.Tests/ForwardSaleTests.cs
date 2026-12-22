using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class ForwardSaleTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EscrowClearsExactlyOnce(bool deliver)
    {
        var s = SimulationTests.City();
        long Cash(string id) => s.Owners.Single(o => o.Id == id).Cash;
        var before = Cash("merchant") + Cash("armenian");
        if (deliver) s.Network.Hoards.Add(new("bursa", "raw_silk", "merchant", 5));
        var f = new ForwardSale("bursa", "raw_silk", "merchant", "armenian", 4, 100, 10, s.Week + 1);
        s.Network.SignForward(s, "a", f);
        s.Network.Supply(s);
        Assert.Equal(before - 110, Cash("merchant") + Cash("armenian"));
        s = s.Copy();
        s.Week++;
        var id = deliver ? "merchant" : "armenian";
        var paid = Cash(id);
        s.Network.Supply(s);
        s.Network.Supply(s);
        Assert.Equal(deliver, s.Network.Forwards["a"].Delivered);
        Assert.Equal(paid + 110, Cash(id));
        Assert.Equal(before, Cash("merchant") + Cash("armenian"));
        Assert.Equal(deliver ? 4 : 0, s.Network.Hoards.Where(h => h.Trader == "armenian").Sum(h => h.Units));
        Assert.Equal(deliver ? 5 : 0, s.Network.Hoards.Sum(h => h.Units));
    }
}
