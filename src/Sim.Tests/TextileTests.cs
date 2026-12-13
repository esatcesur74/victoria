using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TextileTests
{
    [Theory]
    [InlineData("cotton_spinner", "cotton", "cotton_yarn", 100, 90)]
    [InlineData("weaver", "cotton_yarn", "cloth", 80, 70)]
    public void OnlyDeliveredInputsCanBecomeOutput(string kind, string input, string output, int need, int yield)
    {
        var s = SimulationTests.City();
        s.Buildings = [new() { DefId = kind, MethodId = kind + "_method", OwnerId = "merchant" }];
        var production = new ProductionSystem();
        production.Step(s);
        Assert.Equal(0, s.Market[output].Sell);
        Assert.Equal(need, s.Market[input].Buy);
        s.Market[input].Fulfillment = .4;
        s.Market[input].BlackMarket = need * .1;
        new SettlementSystem().Step(s);
        s = s.Copy();
        var b = s.Buildings.Single();
        Assert.Equal(need * .5, b.Materials[input], 7);
        s.Policies.BannedGoods.Add(output);
        production.Step(s);
        Assert.Equal(need * .5, b.Materials[input], 7);
        s.Policies.BannedGoods.Clear();
        production.Step(s);
        Assert.Equal(yield * .5, b.Outputs[output], 7);
        Assert.Equal(0, b.Materials[input]);
        production.Step(s);
        Assert.Equal(0, b.Outputs.GetValueOrDefault(output));
    }
}
