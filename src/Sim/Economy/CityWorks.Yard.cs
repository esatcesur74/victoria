using Sim.Core;

namespace Sim.Economy;

// The builders' yard. A work costs money, but it is made of timber, stone and iron, and a crew
// without them stands idle. Timber and stone can be won at home where the land has them. Iron never
// can, so every city that builds needs somebody abroad. All numbers are game-balance assumptions.
public sealed partial class CityWorks
{
    public static readonly string[] YardGoods = ["timber", "stone", "iron"];
    private static readonly Dictionary<string, double> OpeningYard = new() { ["timber"] = 230, ["stone"] = 110, ["iron"] = 26 };
    // The yard orders what the works in hand still need, this part of it a week, plus a small reserve.
    public const double YardPace = .25, YardReserve = 10;
    // Carters from the villages bring this much timber and stone a week even when nobody sells any, so a work never stands for ever.
    public const double Carters = 1.5;

    // Timber, stone and iron for one work, by kind.
    private static readonly Dictionary<string, (double Timber, double Stone, double Iron)> GroupBills = new()
    {
        ["table"] = (60, 45, 12), ["land"] = (50, 20, 5), ["materials"] = (60, 45, 16), ["workshops"] = (80, 55, 28), ["town"] = (110, 110, 40),
    };
    private static readonly Dictionary<string, (double Timber, double Stone, double Iron)> OwnBills = new()
    {
        ["water_mill"] = (80, 70, 10), ["bakery"] = (30, 70, 4), ["fishing_boat"] = (100, 0, 6), ["olive_grove_press"] = (50, 60, 6), ["saltworks"] = (60, 15, 3),
        ["lumberyard"] = (15, 0, 4), ["quarry"] = (20, 0, 6), ["charcoal_burner"] = (15, 30, 0), ["shipyard"] = (300, 90, 80),
    };

    public Dictionary<string, double> Yard { get; set; } = [];
    // Share of the week's work the crews had the material for.
    public double MaterialShare { get; set; } = 1;

    // Every work is a little larger than the last: a grown city does not build in the size of a village.
    public const double BillRise = .02, BiggestBill = 2.5;
    public double NextScale => Math.Min(BiggestBill, 1 + BillRise * Projects.Count);
    public Dictionary<string, double> BillFor(string def) => BillOf(def).ToDictionary(x => x.Key, x => Math.Round(x.Value * NextScale));
    // All the weeks of crew work in a project, from the first stone to the last.
    public static double WholeOf(CityProject p) => Plans[p.DefId].Weeks * p.Scale;

    public static Dictionary<string, double> BillOf(string def)
    {
        var (timber, stone, iron) = OwnBills.TryGetValue(def, out var own) ? own : GroupBills[Groups.First(g => g.Works.Contains(def)).Id];
        return new Dictionary<string, double> { ["timber"] = timber, ["stone"] = stone, ["iron"] = iron }.Where(x => x.Value > 0).ToDictionary();
    }

    public double YardOf(string good) => Yard.GetValueOrDefault(good);
    // What all works in hand still need of a good.
    public double YardNeed(string good) => Active.Sum(p => BillOf(p.DefId).GetValueOrDefault(good) * p.Left / Plans[p.DefId].Weeks) + GreatNeed(good) + OutsideNeed.GetValueOrDefault(good);
    // What a new quarter outside the walls still takes from the yard.
    public Dictionary<string, double> OutsideNeed { get; set; } = [];
    // What the yard deals in now: a great work wants one costly thing on top of the three.
    public string[] YardList => OpenSite is { Left: > 0 } x ? [.. YardGoods, x.Rare] : YardGoods;
    // A crew without material goes on with the next order that has it.
    public string Awaits(CityProject p) => p.Done || !p.Begun && !Working.Contains(p) ? "" : Lack(p);
    // The first material that stops this work now, or "" when the yard has enough for it.
    public string Lack(CityProject p) => BillOf(p.DefId).Where(x => YardOf(x.Key) < x.Value / Plans[p.DefId].Weeks * .5).OrderBy(x => YardOf(x.Key)).Select(x => x.Key).FirstOrDefault() ?? "";

    private static bool Carted(string good) => good is "timber" or "stone";
    private double YardOrder(string good) => Math.Max(0, YardNeed(good) + (YardGoods.Contains(good) ? YardReserve : 0) - YardOf(good)) is var gap && gap <= 0 ? 0 : Math.Max(Math.Min(gap, 4), gap * YardPace);

    // The price of the work already covers what the yard buys.
    private void PostYard(SimState s)
    {
        foreach (var good in YardList) if (!s.Policies.BannedGoods.Contains(good)) s.Market[good].Buy += YardOrder(good);
    }

    private void FillYard(SimState s)
    {
        foreach (var good in YardList)
            Yard[good] = YardOf(good) + (s.Week < SuppliedUntil && Carted(good) ? YardOrder(good) : s.Policies.BannedGoods.Contains(good) ? 0 : Math.Max(!Carted(good) ? 0 : Math.Min(Carters, YardOrder(good)), YardOrder(good) * s.Market[good].Fulfillment));
    }

    // Takes the material for a piece of work and returns the share of it that could be done.
    private double Draw(CityProject p, double step) => DrawFrom(BillOf(p.DefId), step / Plans[p.DefId].Weeks);

    private double DrawFrom(Dictionary<string, double> bill, double part)
    {
        var need = bill.ToDictionary(x => x.Key, x => x.Value * part);
        var share = need.Select(n => Math.Min(1, YardOf(n.Key) / n.Value)).DefaultIfEmpty(1).Min();
        foreach (var (good, quantity) in need) Yard[good] = Math.Max(0, YardOf(good) - quantity * share);
        return share;
    }
}
