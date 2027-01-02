using System.Text.Json.Serialization;
using Sim.Core;

namespace Sim.Economy;

// ECO-26: the city treasury's yearly book. Every weekly system, sub-step and player command
// that moves the treasury is measured once by cash before/after, so the flows of a year always
// add up to closing − opening. A nested measurement is taken out of its parent, never counted
// twice. Anything moved outside a measurement shows up as "unattributed".
public sealed class CashBook
{
    public const int Keep = 120;

    public sealed class Year
    {
        public int Number { get; set; }
        public double Opening { get; set; }
        public double Closing { get; set; }
        public Dictionary<string, double> Flows { get; set; } = [];
        public double Unattributed => Closing - Opening - Flows.Values.Sum();
    }

    public List<Year> Years { get; set; } = [];
    // ECO-34 markers: highest cash and its week, first week public wages went unpaid.
    public double PeakCash { get; set; } = double.MinValue;
    public int PeakWeek { get; set; } = -1;
    public int PeakYear { get; set; } = -1;
    public int FirstArrearsWeek { get; set; } = -1;
    [JsonIgnore] private readonly Stack<double> inner = new();
    [JsonIgnore] private double rootBefore;

    public static double Cash(SimState s) => s.Treasury + s.TreasuryRemainder;

    public Year Current(SimState s) => Current(s, Cash(s));

    private Year Current(SimState s, double open)
    {
        if (Years.Count == 0 || Years[^1].Number != s.Year)
        {
            Years.Add(new() { Number = s.Year, Opening = open, Closing = open });
            if (Years.Count > Keep) Years.RemoveAt(0);
        }
        return Years[^1];
    }

    public void Measure(SimState s, string category, Action act)
    {
        // INT-01: a step that moves no cash (e.g. a refused command) leaves the book untouched;
        // a new year still opens at the cash held before the step.
        var before = Cash(s);
        if (inner.Count == 0) rootBefore = before;
        inner.Push(0);
        try { if (category.StartsWith("command", StringComparison.Ordinal)) act(); else s.Names.By(category, act); }
        finally
        {
            var child = inner.Pop();
            var delta = Cash(s) - before;
            if (delta != 0 || child != 0)
            {
                var year = Current(s, rootBefore);
                if (delta - child != 0) year.Flows[category] = year.Flows.GetValueOrDefault(category) + delta - child;
                year.Closing = Cash(s);
            }
            if (inner.Count > 0) inner.Push(inner.Pop() + delta);
        }
    }

    // Called once at the end of each week, after every measured step.
    public void Seal(SimState s)
    {
        var cash = Current(s).Closing = Cash(s);
        if (cash > PeakCash) { PeakCash = cash; PeakWeek = s.Week; PeakYear = s.Year; }
        if (FirstArrearsWeek < 0 && s.PublicPayrollArrears > 0) FirstArrearsWeek = s.Week;
    }

    // First year after the peak whose closing is below its opening.
    public int FirstFallingYear => Years.FirstOrDefault(y => y.Number >= PeakYear && y.Closing < y.Opening)?.Number ?? -1;

    // The centre's yearly take and what the city kept (alternative use of the surplus).
    public static readonly string[] Central = ["remittance", "obligations", "obligations:year", "interest"];
    public double CentralTake(Year y) => -Central.Sum(c => Math.Min(0, y.Flows.GetValueOrDefault(c)));

    public IEnumerable<(string Category, double Amount)> LargestCosts(Year y, int n = 3) =>
        y.Flows.Where(f => f.Value < 0).OrderBy(f => f.Value).Take(n).Select(f => (f.Key, f.Value));
}
