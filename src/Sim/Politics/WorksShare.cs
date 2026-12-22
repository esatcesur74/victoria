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
    public bool Closed { get; set; }

    public double Influence(int week, string estate)
    {
        if (!Reserved(week) || estate != (Partner == "vakif" ? "ulema" : "tuccarlar")) return 0;
        return Math.Max(0, Capital - Paid) / 10;
    }

    public void CloseWeek(SimState s)
    {
        if (Closed || Reserved(s.Week + 1)) return;
        Closed = true;
        var result = Paid - Capital;
        var owner = s.Owners.Single(o => o.Id == Partner);
        s.Notify($"{CityCompact.Name(Project)} · {owner.Name} ortaklığı sona erdi. Net sonuç {result:+0.##;-0.##;0} akçe.");
    }

    public bool Reserved(int week) => !Closed && week < Expires && Paid < Limit;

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
            !s.Owners.Any(o => o.Id == partner && TermCredit.Investable(s, o) >= capital) ||
            s.CreditHistory.Standing(partner) < 40) return null;
        var opens = s.Week + CityCompact.Duration(id);
        if (!s.FreePlay && opens + 104 > (s.EndYear - s.StartYear) * 52) return null;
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
