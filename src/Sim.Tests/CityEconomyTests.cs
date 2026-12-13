using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CityEconomyTests
{
    [Fact]
    public void CitiesRetainIndependentAccountsAcrossCopies()
    {
        var s = SimulationTests.City();
        foreach (var id in new[] { "a", "b" })
            s.Cities.Add(id, CityEconomy.Create(s, id, 100, 500, "wheat", "bread"));
        var copy = s.Copy();
        copy.Cities["a"].Treasury -= 100;
        copy.Cities["a"].Goods["bread"].Price = 20;
        Assert.Equal(500, s.Cities["a"].Treasury);
        Assert.Equal(10, copy.Cities["b"].Goods["bread"].Price);
        Assert.Equal(10, copy.Market["bread"].Price);
        Assert.Equal(s.Treasury, copy.Treasury);
    }
}
