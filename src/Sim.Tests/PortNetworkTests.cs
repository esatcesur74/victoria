using Sim.Core;
using Sim.Trade;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PortNetworkTests
{
    [Fact]
    public void FundedCropRequiresConstructionAndHarvestBeforeDutchTrade()
    {
        var s = SimulationTests.City();
        s.Week = 12 * 52;
        var project = AmsterdamMarket.FarmProject(s);
        var before = s.Treasury;
        CommandHandler.Execute(s, new("cotton_grant"));
        Assert.Equal(before - project.Cost, s.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("cotton_grant")));
        var store = s.Warehouses.Single();
        CommandHandler.Execute(s, new("warehouse_sell", store.Id, 80, "cotton"));
        var runner = new TickRunner();
        s.Features.Events = false;
        for (int n = 0; n <= 25; n++)
        {
            Assert.Equal(0, store.Stock.GetValueOrDefault("cotton"));
            s.Paused = false;
            Assert.True(runner.Advance(s));
        }
        Assert.True(store.Stock["cotton"] > 0);
        Assert.True(s.Routes.Single(r => r.Id == "amsterdam").SettledVolumes["cotton"] > 0);
    }

    [Fact]
    public void DutchBuyerPaysLockedBidOnlyAtArrivalAndTrustImprovesCapacity()
    {
        var s = SimulationTests.City();
        TradeSystem.Settle(s);
        Assert.Equal(32, s.Amsterdam.Cotton);
        s.Week = 12 * 52;
        s.Routes.RemoveAll(r => r.Id != "amsterdam");
        CommandHandler.Execute(s, new("port_charter", "dutch"));
        var r = s.Routes.Single();
        r.DelayWeeks = 2;
        r.LastVolumes["cotton"] = 20;
        s.Market["cotton"].Fulfillment = .5;
        var price = s.Amsterdam.Bid(r);
        TradeSystem.Settle(s);
        Assert.Equal(24, s.Amsterdam.Cotton);
        Assert.True(price < s.Amsterdam.Bid(r));
        Assert.Equal(price * 10 * (1 - r.Freight), Assert.Single(s.Cargoes).Payment, 8);
        s = s.Copy();
        s.Week += 2;
        r = s.Routes.Single();
        var capacity = TradeSystem.EffectiveCapacity(s, r);
        new TradeSystem().Step(s);
        Assert.Equal(34, s.Amsterdam.Cotton);
        Assert.DoesNotContain(s.Cargoes, c => c.Export);
        TradeSystem.Settle(s);
        Assert.Equal(26, s.Amsterdam.Cotton);
        Assert.Equal(51, s.Amsterdam.Trust);
        Assert.True(TradeSystem.EffectiveCapacity(s, r) > capacity);
    }

    [Fact]
    public void DutchShortageOnlyCostsTrustDuringAPierAgreement()
    {
        var s = SimulationTests.City();
        s.Week = 12 * 52;
        s.Amsterdam.Cotton = 0;
        TradeSystem.Settle(s);
        Assert.Equal(8, s.Amsterdam.Shortfall);
        Assert.Equal(50, s.Amsterdam.Trust);
        CommandHandler.Execute(s, new("port_charter", "dutch"));
        TradeSystem.Settle(s);
        Assert.Equal(49, s.Amsterdam.Trust);
        Assert.Equal(0, s.Amsterdam.Cotton);
    }

    [Fact]
    public void GuildPriorityProtectsInputsWithoutCreatingCotton()
    {
        var s = SimulationTests.City();
        s.Week = 12 * 52;
        var cotton = s.Market["cotton"];
        cotton.Sell = 80;
        cotton.Buy = 75;
        CommandHandler.Execute(s, new("port_charter", "guild"));
        new TradeSystem().Step(s);
        Assert.InRange(cotton.Buy, 75, 80);
        Assert.Equal(80, cotton.Sell);
        Assert.Equal(6, s.Charter.Opinion(s.Week, "loncalar"));
        Assert.Equal(-6, s.Charter.Opinion(s.Week, "tuccarlar"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("port_charter", "dutch")));
    }

    [Fact]
    public void PierRightsRequireAccessAndExpireWithoutChangingTreatyRates()
    {
        var s = SimulationTests.City();
        var route = s.Routes.Single(r => r.Id == "amsterdam");
        var cash = s.Treasury;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("port_charter", "dutch")));
        s.Week = 12 * 52;
        var capacity = TradeSystem.EffectiveCapacity(s, route);
        CommandHandler.Execute(s, new("port_charter", "dutch"));
        Assert.Equal(cash - 400, s.Treasury);
        Assert.Equal(capacity * 1.25, TradeSystem.EffectiveCapacity(s, route), 8);
        Assert.Equal(.03, TradeSystem.CustomsRate(s, route));
        s.Week += 52;
        Assert.Equal(capacity, TradeSystem.EffectiveCapacity(s, route), 8);
        Assert.Equal(0, s.Charter.Opinion(s.Week, "loncalar"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void PublicShipmentReservesCapacityAndArrivesOnce(int delay)
    {
        var s = Petition();
        var route = s.Routes.Single(r => r.Id == "istanbul");
        route.DelayWeeks = delay;
        var w = s.Warehouses.Single();
        var start = w.Stock["wheat"];
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("grain_petition", "accept"));
        CommandHandler.Execute(s, new("ship_relief"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("ship_relief")));
        Assert.Equal(start - 25, w.Stock["wheat"]);
        var file = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, file);
            s = SaveGame.Read(s.Defs, file);
            route = s.Routes.Single(r => r.Id == "istanbul");
            var trade = new TradeSystem();
            s.Market["wheat"].Sell = 500;
            trade.Step(s);
            Assert.True(route.LastVolumes.Values.Where(v => v > 0).Sum() <= TradeSystem.EffectiveCapacity(s, route) - 25 + 1e-7);
            if (delay > 0) Assert.Equal(0, s.IstanbulWheatStock);
            s.Week += delay;
            trade.Step(s);
            s.Week++;
            trade.Step(s);
            Assert.Equal(25, s.IstanbulWheatStock);
            Assert.Equal(reputation + 2, s.Reputation);
            Assert.Null(s.Petition.Deadline);
            Assert.Equal(0, s.Provisioning.GetValueOrDefault("wheat"));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void CannotShipPrivateLotsOrBypassABan()
    {
        var s = Petition();
        var w = s.Warehouses.Single();
        CommandHandler.Execute(s, new("grain_petition", "accept"));
        w.ProducerLots.Add(new() { GoodId = "wheat", Quantity = w.Stock["wheat"] - 24 });
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("ship_relief")));
        w.ProducerLots.Clear();
        CommandHandler.Execute(s, new("export_ban", "wheat", 1));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("ship_relief")));
        Assert.Null(s.Petition.ArrivalWeek);
    }

    private static SimState Petition()
    {
        var s = SimulationTests.City();
        for (int i = 0; i < 3; i++, s.Week++)
        {
            Assert.Null(s.Petition.Deadline);
            TradeSystem.Settle(s);
        }
        Assert.Equal(11, s.Petition.Deadline);
        return s;
    }

    [Theory]
    [InlineData("decline", 0)]
    [InlineData("accept", 3)]
    public void OnlyBrokenPromisesCostReputationAndRequestsHaveACooldown(string answer, int loss)
    {
        var s = Petition();
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("grain_petition", answer));
        s = s.Copy();
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("grain_petition", "accept")));
        for (; s.Week < 22; s.Week++) TradeSystem.Settle(s);
        Assert.Null(s.Petition.Deadline);
        Assert.Equal(reputation - loss, s.Reputation);
    }

    [Fact]
    public void RecoveryResetsTheShortageStreak()
    {
        var s = SimulationTests.City();
        for (; s.Week < 2; s.Week++) TradeSystem.Settle(s);
        s.IstanbulWheatStock = 100;
        TradeSystem.Settle(s);
        Assert.Equal(0, s.Petition.ShortWeeks);
        Assert.Null(s.Petition.Deadline);
    }
}
