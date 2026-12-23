using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    public Dictionary<string, TradingCompany> Companies { get; set; } = [];

    public void Incorporate(SimState s, string id, Dictionary<string, long> subscriptions)
    {
        if (s.GameOver || !s.Features.Trade || string.IsNullOrWhiteSpace(id) || Companies.ContainsKey(id)
            || subscriptions.Count < 2 || subscriptions.Any(p => p.Value <= 0 ||
                p.Value > Politics.TermCredit.Investable(s, s.Owners.Single(o => o.Id == p.Key))))
            throw new InvalidOperationException();
        var total = subscriptions.Values.Sum();
        Companies.Add(id, new() { Shares = new(subscriptions), Capital = total, Cash = total });
        foreach (var (holder, amount) in subscriptions) s.Owners.Single(o => o.Id == holder).Cash -= amount;
    }
}

public sealed class TradingCompany
{
    public Dictionary<string, long> Shares { get; set; } = [];
    public long Capital { get; set; }
    public long Cash { get; set; }

    public void Sell(SimState s, string from, string to, long units, long price)
    {
        var buyer = s.Owners.Single(o => o.Id == to);
        var seller = s.Owners.Single(o => o.Id == from);
        if (s.GameOver || !s.Features.Trade || buyer == seller || units <= 0 || price <= 0
            || units > Shares.GetValueOrDefault(from) || price > Politics.TermCredit.Investable(s, buyer))
            throw new InvalidOperationException();
        seller.Cash = checked(seller.Cash + price);
        buyer.Cash -= price;
        Shares[from] -= units;
        if (Shares[from] == 0) Shares.Remove(from);
        Shares[to] = Shares.GetValueOrDefault(to) + units;
    }

    public void Receive(SimState s, string customer, long amount)
    {
        var payer = s.Owners.Single(o => o.Id == customer);
        if (s.GameOver || !s.Features.Trade || amount <= 0 || amount > Politics.TermCredit.Investable(s, payer))
            throw new InvalidOperationException();
        Cash = checked(Cash + amount);
        payer.Cash -= amount;
    }

    // Keep fractional dividends as retained earnings.
    public long Distribute(SimState s)
    {
        if (s.GameOver || !s.Features.Trade || Capital <= 0 || Shares.Values.Sum() != Capital)
            throw new InvalidOperationException();
        if (Cash <= Capital) return 0;
        var payments = Shares.Select(p => (Owner: s.Owners.Single(o => o.Id == p.Key),
            Amount: (long)((Int128)(Cash - Capital) * p.Value / Capital))).ToArray();
        foreach (var p in payments) _ = checked(p.Owner.Cash + p.Amount);
        foreach (var p in payments) p.Owner.Cash += p.Amount;
        long paid = payments.Sum(p => p.Amount);
        Cash -= paid;
        return paid;
    }
}
