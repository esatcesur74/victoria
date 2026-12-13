using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class BreadDistributionTests
{
    [Fact]
    public void OnlySustainedReliefInBothDistrictsImprovesCapacity()
    {
        var s = Shortage();
        s.Market["bread"].Fulfillment = .6;
        var rep = s.Reputation;
        foreach (var district in new[] { "port", "inland" })
        {
            CommandHandler.Execute(s, new("district_relief", district));
            for (var i = 0; i < 13; i++, s.Week++)
            {
                ConsumptionSystem.Settle(s);
                s.Relief.Review(s);
                if (i == 6) s = s.Copy();
            }
            Assert.Equal(260, s.Relief.Served, 6);
            Assert.Equal(390, s.Relief.UnmetBeforeAid, 6);
            Assert.Equal(district == "port" ? 20 : 30, s.Relief.WeeklyCapacity());
        }
        Assert.Equal(rep + 4, s.Reputation);
        CommandHandler.Execute(s, new("district_relief", "port"));
        s.Policies.BannedGoods.Add("wheat");
        for (var i = 0; i < 13; i++, s.Week++)
        {
            ConsumptionSystem.Settle(s);
            s.Relief.Review(s);
        }
        Assert.Equal(0, s.Relief.Served);
        Assert.Equal(rep + 2, s.Reputation);
    }

    [Theory]
    [InlineData("vakif", "ulema")]
    [InlineData("merchant", "tuccarlar")]
    public void PetitionUnlocksJointFundingAndTemporaryInfluence(string sponsor, string estate)
    {
        var s = Shortage();
        var order = new PlayerCommand("district_relief", "inland", Choice: sponsor);
        var owner = s.Owners.Single(o => o.Id == sponsor);
        var cash = owner.Cash;
        s.Treasury = 60;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Relief.InlandShortage = 4;
        s.Bills.Frozen.Add(new("persia", sponsor, 100));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Bills.Frozen.Clear();
        CommandHandler.Execute(s, order);
        Assert.Equal(cash - 200, owner.Cash);
        Assert.Equal(0, s.Treasury);
        s = s.Copy();
        Assert.Equal(200, s.Relief.Influence(12, estate));
        Assert.Equal(0, s.Relief.Influence(13, estate));
        Assert.Equal(0, s.Relief.Influence(12, "loncalar"));
    }

    [Fact]
    public void KitchenUsesOnlyUncommittedPublicWheatAndDoesNotBillHouseholds()
    {
        var s = Shortage();
        var w = s.Warehouses.Single(w => w.Id == "state_granary");
        w.Stock["wheat"] = 50;
        w.ProducerLots.Add(new() { GoodId = "wheat", Quantity = 25 });
        w.PostedSells["wheat"] = 12;
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("district_relief", "port"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("district_relief", "inland")));
        Assert.Equal(cash - 260, s.Treasury);
        ConsumptionSystem.Settle(s);
        Assert.Equal(37, w.Stock["wheat"]);
        Assert.Equal(63, s.PortBread.Delivered);
        Assert.Equal(.63, s.Pops[0].BasicFulfillment, 8);
        Assert.Equal(.5, s.Pops[1].BasicFulfillment, 8);
        Assert.Equal(600, s.Pops.Sum(p => p.Expense), 8);
        s.Week = 13;
        w.Stock["wheat"] = 100;
        ConsumptionSystem.Settle(s);
        Assert.Equal(100, w.Stock["wheat"]);
    }

    [Fact]
    public void DistrictPetitionsTrackConsecutiveShortagesAndResetAtNinetyPercent()
    {
        var s = Shortage();
        s.PortBread = new(10, 8);
        s.InlandBread = new(10, 9);
        for (; s.Week < 3; s.Week++) s.Relief.Review(s);
        s = s.Copy();
        s.Relief.Review(s);
        Assert.Equal(4, s.Relief.PortShortage);
        Assert.Equal(0, s.Relief.InlandShortage);
        Assert.Contains("İskele", s.Notifications.Last());
        s.PortBread = new();
        s.Relief.Review(s);
        Assert.Equal(0, s.Relief.PortShortage);
    }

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
