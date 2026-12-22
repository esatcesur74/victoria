using Sim.Core;

namespace Sim.Integration;

// INT-37: a port's share of the booked port calls (ECO-55) over the last year becomes its
// leverage against the centre in the central-share dispute (POL-12): each point of power
// counts as five points of local support when the centre decides on a petition or a counter
// offer. The share is recomputed every week from the calls of the last 52 weeks, so a port
// that loses its trade loses the leverage again. The fair share is one over the number of
// ports; the scale (ten points of share per point, at most three) is a game assumption.
public sealed class PortPower
{
    public const int Window = 52, MaxPower = 3, SupportPerPower = 5;
    public const double SharePerPower = .1;

    public sealed class Call
    {
        public int Week { get; set; }
        public string City { get; set; } = "";
    }

    public Dictionary<string, Call> Seen { get; set; } = [];   // every booked call, by manifest, with the week it was first seen

    public void Observe(SimState s)
    {
        foreach (var (manifest, bid) in s.Network.PortCalls)
            if (!Seen.ContainsKey(manifest)) Seen[manifest] = new() { Week = s.Week, City = bid.City };
    }

    public double Share(SimState s, string city)
    {
        var recent = Seen.Values.Where(c => s.Week - c.Week < Window).ToList();
        return recent.Count == 0 ? 0 : (double)recent.Count(c => c.City == city) / recent.Count;
    }

    public int Power(SimState s, string city)
    {
        if (Seen.Count == 0 || s.Cities.Count == 0 || !Seen.Values.Any(c => s.Week - c.Week < Window)) return 0;
        var fair = 1.0 / s.Cities.Count;
        return Math.Clamp((int)Math.Round((Share(s, city) - fair) / SharePerPower), -MaxPower, MaxPower);
    }

    public int Leverage(SimState s, string city) => Power(s, city) * SupportPerPower;
}
