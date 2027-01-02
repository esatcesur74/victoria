using Sim.Core;

namespace Sim.Politics;

// POL-78: political exiles ask for refuge. Accepting adds the group to the city's people (once,
// into one cohort, recorded), brings its skill (artisans, merchants or scholars, each pleasing
// its estate) and angers the power it fled. Handing it back pleases that power and costs some
// reputation; turning it away changes nothing. The power may later demand the exiles back:
// handing them over removes exactly the people who were added, never more and never twice.
// Each group arrives at most once in a game.
// Historical frame: the Morisco expulsion from Spain (1609–14), Iberian converso merchants, the
// Huguenot exodus after 1685, banished Venetian nobles (banditi). Where they go, how many and
// every effect here are game assumptions.
public sealed class Asylum
{
    public const int CheckWeeks = 26, AnswerWeeks = 8, DemandAfter = 26, SkillWeeks = 104;
    public const double ArriveChance = .15, DemandChance = .3;
    public const int Standing = 5, SkillOpinion = 2, ReturnReputation = 1, HandOverReputation = 2;

    public sealed record Group(string Id, string Name, string Origin, string Partner, string Kind, int People, int From, int To, string Realm);

    public static readonly Group[] Groups =
    [
        new("morisko", "İspanya'dan sürülen Moriskolar", "İspanya", "", "usta", 60, 1609, 1614, "castilian"),
        new("converso", "Portekizli yeni Hristiyan tüccarlar", "Portekiz", "", "tuccar", 25, 1600, 1640, "portuguese"),
        new("bandito", "Venedik'ten sürgün soylular", "Venedik", "venice", "tuccar", 15, 1600, 1700, "venetian"),
        new("huguenot", "Fransa'dan kaçan Huguenotlar", "Fransa", "marseille", "usta", 40, 1685, 1700, "french"),
    ];

    public sealed class Refuge
    {
        public string Group { get; set; } = "";
        public string Pop { get; set; } = "";
        public int Added { get; set; }
        public int Since { get; set; }
        public bool Demanded { get; set; }
        public int DemandBy { get; set; }
        public bool Returned { get; set; }
        public bool Kept { get; set; }
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Until { get; set; }
    }

