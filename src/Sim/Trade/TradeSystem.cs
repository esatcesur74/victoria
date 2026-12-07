using Sim.Core;
namespace Sim.Trade;

public sealed class TradeSystem : ISimSystem
{
    public static double CustomsRate(SimState s, TradeRoute route) => s.Defs.Millets[route.Millet].CustomsRateOverride ?? s.Policies.CustomsRate;
    public static double Volume(double capacity, double external, double local, double freight, double customs)
    {
        if (capacity <= 0 || local <= 0) return 0;
        var gap = external - local;
        var net = Math.Max(0, Math.Abs(gap) - local * (freight + customs));
        return capacity * Math.Sign(gap) * Math.Clamp(net / local, 0, 1);
    }

    public void Step(SimState s)
    {
        foreach (var r in s.Routes)
        {
            r.LastVolumes.Clear();
            if (!s.Features.Trade) continue;
            var ships = r.Sea ? s.Ships.Where(sh => sh.RouteId == r.Id).Sum(sh => sh.Capacity) : 1;
            var winter = r.Sea && s.Season == "winter" ? .5 : 1;
            var defense = s.Multiplier("corsair_defense");
            var capacity = r.Capacity * ships * winter * Math.Max(0, 1 - r.CorsairRisk / defense) * r.CapacityMultiplier * s.Multiplier("trade") * s.Multiplier($"route:{r.Id}");
            var candidates = new List<(string Id, double Qty)>();
            foreach (var (id, price) in r.Prices)
            {
                if (s.Year < s.Defs.Goods[id].AvailableFrom || s.Policies.BannedGoods.Contains(id)) continue;
                var qty = Volume(capacity, price, s.Market[id].Price, r.Freight, CustomsRate(s, r));
                if (qty > 0 && s.Policies.ExportBans.Contains(id)) continue;
                if (qty > 0) qty = Math.Min(qty, s.Market[id].Sell);
                candidates.Add((id, qty));
            }
            var total = candidates.Sum(c => Math.Abs(c.Qty));
            var scale = total > capacity && total > 0 ? capacity / total : 1;
            foreach (var (id, volume) in candidates)
            {
                var qty = volume * scale;
                r.LastVolumes[id] = qty;
                if (qty > 0) s.Market[id].Buy += qty; else s.Market[id].Sell -= qty;
                s.TaxIncome["customs"] = s.TaxIncome.GetValueOrDefault("customs") + Math.Abs(qty) * s.Market[id].Price * CustomsRate(s, r);
            }
        }
    }
}
