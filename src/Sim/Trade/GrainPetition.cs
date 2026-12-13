using Sim.Core;

namespace Sim.Trade;

public sealed class GrainPetition
{
    public const int Quantity = 25;
    public int ShortWeeks { get; set; }
    public int NextEligibleWeek { get; set; }
    public int? Deadline { get; set; }
    public bool Promised { get; set; }
    public int? DispatchedWeek { get; set; }
    public int? ArrivalWeek { get; set; }

    public static double PublicWheat(Warehouse w) => Math.Max(0, w.Stock.GetValueOrDefault("wheat")
        - w.ProducerLots.Where(l => l.GoodId == "wheat").Sum(l => l.Quantity));

    public string? Blocker(SimState s)
    {
        if (!Promised || !Deadline.HasValue || ArrivalWeek.HasValue) return "Sevkiyat bekleyen söz yok.";
        var route = s.Routes.SingleOrDefault(r => r.Id == "istanbul");
        if (!s.Features.Trade || !s.Features.Storage || route == null || !TradeSystem.IsOpen(s, route))
            return "İstanbul hattı kapalı.";
        if (s.Policies.BannedGoods.Contains("wheat") || s.Policies.ExportBans.Contains("wheat"))
            return "Buğday sevkiyatı yasak.";
        if (s.Week + route.DelayWeeks >= Deadline.Value) return "Teslim süresine yetişmiyor.";
        if (TradeSystem.EffectiveCapacity(s, route) < Quantity) return "Gemi kapasitesi yetersiz.";
        return PublicStores(s).Sum(PublicWheat) < Quantity ? "Kamu buğdayı yetersiz." : null;
    }

    private static IEnumerable<Warehouse> PublicStores(SimState s) =>
        s.Warehouses.Where(w => w.OwnerId == "state" && Sim.Economy.WarehouseSystem.Operational(s, w));

    public void Ship(SimState s)
    {
        if (Blocker(s) is string reason) throw new InvalidOperationException(reason);
        double remaining = Quantity;
        foreach (var w in PublicStores(s))
        {
            var take = Math.Min(remaining, PublicWheat(w));
            if (take > 0) w.Stock["wheat"] -= take;
            remaining -= take;
            if (remaining <= 0) break;
        }
        DispatchedWeek = s.Week;
        ArrivalWeek = s.Week + s.Routes.Single(r => r.Id == "istanbul").DelayWeeks;
        s.Notify("Kamu ambarından ek buğday yola çıktı.");
    }

    public void Receive(SimState s)
    {
        if (ArrivalWeek is not int arrival || arrival > s.Week) return;
        s.IstanbulWheatStock += Quantity;
        Sim.Politics.FiscalObligations.Recover(s, 2);
        s.Notify("İstanbul ek buğdayı teslim aldı. Yıllık kota değişmedi.");
        ArrivalWeek = null;
        Close(s);
    }

    public void Respond(SimState s, string answer)
    {
        if (Deadline == null || s.Week >= Deadline || Promised || answer is not ("accept" or "decline"))
            throw new InvalidOperationException("Yanıt bekleyen iaşe talebi yok.");
        if (answer == "accept")
        {
            Promised = true;
            s.Notify("İstanbul'a ek buğday sözü verildi. Süresinde teslim edilmezse itibar −3.");
        }
        else
        {
            Close(s);
            s.Notify("Ek sevkiyat reddedildi. Yıllık kota değişmedi.");
        }
    }

    public void Close(SimState s)
    {
        Deadline = null;
        Promised = false;
        ShortWeeks = 0;
        NextEligibleWeek = s.Week + 52;
    }

    public void EndWeek(SimState s)
    {
        if (!s.Features.Politics || !s.Features.Storage || !s.Features.Trade) return;
        if (Deadline.HasValue)
        {
            if (s.Week + 1 >= Deadline)
            {
                if (Promised) s.Reputation = Math.Max(0, s.Reputation - 3);
                s.Notify(Promised ? "Ek sevkiyat yetişmedi. İtibar −3." : "İstanbul'un ek talebinin süresi doldu.");
                Close(s);
            }
            return;
        }
        if (s.Week < NextEligibleWeek) return;
        var demand = IstanbulMarket.Demand(s);
        ShortWeeks = demand > 0 && s.IstanbulWheatShortfall >= demand * .25 ? ShortWeeks + 1 : 0;
        if (ShortWeeks < 3 || !s.Routes.Any(r => r.Id == "istanbul" && TradeSystem.IsOpen(s, r))) return;
        Deadline = s.Week + 1 + 8;
        s.Notify($"İstanbul 8 hafta içinde {Quantity} birim ek buğday istiyor. İaşe bölümünden yanıtlayın.");
    }
}
