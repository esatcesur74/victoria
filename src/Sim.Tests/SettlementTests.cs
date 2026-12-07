using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SettlementTests
{
    [Fact]
    public void CapacityLimitedBuySettlesOnlyPostedQuantity()
    {
        var s=SimulationTests.City();var w=s.Warehouses[0];
        w.Stock.Clear();w.SellOrders.Clear();w.Capacity=100;w.BuyOrders["wheat"]=200;
        new WarehouseSystem().Step(s);
        Assert.Equal(100,s.Market["wheat"].Buy);
        s.Market["wheat"].Fulfillment=.5;
        WarehouseSystem.Settle(s);
        Assert.Equal(50,w.Stock["wheat"]);
    }

    [Fact]
    public void CeilingSellerProceedsMatchLegalAndBlackMarketPurchases()
    {
        var s=SimulationTests.City();var m=s.Market["bread"];
        m.Price=10;m.Buy=100;m.Sell=100;s.Policies.PriceCaps["bread"]=5;
        new PriceSystem().Step(s);
        Assert.Equal(50,m.LegalSold,6);Assert.Equal(15,m.BlackMarket,6);
        Assert.Equal(400,m.RevenuePerOfferedUnit*100,6);
        Assert.Equal(.65,m.SoldFraction,6);
    }

    [Fact]
    public void HouseholdSettlementUsesThePlacedBasketAfterPricesChange()
    {
        var s=SimulationTests.City();s.Pops.Clear();
        var p=new Pop{Id="one",Size=100,Wealth=18,Profession="ciftci",Millet="muslim"};s.Pops.Add(p);
        foreach(var m in s.Market.Values){m.Sell=100;m.Fulfillment=1;}
        new ConsumptionSystem().Step(s);
        var placed=p.Basket.SelectMany(n=>n.Goods).GroupBy(x=>x.Key).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Value));
        s.Market["barley"].Price=s.Market["barley"].FreePrice=40;
        foreach(var (id,m) in s.Market)if(id!="barley")m.FreePrice=m.Price;
        ConsumptionSystem.Settle(s);
        Assert.Equal(placed.Sum(x=>x.Value*s.Market[x.Key].Price),p.Expense,6);
    }

    [Fact]
    public void HarvestStoragePreservesProducerOwnershipWithoutCreatingCash()
    {
        var s=SimulationTests.City();s.Treasury=0;s.Week=25;
        var w=s.Warehouses[0];w.Stock.Clear();
        foreach(var b in s.Buildings)b.Occupancy=1;
        var before=s.Buildings.Sum(b=>b.Cash);
        new HarvestSystem().Step(s);
        Assert.Equal(before,s.Buildings.Sum(b=>b.Cash));
        Assert.True(w.Stock["wheat"]>0);
        Assert.Contains(w.ProducerLots,l=>l.GoodId=="wheat"&&l.BuildingId=="wheat_farm_1");
    }

    [Fact]
    public void WarehouseUnderConstructionDoesNotOfferOrAcceptStock()
    {
        var s=SimulationTests.City();var slot=s.Defs.Slots.First(sl=>sl.Type=="urban"&&!s.Buildings.Any(b=>b.SlotId==sl.Id));
        CommandHandler.Execute(s,new("public_build","warehouse",Choice:slot.Id));
        var w=s.Warehouses.Last();w.Stock["wheat"]=10;w.SellOrders["wheat"]=10;
        new WarehouseSystem().Step(s);
        Assert.Empty(w.PostedSells);
    }
}
