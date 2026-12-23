using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record ForwardSale(string City, string Good, string Seller, string Buyer, int Units,
    long Total, long Bond, int Due)
{
    public bool? Delivered { get; set; }
}

public sealed partial class CityNetwork
{
    public Dictionary<string, ForwardSale> Forwards { get; set; } = [];

    public void SignForward(SimState s, string id, ForwardSale f)
    {
        var seller = s.Owners.Single(o => o.Id == f.Seller);
        var buyer = s.Owners.Single(o => o.Id == f.Buyer);
        if (s.GameOver || !s.Features.Trade || string.IsNullOrWhiteSpace(id) || Forwards.ContainsKey(id)
            || f.Delivered != null || f.Due <= s.Week || f.Units <= 0 || f.Total < f.Bond || f.Bond <= 0
            || buyer == seller || !s.Cities.TryGetValue(f.City, out var city) || !city.Goods.ContainsKey(f.Good)
            || !s.Defs.Goods[f.Good].Storable || s.Policies.BannedGoods.Contains(f.Good)
            || f.Total > Politics.TermCredit.Investable(s, buyer) || f.Bond > Politics.TermCredit.Investable(s, seller))
            throw new InvalidOperationException();
        buyer.Cash -= f.Total;
        seller.Cash -= f.Bond;
        Forwards.Add(id, f with { });
    }

    private void ClearForwards(SimState s)
    {
        if (s.GameOver || Forwards.Count == 0) return;
        foreach (var f in Forwards.Values.Where(f => f.Delivered == null && f.Due <= s.Week)
                     .OrderBy(f => f.Due).ThenBy(f => f.Seller, StringComparer.Ordinal))
        {
            SpeculativeStock? Lot(string who) => Hoards.SingleOrDefault(h =>
                h.City == f.City && h.Good == f.Good && h.Trader == who);
            var stock = Lot(f.Seller);
            bool deliver = stock?.Units >= f.Units && !s.Policies.BannedGoods.Contains(f.Good);
            var payee = s.Owners.Single(o => o.Id == (deliver ? f.Seller : f.Buyer));
            var cash = checked(payee.Cash + f.Total + f.Bond);
            if (deliver)
            {
                var old = Lot(f.Buyer);
                int units = checked((old?.Units ?? 0) + f.Units);
                if (old != null) Hoards.Remove(old);
                Hoards.Remove(stock!);
                if (stock!.Units > f.Units) Hoards.Add(stock with { Units = stock.Units - f.Units });
                Hoards.Add(new(f.City, f.Good, f.Buyer, units));
            }
            payee.Cash = cash;
            f.Delivered = deliver;
        }
    }
}
