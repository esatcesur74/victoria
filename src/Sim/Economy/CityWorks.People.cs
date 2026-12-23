using Sim.Core;

namespace Sim.Economy;

// How the people live and what they make of it. Each class compares its life with the life it is
// used to. A class that falls, goes hungry or finds no work grows angry; anger sours its estate,
// keeps new families away, and in the end becomes a movement with a demand (CityWorks.Laws.cs).
// All numbers are game-balance assumptions.
public sealed class CityClass
{
    public string Id { get; set; } = "";
    public double Living { get; set; }
    // The life the class is used to; it follows the real one slowly.
    public double Used { get; set; }
    public double Anger { get; set; }
    public double Idle { get; set; }
    // A year ago, for the arrow on the page.
    public double LastLiving { get; set; }
    // Until this week the class strikes.
    public int StrikeUntil { get; set; }
    public int QuietUntil { get; set; }
    // What the guard left behind: anger never falls below it again.
    public double Scar { get; set; }
}

public sealed partial class CityWorks
{
    public sealed record ClassDef(string Id, string Title, string Estate, string[] Jobs);
    public static readonly ClassDef[] ClassDefs =
    [
        new("country", "Farmers and fishermen", "koyluler", ["ciftci", "irgat", "coban", "balikci"]),
        new("hands", "Journeymen and porters", "loncalar", ["kalfa_cirak", "hamal", "gemici"]),
        new("masters", "Masters of the workshops", "loncalar", ["esnaf_ustasi"]),
    ];

    public const double UsedPace = 1.0 / 130, Hungry = 45, Envy = 10, Content = 60, AngerOpinion = 14, StrikeWork = .55;
    public const int StrikeWeeks = 6;
    public List<CityClass> Classes { get; set; } = [];

    public static ClassDef ClassDefOf(string id) => ClassDefs.First(c => c.Id == id);
    // A shop pays what it can. It raises the wage while hands are missing, while the pay is below the
    // custom of the city, or while its own gain is so large that the workers ask for their part.
    // Before this rule every shop promised more each week and paid nobody.
    public const double CustomWage = 24, PoorestWage = 8, RichestWage = 400, MasterShare = .3, MasterPart = 2, FullHands = .97, BoomShare = .5;
    public double WageOf(Building b)
    {
        var bill = b.Employment.Values.Sum() * b.Wage;
        var boom = b.Profit > bill * BoomShare;
        var rise = b.Profit > 0 && b.UnpaidWages < 1 && (boom || b.Wage < CustomWage || b.Occupancy < FullHands * Shift(b.Id));
        var fall = b.Profit <= 0 && b.Cash < WorkingCapital || b.UnpaidWages >= 1 || b.Wage > CustomWage && b.Occupancy >= FullHands && b.Profit < bill * BoomShare / 2;
        var wage = Math.Clamp(b.Wage * (rise ? 1.02 : fall ? .98 : 1), PoorestWage, RichestWage);
        return Stands("floor") ? Math.Max(wage, LowestWage) : Stands("cap") ? Math.Min(wage, HighestWage) : wage;
    }

    // Great fortunes do not stay in the city: they buy land, titles and houses elsewhere.
    public const double Fortune = 60_000, FortuneLeaves = .015;
    private static void SpendFortunes(SimState s)
    {
        foreach (var owner in s.Owners.Where(o => o.Type != "state" && o.Cash > Fortune)) Politics.RevenueBook.Credit(owner, -(owner.Cash - Fortune) * FortuneLeaves);
    }

    private static IEnumerable<Pop> PopsOf(SimState s, string id) => s.Pops.Where(p => p.Size > 0 && ClassDefOf(id).Jobs.Contains(p.Profession));
    public static int PeopleOf(SimState s, string id) => PopsOf(s, id).Sum(p => p.Size);

