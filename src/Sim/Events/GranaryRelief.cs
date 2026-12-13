using Sim.Core;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Events;

public static class GranaryRelief
{
    public const int BuildWeeks = 4;
    public const long BuildingCost = 4500;

    public static Warehouse? Available(SimState s)
    {
        if (s.PendingEvent != "bad_harvest" || s.CityId != "izmir_1600" || !s.Features.Storage)
            return null;
        return s.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && w.OwnerId == "state"
            && w.GrainUpgradeWeek == null && WarehouseSystem.Operational(s, w));
    }

    // Keep the ordinary relief choice and its catalogue effects as the single source of the harvest outcome.
    public static long Cost(SimState s) => BuildingCost - s.Defs.Events["bad_harvest"].Options[0].Effects
        .Sum(e => e.TryGetProperty("treasury", out var value) ? value.GetInt64() : 0);

    public static bool CanPay(SimState s, string source)
    {
        var cash = Math.Min(s.Treasury, s.Treasury + s.TreasuryRemainder);
        if (source == "treasury") return cash >= Cost(s);
        return source is "vakif" or "merchant" && s.Features.Politics && s.Credit == null &&
            cash + TermCredit.Principal >= Cost(s) && TermCredit.Quote(s, source).Funded(s);
    }

    public static void Start(SimState s, string source)
    {
        var warehouse = Available(s) ?? throw new InvalidOperationException("Ambar yenilemesi yapılamıyor.");
        if (!CanPay(s, source)) throw new InvalidOperationException("Ambar için finansman sağlanamadı.");
        if (source != "treasury") TermCredit.Sign(s, source);
        EventEngine.Resolve(s, 0);
        s.Treasury -= BuildingCost;
        warehouse.GrainUpgradeWeek = s.Week + BuildWeeks;
        s.Notify($"Şehir ambarının yenilenmesi başladı. Süre {BuildWeeks} hafta.");
    }
}
