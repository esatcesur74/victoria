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
        var shortage = m.Inputs.Count == 0 ? 1 : m.Inputs.Keys.Min(id => Production.ShortageFactor(s.Market[id].PreviousSell, s.Market[id].PreviousBuy));
        foreach (var (id, qty) in m.Outputs)
        {
            var market = s.Market[id];
            var weekly = building.HarvestWeeks.Length > 0 ? building.HarvestMultiplier * building.HarvestWeeks.Length / 52.0 : 1;
            var offered = qty * weekly * shortage;
            var basis = s.Defs.Goods[id].BasePrice;
            var low = basis * .25; var high = basis * 1.75;
            // Solve the monotone price/demand response without mutating the market.
            for (var iteration = 0; iteration < 24; iteration++)
            {
                var quote = (low + high) / 2;
                var demandAtQuote = market.Buy + ProspectiveExports(s, id, offered, quote);
                if (quote < Pricing.Target(basis, demandAtQuote, market.Sell + offered)) low = quote;
                else high = quote;
            }
            var price = (low + high) / 2;
            var demand = market.Buy + ProspectiveExports(s, id, offered, price);
            var sellThrough = Math.Min(1, demand / Math.Max(1, market.Sell + offered));
            value += offered * price * sellThrough;
        }
        foreach (var (id, qty) in m.Inputs)
        {
            var market = s.Market[id];
            var input = s.Milling.Input(m.Id, id, qty) * Textiles.MaterialFactor(s, building.Id);
            value -= input * Math.Clamp(market.Fulfillment, 0, 1) * Pricing.Target(s.Defs.Goods[id].BasePrice, market.Buy + input, market.Sell);
        }
        var observedWage = s.Buildings.Where(b => b.DefId == building.Id && b.Employment.Count > 0).Select(b => b.Wage).DefaultIfEmpty(building.Workforce.Count == 0 ? 0 : building.Workforce.Average(w => s.Defs.Professions[w.Key].BaseWage)).Average();
        value -= building.Workforce.Values.Sum() * m.WorkforceMult * observedWage / s.CurrencyValue;
        return (value, ConstructionCost(s, building));
    }

    private static double ProspectiveExports(SimState s, string good, double offered, double localPrice)
    {
        if (!s.Features.Trade || s.Policies.BannedGoods.Contains(good) || s.Policies.ExportBans.Contains(good)) return 0;
        double extra = 0;
        foreach (var r in s.Routes.Where(r => Trade.TradeSystem.IsOpen(s, r) && r.Prices.ContainsKey(good) && (r.ExportGoods.Length == 0 || r.ExportGoods.Contains(good))))
        {
            var capacity = Trade.TradeSystem.EffectiveCapacity(s, r);
            var external = Trade.TradeSystem.Quote(s, r, good) * Math.Pow(1 + r.Markup, r.Intermediaries.Length);
            var requested = Math.Max(0, Trade.TradeSystem.Volume(capacity, external, localPrice, r.Freight, Trade.TradeSystem.CustomsRate(s, r)));
            if (s.Defs.Rules.TryGetValue("memnu_meta", out var rule) && rule.Goods.Contains(good) && rule.AppliesToMillets.Contains(r.Millet))
                requested *= Politics.RuleSystem.Settings(s, "memnu_meta").SmugglingShare;
            var competing = Math.Max(1, r.ExportGoods.Count(g => r.Prices.ContainsKey(g) && s.Market.ContainsKey(g) && s.Market[g].Sell > 0));
            requested = Math.Min(requested, capacity / competing);
            var budget = Math.Max(0, s.Owners.First(o => o.Id == r.OwnerId).Cash);
            requested = Math.Min(requested, budget / (s.Defs.Goods[good].BasePrice * 1.75 * (1 + Trade.TradeSystem.CustomsRate(s, r))));
            requested = Math.Min(requested, s.Market[good].Sell + offered);
            extra += Math.Max(0, requested - r.LastVolumes.GetValueOrDefault(good));
        }
        return extra;
    }

    public static bool CanStaff(SimState s, string buildingId)
    {
        var candidate = s.Defs.Buildings[buildingId];
        var mult = candidate.ProductionMethods.Length == 0 ? 1 : s.Defs.Methods[candidate.ProductionMethods[0]].WorkforceMult;
        var availableJobs = s.Pops.GroupBy(p => p.Profession).ToDictionary(g => g.Key, g => (double)g.Sum(p => p.Workers));
        var required = new Dictionary<string, double>();
        foreach (var b in s.Buildings)
        foreach (var (job, count) in s.Defs.Buildings[b.DefId].Workforce)
            required[job] = required.GetValueOrDefault(job) + count * b.Level * (b.MethodId.Length == 0 ? 1 : s.Defs.Methods[b.MethodId].WorkforceMult);
        var occupied = new Dictionary<string, double>();
        foreach (var b in s.Buildings)
        {
            var workforce = s.Defs.Buildings[b.DefId].Workforce;
            var expected = workforce.Count == 0 ? 1 : workforce.Keys.Min(j => Math.Min(1, availableJobs.GetValueOrDefault(j) / Math.Max(1, required.GetValueOrDefault(j))));
            var method = b.MethodId.Length == 0 ? 1 : s.Defs.Methods[b.MethodId].WorkforceMult;
            foreach (var (job, count) in workforce)
                occupied[job] = occupied.GetValueOrDefault(job) + count * b.Level * method * expected;
        }
        foreach (var (job, count) in candidate.Workforce)
        {
            var expectedOccupied = Math.Min(count * mult, Math.Max(0, availableJobs.GetValueOrDefault(job) - occupied.GetValueOrDefault(job)));
            if (expectedOccupied + 1e-9 < count * mult * .5) return false;
        }
        return true;
    }
    public static long ConstructionCost(SimState s, BuildingDef building) => Math.Max(1, (long)Math.Ceiling(building.BuildCost.Sum(c => c.Value * s.Market[c.Key].Price)));

    public void Step(SimState s)
    {
        if (!s.Features.Investment || s.Works.Enabled || (s.Week + 1) % 4 != 0) return;
        foreach (var owner in s.Owners.Where(o => o.Type is "merchant" or "vakif"))
        {
            if (s.Applications.Any(a => a.OwnerId == owner.Id)) continue;
            var capital = Politics.TermCredit.Investable(s, owner);
            var candidates = new List<(Investment Proposal, double Score)>();

            foreach (var building in s.Defs.Buildings.Values.Where(b => !b.PublicWorks && b.AvailableFrom <= s.Year && b.OwnerTypes.Contains(owner.Type)))
            {
                if (building.ProductionMethods.Length == 0) continue;
                if (s.Defs.Methods[building.ProductionMethods[0]].Outputs.Keys.Any(s.Policies.BannedGoods.Contains)) continue;
                var slot = s.Defs.Slots.FirstOrDefault(sl => building.SlotTypes.Contains(sl.Type) && !s.Buildings.Any(b => b.SlotId == sl.Id) && !s.Applications.Any(a => a.SlotId == sl.Id));
                if (slot is null) continue;
                var (profit, cost) = Forecast(s, building);
                var score = profit / cost * s.Defs.Millets[owner.Millet].InvestmentWeights.GetValueOrDefault(building.Id, 1);
                if (capital < cost || score <= 0) continue;

                candidates.Add((new() { Id = $"permit_{s.Week}_{owner.Id}_{building.Id}", OwnerId = owner.Id, BuildingId = building.Id, SlotId = slot.Id, Cost = cost, ExpectedProfit = profit }, score));
            }
            s.Applications.AddRange(candidates.OrderByDescending(c => c.Score).ThenBy(c => c.Proposal.BuildingId, StringComparer.Ordinal).Take(4).Select(c => c.Proposal));
        }
    }
}