    // 0 to 100: bread first, then the small comforts, then what a household owns, then what the law gives.
    public double LivingNow(SimState s, string id)
    {
        var people = PeopleOf(s, id);
        if (people == 0) return 50;
        var life = PopsOf(s, id).Sum(p => p.Size * (50 * p.BasicFulfillment + 25 * p.DailyFulfillment + 25 * Math.Min(1, p.Wealth / 50.0))) / people;
        return Math.Clamp(life + LawLiving(id) + GreatLiving(id) + s.Coffers.Living, 0, 100);
    }

    public static string LivingWord(double living) => living switch { < 30 => "Hungry", < 45 => "Poor", < 60 => "Getting by", < 75 => "Secure", _ => "Comfortable" };
    public static string AngerWord(double anger) => anger switch { < .1 => "Calm", < .25 => "Grumbling", < Restless => "Angry", _ => "On the edge" };

    // The classes that work in a trade, and how much of its work is theirs.
    private IEnumerable<CityClass> ClassesOf(SimState s, string def) => Classes.Where(c => s.Defs.Buildings[def].Workforce.Keys.Any(ClassDefOf(c.Id).Jobs.Contains));
    // A change in a small trade angers few: the share of the class that works there, doubled because kin feel it too.
    private static double AngerShare(SimState s, string def, string id)
    {
        var jobs = ClassDefOf(id).Jobs;
        double Count(IEnumerable<Building> list) => list.Sum(b => s.Defs.Buildings[b.DefId].Workforce.Where(w => jobs.Contains(w.Key)).Sum(w => (double)w.Value * b.Level));
        var all = Count(s.Buildings.Where(b => b.ConstructionWeeks == 0));
        return all <= 0 ? 0 : Math.Clamp(.3 + 2 * Count(s.Buildings.Where(b => b.DefId == def && b.ConstructionWeeks == 0)) / all, 0, 1);
    }

    // Share of a building's work that is done while one of its classes strikes.
    public double Attendance(SimState s, string def)
    {
        if (!Enabled || Classes.All(c => c.StrikeUntil <= s.Week)) return 1;
        return ClassesOf(s, def).Any(c => c.StrikeUntil > s.Week) ? StrikeWork : 1;
    }

    // The share of the city's people who are angry.
    public double Unrest(SimState s) => s.Population == 0 ? 0 : Classes.Sum(c => c.Anger * PeopleOf(s, c.Id)) / s.Population;

    private void StepPeople(SimState s)
    {
        SpendFortunes(s);
        var jobs = Jobs(s);
        var best = Classes.Select(c => c.Living).DefaultIfEmpty(0).Max();
        foreach (var d in ClassDefs)
        {
            var now = LivingNow(s, d.Id);
            var c = Classes.FirstOrDefault(x => x.Id == d.Id);
            if (c is null) Classes.Add(c = new() { Id = d.Id, Used = now, LastLiving = now });
            c.Living = now;
            double workers = PopsOf(s, d.Id).Sum(p => p.Workers), wanted = jobs.Where(j => d.Jobs.Contains(j.Key)).Sum(j => j.Value);
            c.Idle = workers <= 0 ? 0 : Math.Clamp(1 - wanted / workers, 0, 1);
            var push = Math.Max(0, c.Used - now - 2) * .0018 + Math.Max(0, Hungry - now) * .0004 + Math.Max(0, c.Idle - .05) * .012 + Math.Max(0, best - now - Envy) * .0008;
            var ease = .004 + Math.Max(0, now - Content) * .0004;
            c.Anger = Math.Clamp(c.Anger + push * LawCalm * GreatCalm - ease, c.Scar, 1);
            c.Used += (now - c.Used) * UsedPace;
            if ((s.Week + 1 - Began) % 52 == 0) c.LastLiving = now;
        }
    }

    private double AngerOpinionOf(string estate)
    {
        var mine = Classes.Where(c => ClassDefOf(c.Id).Estate == estate).ToArray();
        return mine.Length == 0 ? 0 : -AngerOpinion * mine.Max(c => c.Anger);
    }
}
