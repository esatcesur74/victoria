namespace Sim.Economy;

// An advance is part of the agreed sale, not additional revenue.
// In the scenario, sailing pauses during weeks 22–34 of each year.
public sealed record SuratContract(int Wait, long Advance, long FinalPayment, long Refund,
    long FinanceCost, long WorkshopCost, long Freight)
{
    public long BuyerPaid => Advance + FinalPayment - Refund;
    public long ProducerNet => BuyerPaid - FinanceCost - WorkshopCost - Freight;

    public static SuratContract Settle(int bolts, int departure, int delay, bool cancelled)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bolts);
        ArgumentOutOfRangeException.ThrowIfNegative(departure);
        ArgumentOutOfRangeException.ThrowIfNegative(delay);
        checked
        {
            int week = (departure + delay) % 52;
            int wait = delay + (!cancelled && week is >= 22 and <= 34 ? 35 - week : 0);
            long face = 80L * bolts;
            long advance = face / 4;
            long fee = (long)decimal.Ceiling(advance * (4m + wait) / 100);
            return new(wait, advance, cancelled ? 0 : face - advance, cancelled ? advance : 0,
                fee, 42L * bolts, cancelled ? 0 : 8L * bolts);
        }
    }
}
