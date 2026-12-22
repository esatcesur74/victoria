namespace Sim.Economy;

// Scenario units per finished bolt. Compare complete orders before choosing a source.
public sealed record IsfahanSilk(long Silk, long Labor, long Water, long Caravan, int Delivered)
{
    public long Total => checked(Silk + Labor + Water + Caravan);

    public static IsfahanSilk Quote(int bolts, bool import, bool drought, bool interrupted)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bolts);
        int count = Math.Min(bolts, import ? (interrupted ? 4 : 40) : (drought ? 10 : 30));
        return import
            ? new(38L * count, 0, 0, (interrupted ? 25L : 8L) * count, count)
            : new(22L * count, 12L * count, (drought ? 18L : 4L) * count, 0, count);
    }

    public static IsfahanSilk Source(int bolts, bool drought, bool interrupted)
    {
        var local = Quote(bolts, false, drought, interrupted);
        var foreign = Quote(bolts, true, drought, interrupted);
        var first = local.Total * foreign.Delivered <= foreign.Total * local.Delivered ? local : foreign;
        if (first.Delivered == bolts) return first;
        var rest = Quote(bolts - first.Delivered, first == local, drought, interrupted);
        return new(first.Silk + rest.Silk, first.Labor + rest.Labor, first.Water + rest.Water,
            first.Caravan + rest.Caravan, first.Delivered + rest.Delivered);
    }
}
