using Sim.Core;

namespace Sim.Trade;

// Only the grain trade supplied by this route. Licensing belongs to dispatch.
public sealed class LagoonMarket
{
    public const double WeeklyNeed = 6;
    public double Grain { get; set; } = 2 * WeeklyNeed;
    public double Shortfall { get; set; }
    public double Delivered { get; set; }
    public double Consumed { get; set; }
    public double DirectPayments { get; set; }
    public double AssignedFace { get; set; }

    public double Bid(TradeRoute route, string good)
    {
        var local = route.CurrentPrices.GetValueOrDefault(good, route.Prices[good]);
        return local * Math.Clamp(1.10 - .05 * Grain / WeeklyNeed, .8, 1.1);
    }

    public void Receive(double quantity, double netPayment, double assigned)
    {
        Grain += quantity;
        Delivered += quantity;
        DirectPayments += netPayment;
        AssignedFace += assigned;
    }

    public void EndWeek(SimState s)
    {
        if (!s.Routes.Any(r => r.Id == "venice" && s.Year >= r.OpensYear)) return;
        var used = Math.Min(Grain, WeeklyNeed);
        Grain -= used;
        Consumed += used;
        Shortfall = WeeklyNeed - used;
    }
}
