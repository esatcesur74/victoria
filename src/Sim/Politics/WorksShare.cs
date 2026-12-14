using Sim.Core;

namespace Sim.Politics;

// Scenario contract. The partner bears the risk of low collections, with no public guarantee.
public sealed class WorksShare
{
    public string Project { get; init; } = "";
    public string Partner { get; init; } = "";
    public string Tax { get; init; } = "";
    public int Opens { get; init; }
    public int Expires { get; init; }
    public int Capital { get; init; }
    public int Limit { get; init; }
    public double Paid { get; set; }

    public bool Reserved(int week) => week < Expires && Paid < Limit;

    public static WorksShare? Offer(SimState s)
    {
        var plan = s.Compact;
        var id = plan.Approved;
        if (s.GameOver || !s.Features.Politics || !s.Features.Investment ||
            id is not ("grain" or "caravan") || s.Week >= plan.ApprovalUntil) return null;
        var partner = id == "grain" ? "vakif" : "merchant";
        var tax = id == "grain" ? "tithe" : "customs";
        var capital = CityCompact.Cost(id) / 2;
        if (s.TaxFarms.Any(f => f.Tax == tax) || plan.Reserved(s.Week, tax) ||
            !s.Owners.Any(o => o.Id == partner && o.Cash >= capital) ||
            s.CreditHistory.Standing(partner) < 40) return null;
        var opens = s.Week + CityCompact.Duration(id);
        return new() { Project = id, Partner = partner, Tax = tax, Capital = capital,
            Limit = capital * 115 / 100, Opens = opens, Expires = opens + 104 };
    }

    public double Distribute(SimState s, double amount)
    {
        if (!Reserved(s.Week) || s.Week < Opens || !s.Compact.Built.Contains(Project) || amount <= 0) return 0;
        var share = Math.Min(amount * .2, Limit - Paid);
        RevenueBook.Credit(s.Owners.Single(o => o.Id == Partner), share);
        Paid += share;
        return share;
    }
}
