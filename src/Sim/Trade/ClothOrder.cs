using Sim.Core;
using Sim.Politics;

namespace Sim.Trade;

// A city-backed export pledge. The normal merchant still buys and sells each shipment.
public sealed class ClothOrder
{
    public const int Bond = 500;
    public const int Duration = 13;
    public string Route { get; set; } = "";
    public int Deadline { get; set; }
    public double Delivered { get; set; }
    public string LastResult { get; set; } = "";
    public static int Target(string route) => route == "persia" ? 40 : 25;

    public string? Blocker(SimState s, string route)
    {
        if (Route != "") return "Önce açık taahhüdün sonuçlanması gerekiyor.";
        if (!s.Features.Trade || !s.Features.Politics || s.CityId != "izmir_1600" ||
            route is not ("persia" or "north_africa")) return "Bu sipariş kullanılamıyor.";
        if (s.Policies.BannedGoods.Contains("cloth") || s.Policies.ExportBans.Contains("cloth"))
            return "Bez ihracatı yasak.";
        if (!s.Routes.Any(r => r.Id == route && TradeSystem.IsOpen(s, r) && r.DelayWeeks < Duration))
            return "Hat kapalı veya varış süresi çok uzun.";
        if (!s.Buildings.Any(b => b.MethodId == "weaver_method" && b.ConstructionWeeks == 0))
            return "Tamamlanmış dokumacı atölyesi gerekli.";
        return s.Treasury < Bond ? "Teminat için hazine yetersiz." : null;
    }

    public void Sign(SimState s, string route)
    {
        if (Blocker(s, route) is string reason) throw new InvalidOperationException(reason);
        s.Treasury -= Bond;
        Route = route;
        Delivered = 0;
        Deadline = s.Week + Duration;
    }

    public double Remaining(SimState s) => Route == "" ? 0 :
        Math.Max(0, Target(Route) - Delivered - s.Cargoes.Where(c => c.ClothDeadline == Deadline &&
            c.RouteId == Route).Sum(c => c.ClothQuantity));

    public double Reserve(SimState s, TradeRoute r) =>
        Route == r.Id && s.Week + r.DelayWeeks < Deadline ? Math.Min(6, Remaining(s)) : 0;

    public void Receive(SimState s, string route, int deadline, double amount)
    {
        if (Route == route && Deadline == deadline && s.Week < Deadline) Delivered += amount;
    }

    public void Review(SimState s)
    {
        if (Route == "" || s.Week + 1 < Deadline) return;
        var met = Delivered + 1e-6 >= Target(Route);
        if (met)
        {
            s.Treasury = checked(s.Treasury + Bond);
            FiscalObligations.Recover(s, Route == "persia" ? 3 : 2);
        }
        else s.Reputation = Math.Max(0, s.Reputation - 2);
        var name = Route == "persia" ? "İran" : "Kuzey Afrika";
        LastResult = $"{name} · {Delivered:F1}/{Target(Route)} bez · " +
            (met ? "Teminat iade edildi." : "Teminat kaybedildi. İtibar −2.");
        s.Notify(LastResult);
        Route = "";
    }
}
