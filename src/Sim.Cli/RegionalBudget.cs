using Sim.Core;

namespace Sim.Cli;

// Cash on hand can include this week's harvest before the next payroll settlement.
public static class RegionalBudget
{
    public static long PayableCash(SimState s)
    {
        var payroll = s.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks)
            .Sum(b => b.Employment.Values.Sum() * b.Wage / s.CurrencyValue);
        var pending = s.Network.Orders.Values.Where(o => o.ToIzmir && o.Until > s.Week)
            .Sum(o => o.Limit - o.Spent);
        var reserve = 500 + (long)Math.Ceiling(payroll * 13 + s.PublicArrears);
        return s.Treasury - reserve - pending - s.Remittance.NextAmount();
    }

    public static long PurchasingRoom(SimState s) =>
        PayableCash(s) - 4500 - s.Policies.AnnualRemittance - s.DeferredRemittance;
}
