using Sim.Core;
using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class HouseBalanceTests
{
    [Fact]
    public void SameShockLeavesOnlyTheUncommittedRivalAbleToTakeTheSlot()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        foreach (var id in new[] { "merchant", "armenian" })
        {
            s.Owners.Single(o => o.Id == id).Cash = 6000;
            s.Applications.Add(new() { Id = id, OwnerId = id, BuildingId = "weaver", SlotId = "test", Cost = 5000 });
            s.Bills.Mature(s, new() { RouteId = "persia", Payee = id, Payment = 1000 });
        }
        CommandHandler.Execute(s, new("term_credit", "vakif"));
        s = s.Copy();
        var merchant = HouseBalance.Read(s, "merchant");
        var rival = HouseBalance.Read(s, "armenian");
        Assert.Equal(7000, merchant.FinancialAssets);
        Assert.Equal(rival.FinancialAssets, merchant.FinancialAssets);
        Assert.Equal(3500, merchant.Investable);
        Assert.Equal(6000, rival.Investable);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("permit", "merchant")));
        CommandHandler.Execute(s, new("permit", "armenian"));
        Assert.Equal("armenian", s.Buildings.Single(b => b.SlotId == "test").OwnerId);
        Assert.Equal(1000, HouseBalance.Read(s, "armenian").Cash);
        Assert.Equal(6000, HouseBalance.Read(s, "merchant").Cash);
    }

    [Fact]
    public void AssignedFractionBelongsToExporterThroughFreezeAndCollection()
    {
        var s = SimulationTests.City();
        var cargo = new Cargo { Export = true, RouteId = "persia", OwnerId = "armenian",
            Payee = "merchant", Payment = 1000.75, GoodId = "cloth", Quantity = 10, ArrivalWeek = 156 };
        s.Cargoes.Add(cargo);
        double Assets() => HouseBalance.Read(s, "merchant").FinancialAssets + HouseBalance.Read(s, "armenian").FinancialAssets;
        Assert.Equal(.75, HouseBalance.Read(s, "armenian").InTransit);
        var before = Assets();
        s.Week = 156;
        s.Features.Trade = false;
        new TradeSystem().Step(s);
        Assert.Equal(before, Assets(), 8);
        Assert.Equal(1000, HouseBalance.Read(s, "merchant").Blocked);
        s.Week = 676;
        s.Bills.Resume(s);
        Assert.Equal(before, Assets(), 8);
        Assert.Equal(0, HouseBalance.Read(s, "merchant").Blocked);
    }
}
