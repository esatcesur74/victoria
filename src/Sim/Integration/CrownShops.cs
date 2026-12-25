using Sim.Core;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Integration;

public sealed class CrownShop
{
    // What this trade brought the treasury in the last year; old weeks fade.
    public double Year { get; set; }
    // "" not decided, "own" kept, "lease" let to the masters, "fair" sold cheaply to the town.
    public string Rule { get; set; } = "";
    public int Since { get; set; }
    public int AskedWeek { get; set; }
}

// A city that owns every loom in the town earns like a king and is hated like one. As soon as one trade brings a fortune,
// the people who used to live from it are at the door. Leasing the trade is for good. Keeping it means that every year a
// little more goes out through the back door, until the inspectors come. Selling cheaply pleases everybody but the treasury.
// Without this rule one city with sixteen busy looms took in 870,000 akçe a year and had nothing left to decide.
// All numbers are game assumptions.
public sealed class CrownShops
{
    public const double Much = 60_000, LeasePart = .35, FairPart = .55, Advance = .5, FirstLeak = .05, YearlyLeak = .07, MostLeak = .6, InspectShare = .08;
    // The tithe of a rich harvest belongs to the same question. A common harvest is never touched.
    public const string Tithe = "tithe";
    public const double CommonTithe = 300_000, CommonPerHead = 45, RichTithe = 1.4;
    // A larger city lives on a larger harvest.
    public static double Common(SimState s) => Math.Max(CommonTithe, Math.Round(s.Population * CommonPerHead / 10_000.0) * 10_000);
    public const int AnswerWeeks = 8, Rest = 52, AgainWeeks = 8 * 52, InspectAfter = 104, FairReputation = 3;

