using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class EconomyTests
{
    [Theory]
    [InlineData(10, 100, 100, 10)]
    [InlineData(10, 200, 100, 17.5)]
    [InlineData(10, 100, 200, 2.5)]
    [InlineData(10, 0, 0, 10)]
    [InlineData(10, 100, 0, 17.5)]
    [InlineData(10, 0, 100, 2.5)]
    public void PriceUsesBoundedOrderImbalance(double basis, double buy, double sell, double expected)
        => Assert.Equal(expected, Pricing.Target(basis, buy, sell), 8);

    [Fact]
    public void WeeklyPriceCannotJumpMoreThanTenPercent()
    {
        Assert.Equal(11, Pricing.Smooth(10, 17.5), 8);
        Assert.Equal(9, Pricing.Smooth(10, 2.5), 8);
    }

    [Fact]
    public void RichHouseholdReservesHalfForPreferredBread()
    {
        var shares = Consumption.Allocate(100, 60,
            [new("barley", 4, 100, 1, false), new("bread", 10, 100, 1, true)]);
        Assert.True(shares["bread"] >= 50);
        Assert.Equal(100, shares.Values.Sum(), 8);
    }

    [Fact]
    public void PoorHouseholdSubstitutesTowardCheapGrain()
    {
        var shares = Consumption.Allocate(100, 18,
            [new("barley", 4, 100, 1, false), new("bread", 10, 100, 1, true)]);
        Assert.True(shares["barley"] > shares["bread"]);
    }

    [Fact]
    public void WealthChangesAfterFourWeeksAndStaysWithinBounds()
    {
        var pop = new Pop { Size = 10, Wealth = 18 };
        for (var i = 0; i < 3; i++) PopulationUpdate.ApplyWealth(pop, 20);
        Assert.Equal(18, pop.Wealth);
        PopulationUpdate.ApplyWealth(pop, 20);
        Assert.Equal(19, pop.Wealth);
        pop.Wealth = 1;
        for (var i = 0; i < 4; i++) PopulationUpdate.ApplyWealth(pop, -20);
        Assert.Equal(1, pop.Wealth);
    }

    [Fact]
    public void ShortageOnlyReducesOutputBelowHalfSupply()
    {
        Assert.Equal(1, Production.ShortageFactor(60, 100));
        Assert.Equal(.5, Production.ShortageFactor(25, 100));
        Assert.Equal(1, Production.ShortageFactor(0, 0));
    }
}
