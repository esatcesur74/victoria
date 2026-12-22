using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public static class TransitMarket
{
    public static ImportDiversion[] Offers(SimState s, string origin, long weeklyLoss)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(weeklyLoss);
        return s.Routes.Select(route => ImportDiversion.Quote(s, origin, route.Id))
            .OfType<ImportDiversion>().Where(q => q.Cost <= s.Treasury)
            .OrderBy(q => q.Cost + (decimal)weeklyLoss * q.ExtraWeeks)
            .ThenBy(q => q.ExtraWeeks).ThenBy(q => q.Via, StringComparer.Ordinal).ToArray();
    }

    public static bool Redirect(SimState s, string origin, long weeklyLoss)
    {
        var best = Offers(s, origin, weeklyLoss).FirstOrDefault();
        if (best == null) return false;
        CommandHandler.Execute(s, new("reroute_import", origin, best.Cost, best.Via));
        return true;
    }
}
