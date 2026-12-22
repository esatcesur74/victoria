using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// INT-34: when the scenario names a lending house, the war-year loan (POL-67) becomes one
// public note (ECO-45) with the id war:<year>: the house pays the centre now, the centre repays
// with interest after 52 weeks. Under wartime authority the principal is rolled on the same
// note and unpaid interest waits as arrears without penalty; at peace nothing is rolled, and
// what stays unpaid is a default the merchants resent once per note, however often it is settled. The
// city's own weekly loan repayment is then not charged: one debt, one collector.
// The anger and its length are game assumptions.
public sealed class WarDebt
{
    public const int DefaultAnger = 3, AngerWeeks = 52;

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Until { get; set; }
    }

    public string Lender { get; set; } = "";
    public Dictionary<int, string> Notes { get; set; } = [];
    public HashSet<string> Defaulted { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];

    public static string Id(int year) => $"war:{year}";

    public int Opinion(int week, string estate) => Marks.Where(m => m.Estate == estate && week < m.Until).Sum(_ => -DefaultAnger);

    // Called for the "loan" answer. True when the note took the loan.
    public bool Finance(SimState s, int year)
    {
        if (Lender == "" || Notes.ContainsKey(year) || s.Owners.All(o => o.Id != Lender)) return false;
        var lender = s.Owners.Single(o => o.Id == Lender);
        if (TermCredit.Investable(s, lender) < WarFinance.Cost || s.Network.Notes.ContainsKey(Id(year))) return false;
        PublicNote.Issue(s, Id(year), Lender, WarFinance.Cost, authorized: true, opens: s.Year);
        Notes[year] = Id(year);
        s.Notify($"Harp borcu merkez senedine bağlandı ({Id(year)}): {lender.Name} {WarFinance.Cost} akçe verdi.");
        return true;
    }

    public void Step(SimState s)
    {
        if (s.GameOver) return;
        foreach (var id in Notes.Values.Order(StringComparer.Ordinal))
        {
            if (!s.Network.Notes.TryGetValue(id, out var n) || s.Week < n.Due || (n.Principal == 0 && n.Arrears == 0)) continue;
            var war = s.WarFinance.Authority;
            n.Settle(s, war ? n.Principal : 0, war);
            if (!war && n.Arrears > 0 && Defaulted.Add(id))
            {
                Marks.Add(new() { Estate = Communities.RolesOf(s).Merchant, Until = s.Week + AngerWeeks });
                s.Notify($"Merkez {id} senedini ödeyemedi: tüccarlar küstü (−{DefaultAnger}).");
            }
        }
    }
}
