namespace Sim.Economy;

public static class Pricing
{
    public static double Target(double basis, double buy, double sell)
    {
        if (!double.IsFinite(basis) || basis <= 0 || !double.IsFinite(buy) || !double.IsFinite(sell) || buy < 0 || sell < 0)
            throw new ArgumentOutOfRangeException(nameof(basis));
        var ratio = (buy - sell) / Math.Max(Math.Min(buy, sell), 1e-9);
        return basis * (1 + .75 * Math.Clamp(ratio, -1, 1));
    }
    public static double Smooth(double previous, double target) => Math.Clamp(target, previous * .9, previous * 1.1);
}