    public Dictionary<string, CrownShop> Trades { get; set; } = [];
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; }

    private static bool Fields(SimState s, string def) => def != Tithe && !s.Defs.Buildings[def].Workforce.ContainsKey("esnaf_ustasi");
    // Those who would live from the trade themselves, and those who buy from it.
    private static string Makers(SimState s, string def) => def == Tithe ? "tuccarlar" : Fields(s, def) ? "koyluler" : "loncalar";
    private static string Buyers(SimState s, string def) => Fields(s, def) ? "loncalar" : "koyluler";

    public static string Name(string def) => def == Tithe ? "the tithe" : CityWorks.Name(def);
    // What there is to divide: everything a shop earns, but only the riches of a harvest.
    private static double Shared(SimState s, string def, CrownShop x) => def == Tithe ? Math.Max(0, x.Year - Common(s)) : x.Year;

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    public static double Leak(SimState s, CrownShop x) => x.Rule == "own" ? Math.Min(MostLeak, FirstLeak + YearlyLeak * Math.Max(0, s.Week - x.Since) / 52.0) : 0;
    public static double Part(SimState s, CrownShop x) => x.Rule switch { "lease" => LeasePart, "fair" => FairPart, "own" => 1 - Leak(s, x), _ => 1 };

    // The part of a week's profit that reaches the treasury. The year counts what the shops earned, not what arrived.
    public long Take(SimState s, string def, long profit)
    {
        if (!Trades.TryGetValue(def, out var x)) Trades[def] = x = new();
        x.Year += profit;
        return (long)(profit * Part(s, x));
    }

    public double TakeTithe(SimState s, double amount)
    {
        if (!s.Works.Enabled || amount <= 0) return amount;
        if (!Trades.TryGetValue(Tithe, out var x)) Trades[Tithe] = x = new();
        var common = Math.Min(amount, Math.Max(0, Common(s) - x.Year));
        x.Year += amount;
        return common + (amount - common) * Part(s, x);
    }

    public int Opinion(SimState s, string estate) => Trades.Where(t => t.Value.Rule != "").Sum(t =>
        estate == s.Works.Local(Makers(s, t.Key)) ? t.Value.Rule switch { "lease" => 4, "fair" => -2, _ => -3 }
        : estate == s.Works.Local(Buyers(s, t.Key)) ? t.Value.Rule switch { "lease" => -1, "fair" => 3, _ => -1 } : 0);

    public static (string, int)[] Heard(SimState s, string def, string choice) => def != Tithe && !s.Defs.Buildings.ContainsKey(def) ? [] : choice switch
    {
        "lease" => [(Makers(s, def), 6), (Buyers(s, def), -2)],
        "fair" => [(Buyers(s, def), 5), (Makers(s, def), -3)],
        "own" => [(Makers(s, def), -5), ("yeniceri", 1)],
        "inspect" => [(Makers(s, def), -4), ("ulema", 2)],
        _ => [],
    };

    private static string Folk(SimState s, string def) => def == Tithe ? "merchants" : Fields(s, def) ? "peasants" : "guilds";
    public string Question(SimState s) => Trades[Asking].Rule == "own" ? $"The back door again: {Name(Asking)}" : Asking == Tithe ? "Whose is the tithe?" : $"The city's own trade: {Name(Asking)}";
    public string Text(SimState s)
    {
        var x = Trades[Asking];
        var sum = FormattableString.Invariant($"{x.Year:N0}");
        if (x.Rule == "own")
            return FormattableString.Invariant($"The books say that this trade earned {sum} akçe in a year. The treasury saw {Part(s, x) * 100:0} of every hundred. The {Folk(s, Asking)} would still like to have it, and they ask more politely than the last time.");
        if (Asking == Tithe)
            return FormattableString.Invariant($"The fields brought {sum} akçe of tithe in a year, and the collectors have bought new shoes. The merchants offer to collect it for you. The peasants ask why a good harvest should cost more than a bad one. The first {Common(s):N0} are yours in any case.");
        return Asking switch
        {
            "weaver" => $"The city's looms earned {sum} akçe in a year. The old weavers now sit in front of their closed shops and greet you very loudly whenever you walk past.",
            "water_mill" => $"All the flour in the city comes from your mills, and they earned {sum} akçe in a year. The millers say that a governor should not have flour on his sleeves.",
            _ when Fields(s, Asking) => $"The city's own land earned {sum} akçe in a year. The peasants who work on it have counted the carts, although nobody asked them to.",
            _ => $"The city's own shops earned {sum} akçe in a year. The guild has sent its oldest master. He has brought a chair, so this may take some time.",
        } + " Now they want to know whose trade it is.";
    }

    public static long AdvanceOf(SimState s, string def, CrownShop x) => (long)(Shared(s, def, x) * Advance / 1_000) * 1_000;
    public static long InspectCost(SimState s, string def, CrownShop x) => Math.Max(1_000, (long)(Shared(s, def, x) * InspectShare / 1_000) * 1_000);

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        var (def, x) = (Asking, Trades[Asking]);
        var keep = x.Rule == "own"
            ? new CoffersAnswer("inspect", FormattableString.Invariant($"Send the inspectors ({InspectCost(s, def, x):N0} akçe. Almost everything reaches the treasury again, for a while)"), InspectBlocker(s, Asking, false))
            : new CoffersAnswer("own", FormattableString.Invariant($"It is the city's, and it stays the city's (every akçe is yours, but each year {YearlyLeak * 100:0} more of every hundred leave by the back door)"), null);
        return
        [
            keep,
            new("lease", FormattableString.Invariant($"Let it to the {Folk(s, Asking)}, for good ({AdvanceOf(s, def, x):N0} akçe now, then {LeasePart * 100:0} of every hundred. This cannot be undone)"), null),
            new("fair", FormattableString.Invariant($"{(def == Tithe ? "A lighter tithe in good years" : "Sell cheaply to the whole town")}, for good ({FairPart * 100:0} of every hundred reach you, reputation +{FairReputation}. This cannot be undone)"), null),
            .. x.Rule == "own" ? new[] { new CoffersAnswer("leave", "Let the back door be (nothing changes)", null) } : [],
        ];
    }

    private static string? InspectBlocker(SimState s, string def, bool wait) =>
        !s.Shops.Trades.TryGetValue(def, out var x) || x.Rule != "own" ? "The city does not run this trade for itself."
        : wait && s.Week - x.Since < InspectAfter ? "The inspectors have only just been there."
        : s.Treasury < InspectCost(s, def, x) ? FormattableString.Invariant($"The treasury needs {InspectCost(s, def, x):N0} akçe.") : null;

    public string? Blocker(SimState s, string def, string choice) =>
        choice == "inspect" && def != Asking ? InspectBlocker(s, def, true)
        : def == "" || def != Asking ? "Nobody is waiting for this answer."
        : Answers(s).FirstOrDefault(a => a.Id == choice) is { } answer ? answer.Blocker : "Nobody is waiting for this answer.";

    public void Act(SimState s, string def, string choice)
    {
        if (Blocker(s, def, choice) is { } why) throw new InvalidOperationException(why);
        var x = Trades[def];
        if (choice == "inspect") { s.AddTreasury(-InspectCost(s, def, x)); x.Since = s.Week; }
        else if (choice != "leave")
        {
            if (choice == "lease") s.AddTreasury(AdvanceOf(s, def, x));
            if (choice == "fair") s.Reputation = Math.Min(100, s.Reputation + FairReputation);
            (x.Rule, x.Since) = (choice, s.Week);
        }
        if (def == Asking) { x.AskedWeek = s.Week; (Asking, Deadline, Next) = ("", 0, s.Week + Rest); }
    }

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        foreach (var x in Trades.Values) x.Year *= 51.0 / 52;
        if (Asking != "")
        {
            // Whoever does not answer has kept it.
            if (s.Week + 1 >= Deadline) Act(s, Asking, Trades[Asking].Rule == "own" ? "leave" : "own");
            return;
        }
        if (!s.Features.Events || s.Week < Next) return;
        var next = Trades.Where(t => t.Value.Year >= (t.Key == Tithe ? RichTithe * Common(s) : Much) && (t.Value.Rule == "" || t.Value.Rule == "own" && s.Week - Math.Max(t.Value.Since, t.Value.AskedWeek) >= AgainWeeks))
            .OrderByDescending(t => t.Value.Year).ThenBy(t => t.Key, StringComparer.Ordinal).Select(t => t.Key).FirstOrDefault();
        if (next is null) return;
        (Asking, Deadline) = (next, s.Week + 1 + AnswerWeeks);
        s.Notify(s.Works.Say(Question(s)) + ".");
    }

    private static Func<SimState, bool> Ruled(string rule) => s => s.Shops.Trades.Any(t => t.Key != Tithe && t.Value.Rule == rule && s.Week - t.Value.Since > 104);

    private static Func<SimState, bool> TitheRuled(string rule) => s => s.Shops.Trades.TryGetValue(Tithe, out var x) && x.Rule == rule && s.Week - x.Since > 104;

    public static readonly Sequel[] Later =
    [
        new("tithe_own", TitheRuled("own"), "The collector counts in dozens", "One of your collectors counts sheaves in dozens, and his dozen has fourteen. He gives you twelve. Nobody can say what happens to the other two, except his brother, who sells them.",
            [new("brother", "Take the brother's shop", 11_000, 2, Felt: [("koyluler", 3), ("yeniceri", -3)]), new("ten", "Teach him to count to ten", -4_000, 1, 0, "harvest", 1.01, [("ulema", 3), ("yeniceri", -2)]), new("dozen", "It is a local dozen", 0, -3, Felt: [("yeniceri", 3), ("koyluler", -4)])]),
        new("tithe_lease", TitheRuled("lease"), "They collect it twice", "The merchants collected the tithe in spring, and then again in autumn, because the spring one had been for the spring. The peasants would like to know about winter.",
            [new("once", "Once a year, and they give one back", 0, 4, 0, "harvest", 1.02, [("koyluler", 6), ("tuccarlar", -6)]), new("half", "Half of the second one is yours", 16_000, -5, 0, "harvest", .98, [("koyluler", -6), ("tuccarlar", 1)]), new("winter", "Forbid the winter one at least", 0, 0, Felt: [("koyluler", -2), ("tuccarlar", 2)])]),
        new("tithe_fair", TitheRuled("fair"), "Everybody has a good field now", "Since the tithe is light in good years, every village swears that this is a good year. In bad years they swear it too, out of habit.",
            [new("walk", "Walk through the fields yourself", 6_000, 1, Felt: [("ulema", 2), ("koyluler", -3)]), new("seed", "Give seed to the ones who lie worst", -9_000, 2, 0, "harvest", 1.03, [("koyluler", 5), ("tuccarlar", -2)]), new("swear", "An oath is an oath", 0, 1, Felt: [("koyluler", 3), ("yeniceri", -3)])]),
        new("shops_own", s => s.Shops.Trades.Any(t => t.Key != Tithe && Leak(s, t.Value) > .3), "The richest watchman in the city", "He watches the city's shops at night for eleven akçe a week. Last month he bought a house, and yesterday he bought the house next to it, for the view.",
            [new("court", "Ask him in court how he did it", 12_000, 2, Felt: [("ulema", 3), ("yeniceri", -4)]), new("hire", "Make him inspector. He knows every door", 0, -2, 0, "production", 1.02, [("loncalar", -4), ("tuccarlar", 2)]), new("view", "It is a good view", 0, -3, Felt: [("yeniceri", 4), ("koyluler", -2)])]),
        new("shops_lease", Ruled("lease"), "Seven masters and one price", "The city let its trade to seven masters. They used to disagree about everything. Now they have one price, and they meet every Friday to admire it.",
            [new("friday", "Forbid the Fridays", 0, 2, 0, "production", .99, [("koyluler", 4), ("loncalar", -5)]), new("eighth", "Pay an eighth master to disagree", -9_000, 1, 0, "production", 1.03, [("koyluler", 2), ("loncalar", -3)]), new("share", "Ask for a chair at the table", 14_000, -4, 0, "", 1, [("loncalar", 2), ("koyluler", -5)])]),
        new("shops_fair", Ruled("fair"), "Cheap goods travel far", "The city sells its goods cheaply, so that every family can buy them. One family has now bought two hundred bales. It has a ship.",
            [new("one", "One family, one bale", 0, 2, -2, Felt: [("koyluler", 4), ("tuccarlar", -5)]), new("ship", "Tax the ship", 10_000, 0, -3, Felt: [("tuccarlar", -3), ("loncalar", 2)]), new("wind", "Wish the family a good wind", 0, -2, 4, "trade", 1.02, [("tuccarlar", 4), ("koyluler", -3)])]),
    ];
}
