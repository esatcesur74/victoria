using Sim.Core;

namespace Sim.Trade;

public sealed record BillQuote(string Route, int Count, long Face, long Advance, int LastWeek);

public sealed class BillBook
{
    private static IEnumerable<Cargo> Eligible(SimState s, TradeRoute route) =>
        s.Cargoes.Where(c => c.Export && c.Documented && c.Payee == "" && c.RouteId == route.Id &&
            c.OwnerId == route.OwnerId && c.ArrivalWeek > s.Week && c.Quantity > 0 && c.Payment >= 2);

    private static long Price(Cargo c, int week, string lender) =>
        (long)Math.Floor((long)c.Payment * Math.Max(.75, (lender == "vakif" ? .99 : .98)
            - .002 * (c.ArrivalWeek - week)));

    public static void Discount(SimState s, PlayerCommand command)
    {
        var route = s.Routes.SingleOrDefault(r => r.Id == command.Target);
        if (route == null || Quote(s, route, command.Choice) is not { } quote || quote.Advance != command.Value)
            throw new InvalidOperationException("Senet teklifi değişti veya sermaye yetersiz.");
        var lender = s.Owners.Single(o => o.Id == command.Choice);
        var exporter = s.Owners.Single(o => o.Id == route.OwnerId);
        exporter.Cash = checked(exporter.Cash + quote.Advance);
        lender.Cash -= quote.Advance;
        foreach (var cargo in Eligible(s, route))
        {
            cargo.Payee = lender.Id;
            cargo.DiscountAdvance = Price(cargo, s.Week, lender.Id);
        }
        s.Notify($"{route.Name} · {exporter.Name}, {lender.Name} tarafından ödenen {quote.Advance} akçeyi aldı.");
    }

    public static BillQuote? Quote(SimState s, TradeRoute route, string lender = "merchant")
    {
        if (!s.Features.Trade || s.GameOver || !TradeSystem.IsOpen(s, route) ||
            lender is not ("merchant" or "vakif") || lender == route.OwnerId ||
            s.Owners.SingleOrDefault(o => o.Id == lender) is not { } party) return null;
        var bills = Eligible(s, route).ToArray();
        if (bills.Length == 0) return null;
        // Settlement credits each shipment in whole akçe. Never pool fractional payments.
        var face = bills.Sum(c => (long)c.Payment);
        var advance = bills.Sum(c => Price(c, s.Week, lender));
        if (advance > party.Cash / (lender == "vakif" ? 4 : 2)) return null;
        return new(route.Id, bills.Length, face, advance, bills.Max(c => c.ArrivalWeek));
    }
}
