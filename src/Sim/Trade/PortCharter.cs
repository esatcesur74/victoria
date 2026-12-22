using Sim.Core;

namespace Sim.Trade;

// Scenario choices for Izmir. Neither ordinance overrides the treaty customs rate.
public sealed class PortCharter
{
    public string Policy { get; set; } = "open";
    public int UntilWeek { get; set; }

    public string Active(int week) => week < UntilWeek ? Policy : "open";

    public string? Blocker(SimState s, string policy)
    {
        if (s.CityId != "izmir_1600" || !s.Features.Trade || !s.Features.Politics ||
            policy is not ("guild" or "dutch")) return "Bu ticaret kararı kullanılamıyor.";
        if (s.Week < UntilWeek) return "Mevcut kararın süresi dolmadı.";
        if (policy == "guild") return null;
        if (s.Works.Shuts("amsterdam")) return "The quay was given away for good.";
        if (!s.Routes.Any(r => r.Id == "amsterdam" && TradeSystem.IsOpen(s, r)))
            return "Amsterdam hattı kapalı.";
        if (s.Reputation < 40) return "Ticaret imtiyazı için 40 itibar gerekli.";
        if (s.Treasury < 400) return "İskele masrafı için 400 akçe gerekli.";
        return null;
    }

    public void Enact(SimState s, string policy)
    {
        if (Blocker(s, policy) is string reason) throw new InvalidOperationException(reason);
        if (policy == "dutch") s.Treasury -= 400;
        Policy = policy;
        UntilWeek = s.Week + 52;
        s.Notify(policy == "guild" ? "Bir yıl yerli iplikçilere pamuk önceliği verildi."
            : "Amsterdam hattına bir yıllık iskele imtiyazı verildi.");
    }

    public int Opinion(int week, string estate) => (Active(week), estate) switch
    {
        ("guild", "loncalar") or ("dutch", "tuccarlar") => 6,
        ("guild", "tuccarlar") or ("dutch", "loncalar") => -6,
        _ => 0
    };

    // Local orders are already posted before any export order. As routes bid,
    // their purchases use up the remaining surplus instead of reserving it twice.
    public double Exportable(SimState s, string good)
    {
        var m = s.Market[good];
        return good == "cotton" && Active(s.Week) == "guild" ? Math.Max(0, m.Sell - m.Buy) : m.Sell;
    }
}
