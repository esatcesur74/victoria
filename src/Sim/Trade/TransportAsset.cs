using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    // Keys are regional road endpoints. The main port is shared by all routes.
    public Dictionary<string,TransportAsset> Roads { get; set; } = [];
    public TransportAsset? Port { get; set; }

    private void Maintain(SimState s)
    {
        if (s.GameOver) return;
        if (Port != null) s.Treasury -= Port.Upkeep(s.Week,s.Treasury,8);
        foreach (var (id,road) in Roads)
            if (s.Cities.TryGetValue(id,out var city) && city.RoadComplete)
                city.Treasury -= road.Upkeep(s.Week,city.Treasury,4);
    }
}

public sealed class TransportAsset
{
    public int Wear { get; set; }
    public bool Defer { get; set; }
    public int LastWeek { get; set; } = -1;
    public long Spent { get; set; }

    public int Capacity(int full) => full * (100 - Math.Min(75,Wear)) / 100;

    public long Upkeep(int week, long cash, int unit)
    {
        if (week <= LastWeek) return 0;
        LastWeek = week;
        Wear = Math.Min(75,Wear + 1);
        if (Wear < 13 || Defer) return 0;
        long cost = (long)Wear * unit;
        if (cash < cost) return 0;
        Spent = checked(Spent + cost);
        Wear = 0;
        return cost;
    }
}
