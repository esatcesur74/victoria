using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record UrbanLease(string Tenant, string Landlord, int Housing, bool Waterfront)
{
    public int LastWeek { get; set; } = -1;
    public long Arrears { get; set; }

    public long Value(CityEconomy city)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Housing);
        return 520L * (Math.Clamp(100L * city.Residents / Housing, 50, 200)
            + (Waterfront ? 25 : 0) + (city.RoadOpen() ? 10 : 0)) / 100;
    }
}

public sealed partial class CityNetwork
{
    public Dictionary<string, UrbanLease> Leases { get; set; } = [];

    private void CollectRent(SimState s)
    {
        if (s.GameOver || !s.Features.Trade || Leases.Count == 0) return;
        foreach (var (id, lease) in Leases.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (lease.LastWeek >= s.Week) continue;
            if (lease.Tenant == lease.Landlord) throw new InvalidOperationException();
            var tenant = s.Owners.Single(o => o.Id == lease.Tenant);
            var landlord = s.Owners.Single(o => o.Id == lease.Landlord);
            var due = checked(lease.Arrears + lease.Value(s.Cities[id]) / 52);
            var paid = Math.Min(due, Politics.TermCredit.Investable(s, tenant));
            landlord.Cash = checked(landlord.Cash + paid);
            tenant.Cash -= paid;
            lease.Arrears = due - paid;
            lease.LastWeek = s.Week;
        }
    }
}
