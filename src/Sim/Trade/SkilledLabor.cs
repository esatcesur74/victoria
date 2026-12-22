using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed class SkilledLabor
{
    public int Masters { get; set; }
    public int Housing { get; set; }
    public long Wage { get; set; }
}

public sealed partial class CityNetwork
{
    public Dictionary<string,SkilledLabor> Trades { get; set; } = [];

    private int OtherResidents(string id, CityEconomy c) =>
        Math.Max(0,c.Residents - (Trades.GetValueOrDefault(id)?.Masters ?? 0));

    private void MoveMasters(SimState s)
    {
        // Process high-wage destinations first, so arrivals cannot move twice this quarter.
        var towns = Trades.Where(x => s.Cities.ContainsKey(x.Key))
            .OrderByDescending(x => x.Value.Wage).ThenBy(x => x.Key,StringComparer.Ordinal).ToArray();
        foreach (var (id,from) in towns)
        {
            var source = s.Cities[id];
            if (from.Masters <= 0 || from.Masters > source.Residents || source.Residents <= 100) continue;
            foreach (var (dest,to) in towns)
            {
                if (to.Wage <= from.Wage) break;
                var target = s.Cities[dest];
                if (target.Shortfall > 0 || to.Housing <= target.Residents) continue;
                int count = Math.Min(Math.Min(5,from.Masters),
                    Math.Min(source.Residents - 100,to.Housing - target.Residents));
                source.Residents -= count;
                target.Residents += count;
                from.Masters -= count;
                to.Masters += count;
                RecordMove(s.Week,id,dest,count);
                break;
            }
        }
    }
}
