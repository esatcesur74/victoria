using Sim.Core;

namespace Sim.Politics;

// POL-46: the estates tell apart a journeyman becoming a master inside the same district from
// people moving into or out of the city. The ledger (economy's workforce transitions and the
// migration step) reports each as a read-only event; this layer only changes opinion and never
// touches population, so a new worker is counted once, by the economy. Game-balance numbers.
public sealed record WorkforceEvent(string Id, string Kind, string District, int Count);

public sealed class WorkforceReactions
{
    public const int Weeks = 26, Small = 5, Large = 20, Floor = -8, Ceiling = 8;
    public static readonly string[] Kinds = ["graduation", "arrival", "departure"];

    public bool Enabled { get; set; }
    public HashSet<string> Seen { get; set; } = [];
    public List<FiscalReaction> Active { get; set; } = [];

    public static IReadOnlyList<(string Estate, int Amount)> Effects(WorkforceEvent e)
    {
        if (e.Count < Small) return [];
        var step = e.Count >= Large ? 2 : 1;
        return e.Kind switch
        {
            // Masters from the district's own shops: the guilds see their order working.
            "graduation" => [("loncalar", 2 * step)],
            // Outsiders compete with guild members and cheapen labour for merchants.
            "arrival" => [("loncalar", -2 * step), ("tuccarlar", step)],
            // Emptying quarters worry the ulema and the guilds.
            "departure" => [("ulema", -2 * step), ("loncalar", -step)],
            _ => []
        };
    }

    public bool React(SimState s, WorkforceEvent e)
    {
        if (!Enabled || !s.Features.Politics || !Kinds.Contains(e.Kind) || !Seen.Add(e.Id)) return false;
        foreach (var (estate, amount) in Effects(e))
            Active.Add(new() { Estate = estate, Amount = amount, Until = s.Week + 1 + Weeks, Key = e.Id });
        return true;
    }

    public int Opinion(int week, string estate) =>
        Math.Clamp(Active.Where(r => r.Estate == estate && week < r.Until).Sum(r => r.Amount), Floor, Ceiling);

    public void Expire(int week) => Active.RemoveAll(r => week >= r.Until);
}
