using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record CraftQuality(string Material, int RequiredMasters)
{
    public int Grade { get; set; }
    public int LastWeek { get; set; } = -1;
}

public sealed partial class CityNetwork
{
    public Dictionary<string, CraftQuality> Specialties { get; set; } = [];

    private void ReviewQuality(SimState s)
    {
        if (s.GameOver || !s.Features.Trade) return;
        foreach (var (id, craft) in Specialties)
        {
            if (craft.LastWeek >= s.Week) continue;
            var city = s.Cities[id];
            var raw = city.Goods[city.Material];
            bool trained = craft.RequiredMasters > 0 && Trades.GetValueOrDefault(id)?.Masters >= craft.RequiredMasters;
            bool local = city.Material == craft.Material && raw.Used > 0 && raw.Output >= raw.Used * .5;
            craft.Grade = Math.Clamp(craft.Grade + (trained && local ? 1 : -2), 0, 20);
            craft.LastWeek = s.Week;
        }
    }
}
