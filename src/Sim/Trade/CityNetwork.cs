using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed class SupplyOrder
{
    public bool ToIzmir { get; set; }
    public long Limit { get; set; }
    public long Spent { get; set; }
    public int Units { get; set; }
    public int Until { get; set; }
    public int LastWeek { get; set; } = -1;
}

public sealed record Migration(int Week, string From, string To, int Count);

public sealed record CityShipment(string City, string Good, int Quantity, long Price, int Arrival, bool ToIzmir);

public sealed partial class CityNetwork
{
    public long WeeklyLimit { get; set; } = long.MaxValue;
    public int SpendingWeek { get; set; } = -1;
    public long AutomaticSpent { get; set; }

    public long Remaining(SimState s)
    {
        if (s.GameOver || s.PendingEvent != null || s.PublicPayrollArrears > .01 || s.Credit?.Overdue == true)
            return 0;
        return Math.Max(0, Math.Max(0, WeeklyLimit) - (SpendingWeek == s.Week ? AutomaticSpent : 0));
    }

    internal void Charge(SimState s, long amount)
    {
        if (SpendingWeek != s.Week) { SpendingWeek = s.Week; AutomaticSpent = 0; }
        AutomaticSpent = checked(AutomaticSpent + amount);
    }

    public HashSet<string> Replenish { get; set; } = [];

    public void SetBuffer(SimState s, PlayerCommand command)
    {
        if (!s.Features.Storage || !s.Features.Trade || s.GameOver || Depot(s) is not { } store ||
            !s.Cities.TryGetValue(command.Target, out var city) || command.Value is not (0 or 1) ||
            city.Material is not ("wool" or "raw_silk"))
            throw new InvalidOperationException("Bu şehir için stok hedefi belirlenemiyor.");
        if (command.Value == 0) Replenish.Remove(city.Material);
        else if (store.BuyOrders.GetValueOrDefault(city.Material) > 0 || store.SellOrders.GetValueOrDefault(city.Material) > 0)
            throw new InvalidOperationException("Önce mevcut ambar emrini kapat.");
        else Replenish.Add(city.Material);
    }

