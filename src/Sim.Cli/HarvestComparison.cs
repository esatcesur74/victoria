using Sim.Core;
using Sim.Trade;

namespace Sim.Cli;

public static class HarvestComparison
{
    public sealed record Week(string Path, int Number, double BreadMissing, double Received,
        double Shortfall, long Treasury, long Debt, long GuaranteedDebt);

    // All three branches start at the same decision, including RNG and in-flight deliveries.
    public static IEnumerable<Week> Run(SimState opening)
    {
        if (opening.PendingEvent != "bad_harvest" || opening.CityId != "izmir_1600")
            throw new ArgumentException("İzmir kötü hasat kararı bekleniyor.", nameof(opening));
        foreach (var path in new[] { "local", "istanbul", "credit" })
        {
            var s = opening.Copy();
            if (path == "credit")
                CommandHandler.Execute(s, new("granary_relief", "vakif"));
            else
                CommandHandler.Execute(s, new("event_option", Value: 0));
            if (path == "local")
            {
                CommandHandler.Execute(s, new("istanbul_quota_only", Value: 1));
                CommandHandler.Execute(s, new("warehouse_sell", "state_granary", 25, "wheat"));
            }
            if (path == "istanbul")
            {
                CommandHandler.Execute(s, new("istanbul_quota_only", Value: 0));
                CommandHandler.Execute(s, new("procurement_subsidy", Value: 1));
            }
            var runner = new TickRunner();
            for (int i = 1; i <= 52 && !s.GameOver; i++)
            {
                if (s.PendingEvent != null) CommandHandler.Execute(s, new("event_option", Value: 0));
                s.Paused = false;
                double stock = s.IstanbulWheatStock, demand = IstanbulMarket.Demand(s);
                if (!runner.Advance(s)) throw new InvalidOperationException($"Hafta ilerlemedi: {path} {i}");
                double received = s.IstanbulWheatStock - stock + demand - s.IstanbulWheatShortfall;
                var gap = s.PortBread.Requested - s.PortBread.Delivered
                    + s.InlandBread.Requested - s.InlandBread.Delivered;
                yield return new(path, i, gap, received, s.IstanbulWheatShortfall, s.Treasury, s.TotalDebt,
                    (s.Credit?.LenderClaim ?? 0) + (s.Credit?.GuarantorClaim ?? 0));
            }
        }
    }
}
