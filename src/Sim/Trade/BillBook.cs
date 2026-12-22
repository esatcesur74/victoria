using Sim.Core;

namespace Sim.Trade;

public sealed record BillQuote(string Route, int Count, long Face, long Advance, int LastWeek);
public sealed record FrozenBill(string Route, string Holder, long Face)
{
    // Assignment transfers whole coins only. The exporter retains the residual receivable.
    public string Exporter { get; init; } = "";
    public double Remainder { get; init; }
}

public sealed class BillBook
{
    public const int RegistryCost = 1500;
    public const int RequiredCollections = 5000;
    public HashSet<string> ClearedRoutes { get; set; } = [];
    public bool Registry { get; set; }
    public int MandateLimit() => Registry ? 15000 : Limit;

    public bool CanRegister(SimState s) => !Registry && !s.GameOver && s.Features.Trade &&
        s.Features.Politics && Collected >= RequiredCollections && ClearedRoutes.Count >= 2 &&
        s.Treasury >= RegistryCost;

    public void EstablishRegistry(SimState s)
    {
        if (!CanRegister(s)) throw new InvalidOperationException("Senet sicili için koşullar sağlanmadı.");
        s.Treasury -= RegistryCost;
        Registry = true;
        s.Notify("Senet sicili kuruldu. Haftalık iskonto yarıya indi, yıllık avans sınırı yükseldi.");
    }

    public List<FrozenBill> Frozen { get; set; } = [];
    public long Collected { get; set; }
    public long TreasuryPaid { get; set; }
    public long TreasuryRecovered { get; set; }

    public long PurchasePrice(SimState s, string route, string holder)
    {
        if (s.GameOver || !s.Features.Trade || !s.Features.Politics || holder is not ("merchant" or "vakif")
            || !s.Routes.Any(r => r.Id == route && !TradeSystem.IsOpen(s, r))) return 0;
        var face = Frozen.Where(b => b.Route == route && b.Holder == holder).Sum(b => b.Face);
        return face - face / 5;
    }

    public void Purchase(SimState s, PlayerCommand command)
    {
        var price = PurchasePrice(s, command.Target, command.Choice);
        if (price <= 0 || command.Value != price || s.Treasury < price)
            throw new InvalidOperationException("Bloke alacak değişti veya hazine yetersiz.");
        var holder = s.Owners.Single(o => o.Id == command.Choice);
        holder.Cash = checked(holder.Cash + price);
        s.Treasury -= price;
        TreasuryPaid += price;
        for (var i = 0; i < Frozen.Count; i++)
            if (Frozen[i].Route == command.Target && Frozen[i].Holder == holder.Id)
                Frozen[i] = Frozen[i] with { Holder = "state" };
        s.Notify($"Hazine {holder.Name} alacaklarını {price} akçeye devraldı. Tahsilat hattın açılmasını bekliyor.");
    }

    public int Pressure(string estate) => estate switch
    {
        "ulema" when Frozen.Any(b => b.Holder == "vakif") => 6,
        "tuccarlar" when Frozen.Any(b => b.Holder == "merchant") => 6,
        _ => 0
    };

    public void Mature(SimState s, Cargo cargo)
    {
        var face = checked((long)cargo.Payment);
        var bill = new FrozenBill(cargo.RouteId, cargo.Payee, face)
        {
            Exporter = cargo.OwnerId, Remainder = cargo.Payment - face
        };
        if (TradeSystem.IsOpen(s, s.Routes.Single(r => r.Id == bill.Route))) Pay(s, bill);
        else
        {
            if (!Frozen.Any(b => b.Holder == bill.Holder))
                s.Notify("Hat kapalı. Alacaklı yeni senet alamıyor. Bloke tutar yeni kredilerde güven indirimini azaltabilir.");
            Frozen.Add(bill);
        }
    }

    private void Pay(SimState s, FrozenBill bill)
    {
        if (bill.Holder == "state")
        {
            s.Treasury = checked(s.Treasury + bill.Face);
            TreasuryRecovered += bill.Face;
        }
        else
        {
            var holder = s.Owners.Single(o => o.Id == bill.Holder);
            holder.Cash = checked(holder.Cash + bill.Face);
        }
        if (bill.Remainder > 0)
            Politics.RevenueBook.Credit(s.Owners.Single(o => o.Id == bill.Exporter), bill.Remainder);
        Collected = checked(Collected + bill.Face);
        if (ClearedRoutes.Add(bill.Route) && ClearedRoutes.Count == 2 && !Registry)
            s.Notify("İki hatta tahsilat yapıldı. Senet sicili için hazine defterini inceleyin.");
    }

    public void Resume(SimState s)
    {
        if (Frozen.Count == 0) return;
        foreach (var bill in Frozen.Where(b => TradeSystem.IsOpen(s, s.Routes.Single(r => r.Id == b.Route))).ToArray())
        {
            Pay(s, bill);
            Frozen.Remove(bill);
            if (!Frozen.Any(b => b.Holder == bill.Holder))
                s.Notify(bill.Holder == "state" ? "Hazinenin bekleyen senetleri tahsil edildi."
                    : "Bekleyen senetler ödendi. Finansman yeniden açık.");
        }
    }

