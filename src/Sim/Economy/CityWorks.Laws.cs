using Sim.Core;

namespace Sim.Economy;

// What the city allows. A law takes sides: the estates that gain argue for it, the others against,
// and their power decides how fast it moves through the council. The governor can buy off an
// opponent, press a law through and carry the grudge, or see it fail. The classes ask for laws too:
// an angry one forms a movement, and answering it means changing the city, paying, or using force.
// All numbers are game-balance assumptions.
// Likes: points of opinion for the estates while the law stands, measured against the old custom.
public sealed record CityLaw(string Id, string Topic, string Title, string Text, (string Estate, int Points)[] Likes, bool Forever = false, double Weekly = 0);
public sealed record LawTopic(string Id, string Title, string Icon, CityLaw[] Laws);

public sealed class Motion
{
    public string Law { get; set; } = "";
    public double Progress { get; set; }
    public int Began { get; set; }
    // Estates that took money to stay quiet.
    public List<string> Quiet { get; set; } = [];
    // The class whose demand this is, or "".
    public string For { get; set; } = "";
}

public sealed class Movement
{
    public string Class { get; set; } = "";
    public string Law { get; set; } = "";
    public int Deadline { get; set; }
}

public sealed class LawGrudge
{
    public string Estate { get; set; } = "";
    public int Points { get; set; }
    public int Until { get; set; }
}

public sealed partial class CityWorks
{
    public static readonly LawTopic[] Topics =
    [
        new("guilds", "The workshops", "gears",
        [
            new("closed", "guilds", "Closed guilds", "Only a guild master may keep a shop, and he works as the guild says.", []),
            new("licensed", "guilds", "Licensed outsiders", "Whoever pays for a licence may work. Room for one more trade, and work can be put out to homes.", [("loncalar", -5), ("tuccarlar", 4)]),
            new("open", "guilds", "Open trades", "Anybody may open any shop of any size. Room for two more trades, and great workshops are allowed.", [("loncalar", -8), ("tuccarlar", 6), ("yeniceri", -2)], true),
        ]),
        new("land", "The land", "wheat",
        [
            new("commons", "land", "Village commons", "The land is the sovereign's, the village works it, and nobody sells it.", []),
            new("leases", "land", "Long leases", "A family that keeps its field for life looks after it. Fields and orchards give 6% more.", [("koyluler", 4), ("ulema", -4)]),
            new("estates", "land", "Land for sale", "Whoever has money may buy the fields. Great estates are allowed.", [("tuccarlar", 5), ("yeniceri", 3), ("koyluler", -8)], true),
        ]),
        new("wages", "Wages", "coin",
        [
            new("custom", "wages", "Wages by custom", "Masters and men settle it between themselves.", []),
            new("floor", "wages", "A lowest wage", "Nobody works for less than 24 akçe a week. Households live better, weak workshops earn less, and bread may cost 12% more where its price is fixed.", [("koyluler", 4), ("loncalar", -2), ("tuccarlar", -4)]),
            new("cap", "wages", "A highest wage", "Nobody may ask for more than 20 akçe a week. Workshops earn more, households live worse.", [("tuccarlar", 5), ("loncalar", 2), ("koyluler", -4)]),
        ]),
        new("relief", "The poor", "bread",
        [
            new("none", "relief", "Each house feeds its own", "Kin and neighbours help, or nobody does.", []),
            new("soup", "relief", "Soup of the vakıf", "The vakıf feeds the poor from its own chest and gains their thanks: 400 power for the ulema.", [("ulema", 4), ("koyluler", 2), ("yeniceri", -2)]),
            new("dole", "relief", "Bread of the city", "The city hands out bread every week. 35 akçe a week for every thousand people.", [("koyluler", 5), ("ulema", -4), ("tuccarlar", -2)]),
        ]),
        new("watch", "The streets", "tower",
        [
            new("neighbours", "watch", "Watch of the quarters", "Every quarter keeps its own night watch.", []),
            new("garrison", "watch", "Janissary patrols", "Anger grows a third more slowly. 45 akçe a week, and 400 power for the janissaries.", [("yeniceri", 5), ("loncalar", -4), ("koyluler", -2)], Weekly: 45),
            new("militia", "watch", "Citizens' guard", "Fewer ships are lost to corsairs and anger grows a little more slowly. 20 akçe a week.", [("loncalar", 4), ("tuccarlar", 2), ("yeniceri", -8)], Weekly: 20),
        ]),
        new("strangers", "Foreign merchants", "anchor",
        [
            new("quarter", "strangers", "A quarter of their own", "Foreigners trade under their consuls, as the old treaties say.", []),
            new("dues", "strangers", "Equal dues", "Foreigners pay what everybody pays. 60 akçe a week for the treasury. Every country thinks 8 worse of you when it is passed.", [("tuccarlar", 5), ("ulema", 2), ("frenk_konsolosluklari", -8)], Weekly: -60),
            new("privilege", "strangers", "An open harbour", "Foreigners trade as they like. Every trade line carries 8% more, and every country thinks 6 better of you when it is passed.", [("frenk_konsolosluklari", 7), ("tuccarlar", -5), ("loncalar", -3)]),
        ]),
    ];

