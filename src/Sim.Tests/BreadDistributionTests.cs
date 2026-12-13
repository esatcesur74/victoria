using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class BreadDistributionTests
{
    private static SimState Shortage()
    {
        var s = SimulationTests.City();
        s.Pops = [new() { Profession = "hamal" }, new() { Profession = "ciftci" }];
        foreach (var p in s.Pops) p.Basket.Add(new("basic", 100, new() { ["bread"] = 100 }));
        var m = s.Market["bread"];
        m.Buy = 200;
        m.Fulfillment = .4;
        m.BlackMarket = 20;
        m.Price = 5;
        m.FreePrice = 10;
        return s;
    }

    [Theory]
    [InlineData("equal", 50)]
    [InlineData("port", 60)]
    [InlineData("inland", 40)]
    public void PriorityRedistributesOnlyLegalBread(string priority, double portShare)
    {
        var s = Shortage();
        CommandHandler.Execute(s, new("bread_priority", priority));
        s = s.Copy();
        ConsumptionSystem.Settle(s);
        Assert.Equal(priority, s.Policies.BreadPriority);
        Assert.Equal(portShare, s.PortBread.Delivered, 8);
        Assert.Equal(100 - portShare, s.InlandBread.Delivered, 8);
        Assert.Equal(portShare / 100, s.Pops[0].BasicFulfillment, 8);
        Assert.Equal((portShare - 10) * 5 + 100, s.Pops[0].Expense, 8);
        Assert.Equal(600, s.Pops.Sum(p => p.Expense), 8);
    }

    [Fact]
    public void PriorityCannotExceedUnmetOrders()
    {
        var s = Shortage();
        s.Market["bread"].Fulfillment = .89;
        CommandHandler.Execute(s, new("bread_priority", "port"));
        ConsumptionSystem.Settle(s);
        Assert.Equal(100, s.PortBread.Delivered, 8);
        Assert.Equal(98, s.InlandBread.Delivered, 8);
    }

    [Fact]
    public void EmptyDistrictDoesNotDivertSupply()
    {
        var s = Shortage();
        s.Pops[0].Profession = "ciftci";
        CommandHandler.Execute(s, new("bread_priority", "port"));
        ConsumptionSystem.Settle(s);
        Assert.Equal(0, s.PortBread.Requested);
        Assert.Equal(100, s.InlandBread.Delivered, 8);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("bread_priority", "other")));
    }
}
