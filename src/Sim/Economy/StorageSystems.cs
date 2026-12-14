using Sim.Core;
namespace Sim.Economy;

public sealed class ModifierSystem : ISimSystem
{
    public void Step(SimState s)
    {
        s.WeekOpeningTreasury = s.Treasury;
        s.Modifiers.RemoveAll(m => m.ExpiresWeek <= s.Week);
        s.CurrencyValue = s.Multiplier("currency");
        s.Revenue.Expire(s, s.Week);
        s.TaxIncome.Clear();
        s.ReservedCash.Clear();
        new Politics.RuleSystem().Step(s);
        foreach (var m in s.Market.Values)
        {
            m.PreviousBuy = m.Buy; m.PreviousSell = m.Sell;
            m.Buy = m.Sell = m.BlackMarket = 0;
        }
        if (s.Features.Storage)
            foreach (var w in s.Warehouses)
            {
                w.PostedBuys.Clear(); w.PostedSells.Clear();
                if (w.GrainUpgradeWeek == s.Week) s.Notify("Şehir ambarı yenilendi. Buğday ve arpa kaybı yarıya indi.");
                double Retained(string id)
                {
                    var loss = s.Defs.Goods[id].SpoilRateWeekly;
                    if (id is "wheat" or "barley")
                    {
                        if (w.GrainUpgradeWeek <= s.Week) loss *= .5;
                        if (w.Id == "state_granary" && s.Compact.Built.Contains("grain")) loss *= .75;
                    }
                    return 1 - loss;
                }
                foreach (var id in w.Stock.Keys.ToArray()) w.Stock[id] *= Retained(id);
                foreach (var lot in w.ProducerLots) lot.Quantity *= Retained(lot.GoodId);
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
                var amount = qty * b.Level * b.Occupancy * d.HarvestMultiplier * s.Multiplier("harvest") * s.Multiplier($"harvest:{id}");
                var tithe = s.Features.Politics ? amount * s.Compact.Tithe(s) : 0;
                s.TaxIncome["tithe"] = s.TaxIncome.GetValueOrDefault("tithe") + tithe * s.Market[id].Price;
                amount -= tithe;
                foreach (var w in s.Warehouses.OrderBy(w => w.OwnerId == b.OwnerId ? 0 : 1))
                {
                    if (!WarehouseSystem.Operational(s, w)) continue;
                    var accepted = Math.Min(amount, s.Network.DepotSpace(s, w));
                    if (!s.Defs.Goods[id].Storable) break;
                    w.Stock[id] = w.Stock.GetValueOrDefault(id) + accepted;
                    amount -= accepted;
                    // Storage is custody, not a compulsory treasury purchase. Ownership
                    // stays with the producer until the warehouse clears a sale.
                    var lot=w.ProducerLots.FirstOrDefault(l=>l.GoodId==id&&l.BuildingId==b.Id);
                    if(lot is null)w.ProducerLots.Add(new(){GoodId=id,BuildingId=b.Id,OwnerId=b.OwnerId,Quantity=accepted});
                    else lot.Quantity+=accepted;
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
            var remaining = s.Network.DepotSpace(s, w);
            var owner = s.Owners.First(o => o.Id == w.OwnerId);
            var budget = Math.Max(0, (owner.Type == "state" ? s.Treasury : owner.Cash)-s.ReservedCash.GetValueOrDefault(owner.Id));
            foreach (var (id, requested) in s.Network.Purchases(w))
            {
                if (s.Policies.BannedGoods.Contains(id)) continue;
                var maximumPrice = s.Defs.Goods[id].BasePrice * 1.75;
                var order = Math.Min(requested, Math.Min(remaining, budget / maximumPrice));
                w.PostedBuys[id] = order;
                s.Market[id].Buy += order; remaining -= order; budget -= (long)Math.Ceiling(order * maximumPrice);
                s.ReservedCash[owner.Id]=s.ReservedCash.GetValueOrDefault(owner.Id)+(long)Math.Ceiling(order*maximumPrice);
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
                var stock=w.Stock.GetValueOrDefault(id);
                var proceeds=order*m.RevenuePerOfferedUnit;
                double producerProceeds=0;
                foreach(var lot in w.ProducerLots.Where(l=>l.GoodId==id))
                {
                    var share=stock<=0?0:lot.Quantity/stock;
                    var producer=s.Buildings.FirstOrDefault(b=>b.Id==lot.BuildingId);
                    if(producer is not null)
                    {
                        var revenue=proceeds*share;
                        SettlementSystem.Transfer(producer,revenue);producer.Revenue+=revenue;producer.Profit+=revenue;
                        producer.ReceiptsByGood[id] = producer.ReceiptsByGood.GetValueOrDefault(id) + revenue;
                        producer.LegalRevenue+=stock<=0?0:order*m.Price*(m.Sell<=0?0:m.LegalSold/m.Sell)*share;
                        producerProceeds+=revenue;
                    }
                    else if(s.Owners.FirstOrDefault(o=>o.Id==lot.OwnerId) is Owner survivingOwner)
                    {
                        var revenue=proceeds*share;
                        survivingOwner.Cash=checked(survivingOwner.Cash+(long)revenue);
                        producerProceeds+=revenue;
                    }
                    lot.Quantity=Math.Max(0,lot.Quantity-qty*share);
                }
                w.Stock[id] = Math.Max(0, stock - qty);
                income += proceeds-producerProceeds;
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
            w.ProducerLots.RemoveAll(l=>l.Quantity<=1e-9);
        }
    }
}
