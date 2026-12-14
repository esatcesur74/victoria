using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class NetworkEconomyTests
{
    [Fact]
    public void ProcurementStopsAtThePublicStockTargetAndHonorsManualOrders()
    {
        var s = SimulationTests.City();
        var w = s.Warehouses.Single(x => x.Id == "state_granary");
        var system = new Sim.Economy.WarehouseSystem();
        w.Stock["raw_silk"] = 50;
        w.ProducerLots.Add(new() { GoodId = "raw_silk", Quantity = 12 });
        CommandHandler.Execute(s, new("city_buffer", "bursa", 1));
        system.Step(s);
        Assert.Equal(2, w.PostedBuys["raw_silk"]);
        w.Stock["raw_silk"] += 2;
        system.Step(s);
        Assert.Equal(0, w.PostedBuys.GetValueOrDefault("raw_silk"));
        w.Stock["raw_silk"] = 20;
        w.BuyOrders["raw_silk"] = 3;
        system.Step(s);
        Assert.Equal(3, w.PostedBuys["raw_silk"]);
        w.BuyOrders["raw_silk"] = 0;
        system.Step(s);
        Assert.Equal(10, w.PostedBuys["raw_silk"]);
        CommandHandler.Execute(s, new("city_buffer", "bursa", 0));
        Assert.Empty(s.Network.Replenish);
    }

    [Fact]
    public void StandingOrdersHonorLocalPricesCashBufferAndCumulativeBudget()
    {
        var s = SimulationTests.City();
        var goods = s.Cities["bursa"].Goods["silk_cloth"];
        goods.Stock = 100;
        s.Treasury = 900;
        goods.Price = 50;
        CommandHandler.Execute(s, new("city_order", "bursa", 500, "buy"));
        s.Network.Supply(s);
        Assert.Empty(s.Network.Shipments);
        s.Week++;
        goods.Price = 40;
        s.Network.Supply(s);
        Assert.Equal(500, s.Treasury);
        Assert.Equal(10, s.Network.Orders["bursa"].Units);
        s = s.Copy();
        s.Week = 3;
        s.Treasury += 2000;
        s.Network.Arrive(s);
        s.Network.Supply(s);
        Assert.Equal(480, s.Network.Orders["bursa"].Spent);
        Assert.Equal(2, s.Network.Shipments.Single().Quantity);
        s.Week = 12;
        s.Network.Supply(s);
        Assert.Empty(s.Network.Orders);
        Assert.Equal(2420, s.Treasury);
    }

    [Fact]
    public void BuyersCanTakeAffordableLotsButCannotRepriceAtDispatch()
    {
        var s = SimulationTests.City();
        var town = s.Cities["selanik"];
        town.Goods["aba"].Stock = 20;
        s.Treasury = 100;
        var affordable = s.Network.Quote(s, "selanik", true)!;
        Assert.Equal(3, affordable.Quantity);
        Assert.Equal(81, affordable.Price);
        var command = new PlayerCommand("city_trade", "selanik", 81, "buy");
        town.Goods["aba"].Price = 31;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        Assert.Equal(100, s.Treasury);
        town.Goods["aba"].Price = 27;
        CommandHandler.Execute(s, command);
        Assert.Equal(19, s.Treasury);
        Assert.Equal(17, town.Goods["aba"].Stock);
        var w = s.Warehouses.Single(x => x.Id == "state_granary");
        w.Stock["wool"] = 30;
        town.Treasury = 15;
        Assert.Equal(1, s.Network.Quote(s, "selanik", false)!.Quantity);
        town.Treasury = 0;
        Assert.Null(s.Network.Quote(s, "selanik", false));
    }

    [Fact]
    public void PaidShipmentsReserveSpaceBeforeWeeklyPurchases()
    {
        var s = SimulationTests.City();
        var w = s.Warehouses.Single(x => x.Id == "state_granary");
        w.Capacity = w.Stock.Values.Sum() + 25;
        s.Cities["bursa"].Goods["silk_cloth"].Stock = 20;
        CommandHandler.Execute(s, new("city_trade", "bursa", 800, "buy"));
        w.BuyOrders.Clear();
        w.BuyOrders["wheat"] = 100;
        new Sim.Economy.WarehouseSystem().Step(s);
        Assert.Equal(5, w.PostedBuys["wheat"]);
        s.Week = 2;
        s.Network.Arrive(s);
        Assert.Equal(5, s.Network.DepotSpace(s, w));
    }

    [Fact]
    public void InvitationsPayForPassageAndRespectTheReceivingDistrict()
    {
        var s = SimulationTests.City();
        var before = s.Population;
        var order = new PlayerCommand("invite_city", "bursa", Choice: "port");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Cities["bursa"].Support = 50;
        s.Relief.PortShortage = 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Relief.PortShortage = 0;
        var cash = s.Treasury;
        CommandHandler.Execute(s, order);
        Assert.Equal(cash - 200, s.Treasury);
        Assert.Equal(2380, s.Cities["bursa"].Residents);
        Assert.Equal(before + 20, s.Population);
        Assert.Equal("port", s.Pops.Last().District);
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Week = 26;
        CommandHandler.Execute(s, order);
        Assert.Equal(40, s.Pops.Last().Size);
    }

    [Fact]
    public void RegionalMigrationIsQuarterlyConservativeAndAvoidsShortages()
    {
        var s = SimulationTests.City();
        var origin = s.Cities["bursa"];
        var target = s.Cities["selanik"];
        origin.Support = 40;
        target.Support = 80;
        var total = s.Cities.Values.Sum(c => c.Residents);
        s.Network.Migrate(s);
        Assert.Empty(s.Network.Moves);
        s.Week = 12;
        target.Shortfall = 1;
        s.Network.Migrate(s);
        Assert.Empty(s.Network.Moves);
        target.Shortfall = 0;
        s.Week = 25;
        s.Network.Migrate(s);
        s = s.Copy();
        s.Network.Migrate(s);
        var move = Assert.Single(s.Network.Moves);
        Assert.Equal("bursa", move.From);
        Assert.Equal("selanik", move.To);
        Assert.Equal(total, s.Cities.Values.Sum(c => c.Residents));
        Assert.Equal(3000 + move.Count, s.Cities["selanik"].Residents);
    }

    [Fact]
    public void OutboundSilkHonorsOwnershipBansAndTravelTime()
    {
        var s = SimulationTests.City();
        var w = s.Warehouses.Single(x => x.Id == "state_granary");
        w.Stock["raw_silk"] = 50;
        w.ProducerLots.Add(new() { GoodId = "raw_silk", Quantity = 38 });
        var bursa = s.Cities["bursa"];
        var cash = s.Treasury + bursa.Treasury;
        s.Policies.ExportBans.Add("raw_silk");
        Assert.Null(s.Network.Quote(s, "bursa", false));
        s.Policies.ExportBans.Clear();
        var order = new PlayerCommand("city_trade", "bursa", 360, "sell");
        CommandHandler.Execute(s, order);
        Assert.Equal(38, w.Stock["raw_silk"]);
        Assert.Equal(cash, s.Treasury + bursa.Treasury);
        Assert.Equal(60, bursa.Goods["raw_silk"].Stock);
        s.Week = 2;
        s.Network.Arrive(s);
        Assert.Equal(72, bursa.Goods["raw_silk"].Stock);
        Assert.Equal(12, s.TotalTradeVolume);
    }

    [Fact]
    public void ImportsPayOnceAndWaitForSpaceAfterArrival()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Goods["silk_cloth"].Stock = 25;
        var before = s.Treasury + city.Treasury;
        var order = new PlayerCommand("city_trade", "bursa", 800, "buy");
        CommandHandler.Execute(s, order);
        Assert.Equal(before, s.Treasury + city.Treasury);
        Assert.Equal(5, city.Goods["silk_cloth"].Stock);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s = s.Copy();
        var w = s.Warehouses.Single(w => w.Id == "state_granary");
        s.Week = 1;
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        s.Week++;
        w.Capacity = w.Stock.Values.Sum();
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        w.Capacity += 20;
        s.Network.Arrive(s);
        s.Network.Arrive(s);
        Assert.Equal(20, w.Stock["silk_cloth"]);
        Assert.Empty(s.Network.Shipments);
    }
}
