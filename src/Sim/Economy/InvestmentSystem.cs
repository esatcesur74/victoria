using Sim.Core;
using Sim.Data;
namespace Sim.Economy;

public sealed class InvestmentSystem : ISimSystem
{
    public static (double Profit, long Cost) Forecast(SimState s, BuildingDef building)
    {
        if (building.ProductionMethods.Length == 0) return (0, ConstructionCost(s, building));
        var m = s.Defs.Methods[building.ProductionMethods[0]];
        double value = 0;
        foreach (var (id, qty) in m.Outputs)
        {
            var market = s.Market[id];
            var price = Pricing.Target(s.Defs.Goods[id].BasePrice, market.Buy, market.Sell + qty);
            value += qty * price;
        }
        foreach (var (id, qty) in m.Inputs)
        {
            var market = s.Market[id];
            value -= qty * Pricing.Target(s.Defs.Goods[id].BasePrice, market.Buy + qty, market.Sell);
        }
        value -= building.Workforce.Sum(w => w.Value * s.Defs.Professions[w.Key].BaseWage);
        return (value, ConstructionCost(s, building));
    }

    public static long ConstructionCost(SimState s, BuildingDef building) => Math.Max(1, (long)Math.Ceiling(building.BuildCost.Sum(c => c.Value * s.Market[c.Key].Price)));

    public void Step(SimState s)
    {
        if (!s.Features.Investment || (s.Week + 1) % 4 != 0) return;
        foreach (var owner in s.Owners.Where(o => o.Type is "merchant" or "vakif"))
        {
            if (s.Applications.Any(a => a.OwnerId == owner.Id)) continue;
            Investment? best = null;
            double bestScore = 0;
            foreach (var building in s.Defs.Buildings.Values.Where(b => !b.PublicWorks && b.AvailableFrom <= s.Year && b.OwnerTypes.Contains(owner.Type)))
            {
                if (building.ProductionMethods.Length == 0) continue;
                if (s.Defs.Methods[building.ProductionMethods[0]].Outputs.Keys.Any(s.Policies.BannedGoods.Contains)) continue;
                var slot = s.Defs.Slots.FirstOrDefault(sl => building.SlotTypes.Contains(sl.Type) && !s.Buildings.Any(b => b.SlotId == sl.Id) && !s.Applications.Any(a => a.SlotId == sl.Id));
                if (slot is null) continue;
                var (profit, cost) = Forecast(s, building);
                var score = profit / cost * s.Defs.Millets[owner.Millet].InvestmentWeights.GetValueOrDefault(building.Id, 1);
                if (owner.Cash < cost || score <= bestScore) continue;
                bestScore = score;
                best = new() { Id = $"permit_{s.Week}_{owner.Id}", OwnerId = owner.Id, BuildingId = building.Id, SlotId = slot.Id, Cost = cost, ExpectedProfit = profit };
            }
            if (best is not null) { s.Applications.Add(best); s.Notify($"Yatırım başvurusu: {s.Defs.Buildings[best.BuildingId].Name}"); }
        }
    }
}
