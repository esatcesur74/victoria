using Sim.Core;

namespace Sim.Politics;

// POL-68: rumours and public opinion. A rumour starts in a neighbourhood (reaches the guilds and
// the poor) or at the port (reaches the merchants and the foreign community) and costs the
// governor a little standing with them while it lives. Port news travels further and lives
// longer. The governor may deny it publicly: a false rumour dies and the denial earns a little
// reputation; a true one (the governor really took bribes, a plot is really under way) makes the
// denial backfire. Left alone, a rumour is forgotten. The same rumour is charged once: while it
// is remembered it neither returns nor costs again.
// Historical frame: coffeehouse and market news, the town crier (münadi) and the kadı's
// proclamations; every rumour, reach, duration and number here is a game assumption.
public sealed class Rumours
{
    public sealed record Story(string Id, string Text, string Source);

    public const string Quarter = "mahalle", Port = "liman";
    public const int CheckWeeks = 13, QuarterWeeks = 13, PortWeeks = 26, MemoryWeeks = 104;
    public const double StartChance = .2;
    public const int Sting = 2, StartReputation = 1;
    public const long DenyCost = 150;
    public const int DenyReputation = 1, BackfireReputation = 3;
    public const double BackfireRisk = .05;

    public static readonly Story[] Stories =
    [
        new("rusvet", "Valinin gizlice rüşvet aldığı konuşuluyor.", Port),
        new("veba", "Limana vebalı bir gemi yanaştığı fısıldanıyor.", Port),
        new("komplo", "Ağaların valiye kuyu kazdığı söyleniyor.", Quarter),
        new("vergi", "Yakında yeni bir vergi salınacağı konuşuluyor.", Quarter),
        new("kitlik", "Ambarların boşaldığı, ekmeğin biteceği söyleniyor.", Quarter),
    ];

    // Told only in games begun with the construction start, where work and trade suffer from talk (Integration/Cases).
    public static readonly Story[] TownStories =
    [
        new("define", "Şantiyede altın dolu bir küp bulunduğu söyleniyor.", Quarter),
        new("azil", "Valinin bahara kalmadan geri çağrılacağı konuşuluyor.", Port),
        new("kuyu", "Tabakhanenin yanındaki kuyunun zehirli olduğu söyleniyor.", Quarter),
        new("tercuman", "Tercümanın üç elçilikten para aldığı fısıldanıyor.", Port),
    ];
    public const double ShakyName = 35, FoulGround = .6;

    private static Story[] Pool(SimState s) => s.Works.Enabled ? [.. Stories, .. TownStories] : Stories;

    // In a long game the stories that were told least come first.
    private const double Stale = .1;
    private static double Fresh(SimState s, Story[] pool, Story story)
    {
        if (!s.Works.Enabled) return 1;
        int Heard(string id) => s.Cases.Told.GetValueOrDefault("rumour:" + id);
        return Heard(story.Id) > pool.Min(x => Heard(x.Id)) ? Stale : 1;
    }

    public static Story Get(string id) => Stories.Concat(TownStories).First(x => x.Id == id);

    // Whether the rumour is true in the current state of the game.
    public static bool True(SimState s, string id) => id switch
    {
        "rusvet" => s.Bribes.Hidden > 0,
        "komplo" => s.Plots.Active != null,
        "vergi" => s.WarFinance.Pending(s) || s.War.Pending != null,
        "veba" => s.Dangers.Coming == "plague",
        "kitlik" => s.Works.Enabled && s.Dangers.Level("hunger") == 0,
        "azil" => s.Reputation < ShakyName,
        "kuyu" => s.Ground.State < FoulGround,
        "tercuman" => s.Intel.Pending(s),
        _ => false,
    };

    public static int Lifetime(string source) => source == Port ? PortWeeks : QuarterWeeks;

