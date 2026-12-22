using Sim.Core;
using Sim.Trade;

namespace Sim.Cli;

// Compare with regional under the same seed. All decisions use visible offers and player commands.
public static class FinancePolicy
{
    public static void Manage(SimState s)
    {
        if (s.GameOver || !s.Features.Politics || !s.Features.Trade) return;
        var book = s.Bills;
        if (s.PublicArrears < 1 && s.Remittance.Balance == 0 && s.DeferredRemittance == 0 &&
            book.CanRegister(s) && RegionalBudget.PurchasingRoom(s) >= BillBook.RegistryCost)
            CommandHandler.Execute(s, new("bill_registry"));

        if (s.Week < book.Until || !s.Cargoes.Any(c => c.Export && c.Documented && c.Payee == "")) return;
        // Diversify the collection history, then prefer the largest fundable advance.
        var bids = from route in s.Routes.OrderBy(r => r.Id, StringComparer.Ordinal)
                   from lender in new[] { "vakif", "merchant" }
                   let offer = BillBook.Quote(s, route, lender, book.MandateLimit())
                   where offer != null
                   orderby !book.Registry && !book.ClearedRoutes.Contains(route.Id) descending,
                       offer.Advance descending
                   select (route.Id, lender);
        var best = bids.FirstOrDefault();
        if (best.Id != null)
            CommandHandler.Execute(s, new("bill_mandate", best.Id, Choice: best.lender));
    }
}
