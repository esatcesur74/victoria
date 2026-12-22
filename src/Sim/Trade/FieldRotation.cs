using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public enum FieldUse { Continuous, Rotation, Fallow }

public sealed class FieldRotation
{
    public FieldUse Plan { get; set; }
    public FieldUse Current { get; set; }
    public int Fertility { get; set; } = 100;
    public int SeasonIndex { get; set; } = -1;

    public double Harvest(int week)
    {
        // A field plan is fixed for thirteen weeks. Rest improves the following harvest.
        int season = week / 13;
        if (season > SeasonIndex)
        {
            if (SeasonIndex >= 0)
                Fertility = Math.Clamp(Fertility + (Current switch
                {
                    FieldUse.Continuous => -8, FieldUse.Rotation => 3, _ => 20
                }), 40, 100);
            Current = Plan;
            SeasonIndex = season;
        }
        return Fertility / 100d * (Current switch
        {
            FieldUse.Continuous => 1, FieldUse.Rotation => .9, FieldUse.Fallow => 0,
            _ => throw new InvalidOperationException()
        });
    }
}
