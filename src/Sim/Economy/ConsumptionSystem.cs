using Sim.Core;
namespace Sim.Economy;

public sealed class ConsumptionSystem : ISimSystem
{
    public void Step(SimState s)
    {
        foreach (var p in s.Pops)
        {
            p.Income = p.Expense = p.Tax = 0;
            p.Basket.Clear();
            foreach (var need in s.Defs.Needs)
            {
                var amount = p.Size * need.Quantity(p.Wealth);
                var goods = s.Defs.Goods.Values
                    .Where(g => g.SubstitutionGroup == need.Group && s.Year >= g.AvailableFrom && !s.Policies.BannedGoods.Contains(g.Id))
                    .Select(g => new Substitute(g.Id, s.Market[g.Id].Price,
                        Math.Max(s.Market[g.Id].Sell, s.Market[g.Id].PreviousSell), g.SubstitutionWeight, g.Preferred)).ToArray();
                var shares = Consumption.Allocate(amount, p.Wealth, goods);
                p.Basket.Add(new(need.Tier, amount, shares));
                foreach (var (id, qty) in shares) s.Market[id].Buy += qty;
            }
        }
    }

    // Settle the placed basket; price changes cannot rewrite household orders.
    public static void Settle(SimState s)
    {
        foreach (var p in s.Pops)
        {
            double basic = 0, basicNeed = 0, daily = 0, dailyNeed = 0;
            foreach (var need in p.Basket)
            {
                var amount = need.Requested;
                double fulfilled = 0;
                foreach (var (id, qty) in need.Goods)
                {
                    var m = s.Market[id];
                    var legal = qty * m.Fulfillment;
                    var black = m.Buy <= 0 ? 0 : qty / m.Buy * m.BlackMarket;
                    fulfilled += legal + black;
                    p.Expense += legal * m.Price + black * m.FreePrice;
                }
                if (need.Tier == "basic") { basic += fulfilled; basicNeed += amount; }
                if (need.Tier == "daily") { daily += fulfilled; dailyNeed += amount; }
            }
            p.BasicFulfillment = basicNeed == 0 ? 1 : Math.Clamp(basic / basicNeed, 0, 1);
            p.DailyFulfillment = dailyNeed == 0 ? 1 : Math.Clamp(daily / dailyNeed, 0, 1);
        }
    }
}