    public string RouteId { get; set; } = "";
    public string Lender { get; set; } = "";
    public int Until { get; set; }
    public long Advanced { get; set; }
    public const int Limit = 10000;

    public static long Outstanding(SimState s, string lender) =>
        s.Cargoes.Where(c => c.Export && c.Payee == lender).Sum(c => c.DiscountAdvance);

    public static long Capacity(SimState s, string lender)
    {
        if (lender is not ("vakif" or "merchant") || s.Bills.Frozen.Any(b => b.Holder == lender)) return 0;
        var cash = Politics.TermCredit.Investable(s, s.Owners.Single(o => o.Id == lender));
        var exposed = Outstanding(s, lender);
        // One portfolio limit across all routes, including advances already committed.
        return Math.Max(0, checked(cash + exposed) / (lender == "vakif" ? 4 : 2) - exposed);
    }

    public static bool Available(SimState s, TradeRoute route, string lender) =>
        s.Features.Trade && !s.GameOver && route.DelayWeeks > 0 && route.ExportGoods.Length > 0 &&
        TradeSystem.IsOpen(s, route) && lender is "vakif" or "merchant" &&
        lender != route.OwnerId && s.Owners.Any(o => o.Id == lender) &&
        !s.Bills.Frozen.Any(b => b.Holder == lender);

    public void Authorize(SimState s, string routeId, string lender)
    {
        var route = s.Routes.SingleOrDefault(r => r.Id == routeId);
        if (s.Week < Until || route == null || !Available(s, route, lender))
            throw new InvalidOperationException("Açık bir ihracat hattı ve boş yetki gerekir.");
        RouteId = routeId;
        Lender = lender;
        Advanced = 0;
        Until = s.Week + 52;
        s.Notify($"{route.Name} için bir yıllık senet yetkisi verildi.");
    }

    public void EndWeek(SimState s)
    {
        if (s.Week >= Until) return;
        var route = s.Routes.Single(r => r.Id == RouteId);
        var room = Math.Min(MandateLimit() - Advanced, s.Network.Remaining(s));
        if (room > 0 && Quote(s, route, Lender, room) is { } bid)
        {
            Discount(s, new("discount_bills", RouteId, bid.Advance, Lender), false, room);
            s.Network.Charge(s, bid.Advance);
            Advanced += bid.Advance;
        }
        if (s.Week + 1 == Until) s.Notify($"{route.Name} yetkisi doldu. Toplam avans {Advanced} akçe.");
    }

    private static IEnumerable<Cargo> Eligible(SimState s, TradeRoute route) =>
        s.Cargoes.Where(c => c.Export && c.Documented && c.Payee == "" && c.RouteId == route.Id &&
            c.OwnerId == route.OwnerId && c.ArrivalWeek > s.Week && c.Quantity > 0 && c.Payment >= 2);

    private static long Price(Cargo c, SimState s, string lender) =>
        (long)Math.Floor((long)c.Payment * Math.Max(.75, (lender == "vakif" ? .99 : .98)
            - (s.Bills.Registry ? .001 : .002) * (c.ArrivalWeek - s.Week)));

    private static IEnumerable<Cargo> SelectBills(SimState s, TradeRoute route, string lender, long budget)
    {
        var remaining = Math.Min(budget, Capacity(s, lender));
        foreach (var cargo in Eligible(s, route).OrderBy(c => c.ArrivalWeek))
        {
            var cost = Price(cargo, s, lender);
            if (cost > remaining) continue;
            remaining -= cost;
            yield return cargo;
        }
    }

    public static void Discount(SimState s, PlayerCommand command, bool notify = true, long budget = long.MaxValue)
    {
        var route = s.Routes.SingleOrDefault(r => r.Id == command.Target);
        if (route == null || Quote(s, route, command.Choice, budget) is not { } quote || quote.Advance != command.Value)
            throw new InvalidOperationException("Senet teklifi değişti veya sermaye yetersiz.");
        var lender = s.Owners.Single(o => o.Id == command.Choice);
        var exporter = s.Owners.Single(o => o.Id == route.OwnerId);
        var selected = SelectBills(s, route, lender.Id, budget).ToArray();
        exporter.Cash = checked(exporter.Cash + quote.Advance);
        lender.Cash -= quote.Advance;
        foreach (var cargo in selected)
        {
            cargo.Payee = lender.Id;
            cargo.DiscountAdvance = Price(cargo, s, lender.Id);
        }
        if (notify) s.Notify($"{route.Name} · {exporter.Name}, {lender.Name} tarafından ödenen {quote.Advance} akçeyi aldı.");
    }

    public static BillQuote? Quote(SimState s, TradeRoute route, string lender = "merchant", long budget = long.MaxValue)
    {
        if (!Available(s, route, lender)) return null;
        var bills = SelectBills(s, route, lender, budget).ToArray();
        if (bills.Length == 0) return null;
        // Only the whole face amount of each shipment may be assigned.
        var face = bills.Sum(c => (long)c.Payment);
        var advance = bills.Sum(c => Price(c, s, lender));
        return new(route.Id, bills.Length, face, advance, bills.Max(c => c.ArrivalWeek));
    }
}