    public static readonly CityLaw[] AllLaws = [.. Topics.SelectMany(t => t.Laws)];
    public static CityLaw LawOf(string id) => AllLaws.First(l => l.Id == id);
    private string LawTitle(string id) => LawOf(id).Title;

    public const double LowestWage = 24, HighestWage = 20, LeaseGain = .06, Restless = .4, Fading = .15;
    public const int LawRest = 52, LawPatience = 78, AnswerWeeks = 8, MovementRest = 104, PressPoints = -9, PressWeeks = 156, LawPower = 400;
    public const double PressFrom = 30, PressReputation = 4, FailReputation = 2, GuardReputation = 3, KeptReputation = 2;

    // Topic to law; absent means the old custom.
    public Dictionary<string, string> InForce { get; set; } = [];
    public Motion? Debate { get; set; }
    public Movement? Demand { get; set; }
    public List<LawGrudge> Grudges { get; set; } = [];
    public int NextLaw { get; set; }

    public CityLaw Current(string topic) => Topics.First(t => t.Id == topic) is var t && InForce.TryGetValue(topic, out var id) ? LawOf(id) : t.Laws[0];
    private bool Stands(string id) => InForce.ContainsValue(id);
    // Open trades allow what licences allowed.
    public bool Allows(string law) => Stands(law) || law == "licensed" && Stands("open");

    // ---- the estates and the council ----------------------------------------------------

    // Points the change means to a local estate: what the new law gives it less what the old one did.
    public int Stance(string estate, CityLaw law)
    {
        int Of(CityLaw l) => l.Likes.Where(x => PartsOf(estate).Contains(x.Estate)).Sum(x => x.Points);
        return Of(law) - Of(Current(law.Topic));
    }

    // The council is not a head count: great power is heard less than it weighs, and the villages send few voices.
    public const double VillageSeats = .5;
    private double Seats(SimState s, string estate) => Math.Sqrt(Math.Max(0, s.Estates[estate].Power)) * (Local("koyluler") == estate ? VillageSeats : 1);
    public double Share(SimState s, string estate) => s.Estates.Keys.Sum(e => Seats(s, e)) is var all and > 0 ? Seats(s, estate) / all : 0;

    // Weight of an estate in the council on this law, -1 to 1. A quiet one does not count.
    public double Voice(SimState s, string estate, CityLaw law) => Debate is { } d && d.Law == law.Id && d.Quiet.Contains(estate) ? 0 : Share(s, estate) * Math.Clamp(Stance(estate, law) / 5.0, -1, 1);

    public const double PlainPace = 3.2, VoicePace = 9, CrowdPace = 1.5;
    // How much of the way the law makes in a week, of 100.
    public double Pace(SimState s, CityLaw law, string backing = "") =>
        PlainPace * Integration.Statecraft.LawPace(s) + VoicePace * s.Estates.Keys.Sum(e => Voice(s, e, law)) + (backing != "" || Debate?.Law == law.Id && Debate.For != "" ? CrowdPace : 0);