    public IEnumerable<KeyValuePair<string, double>> Purchases(Warehouse store)
    {
        foreach (var order in store.BuyOrders) yield return order;
        if (store.Id != "state_granary" || store.OwnerId != "state") yield break;
        foreach (var good in Replenish.Order(StringComparer.Ordinal))
        {
            if (store.BuyOrders.GetValueOrDefault(good) > 0 || store.SellOrders.GetValueOrDefault(good) > 0) continue;
            var stock = store.Stock.GetValueOrDefault(good) -
                store.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity);
            if (stock < 40) yield return new(good, Math.Min(10, 40 - stock));
        }
    }

    public Dictionary<string, SupplyOrder> Orders { get; set; } = [];

    public void SetOrder(SimState s, PlayerCommand c)
    {
        if (!s.Features.Trade || !s.Features.Storage || s.GameOver || !s.Cities.ContainsKey(c.Target))
            throw new InvalidOperationException("Geçersiz ikmal hattı.");
        if (c.Choice == "stop" && Orders.Remove(c.Target)) return;
        if (c.Choice is not ("buy" or "sell") || Orders.ContainsKey(c.Target) || c.Value is not (500 or 1500))
            throw new InvalidOperationException("İkmal emri geçersiz.");
        Orders.Add(c.Target, new() { ToIzmir = c.Choice == "buy", Limit = (long)c.Value, Until = s.Week + 13 });
    }

    // Opt in by scenario. Trade still needs an explicit sell mandate from the player.
    public Dictionary<string, IntercityCredit> Loans { get; set; } = [];
    public HashSet<string> Rivals { get; set; } = [];
    public int LastReview { get; set; } = -1;

    private void ReviewRivals(SimState s)
    {
        if (Rivals.Count == 0 || s.Week % 13 != 0 || LastReview == s.Week || s.GameOver) return;
        LastReview = s.Week;
        foreach (var id in Rivals.Order(StringComparer.Ordinal))
        {
            if (!s.Cities.TryGetValue(id, out var city)) continue;
            var plan = LocalPlan.Decide(city);
            if (s.Features.Politics && city.PolicyUntil <= s.Week && city.Policy != plan.Policy)
                city.SetPolicy(s, plan.Policy);
            if (plan.Expand && city.ExpansionBlocker(s) == null) city.Expand(s);
        }
    }

    public void Supply(SimState s)
    {
        Maintain(s);
        // Settle contractual obligations before discretionary purchases.
        ReviewQuality(s);
        ClearForwards(s);
        if (s.Features.Trade && !s.GameOver)
        {
            foreach (var bank in PrivateBanks.Values.OrderBy(b => b.Founder, StringComparer.Ordinal))
                bank.CollectLoan(s);
            foreach (var bank in PrivateBanks.Values) bank.PayYield(s);
        }
        CollectRent(s);
        BuyLuxuries(s);
        if (Rivals.Count > 0) SendPrices(s);
        ReviewRivals(s);
        if (Orders.Count == 0) return;
        foreach (var (id, order) in Orders.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray())
        {
            if (order.Until > s.Week && order.LastWeek != s.Week)
            {
                order.LastWeek = s.Week;
                var buyer = order.ToIzmir ? s.Treasury : s.Cities[id].Treasury;
                var budget = Math.Min(order.Limit - order.Spent, Math.Max(0, buyer - 500));
                if (!order.ToIzmir && Rivals.Contains(id))
                    budget = Math.Min(budget, RivalBudget(id,s.Cities[id],s.Week));
                var offer = Quote(s, id, order.ToIzmir, Math.Min(budget, Remaining(s)));
                if (offer != null)
                {
                    var reference = s.Market[offer.Good].Price * offer.Quantity;
                    if (order.ToIzmir ? offer.Price <= reference : offer.Price >= reference)
                    {
                        Transfer(s, offer);
                        Charge(s, offer.Price);
                        order.Spent += offer.Price;
                        order.Units += offer.Quantity;
                    }
                }
            }
            if (s.Week + 1 < order.Until && order.Spent < order.Limit) continue;
            Orders.Remove(id);
            s.Notify($"{s.Cities[id].Name} ikmali sona erdi · {order.Units} birim, {order.Spent} akçe.");
        }
    }

    public double DepotSpace(SimState s, Warehouse depot)
    {
        var reserved = depot.Id == "state_granary" && depot.OwnerId == "state"
            ? Shipments.Where(x => x.ToIzmir).Sum(x => x.Quantity) : 0;
        return Math.Max(0, depot.Capacity - depot.Stock.Values.Sum() - reserved);
    }

    public int InvitationUntil { get; set; }
    public const int Passage = 200;
    public const int Arrivals = 20;

    public string? InvitationBlocker(SimState s, string origin, string district)
    {
        if (!s.Features.Trade || !s.Features.Politics || s.GameOver || s.CityId != "izmir_1600" ||
            !s.Cities.TryGetValue(origin, out var town) || district is not ("port" or "inland"))
            return "Geçersiz göç daveti.";
        if (OtherResidents(origin,town) < Arrivals)
            return "Davet için yeterli usta dışı nüfus yok.";
        if (s.Week < InvitationUntil) return $"Yeni davet için {InvitationUntil - s.Week} hafta kaldı.";
        if (town.Residents < 120 || town.Support >= 60) return "Kaynak şehirde destek 60 altında olmalı ve en az 120 kişi yaşamalı.";
        if (s.Treasury < Passage) return $"{s.Defs.City.Name} hazinesi yetersiz.";
        var census = Population.Districts.Census(s, district);
        if (census.Capacity - census.Residents < Arrivals) return "Mahallede yeterli yer yok.";
        if ((district == "port" ? s.Relief.PortShortage : s.Relief.InlandShortage) > 0)
            return "Mahallede ekmek açığı var.";
        return null;
    }

    public void Invite(SimState s, string origin, string district)
    {
        if (InvitationBlocker(s, origin, district) is string reason) throw new InvalidOperationException(reason);
        var city = s.Cities[origin];
        var job = origin == "istanbul" ? "hamal" : "kalfa_cirak";
        var id = $"settlers_{origin}_{district}";
        var group = s.Pops.SingleOrDefault(p => p.Id == id && p.District == district);
        if (group == null)
        {
            group = new() { Id = s.Pops.Any(p => p.Id == id) ? $"{id}_{s.Week}" : id,
                Profession = job, Millet = "muslim", District = district };
            s.Pops.Add(group);
        }
        group.Size += Arrivals;
        city.Residents -= Arrivals;
        s.Treasury -= Passage;
        InvitationUntil = s.Week + 26;
        RecordMove(s.Week, origin, "izmir", Arrivals);
        s.Notify($"{city.Name} şehrinden {Arrivals} kişi {Politics.DistrictRelief.Name(district)} mahallesine yerleşti.");
    }

    public List<Migration> Moves { get; set; } = [];
    public int LastMoveWeek { get; set; } = -1;

    public void Migrate(SimState s)
    {
        if (!s.Features.Politics || !s.Features.Trade || s.Cities.Count < 2 ||
            (s.Week + 1) % 13 != 0 || LastMoveWeek == s.Week) return;
        LastMoveWeek = s.Week;
        if (Trades.Count > 0) MoveMasters(s);
        var ranked = s.Cities.OrderBy(pair => pair.Value.Support)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
        var origin = ranked.First();
        var destination = ranked.Last();
        var gap = destination.Value.Support - origin.Value.Support;
        if (gap < 10 || origin.Value.Residents < 100 || destination.Value.Shortfall > 0) return;
        var people = Math.Min(25, (int)(origin.Value.Residents * .0002 * gap));
        people = Math.Min(people,OtherResidents(origin.Key,origin.Value));
        if (Trades.TryGetValue(destination.Key,out var housing))
            people = Math.Min(people,housing.Housing - destination.Value.Residents);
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

    public CityShipment? Quote(SimState s, string id, bool toIzmir, long budget = long.MaxValue)
    {
        if (!s.Features.Trade || !s.Features.Storage || s.GameOver ||
            !s.Cities.TryGetValue(id, out var city) || Depot(s) is not { } depot ||
            Shipments.Any(x => x.City == id && x.ToIzmir == toIzmir)) return null;
        var good = toIzmir ? city.Product : city.Material;
        if (s.Policies.BannedGoods.Contains(good) || !s.Defs.Goods[good].Storable) return null;
        var stock = city.Goods[good];
        var available = Math.Min(budget, toIzmir ? s.Treasury : city.Treasury);
        if (available < 1 || stock.Price <= 0) return null;
        var capacity = (city.RoadOpen() ? 30 : 20) + (s.Compact.Built.Contains("caravan") ? 5 : 0);
        if (city.RoadOpen() && Roads.TryGetValue(id,out var road)) capacity = road.Capacity(capacity);
        if (Port != null) capacity = Math.Min(capacity,Port.Capacity(35));
        var unitPrice = stock.Price;
        if (toIzmir && Specialties.TryGetValue(id, out var craft)) unitPrice *= 1 + craft.Grade / 100d;
        if (toIzmir && ImportStandards.TryGetValue(id, out var coin)) unitPrice *= coin.Premium();
        var lot = Math.Min(capacity, Math.Floor(available / unitPrice));
        var arrival = s.Week + (id == "bursa" ? 2 : 3) - (city.RoadOpen() ? 1 : 0);
        if (!toIzmir)
        {
            if (s.Policies.ExportBans.Contains(good)) return null;
            var publicStock = depot.Stock.GetValueOrDefault(good) -
                depot.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity);
            var room = city.WorkshopCapacity * city.InputPerUnit * 8 - stock.Stock;
            var count = (int)Math.Floor(Math.Min(lot, Math.Min(publicStock, room)));
            if (count < 1) return null;
            return new(id, good, count, (long)Math.Floor(count * stock.Price),
                arrival, false);
        }
        var space = DepotSpace(s, depot);
        var units = (int)Math.Floor(Math.Min(lot, Math.Min(stock.Stock, space)));
        if (units < 1) return null;
        var price = (long)Math.Ceiling(units * unitPrice);
        return new(id, good, units, price, arrival, true);
    }

    public void Dispatch(SimState s, PlayerCommand c)
    {
        if (c.Choice is not ("buy" or "sell") || Quote(s, c.Target, c.Choice == "buy") is not { } offer
            || offer.Price != c.Value || (offer.ToIzmir ? s.Treasury : s.Cities[c.Target].Treasury) < offer.Price)
            throw new InvalidOperationException("Teklif değişti veya hazine yetersiz.");
        Transfer(s, offer);
    }

    private void Transfer(SimState s, CityShipment offer)
    {
        var city = s.Cities[offer.City];
        var transfer = offer.ToIzmir ? offer.Price : -offer.Price;
        var balance = checked(city.Treasury + transfer);
        s.Treasury = checked(s.Treasury - transfer);
        city.Treasury = balance;
        if (offer.ToIzmir) city.Goods[offer.Good].Stock -= offer.Quantity;
        else Depot(s)!.Stock[offer.Good] -= offer.Quantity;
        Shipments.Add(offer);
        s.Notify($"{city.Name} · {offer.Quantity} birim {s.Defs.Goods[offer.Good].Name} yola çıktı.");
    }

    public int HandlingWeek { get; set; } = -1;
    public int HandledUnits { get; set; }
    public long WaitingFees { get; set; }

    // One akçe per started ten units per complete week. Never exceed cargo value.
    public static long WaitingCost(CityShipment cargo, int week) =>
        Math.Min(cargo.Price, Math.Max(0L, (long)week - cargo.Arrival) * ((cargo.Quantity + 9L) / 10));

    public void Arrive(SimState s)
    {
        if (Shipments.Count == 0 || Depot(s) is not { } depot) return;
        if (HandlingWeek != s.Week) { HandledUnits = 0; HandlingWeek = s.Week; }
        // One shared transfer point fits even the largest upgraded caravan.
        // Stable arrival order breaks ties by dispatch order.
        foreach (var cargo in Shipments.Where(x => x.Arrival <= s.Week).OrderBy(x => x.Arrival).ToArray())
        {
            if (s.Policies.BannedGoods.Contains(cargo.Good)) continue;
            if (HandledUnits + cargo.Quantity > 35) break;
            var fee = WaitingCost(cargo, s.Week);
            if (fee > 0 && (cargo.ToIzmir ? s.Treasury : s.Cities[cargo.City].Treasury) < fee) continue;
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
            HandledUnits += cargo.Quantity;
            if (cargo.ToIzmir) s.Treasury -= fee;
            else s.Cities[cargo.City].Treasury -= fee;
            WaitingFees += fee;
            if (fee > 0) s.Notify($"Aktarma bekleme bedeli: {fee} akçe.");
            Shipments.Remove(cargo);
            s.TotalTradeVolume += cargo.Quantity;
            var destination = cargo.ToIzmir ? s.Defs.City.Name : s.Cities[cargo.City].Name;
            s.Notify($"{destination} · {cargo.Quantity} birim {s.Defs.Goods[cargo.Good].Name} teslim edildi.");
        }
    }
}
