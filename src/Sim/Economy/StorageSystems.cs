using Sim.Core;
namespace Sim.Economy;

public sealed class ModifierSystem : ISimSystem
{
    public void Step(SimState s)
    {
        s.WeekOpeningTreasury = s.Treasury;
        s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week);
        s.CurrencyValue = s.Multiplier("currency");
        s.TaxFarms.RemoveAll(f => f.ExpiresWeek <= s.Week);
        s.TaxIncome.Clear();
        foreach (var m in s.Market.Values)
        {
            m.PreviousBuy = m.Buy; m.PreviousSell = m.Sell;
            m.Buy = m.Sell = m.BlackMarket = 0;
        }
        if (s.Features.Storage)
            foreach (var w in s.Warehouses)
            {
                w.PostedBuys.Clear(); w.PostedSells.Clear();
                foreach (var id in w.Stock.Keys.ToArray()) w.Stock[id] *= 1 - s.Defs.Goods[id].SpoilRateWeekly;
            }
    }
}

public sealed class HarvestSystem : ISimSystem
{
    public void Step(SimState s)
    {
        if (!s.Features.Storage) return;
        foreach (var b in s.Buildings.Where(b => b.ConstructionWeeks == 0))
        {
            var d = s.Defs.Buildings[b.DefId];
            if (!d.HarvestWeeks.Contains(s.WeekOfYear) || b.MethodId.Length == 0) continue;
            foreach (var (id, qty) in s.Defs.Methods[b.MethodId].Outputs)
            {
                if (s.Policies.BannedGoods.Contains(id)) continue;
                var amount = qty * b.Level * b.Occupancy * d.HarvestMultiplier * s.Multiplier("harvest");
                var tithe = s.Features.Politics ? amount * s.Policies.TitheRate : 0;
                s.TaxIncome["tithe"] = s.TaxIncome.GetValueOrDefault("tithe") + tithe * s.Market[id].Price;
                amount -= tithe;
                foreach (var w in s.Warehouses.OrderBy(w => w.OwnerId == b.OwnerId ? 0 : 1))
                {
                    if (!WarehouseSystem.Operational(s, w)) continue;
                    var owner = s.Owners.First(o => o.Id == w.OwnerId);
                    var cash = owner.Type == "state" ? s.Treasury : owner.Cash;
                    var accepted = Math.Min(amount, Math.Min(Math.Max(0, w.Capacity - w.Stock.Values.Sum()), Math.Max(0, cash) / s.Market[id].Price));
                    if (!s.Defs.Goods[id].Storable) break;
                    w.Stock[id] = w.Stock.GetValueOrDefault(id) + accepted;
                    amount -= accepted;
                    // Warehouse buys harvest from its producer at current market price.
                    var value = (long)(accepted * s.Market[id].Price);
                    if (owner.Type == "state") s.AddTreasury(-value);
                    else owner.Cash -= value;
                    SettlementSystem.Transfer(b, value);
                    if (amount <= 0) break;
                }
                if (amount > 0) s.Notify($"Ambar kapasitesi aşıldı: {s.Defs.Goods[id].Name} {amount:F0} birim kayıp.");
            }
        }
    }
}

public sealed class WarehouseSystem : ISimSystem
{
    public static bool Operational(SimState s, Warehouse w) => w.BuildingId is null || s.Buildings.Any(b => b.Id == w.BuildingId && b.ConstructionWeeks == 0);
    public void Step(SimState s)
    {
        if (!s.Features.Storage) return;
        foreach (var w in s.Warehouses)
        {
            w.PostedSells.Clear(); w.PostedBuys.Clear();
            if (!Operational(s, w)) continue;
            foreach (var (id, requested) in w.SellOrders)
                if (!s.Policies.BannedGoods.Contains(id))
                {
                    var quantity = Math.Min(requested, w.Stock.GetValueOrDefault(id));
                    w.PostedSells[id] = quantity; s.Market[id].Sell += quantity;
                }
            var remaining = Math.Max(0, w.Capacity - w.Stock.Values.Sum());
            var owner = s.Owners.First(o => o.Id == w.OwnerId);
            var budget = Math.Max(0, owner.Type == "state" ? s.Treasury : owner.Cash);
            foreach (var (id, requested) in w.BuyOrders)
            {
                if (s.Policies.BannedGoods.Contains(id)) continue;
                var maximumPrice = s.Defs.Goods[id].BasePrice * 1.75;
                var order = Math.Min(requested, Math.Min(remaining, budget / maximumPrice));
                w.PostedBuys[id] = order;
                s.Market[id].Buy += order; remaining -= order; budget -= (long)Math.Ceiling(order * maximumPrice);
            }
        }
    }

    public static void Settle(SimState s)
    {
        if (!s.Features.Storage) return;
        foreach (var w in s.Warehouses)
        {
            if (!Operational(s, w)) continue;
            double income = 0;
            foreach (var (id, order) in w.PostedSells)
            {
                if (s.Policies.BannedGoods.Contains(id)) continue;
                var m = s.Market[id];
                var qty = order * m.SoldFraction;
                w.Stock[id] = Math.Max(0, w.Stock.GetValueOrDefault(id) - qty);
                income += order * m.RevenuePerOfferedUnit;
            }
            foreach (var (id, order) in w.PostedBuys)
            {
                var m = s.Market[id];
                var blackFraction = m.Buy <= 0 ? 0 : m.BlackMarket / m.Buy;
                var qty = order * (m.Fulfillment + blackFraction);
                w.Stock[id] = w.Stock.GetValueOrDefault(id) + qty;
                income -= order * (m.Fulfillment * m.Price + blackFraction * m.FreePrice);
            }
            var owner = s.Owners.First(o => o.Id == w.OwnerId);
            if (owner.Type == "state") s.AddTreasury(income); else owner.Cash = checked(owner.Cash + (long)income);
        }
    }
}
