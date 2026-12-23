using Sim.Core;
namespace Sim.Economy;

public sealed class ProductionSystem : ISimSystem
{
    public void Step(SimState s)
    {
        s.Milling.BeginProduction(s);
        var available = s.Pops.GroupBy(p => p.Profession).ToDictionary(g => g.Key, g => (double)g.Sum(p => p.Workers));
        var required = new Dictionary<string, double>();
        foreach (var b in s.Buildings.Where(b => b.ConstructionWeeks == 0))
        {
            var d = s.Defs.Buildings[b.DefId];
            var mult = (b.MethodId.Length == 0 ? 1 : s.Defs.Methods[b.MethodId].WorkforceMult) * s.Works.HandsOf(b.DefId);
            foreach (var (job, workers) in d.Workforce)
                required[job] = required.GetValueOrDefault(job) + workers * b.Level * mult;
        }
        var crowding = s.Works.Crowding(s);
        foreach (var b in s.Buildings)
        {
            b.Inputs.Clear(); b.Outputs.Clear(); b.Employment.Clear(); b.Revenue = b.Costs = b.Profit = 0;
            if (b.ConstructionWeeks > 0) { b.ConstructionWeeks--; b.Occupancy = 0; continue; }
            var d = s.Defs.Buildings[b.DefId];
            var method = b.MethodId.Length == 0 ? null : s.Defs.Methods[b.MethodId];
            b.Occupancy = d.Workforce.Count == 0 ? 1 : d.Workforce.Keys.Min(job => Math.Min(1, available.GetValueOrDefault(job) / Math.Max(1, required.GetValueOrDefault(job))));
            b.Occupancy *= s.Works.Shift(b.Id) * s.Works.Attendance(s, b.DefId);
            foreach (var (job, workers) in d.Workforce)
                b.Employment[job] = workers * b.Level * (method?.WorkforceMult ?? 1) * s.Works.HandsOf(b.DefId) * b.Occupancy;
            if (method is null) continue;
            var scale = b.Level * b.Occupancy;
            var shortage = method.Inputs.Count == 0 ? 1 : method.Inputs.Keys.Min(id => s.Works.Enabled
                // A workshop makes only what its material allows, so a missing input is felt downstream.
                ? Production.ShortageFactor(s.Market[id].PreviousSell * .5, s.Market[id].PreviousBuy)
                : Production.ShortageFactor(s.Market[id].PreviousSell, s.Market[id].PreviousBuy));
            if (Textiles.UsesStock(b))
            {
                shortage = Textiles.Consume(s, b, scale);
                // Keep orders at planned capacity. Pay only the shifts actually worked.
                if (shortage < 1)
                {
                    b.Occupancy *= shortage;
                    foreach (var job in b.Employment.Keys.ToArray()) b.Employment[job] *= shortage;
                }
                if (shortage <= 0) continue;
            }
            else
            foreach (var (id, plain) in method.Inputs)
            {
                var qty = plain * s.Works.Takes(b.DefId);
                if (s.Policies.BannedGoods.Contains(id)) { shortage = 0; continue; }
                var input = s.Milling.Input(method.Id, id, qty) * scale;
                if (id == "wheat") s.Milling.LastWheatSaved += qty * scale - input;
                b.Inputs[id] = input;
                s.Market[id].Buy += input;
            }
            s.Works.PostHelpers(s, b, scale);
            foreach (var (id, qty) in method.Outputs)
            {
                if (s.Policies.BannedGoods.Contains(id) || s.Year < s.Defs.Goods[id].AvailableFrom) continue;
                var output = qty * scale * shortage * s.Multiplier("production") * s.Multiplier($"production:{id}") * s.Works.HelperBonus(b.DefId) * crowding;
                if (id == "flour" && s.Steward.Patron == "loncalar") output *= 1.04;
                if (s.Features.Storage && d.HarvestWeeks.Length > 0) continue;
                b.Outputs[id] = output;
                s.Market[id].Sell += output;
            }
        }
    }
}
