using Sim.Core;

namespace Sim.Trade;

// The city charters a relief passage. The original merchant retains title and customs terms.
public sealed record ImportDiversion(string Origin, string Via, double Units, int ExtraWeeks, long Cost)
{
    private static IEnumerable<Cargo> Eligible(SimState s, string origin) => s.Cargoes.Where(c =>
        c.RouteId == origin && !c.Export && !c.Landed && c.TransitRoute == "" && c.Quantity > 0);

    public static ImportDiversion? Quote(SimState s, string origin, string via)
    {
        if (s.GameOver || !s.Features.Trade || origin == via) return null;
        var from = s.Routes.SingleOrDefault(r => r.Id == origin);
        var transit = s.Routes.SingleOrDefault(r => r.Id == via);
        if (from == null || transit == null || TradeSystem.IsOpen(s, from) || !TradeSystem.IsOpen(s, transit))
            return null;
        // Silk caravans can transship via a regional port even without local silk production.
        var cargo = Eligible(s, origin).ToArray();
        if (cargo.Length == 0 || cargo.Any(c => s.Policies.BannedGoods.Contains(c.GoodId) ||
            !(transit.ImportGoods.Contains(c.GoodId) ||
            (origin == "persia" && c.GoodId == "raw_silk" && via is "istanbul" or "alexandria")))) return null;
        var units = cargo.Sum(c => c.Quantity);
        var booked = s.Cargoes.Where(c => !c.Landed && c.TransitRoute == via).Sum(c => c.Quantity);
        if (units + booked > TradeSystem.EffectiveCapacity(s, transit)) return null;
        var weeks = 2 + transit.DelayWeeks;
        var charge = cargo.Sum(c => c.Quantity * (weeks + s.Defs.Goods[c.GoodId].BasePrice * transit.Freight));
        return new(origin, via, units, weeks, checked((long)Math.Ceiling(charge)));
    }

    public static void Accept(SimState s, PlayerCommand command)
    {
        var offer = Quote(s, command.Target, command.Choice);
        if (offer == null || offer.Cost != command.Value || s.Treasury < offer.Cost)
            throw new InvalidOperationException("Aktarma teklifi geçersiz veya hazine yetersiz.");
        foreach (var cargo in Eligible(s, offer.Origin))
        {
            cargo.TransitRoute = offer.Via;
            cargo.ArrivalWeek = Math.Max(cargo.ArrivalWeek, s.Week) + offer.ExtraWeeks;
        }
        s.Treasury -= offer.Cost;
        s.Notify($"Aktarma · {offer.Via} · {offer.ExtraWeeks} ek hafta, {offer.Cost} akçe.");
    }
}
