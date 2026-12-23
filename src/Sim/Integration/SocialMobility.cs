using Sim.Core;

namespace Sim.Integration;

// INT-38: intergenerational mobility. Once a year a generation of each population cohort
// (one in twenty-five) comes of age and may leave its parents' station:
// - wealth (ECO-56/57/61 feed it through rents, banking and craft quality) lifts rich masters
//   into trade and rich merchants into banking; banking needs a private bank in the city
//   (ECO-57) or an existing money-changer class;
// - authority: in the Ottoman realm a rich money-changer can buy a tax farm (iltizam);
// - education: graduates of the endowment schools (POL-74) enter the learned class, taken
//   from the poorest stations first;
// - debt: a cohort whose wealth has fallen to the floor loses part of its young one step down.
// Apprenticeship (labourer → journeyman → master) stays with WorkforceTransitions and is not
// counted again here. People move with their wealth: the receiving cohort's per-head wealth is
// the weighted mean and the rounding remainder is kept in Residue, so the city's total
// population and wealth are unchanged. Each year runs once, also after a reload.
// Historical frame: guild masters entering long-distance trade, sarraf and shroff money-changers,
// iltizam tax farms, medrese graduates in the ilmiye; the rates and thresholds are game assumptions.
public sealed class SocialMobility
{
    public const int Generation = 25, StepWeek = 50, MerchantWealth = 40, BankerWealth = 60, FarmWealth = 70, FloorWealth = 8, LogSize = 40;

    public static readonly string[][] Stations =
    [
        ["ciftci", "irgat", "coban", "balikci", "hamal", "gemici"],
        ["kalfa_cirak", "esnaf_ustasi"],
        ["tuccar", "frenk_tuccar"],
        ["sarraf", "multezim"],
        ["ulema", "asker"],
    ];

    public static readonly string[] Titles = ["köylü ve emekçi", "zanaatkâr", "tüccar", "banker", "seçkin"];

    public sealed class Move
    {
        public int Year { get; set; }
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public int People { get; set; }
        public string Cause { get; set; } = "";
    }

    public HashSet<int> Done { get; set; } = [];
    public int Risen { get; set; }
    public int Fallen { get; set; }
    public int Schooled { get; set; }
    public int SeenGraduates { get; set; }
    public long Residue { get; set; }          // wealth units left over from rounding mixed cohorts
    public List<Move> Log { get; set; } = [];

    public static int Station(string profession)
    {
        for (var i = 0; i < Stations.Length; i++) if (Stations[i].Contains(profession)) return i;
        return -1;
    }

    public static long TotalWealth(SimState s) => s.Pops.Sum(p => (long)p.Size * p.Wealth) + s.Mobility.Residue;

    public void Step(SimState s)
    {
        if (s.GameOver || !s.Governor.Locked || s.Week % 52 != StepWeek || !Done.Add(s.Year)) return;
        var bank = s.Network.PrivateBanks.Values.Any(b => b.City == s.CityId) || s.Pops.Any(p => p.Profession == "sarraf" && p.Size > 0);
        var ottoman = s.Defs.City.Jurisdiction == "ottoman";
        int moved = 0;
        foreach (var p in s.Pops.OrderBy(p => p.Id, StringComparer.Ordinal).ToList())
        {
            var young = p.Size / Generation;
            if (young < 1) continue;
            var rise = (p.Profession, p.Wealth) switch
            {
                ("esnaf_ustasi", >= MerchantWealth) => ("tuccar", MerchantWealth, "servet"),
                ("tuccar" or "frenk_tuccar", >= BankerWealth) when bank => ("sarraf", BankerWealth, "servet"),
                ("sarraf", >= FarmWealth) when ottoman => ("multezim", FarmWealth, "yetki"),
                _ => default((string, int, string)?),
            };
            if (rise is var (to, floor, cause))
            {
                var n = (int)(young * Math.Min(.5, (p.Wealth - floor + 10) / 50.0));
                if (Shift(s, p, to, n, cause) is var k and > 0) { Risen += k; moved += k; }
                continue;
            }
            if (p.Wealth <= FloorWealth && Down(p.Profession) is { } down && Shift(s, p, down, Math.Max(1, young / 2), "borç") is var f and > 0)
            {
                Fallen += f;
                moved += f;
            }
        }
        var graduates = s.Schools.Graduates - SeenGraduates;
        SeenGraduates = s.Schools.Graduates;
        foreach (var p in s.Pops.Where(p => Station(p.Profession) is 0 or 1).OrderBy(p => p.Wealth).ThenBy(p => p.Id, StringComparer.Ordinal).ToList())
        {
            if (graduates <= 0) break;
            var n = Shift(s, p, "ulema", Math.Min(graduates, Math.Max(1, p.Size / Generation)), "eğitim");
            graduates -= n;
            Schooled += n;
            moved += n;
        }
        if (moved > 0) s.Notify($"Kuşak değişimi: {moved} kişi zümre değiştirdi.");
    }

    public static string? Down(string profession) => profession switch
    {
        "tuccar" or "frenk_tuccar" => "esnaf_ustasi",
        "esnaf_ustasi" or "kalfa_cirak" => "irgat",
        "sarraf" or "multezim" => "tuccar",
        _ => null,
    };

    private int Shift(SimState s, Pop p, string profession, int people, string cause)
    {
        people = Math.Min(people, p.Size - 1);
        if (people <= 0 || !s.Defs.Professions.ContainsKey(profession)) return 0;
        var target = s.Pops.FirstOrDefault(x => x.Profession == profession && x.Millet == p.Millet && x.District == p.District && x.WorkerRatio == p.WorkerRatio);
        if (target is null)
        {
            target = new() { Id = $"mobile_{profession}_{p.Millet}_{s.Pops.Count}", Profession = profession, Millet = p.Millet, District = p.District, Wealth = p.Wealth, WorkerRatio = p.WorkerRatio };
            s.Pops.Add(target);
        }
        var total = (long)target.Size * target.Wealth + (long)people * p.Wealth;
        p.Size -= people;
        target.Size += people;
        target.Wealth = (int)(total / target.Size);
        Residue += total - (long)target.Wealth * target.Size;
        Log.Add(new() { Year = s.Year, From = p.Profession, To = profession, People = people, Cause = cause });
        if (Log.Count > LogSize) Log.RemoveAt(0);
        return people;
    }
}
