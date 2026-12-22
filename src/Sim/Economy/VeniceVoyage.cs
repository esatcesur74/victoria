namespace Sim.Economy;

// All figures are net of the initial outlay. The operator covers debt even on loss.
public sealed record VeniceVoyage(long OperatorNet, long FinancierNet, long Shortfall)
{
    public static VeniceVoyage Settle(long outlay, long sale, bool partnership)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sale);
        var credit = RegionalCredit.Compare(outlay, false, true, false).Single();
        if (credit.Principal != outlay) throw new ArgumentOutOfRangeException(nameof(outlay));
        var profit = sale - outlay;
        var financier = partnership ? (profit <= 0 ? profit : profit / 3) : credit.Fee;
        var owner = profit - financier;
        return new(owner, financier, Math.Max(0, -owner));
    }
}