    public static string[] Reach(SimState s, string source)
    {
        var w = WarFinance.RolesOf(s);
        var list = source == Port
            ? new[] { Communities.RolesOf(s).Merchant, "frenk_konsolosluklari", "fabrikalar" }
            : new[] { w.Guild, w.Poor };
        return [.. list.Distinct().Where(s.Estates.ContainsKey)];
    }

    public sealed class Rumour
    {
        public string Id { get; set; } = "";
        public int Started { get; set; }
        public int Until { get; set; }
        public string[] Estates { get; set; } = [];
        public bool Misfired { get; set; }                         // denied once although it was true
    }

    public SimRandom Dice { get; set; } = new(19);
    public bool Seeded { get; set; }
    public List<Rumour> Live { get; set; } = [];
    public Dictionary<string, int> Remembered { get; set; } = [];   // rumour -> week it may return
    public int Charged { get; set; }

    public int Opinion(int week, string estate) => Live.Where(r => week < r.Until && r.Estates.Contains(estate)).Sum(_ => -Sting);

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0x5eed5UL); Seeded = true; }   // never draws from s.Random
        Live.RemoveAll(r => s.Week >= r.Until);
        if (!s.Docket.Free(s) || (s.Week + 1) % CheckWeeks != 0 || Dice.NextDouble() >= StartChance) return;
        // A true story is twice as likely to be told.
        var pool = Pool(s);
        var weights = pool.Select(x => (True(s, x.Id) ? 2.0 : 1.0) * Fresh(s, pool, x)).ToArray();
        var roll = Dice.NextDouble() * weights.Sum();
        var pick = 0;
        while (pick < pool.Length - 1 && roll >= weights[pick]) roll -= weights[pick++];
        Spread(s, pool[pick].Id);
    }

    // Starts a rumour unless it is still remembered. Returns whether it started.
    public bool Spread(SimState s, string id)
    {
        if (s.Week < Remembered.GetValueOrDefault(id)) return false;
        var story = Get(id);
        var reach = Reach(s, story.Source);
        Live.Add(new() { Id = id, Started = s.Week, Until = s.Week + Lifetime(story.Source), Estates = reach });
        Remembered[id] = s.Week + MemoryWeeks;
        s.Reputation = Math.Max(0, s.Reputation - StartReputation);
        Charged++;
        s.Notify($"Söylenti ({story.Source}): {story.Text} " + string.Join(", ", reach.Select(e => Bribery.Name(s, e))) + $" −{Sting}.");
        return true;
    }

    public string? Blocker(SimState s, string id)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Live.All(r => r.Id != id || s.Week >= r.Until)) return "Böyle bir söylenti dolaşmıyor.";
        if (Live.Any(r => r.Id == id && r.Misfired)) return "Yalanlama bir kez geri tepti; bu söylentiye artık kimse inanmaktan vazgeçmez.";
        if (s.Treasury < DenyCost) return $"Münadi ve kadı ilanı için {DenyCost} akçe gerekir.";
        return null;
    }

    public void Deny(SimState s, string id)
    {
        if (Blocker(s, id) is { } why) throw new InvalidOperationException(why);
        s.AddTreasury(-DenyCost);
        var story = Get(id);
        if (True(s, id))
        {
            foreach (var r in Live.Where(r => r.Id == id)) r.Misfired = true;
            s.Reputation = Math.Max(0, s.Reputation - BackfireReputation);
            s.InspectionRisk = Math.Min(1, s.InspectionRisk + BackfireRisk);
            s.Notify($"Yalanlama tepti: herkes doğru olduğunu biliyor. İtibar −{BackfireReputation}, teftiş riski +{BackfireRisk:P0}.");
            return;
        }
        Live.RemoveAll(r => r.Id == id);
        s.Reputation = Math.Min(100, s.Reputation + DenyReputation);
        s.Notify($"Söylenti yalanlandı: \"{story.Text}\" unutuldu. İtibar +{DenyReputation}.");
    }
}
