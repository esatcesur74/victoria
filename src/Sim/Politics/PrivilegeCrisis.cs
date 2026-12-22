using Sim.Core;

namespace Sim.Politics;

// POL-57: a three-party privilege crisis. While one partner holds Izmir's berth privilege,
// a rival council that wants the same quay protests, and the French consul joins it. Izmir
// chooses once: neutrality, retaliation against the challenger, or a paid compromise.
// One crisis per active privilege. The choices are compared in PrivilegeCrisisTests.
// Every number is a game-balance assumption.
public sealed record CrisisOption(string Id, string Title, long Cost, int Holder, int Challenger, int French,
    double HolderRoute, double ChallengerRoute);

public sealed class CrisisPrompt
{
    public string Holder { get; set; } = "";
    public string Challenger { get; set; } = "";
    public int Treaty { get; set; }
    public int Deadline { get; set; }
}

public sealed class PrivilegeCrisis
{
    public const int Window = 8, EffectWeeks = 52, ChallengeStanding = 55;
    public static readonly string[] Berths = ["dutch_berth", "venice_berth"];

    public static readonly CrisisOption[] Options =
    [
        new("neutral", "Tarafsız kal", 0, -2, -2, 0, 1, 1),
        new("retaliate", "Ayrıcalığı savun, itirazcıya misilleme yap", 0, 3, -8, -2, 1, .92),
        new("compromise", "Ücretli uzlaşma: iskele sırası paylaşılır", 300, -2, 2, 2, 1.02, 1.02),
    ];

    public bool Enabled { get; set; }
    public CrisisPrompt? Pending { get; set; }
    public HashSet<int> Seen { get; set; } = [];
    public List<string> Results { get; set; } = [];

    private static string Route(string partner) => partner;

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return;
        if (Pending is { } p)
        {
            if (s.Week + 1 >= p.Deadline) Apply(s, "neutral", lapsed: true);
            return;
        }
        foreach (var holder in new[] { "venice", "amsterdam" })
        {
            var t = s.Diplomacy.Active(holder, s.Week);
            if (t is null || !Berths.Contains(t.Kind)) continue;
            var id = s.Diplomacy.Treaties.IndexOf(t);
            if (Seen.Contains(id)) continue;
            var challenger = holder == "venice" ? "amsterdam" : "venice";
            if (Diplomacy.Standing(s, challenger) < ChallengeStanding || !Wants(s, challenger)) continue;
            Seen.Add(id);
            Pending = new() { Holder = holder, Challenger = challenger, Treaty = id, Deadline = s.Week + Window };
            s.Notify($"İskele krizi: {challenger} {holder} ayrıcalığına itiraz ediyor, Fransız konsolosu da katıldı. {Window} hafta içinde: " +
                     string.Join(" · ", Options.Select(o => o.Title + (o.Cost > 0 ? $" ({s.Governor.Price(o.Cost)} akçe)" : ""))));
            return;
        }
    }

    // Only a council that wants the quay protests (its own observable need).
    private static bool Wants(SimState s, string partner) => partner switch
    {
        "amsterdam" => s.Dutch.Estates != null && s.Dutch.Stance == "premium",
        "venice" => s.Venice.Estates != null && s.Venice.ShortWeeks == 0,
        _ => false,
    };

    public string? Blocker(SimState s, string choice)
    {
        if (!Enabled || s.GameOver || Pending is null) return "Bekleyen iskele krizi yok.";
        var o = Options.FirstOrDefault(x => x.Id == choice);
        if (o is null) return "Geçersiz seçim.";
        return s.Treasury < s.Governor.Price(o.Cost) ? "Hazine yetersiz." : null;
    }

    public void Choose(SimState s, string choice)
    {
        if (Blocker(s, choice) is string reason) throw new InvalidOperationException(reason);
        Apply(s, choice, lapsed: false);
    }

    private void Apply(SimState s, string choice, bool lapsed)
    {
        var p = Pending!;
        var o = Options.First(x => x.Id == choice);
        Pending = null;
        if (!lapsed) s.Treasury -= s.Governor.Price(o.Cost);
        s.Diplomacy.Adjust(p.Holder, o.Holder);
        s.Diplomacy.Adjust(p.Challenger, o.Challenger);
        s.Diplomacy.Adjust("marseille", o.French);
        Add(s, $"crisis:{p.Treaty}:holder", Route(p.Holder), o.HolderRoute);
        Add(s, $"crisis:{p.Treaty}:challenger", Route(p.Challenger), o.ChallengerRoute);
        Results.Add($"{p.Treaty}:{choice}{(lapsed ? ":lapsed" : "")}");
        s.Notify($"İskele krizi: {o.Title}{(lapsed ? " (yanıt verilmedi)" : "")}.");
    }

    private static void Add(SimState s, string id, string route, double multiplier)
    {
        if (multiplier == 1) return;
        s.Modifiers.Add(new() { Id = id, Target = $"route:{route}", Multiplier = multiplier, ExpiresWeek = s.Week + 1 + EffectWeeks });
    }
}