    public string? LawBlocker(SimState s, string id)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (AllLaws.FirstOrDefault(l => l.Id == id) is not { } law) return "Unknown law.";
        if (Current(law.Topic) == law) return "This is the law now.";
        if (Current(law.Topic).Forever) return "What was given cannot be taken back.";
        if (Debate is not null) return "The council debates another law.";
        if (s.Week < NextLaw) return FormattableString.Invariant($"The council needs rest. It takes up a new law in {NextLaw - s.Week} weeks.");
        return null;
    }

    public void Propose(SimState s, string id, string backing = "")
    {
        if (LawBlocker(s, id) is { } reason) throw new InvalidOperationException(reason);
        Debate = new() { Law = id, Began = s.Week, For = backing };
        s.Notify(Say($"The council takes up a new law: {LawTitle(id)}."));
    }

    public long QuietCost(SimState s, string estate) => (long)Math.Round((400 + 6_000 * Share(s, estate)) / 50) * 50;
    public string? QuietBlocker(SimState s, string estate) => Debate is not { } d ? "No law is before the council."
        : !s.Estates.ContainsKey(estate) || Stance(estate, LawOf(d.Law)) >= 0 ? "They are not against it."
        : d.Quiet.Contains(estate) ? "They have taken the money and keep quiet."
        : s.Treasury < QuietCost(s, estate) ? FormattableString.Invariant($"The treasury needs {QuietCost(s, estate):N0} akçe.") : null;

    public string? PressBlocker(SimState s) => Debate is not { } d ? "No law is before the council."
        : d.Progress < PressFrom ? FormattableString.Invariant($"The council must have heard it first. It can be pressed through from {PressFrom:0}%.") : null;

    // law: propose:<id>, quiet:<estate>, press, withdraw; movement: grant, coins, guard.
    public void Rule(SimState s, string action)
    {
        if (!Enabled || s.GameOver) throw new InvalidOperationException("Construction is not open in this game.");
        var (verb, what) = action.Split(':') is { Length: 2 } parts ? (parts[0], parts[1]) : (action, "");
        switch (verb)
        {
            case "propose": Propose(s, what); break;
            case "quiet":
                if (QuietBlocker(s, what) is { } dear) throw new InvalidOperationException(dear);
                s.AddTreasury(-QuietCost(s, what));
                Debate!.Quiet.Add(what);
                break;
            case "press":
                if (PressBlocker(s) is { } early) throw new InvalidOperationException(early);
                var law = LawOf(Debate!.Law);
                foreach (var e in s.Estates.Keys.Where(e => Stance(e, law) < 0 && !Debate.Quiet.Contains(e))) Grudges.Add(new() { Estate = e, Points = PressPoints, Until = s.Week + PressWeeks });
                s.Reputation = Math.Max(0, s.Reputation - PressReputation);
                Pass(s);
                break;
            case "withdraw":
                if (Debate is null) throw new InvalidOperationException("No law is before the council.");
                Drop(s, "The law was withdrawn");
                break;
            case "grant" or "coins" or "guard": Answer(s, verb); break;
            default: throw new InvalidOperationException("Unknown choice.");
        }
    }

    private void Pass(SimState s)
    {
        var (motion, law) = (Debate!, LawOf(Debate!.Law));
        Debate = null;
        NextLaw = s.Week + LawRest;
        if (law == Topics.First(t => t.Id == law.Topic).Laws[0]) InForce.Remove(law.Topic); else InForce[law.Topic] = law.Id;
        if (law.Id == "dues") s.Abroad.Everyone(s, -8);
        if (law.Id == "privilege") s.Abroad.Everyone(s, 6);
        foreach (var (target, factor, on) in new[] { ("trade", 1.08, "privilege"), ("corsair_defense", 1.2, "militia") })
        {
            s.Modifiers.RemoveAll(m => m.Id == $"law_{on}");
            if (Stands(on)) s.Modifiers.Add(new() { Id = $"law_{on}", Target = target, Multiplier = factor, ExpiresWeek = int.MaxValue });
        }
        if (motion.For != "" && Classes.FirstOrDefault(c => c.Id == motion.For) is { } glad)
        {
            glad.Anger = Math.Max(glad.Scar, glad.Anger - .3);
            Politics.FiscalObligations.Recover(s, KeptReputation);
        }
        s.Notify(Say($"The council has passed a law: {law.Title}."));
    }

    private void Drop(SimState s, string what)
    {
        var motion = Debate!;
        Debate = null;
        NextLaw = s.Week + LawRest / 2;
        // They were promised it.
        if (motion.For != "" && Classes.FirstOrDefault(c => c.Id == motion.For) is { } cheated) cheated.Anger = Math.Min(1, cheated.Anger + .25);
        s.Notify(Say($"{what}: {LawTitle(motion.Law)}."));
    }

    // ---- movements -----------------------------------------------------------------------

    private static readonly Dictionary<string, string[]> Wishes = new()
    {
        ["country"] = ["dole", "leases", "floor", "soup"],
        ["hands"] = ["floor", "dole", "militia"],
        ["masters"] = ["closed", "cap", "militia", "dues"],
    };

    public Movement? PendingDemand(SimState s) => Enabled && !s.GameOver ? Demand : null;
    public long CoinsCost(SimState s, string id) => (long)Math.Round((600 + .9 * PeopleOf(s, id)) / 50) * 50;

    public string? DemandBlocker(SimState s, string answer) => Demand is not { } d ? "Nobody is waiting for this answer."
        : answer == "grant" ? LawBlocker(s, d.Law)
        : answer == "coins" && s.Treasury < CoinsCost(s, d.Class) ? FormattableString.Invariant($"The treasury needs {CoinsCost(s, d.Class):N0} akçe.") : null;

    private void Answer(SimState s, string answer)
    {
        if (DemandBlocker(s, answer) is { } reason) throw new InvalidOperationException(reason);
        var d = Demand!;
        var c = Classes.First(x => x.Id == d.Class);
        Demand = null;
        c.QuietUntil = s.Week + MovementRest;
        switch (answer)
        {
            case "grant": Propose(s, d.Law, d.Class); c.Anger = Math.Max(c.Scar, c.Anger - .1); break;
            case "coins": s.AddTreasury(-CoinsCost(s, d.Class)); c.Anger = Math.Max(c.Scar, c.Anger - .25); c.QuietUntil = s.Week + MovementRest / 2; break;
            case "guard":
                c.Scar = Math.Min(.35, c.Scar + .12);
                c.Anger = Math.Max(c.Scar, c.Anger - .35);
                s.Reputation = Math.Max(0, s.Reputation - GuardReputation);
                break;
        }
    }

    private void StepLaws(SimState s)
    {
        Grudges.RemoveAll(g => s.Week >= g.Until);
        if (Stands("dole")) Politics.FiscalObligations.Pay(s, "bread_dole", DoleCost(s));
        if (Stands("soup"))
        {
            var chest = s.Owners.First(o => o.Id == "vakif");
            Politics.RevenueBook.Credit(chest, -Math.Min(Math.Max(0, chest.Cash), DoleCost(s) * .5));
        }
        foreach (var law in InForce.Values.Select(LawOf).Where(l => l.Weekly != 0))
            if (law.Weekly > 0) Politics.FiscalObligations.Pay(s, $"law_{law.Id}", law.Weekly); else { s.AddTreasury(-law.Weekly); s.TaxableRevenueYear -= law.Weekly; }

        if (Debate is { } motion)
        {
            motion.Progress += Pace(s, LawOf(motion.Law));
            if (motion.Progress >= 100) Pass(s);
            else if (motion.Progress <= -10 || s.Week - motion.Began >= LawPatience)
            {
                s.Names.By("law", () => s.Reputation = Math.Max(0, s.Reputation - FailReputation));
                Drop(s, "The council has thrown out a law");
            }
        }

        if (Demand is { } waiting)
        {
            var c = Classes.First(x => x.Id == waiting.Class);
            if (c.Anger < Fading) { Demand = null; s.Notify(Say($"{ClassDefOf(c.Id).Title} have calmed down on their own.")); }
            else if (s.Week + 1 >= waiting.Deadline)
            {
                // Nobody answered: the tools are laid down.
                Demand = null;
                c.StrikeUntil = s.Week + 1 + StrikeWeeks;
                c.QuietUntil = s.Week + MovementRest / 2;
                s.Names.By("strike", () => s.Reputation = Math.Max(0, s.Reputation - GuardReputation));
                s.Notify(Say($"{ClassDefOf(c.Id).Title} got no answer and have stopped work for {StrikeWeeks} weeks."));
            }
        }
        else if (s.Docket.Free(s) && Classes.Where(c => c.Anger >= Restless && s.Week >= c.QuietUntil && Debate?.For != c.Id).MaxBy(c => c.Anger) is { } angry &&
            Wishes[angry.Id].FirstOrDefault(w => Current(LawOf(w).Topic) is var now && now.Id != w && !now.Forever) is { } wish)
        {
            Demand = new() { Class = angry.Id, Law = wish, Deadline = s.Week + 1 + AnswerWeeks };
            s.Notify(Say($"{ClassDefOf(angry.Id).Title} gather in the streets. They demand: {LawTitle(wish)}."));
        }
    }

    // ---- what the laws in force do -------------------------------------------------------

    public const double DolePerThousand = 35;
    public static double DoleCost(SimState s) => DolePerThousand * s.Population / 1_000;
    private double LawLiving(string id) => (Known.Contains("medicine") ? MedicineLiving : 0) + (id == "masters" ? 0 : Stands("dole") ? 7 : Stands("soup") ? 4 : 0);
    private double LawCalm => Stands("garrison") ? .67 : Stands("militia") ? .85 : 1;
    private int LawRoom => Stands("open") ? 2 : Stands("licensed") ? 1 : 0;
    // The fields and orchards are the trades that can become great estates.
    private double LawYield(string def) => Stands("leases") && WaysOf(def).Contains(Estates) ? 1 + LeaseGain : 1;
    private double LawPowerOf(string estate) => (Stands("soup") && Local("ulema") == estate ? LawPower : 0) + (Stands("garrison") && Local("yeniceri") == estate ? LawPower : 0);
    private double LawOpinion(string part) => InForce.Values.Sum(id => LawOf(id).Likes.Where(l => l.Estate == part).Sum(l => l.Points));
    private double GrudgeOpinion(int week, string estate) => Math.Max(-15, Grudges.Where(g => g.Estate == estate && week < g.Until).Sum(g => g.Points));
}
