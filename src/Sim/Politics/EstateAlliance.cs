using Sim.Core;

namespace Sim.Politics;

// A temporary pact for one Izmir consultation: an estate that backs the project brings an
// opposing estate to its side. Only positions change; each estate's power is still counted
// once in CityCompact.Support. Game-balance assumption.
public sealed class EstateAlliance
{
    public const long Cost = 150;
    public const double MinSatisfaction = 40;
    public const double BreakBelow = 35;
    public const double Solidarity = 4;

    public string Project { get; set; } = "";
    public string Leader { get; set; } = "";
    public string Partner { get; set; } = "";

    public double Position(string estate) =>
        estate == Partner ? -CityCompact.Interest(Project, Partner) + Solidarity :
        estate == Leader ? -Solidarity : 0;

    public static string? Blocker(SimState s, string leader, string partner)
    {
        var c = s.Compact;
        if (s.GameOver || !s.Features.Politics || c.Project == "") return "Açık bir istişare yok.";
        if (c.Alliance != null) return "Bu istişarede zaten bir ittifak var.";
        if (!s.Estates.TryGetValue(leader, out var l) || !s.Estates.TryGetValue(partner, out var p) || leader == partner)
            return "Geçersiz zümreler.";
        if (CityCompact.Interest(c.Project, leader) <= 0 || CityCompact.Interest(c.Project, partner) >= 0)
            return "İttifak, projeyi destekleyen bir zümre ile karşı çıkan bir zümre arasında kurulur.";
        if (l.Satisfaction < MinSatisfaction || p.Satisfaction < MinSatisfaction) return "İki zümrenin memnuniyeti en az 40 olmalı.";
        return s.Treasury < Cost ? "Hazine yetersiz." : null;
    }

    public static void Broker(SimState s, string leader, string partner)
    {
        if (Blocker(s, leader, partner) is string reason) throw new InvalidOperationException(reason);
        s.Treasury -= Cost;
        s.Compact.Alliance = new() { Project = s.Compact.Project, Leader = leader, Partner = partner };
        s.Notify($"{s.Defs.Estates[leader].Name} ile {s.Defs.Estates[partner].Name} {CityCompact.Name(s.Compact.Project)} için anlaştı. " +
                 $"Biri memnuniyeti {BreakBelow:F0} altına düşerse ittifak dağılır.");
    }

    // Returns true when a partner withdrew support.
    public bool Breaks(SimState s) =>
        s.Estates[Leader].Satisfaction < BreakBelow || s.Estates[Partner].Satisfaction < BreakBelow;
}
