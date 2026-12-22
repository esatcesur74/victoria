namespace Sim.Economy;

using Sim.Core;

// A snapshot of physical goods held in the regional supply network.
// Producer lots are already included in depot stock.
public sealed record NetworkStock(double Depot, double InTransit, double Regional)
{
    public double Total => Depot + InTransit + Regional;

    public static NetworkStock Read(SimState s, string good) => new(
        s.Warehouses.Where(w => w.Id == "state_granary" && w.OwnerId == "state")
            .Sum(w => w.Stock.GetValueOrDefault(good)),
        s.Network.Shipments.Where(c => c.Good == good).Sum(c => (double)c.Quantity),
        s.Cities.Values.Sum(c => c.Goods.GetValueOrDefault(good)?.Stock ?? 0) +
        s.Network.Hoards.Where(h => h.Good == good).Sum(h => (double)h.Units));
}
