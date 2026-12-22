namespace Sim.Economy;

// Before clearing, the entire outgoing amount must be available before receipts.
// Clearing nets opposing bills once. The fee is paid in cash on the outgoing face.
public sealed record AmsterdamClearing(long Fee, long RequiredCash, long EndCash, long FundingGap)
{
    public static AmsterdamClearing Quote(long cash, long outgoing, long incoming, bool open)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cash);
        ArgumentOutOfRangeException.ThrowIfNegative(outgoing);
        ArgumentOutOfRangeException.ThrowIfNegative(incoming);
        checked
        {
            long fee = (long)decimal.Ceiling(outgoing * (open ? .005m : .02m));
            long required = (open ? Math.Max(0, outgoing - incoming) : outgoing) + fee;
            long gap = Math.Max(0, required - cash);
            return new(fee, required, gap == 0 ? cash - outgoing - fee + incoming : cash, gap);
        }
    }
}
