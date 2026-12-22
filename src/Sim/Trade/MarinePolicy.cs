using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    public Dictionary<string, MarinePolicy> Insurance { get; set; } = [];
}

public sealed class MarinePolicy
{
    public long Outlay { get; init; }
    public long Limit { get; init; }
    public long Deductible { get; init; }
    public long Premium { get; init; }
    public long? Claim { get; set; }

    public static MarinePolicy Bind(SimState s, string voyage, long cost, long limit, long deductible)
    {
        if (s.GameOver || string.IsNullOrWhiteSpace(voyage) || cost is < 1 or > 2500 ||
            limit <= 0 || limit > cost || deductible < 0 || deductible >= cost)
            throw new InvalidOperationException();
        var p = new MarinePolicy { Outlay = cost, Limit = limit, Deductible = deductible,
            Premium = (limit * 4 + 99) / 100 };
        if (!s.Network.Insurance.TryAdd(voyage,p)) throw new InvalidOperationException();
        return p;
    }

    // The capital provider buys protection in a partnership, the operator on credit.
    public (long Operator, long Financier, long Insurer) Close(long sale, bool partnership)
    {
        if (Claim.HasValue) throw new InvalidOperationException();
        var v = VeniceVoyage.Settle(Outlay,sale,partnership);
        long payout = Math.Min(Limit,Math.Max(0,Outlay - Deductible - sale));
        var net = payout - Premium;
        Claim = payout;
        return (v.OperatorNet + (partnership ? 0 : net),v.FinancierNet + (partnership ? net : 0),-net);
    }
}
