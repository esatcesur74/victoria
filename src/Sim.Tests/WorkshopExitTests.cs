using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class WorkshopExitTests
{
    private static Building Open(SimState s, string owner)
    {
        s.Applications.Add(new() { Id = owner, OwnerId = owner, BuildingId = "weaver", SlotId = "trial", Cost = 900 });
        CommandHandler.Execute(s, new("permit", owner));
        var b = s.Buildings.Last();
        b.ConstructionWeeks = 0;
        return b;
    }

    [Fact]
    public void OldOwnerRetainsResidualCashAndStockWhenRivalReusesSlot()
    {
        var s = SimulationTests.City();
        var owner = s.Owners.Single(o => o.Id == "merchant");
        var cash = owner.Cash;
        var b = Open(s, owner.Id);
        SettlementSystem.Transfer(b, 1200.75);
        b.Materials["cotton_yarn"] = 5;
        CommandHandler.Execute(s, new("close_workshop", b.Id));
        Assert.Equal(cash + 300.75, owner.Cash + owner.MoneyRemainder, 8);
        s = s.Copy();
        var rival = Open(s, "armenian");
        Assert.NotEqual(b.Id, rival.Id);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("close_workshop", b.Id)));
        var w = s.Warehouses.Single();
        Assert.Equal(5, w.Stock["cotton_yarn"]);
        w.PostedSells["cotton_yarn"] = 5;
        var m = s.Market["cotton_yarn"];
        m.Buy = m.Sell = m.LegalSold = 5;
        m.Price = 16;
        WarehouseSystem.Settle(s);
        Assert.Equal(0, rival.Cash);
        Assert.Equal(cash + 380, s.Owners.Single(o => o.Id == "merchant").Cash);
        Assert.Equal(0, w.Stock["cotton_yarn"]);
    }

    [Fact]
    public void WorkshopDividendCanFinanceTheOwnersNextPermit()
    {
        var s = SimulationTests.City();
        var owner = s.Owners.Single(o => o.Id == "merchant");
        owner.Cash = 900;
        var shop = Open(s, owner.Id);
        s.Buildings = [shop];
        SettlementSystem.Transfer(shop, 23600);
        new WagesSystem().Step(s);
        Assert.Equal(900, owner.Cash);
        Assert.Equal(22700, shop.Cash);
        s.Applications.Add(new() { Id = "second", OwnerId = owner.Id, BuildingId = "weaver", SlotId = "second", Cost = 900 });
        CommandHandler.Execute(s, new("permit", "second"));
        Assert.Equal(0, owner.Cash);
        Assert.Equal(22700, s.Buildings.Sum(b => b.Cash));
        Assert.Equal(2, s.Buildings.Count);
    }

    [Fact]
    public void FullStorageAndUnpaidWorkersBlockExitBeforeAnyTransfer()
    {
        var s = SimulationTests.City();
        var b = Open(s, "merchant");
        b.Cash = 400;
        var owner = s.Owners.Single(o => o.Id == "merchant");
        var before = owner.Cash;
        b.UnpaidWages = 1;
        Assert.Throws<InvalidOperationException>(() => WorkshopExit.Close(s, b.Id));
        b.UnpaidWages = 0;
        b.Materials["cotton_yarn"] = 500000;
        Assert.Throws<InvalidOperationException>(() => WorkshopExit.Close(s, b.Id));
        Assert.Equal(before, owner.Cash);
        Assert.Contains(b, s.Buildings);
    }
}
