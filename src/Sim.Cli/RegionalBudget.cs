using Sim.Core;

namespace Sim.Cli;

// Cash on hand can include this week's harvest before the next payroll settlement.
public static class RegionalBudget
{
    public static void ReviewTithe(SimState s)
    {
        if (!s.Features.Storage || s.Week % 13 != 0 || s.Policies.TitheRate is not (.10 or .12)) return;
        var stressed = s.PublicArrears >= 500 || s.MissedRemittances > 0;
        var canCollect = !s.Compact.Active(s.Week, "tithe") && !s.TaxFarms.Any(f => f.Tax == "tithe");
        var breadAffordable = s.Market["bread"].Price <= s.Defs.Goods["bread"].BasePrice * 1.25;
        var desired = stressed && canCollect && breadAffordable ? .12 : .10;
        if (s.Policies.TitheRate != desired) CommandHandler.Execute(s, new("tithe", Value: desired));
    }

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
