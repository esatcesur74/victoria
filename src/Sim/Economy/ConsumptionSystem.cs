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

    // Temporary catchments until household addresses are available.
    private static bool AtPort(Pop p) => p.Profession is "hamal" or "balikci";

    private static (double Port, double Inland) BreadRates(SimState s)
    {
        if (s.CityId != "izmir_1600" || !s.Market.TryGetValue("bread", out var m))
            return (1, 1);

        double port = 0, inland = 0;
        foreach (var p in s.Pops)
        {
            var order = p.Basket.Sum(n => n.Goods.GetValueOrDefault("bread"));
            if (AtPort(p)) port += order;
            else inland += order;
        }

        var black = m.Buy > 0 ? m.BlackMarket / m.Buy : 0;
        var unmet = Math.Max(0, 1 - m.Fulfillment - black);
        // Move up to a quarter of the other district's legal ration.
        double transfer = s.Policies.BreadPriority switch
        {
            "port" => Math.Min(port * unmet, inland * m.Fulfillment * .25),
            "inland" => -Math.Min(inland * unmet, port * m.Fulfillment * .25),
            _ => 0
        };
        var portRate = m.Fulfillment + (port > 0 ? transfer / port : 0);
        var inlandRate = m.Fulfillment - (inland > 0 ? transfer / inland : 0);
        s.PortBread = new(port, port * (portRate + black));
        s.InlandBread = new(inland, inland * (inlandRate + black));
        return (portRate, inlandRate);
    }

    // Settle the placed basket; price changes cannot rewrite household orders.
    public static void Settle(SimState s)
    {
        var bread = BreadRates(s);
        var relief = s.Relief.Serve(s);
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
                    var rate = id == "bread" && s.CityId == "izmir_1600"
                        ? (AtPort(p) ? bread.Port : bread.Inland) : m.Fulfillment;
                    var legal = qty * rate;
                    var black = m.Buy <= 0 ? 0 : qty / m.Buy * m.BlackMarket;
                    fulfilled += legal + black;
                    if (id == "bread" && relief > 0 && AtPort(p) == (s.Relief.District == "port"))
                        fulfilled += qty * relief;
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
