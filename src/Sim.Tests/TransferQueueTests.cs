using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class TransferQueueTests
{
    [Fact]
    public void OldestLotFirstAndOneFeeAcrossReloadAndDuplicateArrival()
    {
        var s = SimulationTests.City();
        var cash = s.Treasury;
        var depot = s.Warehouses.Single();
        depot.Stock.Clear();
        s.Network.Shipments.Add(new("selanik", "aba", 20, 540, 3, true));
        s.Network.Shipments.Add(new("bursa", "silk_cloth", 20, 800, 2, true));
        s.Week = 3;
        s.Network.Arrive(s);
        Assert.Equal(20, depot.Stock["silk_cloth"]);
        Assert.Equal("selanik", Assert.Single(s.Network.Shipments).City);
        s = s.Copy();
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        s.Week++;
        s.Network.Arrive(s);
        s.Network.Arrive(s);
        Assert.Empty(s.Network.Shipments);
        Assert.Equal(4, s.Network.WaitingFees);
        Assert.Equal(cash - 4, s.Treasury);
        Assert.Equal(40, s.TotalTradeVolume);
    }

    [Fact]
    public void FullDepotWaitsWithoutConsumingTransferCapacityOrOverdrawingBuyer()
    {
        var s = SimulationTests.City();
        var depot = s.Warehouses.Single();
        depot.Stock.Clear();
        depot.Capacity = 9;
        var lot = new CityShipment("bursa", "silk_cloth", 10, 400, 0, true);
        s.Network.Shipments.Add(lot);
        s.Network.Arrive(s);
        Assert.Equal(0, s.Network.HandledUnits);
        depot.Capacity++;
        s.Week = 2;
        s.Treasury = 1;
        s.Network.Arrive(s);
        Assert.Single(s.Network.Shipments);
        Assert.Equal(1, s.Treasury);
        s.Treasury++;
        s.Network.Arrive(s);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(10, depot.Stock["silk_cloth"]);
        Assert.Equal(400, CityNetwork.WaitingCost(lot, 1000));
    }
}