    public SimRandom Dice { get; set; } = new(41);
    public bool Seeded { get; set; }
    public HashSet<string> Arrived { get; set; } = [];
    public string Pending { get; set; } = "";
    public int AnswerBy { get; set; }
    public List<Refuge> Refuges { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public int Skilled { get; set; }

    public static Group Get(string id) => Groups.First(g => g.Id == id);
    public bool Asking(SimState s) => Pending != "" && s.Week < AnswerBy;
    public Refuge? Demand(SimState s) => Refuges.FirstOrDefault(r => r.Demanded && !r.Returned && s.Week < r.DemandBy);
    public int Opinion(int week, string estate) => Marks.Where(m => m.Estate == estate && week < m.Until).Sum(_ => SkillOpinion);

    private static string? EstateOf(SimState s, string kind) => kind switch
    {
        "usta" => WarFinance.RolesOf(s).Guild,
        "tuccar" => Communities.RolesOf(s).Merchant,
        _ => CityProfiles.Clergy(s),
    } is { } e && s.Estates.ContainsKey(e) ? e : null;

    private static Pop? Cohort(SimState s, string kind) =>
        s.Pops.Where(p => p.Profession == (kind == "usta" ? "esnaf_ustasi" : "kalfa_cirak")).OrderByDescending(p => p.Size).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault()
        ?? s.Pops.OrderByDescending(p => p.Size).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xa5713UL); Seeded = true; }   // never draws from s.Random
        if (Pending != "" && s.Week + 1 >= AnswerBy) Answer(s, "refuse");
        foreach (var r in Refuges.Where(r => r.Demanded && !r.Returned && s.Week + 1 >= r.DemandBy && r.DemandBy > 0).ToList())
            Answer(s, "keep");
        foreach (var r in Refuges.Where(r => !r.Demanded && !r.Returned && !r.Kept && Get(r.Group).Partner != "" && s.Week - r.Since == DemandAfter))
        {
            if (Dice.NextDouble() >= DemandChance) continue;
            r.Demanded = true;
            r.DemandBy = s.Week + AnswerWeeks;
            s.Notify($"{Get(r.Group).Origin} sığınanların iadesini istiyor.");
        }
        if (Pending != "" || !s.Docket.Free(s) || (s.Week + 1) % CheckWeeks != 0) return;
        var open = Groups.Where(g => s.Year >= g.From && s.Year <= g.To && !Arrived.Contains(g.Id) && g.Realm != s.Defs.City.Jurisdiction).ToList();   // nobody flees to the realm that drove them out
        if (open.Count == 0 || Dice.NextDouble() >= ArriveChance) return;
        var group = open[(int)(Dice.NextDouble() * open.Count)];
        Arrived.Add(group.Id);
        Pending = group.Id;
        AnswerBy = s.Week + AnswerWeeks;
        s.Notify($"{group.Name} ({group.People} kişi) şehre sığınmak istiyor.");
    }

    public string? Blocker(SimState s, string answer)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (answer is "handover" or "keep") return Demand(s) == null ? "Bekleyen iade talebi yok." : null;
        if (!Asking(s)) return "Sığınma isteyen yok.";
        return answer is "accept" or "extradite" or "refuse" ? null : "Geçersiz seçim.";
    }

    public void Answer(SimState s, string answer)
    {
        var quiet = answer is "refuse" or "keep";
        if (!quiet && Blocker(s, answer) is { } why) throw new InvalidOperationException(why);
        if (answer is "handover" or "keep")
        {
            var r = Refuges.First(x => x.Demanded && !x.Returned);
            var gg = Get(r.Group);
            if (answer == "keep")
            {
                r.DemandBy = 0;
                r.Demanded = false;
                r.Kept = true;                       // the demand is not repeated
                if (gg.Partner != "") s.Diplomacy.Adjust(gg.Partner, -Standing);
                s.Notify($"Sığınanlar teslim edilmedi: {gg.Origin} duruşu −{Standing}.");
                return;
            }
            var pop = s.Pops.FirstOrDefault(p => p.Id == r.Pop);
            var removed = pop == null ? 0 : Math.Min(pop.Size, r.Added);
            if (pop != null) pop.Size -= removed;
            r.Added -= removed;
            r.Returned = true;
            if (gg.Kind == "usta") Skilled = Math.Max(0, Skilled - removed);
            if (gg.Partner != "") s.Diplomacy.Adjust(gg.Partner, Standing);
            s.Reputation = Math.Max(0, s.Reputation - HandOverReputation);
            s.Notify($"{removed} sığınan {gg.Origin}'ya teslim edildi.");
            return;
        }
        var g = Get(Pending);
        Pending = "";
        switch (answer)
        {
            case "accept":
                var cohort = Cohort(s, g.Kind);
                if (cohort != null) cohort.Size += g.People;
                Refuges.Add(new() { Group = g.Id, Pop = cohort?.Id ?? "", Added = cohort == null ? 0 : g.People, Since = s.Week });
                if (g.Kind == "usta") Skilled += g.People;
                if (EstateOf(s, g.Kind) is { } e) Marks.Add(new() { Estate = e, Until = s.Week + SkillWeeks });
                if (g.Partner != "") s.Diplomacy.Adjust(g.Partner, -Standing);
                s.Notify($"{g.Name} kabul edildi: {g.People} kişi şehre yerleşti.");
                break;
            case "extradite":
                if (g.Partner != "") s.Diplomacy.Adjust(g.Partner, Standing);
                s.Reputation = Math.Max(0, s.Reputation - ReturnReputation);
                s.Notify($"{g.Name} {g.Origin}'ya iade edildi.");
                break;
            default:
                s.Notify($"{g.Name} geri çevrildi.");
                break;
        }
    }
}
