using Sim.Core;
using Sim.Trade;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PortNetworkTests
{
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
