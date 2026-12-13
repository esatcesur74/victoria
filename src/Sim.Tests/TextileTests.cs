using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TextileTests
{
    [Fact]
    public void GuildTrainingCountsPaidProductiveWeeksOnceAcrossShopsAndReload()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("textile_partnership", "cotton_spinner"));
        var spinner = s.Buildings.Last();
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("textile_training", spinner.DefId)));
        spinner.ConstructionWeeks = 0;
        spinner.Occupancy = 1;
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("textile_training", spinner.DefId));
        Assert.Equal(cash - 1800, s.Treasury);
        Textiles.ReviewTraining(s);
        spinner.Outputs["cotton_yarn"] = 90;
        spinner.UnpaidWages = 10;
        Textiles.ReviewTraining(s);
        Assert.Equal(0, s.TextileTraining[spinner.DefId]);
        spinner.UnpaidWages = 0;
        s.Buildings.Add(new() { DefId = spinner.DefId, MethodId = spinner.MethodId, Occupancy = 1, Outputs = spinner.Outputs });
        for (int i = 0; i < 12; i++, s.Week++) Textiles.ReviewTraining(s);
        s = s.Copy();
        Assert.Equal(12, s.TextileTraining[spinner.DefId]);
        Textiles.ReviewTraining(s);
        Assert.Equal(1, Textiles.MaterialFactor(s, "weaver"));
        var shop = s.Buildings.Last();
        shop.Materials["cotton"] = 95;
        Assert.Equal(1, Textiles.Consume(s, shop, 1), 8);
        Assert.Equal(95, shop.Inputs["cotton"], 8);
        Assert.Equal(0, shop.Materials["cotton"]);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("textile_training", spinner.DefId)));
    }

    [Fact]
    public void TwoPartnersFundDistinctWorkshopsAndRejectedOrdersCostNothing()
    {
        var s = SimulationTests.City();
        var merchant = s.Owners.Single(o => o.Id == "merchant");
        var cash = s.Treasury + merchant.Cash;
        foreach (var id in new[] { "cotton_spinner", "weaver" })
        {
            var offer = Textiles.Offer(s, id);
            Assert.Null(offer.Refusal);
            CommandHandler.Execute(s, new("textile_partnership", id));
            cash -= InvestmentSystem.ConstructionCost(s, s.Defs.Buildings[id]);
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("textile_partnership", id)));
        }
        var shops = s.Buildings.Where(Textiles.UsesStock).ToArray();
        Assert.Equal(2, shops.Select(b => b.SlotId).Distinct().Count());
        Assert.All(shops, b => Assert.Equal(12, b.ConstructionWeeks));
        Assert.Equal(cash, s.Treasury + merchant.Cash + shops.Sum(b => b.Cash));
    }

    [Fact]
    public void RealHarvestPassesThroughBothShopsInThreeSuccessiveWeeks()
    {
        var s = SimulationTests.City();
        s.Features.Events = false;
        CommandHandler.Execute(s, new("cotton_grant"));
        CommandHandler.Execute(s, new("textile_partnership", "cotton_spinner"));
        CommandHandler.Execute(s, new("textile_partnership", "weaver"));
        CommandHandler.Execute(s, new("warehouse_sell", "state_granary", 80, "cotton"));
        var runner = new TickRunner();
        for (int n = 0; n <= 27; n++)
        {
            s.Paused = false;
            Assert.True(runner.Advance(s));
            if (n < 26) Assert.Equal(0, s.Market["cotton_yarn"].Sell);
            if (n < 27) Assert.Equal(0, s.Market["cloth"].Sell);
        }
        Assert.True(s.Market["cloth"].Sell > 0);
    }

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
