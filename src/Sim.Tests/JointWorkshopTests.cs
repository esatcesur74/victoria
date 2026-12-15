using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class JointWorkshopTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 900)]
    [InlineData(10, 3000)]
    public void OnlySoldOutputEntersTheSplit(double sold, double revenue)
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("textile_partnership", "weaver"));
        var shop = s.Buildings.Last();
        shop.ConstructionWeeks = 0;
        shop.Outputs["cloth"] = 10;
        var m = s.Market["cloth"];
        m.Sell = 10;
        m.LegalSold = sold;
        m.Price = 300;
        shop.Materials["cotton_yarn"] = 11;
        shop.Inputs["cotton_yarn"] = 5;
        s.Market["cotton_yarn"].Price = 16;
        s.Market["cotton_yarn"].Fulfillment = 1;
        new SettlementSystem().Step(s);
        s = s.Copy();
        shop = s.Buildings.Last();
        var cash = s.Treasury + s.TreasuryRemainder;
        var exit = new PlayerCommand("leave_partnership", shop.Id);
        CommandHandler.Execute(s, exit);
        var share = (10000 + revenue - 80) / 2;
        Assert.Equal(share, s.Treasury + s.TreasuryRemainder - cash, 7);
        Assert.Equal(share, shop.Cash + shop.MoneyRemainder, 7);
        Assert.Equal(8, shop.Materials["cotton_yarn"]);
        Assert.Equal(8, s.Warehouses.Single().Stock["cotton_yarn"]);
        Assert.False(shop.JointTextile);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, exit));
    }

    [Fact]
    public void LargeProfitCannotBeDivertedBeforeTheSplit()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("textile_partnership", "weaver"));
        var shop = s.Buildings.Last();
        shop.ConstructionWeeks = 0;
        shop.Cash = 25001;
        new WagesSystem().Step(s);
        Assert.Equal(25001, shop.Cash);
        var before = s.Treasury + s.TreasuryRemainder;
        Textiles.Withdraw(s, shop.Id);
        Assert.Equal(12500.5, shop.Cash + shop.MoneyRemainder, 8);
        Assert.Equal(12500.5, s.Treasury + s.TreasuryRemainder - before, 8);
    }
}
