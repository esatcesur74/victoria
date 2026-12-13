using Sim.Core;

namespace Sim.Trade;

public sealed record BillQuote(string Route, int Count, long Face, long Advance, int LastWeek);

public sealed class BillBook
{
    private static IEnumerable<Cargo> Eligible(SimState s, TradeRoute route) =>
        s.Cargoes.Where(c => c.Export && c.Documented && c.RouteId == route.Id &&
            c.OwnerId == route.OwnerId && c.ArrivalWeek > s.Week && c.Quantity > 0 && c.Payment >= 2);

    public static BillQuote? Quote(SimState s, TradeRoute route)
    {
        if (!s.Features.Trade || s.GameOver || !TradeSystem.IsOpen(s, route)) return null;
        var bills = Eligible(s, route).ToArray();
        if (bills.Length == 0) return null;
        // Settlement credits each shipment in whole akçe. Never pool fractional payments.
        var face = bills.Sum(c => (long)c.Payment);
        var advance = bills.Sum(c => (long)Math.Floor((long)c.Payment *
            Math.Max(.75, .98 - .002 * (c.ArrivalWeek - s.Week))));
        return new(route.Id, bills.Length, face, advance, bills.Max(c => c.ArrivalWeek));
    }
}
