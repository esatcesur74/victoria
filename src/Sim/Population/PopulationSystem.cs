using Sim.Core;
using Sim.Economy;
namespace Sim.Population;

public sealed class PopulationSystem : ISimSystem
{
    public void Step(SimState s)
    {
        var opinion = s.Estates.Count == 0 ? .6 : s.Estates.Values.Average(e => e.Satisfaction) / 100;
        foreach (var p in s.Pops)
        {
            PopulationUpdate.ApplyWealth(p, p.Income - p.Expense - p.Tax);
            p.Satisfaction = Math.Clamp(60 * p.BasicFulfillment + 25 * p.DailyFulfillment + 15 * opinion, 0, 100);
            if (!s.Features.Politics) continue;
            // Provisional weekly vital rates; fractions survive across ticks and saves.
            var births = p.Size * .00055;
            var deaths = p.Size * (.0005 + .0003 * (1 - p.BasicFulfillment));
            p.Births += births; p.Deaths += deaths;
            p.DemographicRemainder += births - deaths;
            var vitalChange = (int)Math.Truncate(p.DemographicRemainder);
            p.Size = Math.Max(0, p.Size + vitalChange); p.DemographicRemainder -= vitalChange;
            p.UnhappyWeeks = p.Satisfaction < 30 ? p.UnhappyWeeks + 1 : 0;
            var net = (p.Income - p.Expense - p.Tax) / Math.Max(1, p.Expense + p.Tax);
            var pull = Math.Clamp((p.Satisfaction - 55) / 45 + Math.Clamp(net, -1, 1) * .5, -1, 1);
            var friction = p.Profession is "ciftci" or "irgat" ? Politics.RuleSystem.Settings(s,"ciftbozan_resmi").MigrationMultiplier : 1;
            var rate = pull >= 0 ? .0002 * pull : .001 * pull * friction;
            p.MigrationRemainder += p.Size * rate;
            var migration = (int)Math.Truncate(p.MigrationRemainder);
            var before = p.Size;
            p.Size = Math.Max(0, p.Size + migration); p.MigrationRemainder -= migration;
            if (p.Size != before) s.Labour.Count(p.Size > before ? "arrival" : "departure", p.District, Math.Abs(p.Size - before));
        }
        if (s.Features.Politics) { WorkforceTransitions.Step(s); s.Labour.Flush(s); }
        Districts.ReviewHousing(s);
    }
}
