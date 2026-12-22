using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record Seller(string House, int Capacity, long Cost, long Ask, bool Member);
public sealed record Sale(string House, int Units, long Price, long Margin, decimal Share);

public static class CartelMarket
{
    // Uniform cartel ask, independent offers compete by price. Rotate no random state.
    public static Sale[] Clear(int demand, long cartelAsk, params Seller[] offers)
    {
        if (demand <= 0 || cartelAsk <= 0 || offers.Any(x => x.Capacity < 0 || x.Cost < 0 ||
                x.Ask <= 0 || string.IsNullOrWhiteSpace(x.House)) ||
            offers.Select(x => x.House).Distinct().Count() != offers.Length)
            throw new ArgumentException();
        var sold = Math.Min(demand,offers.Sum(x => (long)x.Capacity));
        int remaining = demand;
        var result = new List<Sale>();
        foreach (var group in offers.GroupBy(x => x.Member ? cartelAsk : x.Ask).OrderBy(g => g.Key))
        {
            long capacity = group.Sum(x => (long)x.Capacity);
            long budget = Math.Min(remaining,capacity);
            foreach (var x in group.OrderBy(x => x.House,StringComparer.Ordinal))
            {
                int qty = capacity == 0 ? 0 : (int)(budget * x.Capacity / capacity);
                result.Add(new(x.House,qty,group.Key,checked((group.Key-x.Cost)*qty),sold == 0 ? 0 : (decimal)qty/sold));
                budget -= qty;
                remaining -= qty;
                capacity -= x.Capacity;
            }
        }
        return result.ToArray();
    }
}
