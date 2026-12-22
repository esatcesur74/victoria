using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public enum HouseholdRank { Laborer, Artisan, Merchant, Notable }

public sealed record LuxuryBasket(string City, string Good, HouseholdRank Rank, long Essentials)
{
    public int LastWeek { get; set; } = -1;
    public int Units { get; set; }
    public long Spent { get; set; }
}

public sealed partial class CityNetwork
{
    public Dictionary<string, LuxuryBasket> Baskets { get; set; } = [];

    private void BuyLuxuries(SimState s)
    {
        if (s.GameOver || !s.Features.Trade || Baskets.Count == 0) return;
        foreach (var (id, basket) in Baskets.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (basket.LastWeek >= s.Week) continue;
            var city = s.Cities[basket.City];
            var stock = city.Goods[basket.Good];
            var owner = s.Owners.Single(o => o.Id == id);
            if (basket.Essentials < 0 || !Enum.IsDefined(basket.Rank)) throw new InvalidOperationException();
            int share = basket.Rank switch
            {
                HouseholdRank.Notable => 20, HouseholdRank.Merchant => 10,
                HouseholdRank.Artisan => 5, _ => 1
            };
            long free = Math.Max(0, Politics.TermCredit.Investable(s, owner) - basket.Essentials);
            long budget = (long)(free * (decimal)share / 100);
            int units = 0;
            if (stock.Price > 0 && stock.Stock >= 1 && !s.Policies.BannedGoods.Contains(basket.Good))
                units = (int)Math.Min(share, Math.Floor(Math.Min(stock.Stock, budget / stock.Price)));
            long cost = units == 0 ? 0 : checked((long)Math.Ceiling(units * stock.Price));
            if (cost > budget) throw new InvalidOperationException();
            city.Treasury = checked(city.Treasury + cost);
            stock.Stock -= units;
            owner.Cash -= cost;
            basket.Units = units;
            basket.Spent = cost;
            basket.LastWeek = s.Week;
        }
    }
}
