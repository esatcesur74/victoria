using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

// Stress test in akçe. Rescue goes to the first borrower, never to unrelated towns.
public sealed record CreditChain(long FirstGap,long SecondGap,long DepositGap,long Support)
{
    public static CreditChain Evaluate(SimState source, string first, string second, long aid)
    {
        var s = source.Copy();
        var a = s.Network.Loans[first];
        var b = s.Network.Loans[second];
        if (a.Lender != b.Borrower || a.Borrower == b.Lender ||
            !a.InDefault(s.Week) || !b.InDefault(s.Week) ||
            a.OriginalRate != 1 || b.OriginalRate != 1 || a.Rounding != 0 || b.Rounding != 0 ||
            aid < 0 || aid > s.Council.Balance) throw new InvalidOperationException();
        var borrower = s.Cities[a.Borrower];
        var grant = Math.Min(aid,Math.Max(0,a.Outstanding - borrower.Treasury));
        s.Council.Balance -= grant;
        borrower.Treasury += grant;
        foreach (var id in new[] { first,second })
        {
            var loan = s.Network.Loans[id];
            long payment = Math.Min(loan.Outstanding,s.Cities[loan.Borrower].Treasury);
            if (payment > 0) IntercityCredit.Repay(s,id,payment,1m);
        }
        // At most the unpaid withdrawal queue can be covered by the final city's surplus.
        var gap = s.Network.Banks.TryGetValue(b.Lender,out var bank)
            ? Math.Max(0,bank.Waiting - bank.Reserve - s.Cities[b.Lender].Treasury) : 0;
        return new(a.Outstanding,b.Outstanding,gap,grant);
    }
}
