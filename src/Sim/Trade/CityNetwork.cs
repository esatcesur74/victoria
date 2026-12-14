using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record Migration(int Week, string From, string To, int Count);

public sealed record CityShipment(string City, string Good, int Quantity, long Price, int Arrival, bool ToIzmir);

public sealed class CityNetwork
{
    public List<Migration> Moves { get; set; } = [];
    public int LastMoveWeek { get; set; } = -1;

    public void Migrate(SimState s)
    {
        if (!s.Features.Politics || !s.Features.Trade || s.Cities.Count < 2 ||
            (s.Week + 1) % 13 != 0 || LastMoveWeek == s.Week) return;
        LastMoveWeek = s.Week;
        var ranked = s.Cities.OrderBy(pair => pair.Value.Support)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
        var origin = ranked.First();
        var destination = ranked.Last();
        var gap = destination.Value.Support - origin.Value.Support;
        if (gap < 10 || origin.Value.Residents < 100 || destination.Value.Shortfall > 0) return;
        var people = Math.Min(25, (int)(origin.Value.Residents * .0002 * gap));
        if (people <= 0) return;
        origin.Value.Residents -= people;
        destination.Value.Residents += people;
        RecordMove(s.Week, origin.Key, destination.Key, people);
    }

    private void RecordMove(int week, string from, string to, int count)
    {
        Moves.Add(new(week, from, to, count));
        if (Moves.Count > 8) Moves.RemoveAt(0);
    }

    public List<CityShipment> Shipments { get; set; } = [];

    private static Warehouse? Depot(SimState s) => s.Warehouses.FirstOrDefault(w =>
        w.Id == "state_granary" && w.OwnerId == "state" && WarehouseSystem.Operational(s, w));

    public CityShipment? Quote(SimState s, string id, bool toIzmir)
    {
        if (!s.Features.Trade || !s.Features.Storage || s.GameOver ||
            !s.Cities.TryGetValue(id, out var city) || Depot(s) is not { } depot ||
            Shipments.Any(x => x.City == id && x.ToIzmir == toIzmir)) return null;
        var good = toIzmir ? city.Product : city.Material;
        if (s.Policies.BannedGoods.Contains(good) || !s.Defs.Goods[good].Storable) return null;
        var stock = city.Goods[good];
        if (!toIzmir)
        {
            if (s.Policies.ExportBans.Contains(good)) return null;
            var publicStock = depot.Stock.GetValueOrDefault(good) -
                depot.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity);
            var room = city.WorkshopCapacity * city.InputPerUnit * 8 - stock.Stock;
            var count = (int)Math.Floor(Math.Min(20, Math.Min(publicStock, room)));
            if (count < 1) return null;
            return new(id, good, count, (long)Math.Floor(count * stock.Price),
                s.Week + (id == "bursa" ? 2 : 3), false);
        }
        var space = depot.Capacity - depot.Stock.Values.Sum() - Shipments.Where(x => x.ToIzmir).Sum(x => x.Quantity);
        var units = (int)Math.Floor(Math.Min(20, Math.Min(stock.Stock, space)));
        if (units < 1) return null;
        var price = (long)Math.Ceiling(units * stock.Price);
        return new(id, good, units, price, s.Week + (id == "bursa" ? 2 : 3), true);
    }

    public void Dispatch(SimState s, PlayerCommand c)
    {
        if (c.Choice is not ("buy" or "sell") || Quote(s, c.Target, c.Choice == "buy") is not { } offer
            || offer.Price != c.Value || (offer.ToIzmir ? s.Treasury : s.Cities[c.Target].Treasury) < offer.Price)
            throw new InvalidOperationException("Teklif değişti veya hazine yetersiz.");
        var city = s.Cities[c.Target];
        var transfer = offer.ToIzmir ? offer.Price : -offer.Price;
        var balance = checked(city.Treasury + transfer);
        s.Treasury = checked(s.Treasury - transfer);
        city.Treasury = balance;
        if (offer.ToIzmir) city.Goods[offer.Good].Stock -= offer.Quantity;
        else Depot(s)!.Stock[offer.Good] -= offer.Quantity;
        Shipments.Add(offer);
        s.Notify($"{city.Name} · {offer.Quantity} birim {s.Defs.Goods[offer.Good].Name} yola çıktı.");
    }

    public void Arrive(SimState s)
    {
        if (Shipments.Count == 0 || Depot(s) is not { } depot) return;
        foreach (var cargo in Shipments.Where(x => x.Arrival <= s.Week).ToArray())
        {
            if (s.Policies.BannedGoods.Contains(cargo.Good)) continue;
            if (cargo.ToIzmir)
            {
                if (depot.Capacity - depot.Stock.Values.Sum() < cargo.Quantity) continue;
                depot.Stock[cargo.Good] = depot.Stock.GetValueOrDefault(cargo.Good) + cargo.Quantity;
            }
            else
            {
                var city = s.Cities[cargo.City];
                var stock = city.Goods[cargo.Good];
                if (stock.Stock + cargo.Quantity > city.WorkshopCapacity * city.InputPerUnit * 8) continue;
                stock.Stock += cargo.Quantity;
            }
            Shipments.Remove(cargo);
            s.TotalTradeVolume += cargo.Quantity;
            var destination = cargo.ToIzmir ? "İzmir" : s.Cities[cargo.City].Name;
            s.Notify($"{destination} · {cargo.Quantity} birim {s.Defs.Goods[cargo.Good].Name} teslim edildi.");
        }
    }
}
