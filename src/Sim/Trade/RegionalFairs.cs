using Sim.Core;

namespace Sim.Trade;

public sealed record FairOrder(string Buyer, string Seller, string Good, int Target, long Budget, int Deadline)
{
    public int Delivered { get; set; }
    public long Spent { get; set; }
}

public sealed class RegionalFairs
{
    public FairOrder? Order { get; set; }

    // Rotating civic demand. The buyer uses local funds, not the Izmir budget.
    public static FairOrder? Opportunity(SimState s)
    {
        if (s.GameOver || !s.Features.Trade || s.WeekOfYear % 13 >= 9) return null;
        var (buyer, seller, units) = (s.WeekOfYear / 13) switch
        {
            0 => ("istanbul", "selanik", 30),
            1 => ("selanik", "bursa", 18),
            2 => ("istanbul", "bursa", 24),
            _ => ("bursa", "selanik", 24)
        };
        if (!s.Cities.TryGetValue(buyer, out var city) || !s.Cities.TryGetValue(seller, out var producer)) return null;
        var product = producer.Product;
        var budget = (long)Math.Ceiling(units * s.Defs.Goods[product].BasePrice * 1.15);
        if (city.Treasury < budget || city.Arrears > 0 || s.Policies.BannedGoods.Contains(product)) return null;
        return new(buyer, seller, product, units, budget, s.Week + 13 - s.WeekOfYear % 13);
    }

    public void Accept(SimState s, PlayerCommand command)
    {
        if (Order != null || Opportunity(s) is not { } bid || command.Target != bid.Buyer ||
            command.Choice != bid.Seller || command.Value != bid.Budget)
            throw new InvalidOperationException("Panayır siparişi artık geçerli değil.");
        s.Cities[bid.Buyer].Treasury -= bid.Budget;
        Order = bid;
        s.Notify($"{s.Cities[bid.Buyer].Name} panayırı için {bid.Budget} akçe ayrıldı.");
    }

    public void Close(SimState s)
    {
        if (Order is not { } order || s.Week + 1 < order.Deadline) return;
        s.Cities[order.Buyer].Treasury += order.Budget - order.Spent;
        Order = null;
    }
}
