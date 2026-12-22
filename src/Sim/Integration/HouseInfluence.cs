using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// INT-32: a merchant house's open claims (public notes it holds, deposits it keeps in a city
// bank) give it a voice: the merchant estate is happier while the claims stand. The house key
// (ECO-48) survives each succession: heirs share the title, but the house still counts once,
// so a split inheritance never doubles the voice. When the debt is repaid the claim closes
// and the temporary influence falls at once, whatever the generation.
// The step (1000 akçe per point) and the caps are game assumptions.
public static class HouseInfluence
{
    public const long PerPoint = 1000;
    public const int HouseCap = 3, EstateCap = 6;

    public static long Claim(SimState s, string house) =>
        s.Network.Notes.Values.Where(n => n.Holder == house).Sum(n => n.Principal + n.Arrears) +
        s.Network.Banks.Values.Where(b => b.Saver == house).Sum(b => b.Deposits);

    public static int Points(SimState s, string house) => (int)Math.Min(HouseCap, Claim(s, house) / PerPoint);

    public static int Generation(SimState s, string house) => s.Network.Successions.GetValueOrDefault(house)?.Count ?? 0;

    public static int Opinion(SimState s, string estate)
    {
        if (s.Network.Notes.Count == 0 && s.Network.Banks.Count == 0) return 0;
        if (estate != Communities.RolesOf(s).Merchant) return 0;
        return Math.Min(EstateCap, s.Owners.Sum(o => Points(s, o.Id)));
    }
}
