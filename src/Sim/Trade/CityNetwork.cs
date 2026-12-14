using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record CityShipment(string City, string Good, int Quantity, long Price, int Arrival, bool ToIzmir);

public sealed class CityNetwork
{
    public List<CityShipment> Shipments { get; set; } = [];

    private static Warehouse? Depot(SimState s) => s.Warehouses.FirstOrDefault(w =>
        w.Id == "state_granary" && w.OwnerId == "state" && WarehouseSystem.Operational(s, w));

    public CityShipment? Quote(SimState s, string id, bool toIzmir)
    {
        if (!s.Features.Trade || !s.Features.Storage || s.GameOver || !toIzmir ||
            !s.Cities.TryGetValue(id, out var city) || Depot(s) is not { } depot ||
            Shipments.Any(x => x.City == id && x.ToIzmir == toIzmir)) return null;
        var good = city.Product;
        if (s.Policies.BannedGoods.Contains(good) || !s.Defs.Goods[good].Storable) return null;
        var stock = city.Goods[good];
        var space = depot.Capacity - depot.Stock.Values.Sum() - Shipments.Where(x => x.ToIzmir).Sum(x => x.Quantity);
        var units = (int)Math.Floor(Math.Min(20, Math.Min(stock.Stock, space)));
        if (units < 1) return null;
        var price = (long)Math.Ceiling(units * stock.Price);
        return new(id, good, units, price, s.Week + (id == "bursa" ? 2 : 3), true);
    }

    public void Dispatch(SimState s, PlayerCommand c)
    {
        if (c.Choice is not ("buy" or "sell") || Quote(s, c.Target, c.Choice == "buy") is not { } offer
            || offer.Price != c.Value || s.Treasury < offer.Price)
            throw new InvalidOperationException("Teklif değişti veya hazine yetersiz.");
        var city = s.Cities[c.Target];
        city.Treasury = checked(city.Treasury + offer.Price);
        s.Treasury -= offer.Price;
        city.Goods[offer.Good].Stock -= offer.Quantity;
        Shipments.Add(offer);
        s.Notify($"{city.Name} · {offer.Quantity} birim {s.Defs.Goods[offer.Good].Name} yola çıktı.");
    }

    public void Arrive(SimState s)
    {
        if (Shipments.Count == 0 || Depot(s) is not { } depot) return;
        foreach (var cargo in Shipments.Where(x => x.Arrival <= s.Week).ToArray())
        {
            if (s.Policies.BannedGoods.Contains(cargo.Good) ||
                depot.Capacity - depot.Stock.Values.Sum() < cargo.Quantity) continue;
            depot.Stock[cargo.Good] = depot.Stock.GetValueOrDefault(cargo.Good) + cargo.Quantity;
            Shipments.Remove(cargo);
            s.TotalTradeVolume += cargo.Quantity;
            s.Notify($"{s.Defs.Goods[cargo.Good].Name} · {cargo.Quantity} birim İzmir ambarına ulaştı.");
        }
    }
}
