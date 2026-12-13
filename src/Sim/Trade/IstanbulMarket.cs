using Sim.Core;

namespace Sim.Trade;

public static class IstanbulMarket
{
    // Only the slice supplied by Izmir. Equal-length seasons preserve the annual total.
    public static double Demand(SimState s)
    {
        var annual = s.Defs.Rules.TryGetValue("istanbul_iase", out var rule)
            ? rule.AnnualQuota.GetValueOrDefault("wheat") : 0;
        return annual / 52 * (s.Season switch { "winter" => 1.2, "summer" => .8, _ => 1 });
    }

    public static double Price(SimState s)
    {
        var basis = s.Routes.FirstOrDefault(r => r.Id == "istanbul")?.Prices.GetValueOrDefault("wheat") ?? 0;
        var demand = Demand(s);
        if (demand <= 0) return basis;
        var weeks = s.IstanbulWheatStock / demand;
        return basis * Math.Clamp(1.25 - weeks / 16, .65, 1.25);
    }
}
