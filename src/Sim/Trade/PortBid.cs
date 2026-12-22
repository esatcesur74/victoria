using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record PortBid(string City, int Weeks, long Fee, int Reliability)
{
    public decimal Cost(long cargo, long weeklyCost) =>
        Fee + (decimal)Weeks * weeklyCost + (decimal)cargo * (100 - Reliability) / 100;
}

public sealed partial class CityNetwork
{
    public Dictionary<string,PortBid> PortCalls { get; set; } = [];

    // One routing decision and one handling receipt per manifest.
    public PortBid BookPort(SimState s, string manifest, string house, int units, long value, long weeklyCost,
        params PortBid[] bids)
    {
        if (s.GameOver || !s.Features.Trade || string.IsNullOrWhiteSpace(manifest) || PortCalls.ContainsKey(manifest)
            || units <= 0 || value <= 0 || weeklyCost < 0 ||
            bids.Any(b => b.Fee < 0 || b.Weeks < 1 || b.Reliability is < 0 or > 100 || !s.Cities.ContainsKey(b.City)))
            throw new InvalidOperationException();
        var trader = s.Owners.Single(o => o.Id == house);
        long budget = Politics.TermCredit.Investable(s,trader);
        bool Fits(PortBid bid)
        {
            var city = s.Cities[bid.City];
            int capacity = city.RoadOpen() ? 30 : 20;
            if (city.RoadOpen() && Roads.TryGetValue(bid.City,out var road)) capacity = road.Capacity(capacity);
            return units <= capacity && units <= (Port?.Capacity(35) ?? 35);
        }
        var chosen = bids.Where(b => b.Fee <= budget && Fits(b))
            .OrderBy(b => b.Cost(value,weeklyCost)).ThenBy(b => b.City,StringComparer.Ordinal)
            .FirstOrDefault() ?? throw new InvalidOperationException("Uygun liman bulunamadı.");
        var town = s.Cities[chosen.City];
        town.Treasury = checked(town.Treasury + chosen.Fee);
        trader.Cash -= chosen.Fee;
        PortCalls.Add(manifest,chosen);
        return chosen;
    }
}
