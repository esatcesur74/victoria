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
            p.UnhappyWeeks = p.Satisfaction < 30 ? p.UnhappyWeeks + 1 : 0;
            if (p.UnhappyWeeks >= 4)
            {
                var friction=p.Profession is "ciftci" or "irgat" ? Politics.RuleSystem.Settings(s,"ciftbozan_resmi").MigrationMultiplier : 1;
                p.MigrationRemainder += p.Size * .005 * friction;
                var leaving = (int)p.MigrationRemainder;
                p.Size = Math.Max(0, p.Size - leaving);
                p.MigrationRemainder -= leaving;
            }
            else if (p.Satisfaction > 75 && p.Income > p.Expense * 1.2 && p.Workers > 0)
            {
                // TODO(spec): calibrate wage-led migration and occupation promotion rates.
                p.MigrationRemainder += p.Size * .0001;
                var arriving = (int)p.MigrationRemainder;
                p.Size += arriving; p.MigrationRemainder -= arriving;
            }
        }
    }
}
