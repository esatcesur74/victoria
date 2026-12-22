using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    public List<SpeculativeStock> Hoards { get; set; } = [];
}

public sealed record SpeculativeStock(string City, string Good, string Trader, int Units)
{
    public static double Spot(SimState s, string city, string good)
    {
        var stock = s.Cities[city].Goods[good];
        return Pricing.Target(s.Defs.Goods[good].BasePrice, stock.Demand,stock.Stock);
    }

    // Positive lots buy from the local public stock. Negative lots release to it.
    public static void Trade(SimState s, string city, string good, string trader, int lots)
    {
        if (lots == 0 || s.GameOver || !s.Features.Trade || s.Policies.BannedGoods.Contains(good) ||
            !s.Defs.Goods[good].Storable) throw new InvalidOperationException();
        var c = s.Cities[city];
        var stock = c.Goods[good];
        var owner = s.Owners.Single(o => o.Id == trader);
        var pool = s.Network.Hoards;
        var old = pool.SingleOrDefault(h => h.City == city && h.Good == good && h.Trader == trader);
        int left = checked((old?.Units ?? 0) + lots);
        // Settle at the last cleared price. The trader cannot mark up its own resale.
        long price = checked((long)Math.Ceiling(lots * stock.Price));
        if (left < 0 || lots > stock.Stock || price > Politics.TermCredit.Investable(s,owner) ||
            -price > c.Treasury) throw new InvalidOperationException();
        var cash = checked(owner.Cash - price);
        c.Treasury = checked(c.Treasury + price);
        owner.Cash = cash;
        stock.Stock -= lots;
        if (old != null) pool.Remove(old);
        if (left > 0) pool.Add(new(city,good,trader,left));
    }
}
