using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Cli;

public static class FinanceReport
{
    public const string Header = "week,lender,cash,guarantee_reserve,advances_out,frozen_face,capacity,trust,annual_rate,term_claim,works_exposed,registry,cleared_routes,collected,mandate_route,mandate_advanced";

    public static void Write(TextWriter output, SimState s)
    {
        var book = s.Bills;
        foreach (var house in s.Owners.Where(o => o.Id is "merchant" or "vakif").OrderBy(o => o.Id, StringComparer.Ordinal))
        {
            var id = house.Id;
            var held = house.Cash - TermCredit.Investable(s, house);
            var advances = BillBook.Outstanding(s, id);
            var frozen = book.Frozen.Where(b => b.Holder == id).Sum(b => b.Face);
            var capacity = BillBook.Capacity(s, id);
            var rate = s.CreditHistory.AnnualRate(s, id);
            var loan = s.Credit;
            var claim = loan?.LenderId == id ? loan.LenderClaim : loan?.GuarantorId == id ? loan.GuarantorClaim : 0;
            var exposed = s.Compact.Shares.Where(x => x.Partner == id && x.Reserved(s.Week)).Sum(x => Math.Max(0, x.Capital - x.Paid));
            var active = book.Lender == id && book.Until > s.Week;
            output.WriteLine(FormattableString.Invariant($"{s.Week},{id},{house.Cash + house.MoneyRemainder:F2},{held},{advances},{frozen},{capacity},{s.CreditHistory.Standing(id)},{rate:F6},{claim},{exposed:F2},{(book.Registry ? 1 : 0)},{book.ClearedRoutes.Count},{book.Collected},{(active ? book.RouteId : "")},{(active ? book.Advanced : 0)}"));
        }
    }
}
