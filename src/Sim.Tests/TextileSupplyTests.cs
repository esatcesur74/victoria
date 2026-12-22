using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TextileSupplyTests
{
    [Theory]
    [InlineData("cotton_spinner", "cotton", "cotton_yarn")]
    [InlineData("weaver", "cotton_yarn", "cloth")]
    [InlineData("wool_spinner", "wool", "wool_yarn")]
    [InlineData("aba_weaver", "wool_yarn", "aba")]
    [InlineData("silk_workshop", "dye", "silk_cloth")]
    [InlineData("carpet_weaver", "wool_yarn", "carpet")]
    public void ScarcityCutsShiftsAndRaisesPricesWithoutWastingOtherInputs(string kind, string scarce, string product)
    {
        var s = SimulationTests.City();
        var method = kind + "_method";
        s.Buildings = [new() { DefId = kind, MethodId = method, OwnerId = "merchant", Wage = 20 }];
        var recipe = s.Defs.Methods[method];
        var b = s.Buildings.Single();
        b.Materials = new(recipe.Inputs);
        var full = s.Copy();
        b.Materials[scarce] /= 2;
        foreach (var city in new[] { s, full })
        {
            city.Market[product].Buy = recipe.Outputs[product];
            new ProductionSystem().Step(city);
            new PriceSystem().Step(city);
            new WagesSystem().Step(city);
        }
        var control = full.Buildings.Single();
        Assert.Equal(control.Outputs[product] / 2, b.Outputs[product], 7);
        Assert.Equal(control.Employment.Values.Sum() / 2, b.Employment.Values.Sum(), 7);
        Assert.Equal((10000 - control.Cash) / 2d, 10000 - b.Cash, 7);
        Assert.True(s.Market[product].Price > full.Market[product].Price);
        foreach (var (id, need) in recipe.Inputs)
            Assert.Equal(id == scarce ? 0 : need / 2, b.Materials[id], 7);
        Assert.Equal(recipe.Inputs[scarce], b.Inputs[scarce], 7);
    }

    [Fact]
    public void OneLoomRevenueIsLimitedBySoldClothAndTheCatalogueCeiling()
    {
        var s = SimulationTests.City();
        s.Buildings = [new() { DefId = "weaver", MethodId = "weaver_method", OwnerId = "merchant" }];
        var b = s.Buildings.Single();
        b.Materials["cotton_yarn"] = 80;
        var cloth = s.Market["cloth"];
        cloth.Buy = 140;
        cloth.Price = 525;
        new ProductionSystem().Step(s);
        new PriceSystem().Step(s);
        new SettlementSystem().Step(s);
        Assert.Equal(70, cloth.LegalSold, 7);
        Assert.Equal(36750, b.LegalRevenue, 7);
        Assert.Equal(b.LegalRevenue, b.Revenue, 7);
        Assert.Equal(0, b.Materials["cotton_yarn"]);
    }
}
