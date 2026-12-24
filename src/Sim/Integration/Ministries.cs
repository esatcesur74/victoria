using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// Who governs with the governor. Five seats: the treasury, the customs, the works, the courts and the watch. Each can
// go to a man who knows the work, or to an estate, and every estate runs every seat in its own way. What counts is the
// whole table: shared among many it is slow and calm, in one hand it is strong and hungry, and a governor who keeps
// everything for himself is quick and alone. Each of the three has a matter of its own that comes back every year or so.
// The holders are the officials of Offices (POL-69), so an inspection, the wages and the older pages see them too.
// Only in games begun with the construction start. All numbers are game-balance assumptions.
public sealed record Seat(string Id, string Title, string Icon, string Text, (string Part, int Skill)[] Skills)
{
    // How well an estate does this work: from −2 to 2.
    public int Skill(string part) => Skills.FirstOrDefault(x => x.Part == part).Skill;
}

public sealed class Ministries
{
    public const string Estate = "zumre";
    public const int Many = 3, SharedSeats = 4, SharedEstates = 3, OwnSeats = 4, Bound = 156, Settle = 26, AnswerWeeks = 6;
    public const double Voice = 1.5, SharedLaws = .9, OwnLaws = 1.1, MonopolyLaws = 1.1, MonopolyPrice = 1.05, SlowPace = .85;
    public const int HeldOpinion = 3, SharedOpinion = 2, OwnOpinion = -3, RivalOpinion = -4, WholeOpinion = -7, DismissAnger = -6, BreakAnger = -15, RootedAnger = -24;
    public const int HeldInfluence = 150, MonopolyInfluence = 400, FirstMatter = 30, NextMatter = 78, SlowWeeks = 13, BreakWeeks = 26, RootWeeks = 156;
    public const double Money = 30, Trade = .015, Work = .05, Law = .05, Raid = .07;
    public const long DemandSum = 5_000, FeastSum = 4_000;

    public static readonly Seat[] Posts =
    [
        new("defterdar", "The treasury", "chest", "Counts everything that comes in.",
            [("tuccarlar", 2), ("ulema", 1), ("frenk_konsolosluklari", 1), ("koyluler", -1), ("yeniceri", -2)]),
        new("emin", "The customs", "scales", "Opens every bale, or looks the other way.",
            [("frenk_konsolosluklari", 2), ("tuccarlar", 1), ("loncalar", -1), ("ulema", -1), ("yeniceri", -2)]),
        new("muhtesib", "The works", "trowel", "Hands, timber and the price of a day's work.",
            [("loncalar", 2), ("koyluler", 1), ("ulema", -1), ("yeniceri", -1), ("frenk_konsolosluklari", -2)]),
        new("naib", "The courts", "gavel", "Decides how long the law takes.",
            [("ulema", 2), ("loncalar", 1), ("tuccarlar", -1), ("frenk_konsolosluklari", -1), ("yeniceri", -2)]),
        new("subasi", "The watch", "tower", "Walls, night rounds and the keys of the gates.",
            [("yeniceri", 2), ("koyluler", 1), ("tuccarlar", -1), ("ulema", -1), ("frenk_konsolosluklari", -2)]),
    ];

    // Who minds most when somebody is given a seat.
    private static readonly Dictionary<string, string> Rivals = new()
    {
        ["tuccarlar"] = "loncalar", ["loncalar"] = "tuccarlar", ["ulema"] = "yeniceri", ["yeniceri"] = "ulema", ["koyluler"] = "tuccarlar", ["frenk_konsolosluklari"] = "loncalar",
    };
    public static string Rival(string part) => Rivals.GetValueOrDefault(part, "");

    // "", "shared", "monopoly" or "own", with the week it began.
    public string Regime { get; set; } = "";
    public string Ruler { get; set; } = "";
    public int Since { get; set; }
    // Their seats have become theirs by custom.
    public bool Rooted { get; set; }
    public int Next { get; set; }
    public int Deadline { get; set; }
    // The two who quarrel at a shared table, as parts.
    public string First { get; set; } = "";
    public string Second { get; set; } = "";
    public int SlowUntil { get; set; }
    // Seats given for a debt cannot be taken back before this week.
    public Dictionary<string, int> BoundUntil { get; set; } = [];
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public static Seat Of(string post) => Posts.First(p => p.Id == post);
    private static double Size(SimState s) => Math.Clamp(s.Population / 4_000.0, .7, 1.6);
    private static string Name(SimState s, string part) => EstateLoans.Name(s, part);
    public static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    private static string Akce(long sum) => FormattableString.Invariant($"{sum:N0} akçe");
    private static long Scaled(SimState s, long sum) => (long)Math.Round(sum * Size(s) / 500) * 500;
    public static string PartOf(SimState s, string estate) => EstateLoans.Lenders.FirstOrDefault(l => s.Works.Local(l.Part) == estate)?.Part ?? "";

    // The estate that holds a seat, "" for an empty one or one of the governor's own men.
    public string Held(SimState s, string post) => s.Offices.Holder(post) is { } h && h.Kind != Offices.Merit ? h.Estate : "";
    public int Taken(SimState s, string estate) => estate == "" ? 0 : Posts.Count(p => Held(s, p.Id) == estate);

    private static (string Regime, string Ruler) Read(SimState s)
    {
        var held = Posts.Select(p => s.Ministries.Held(s, p.Id)).Where(e => e != "").ToArray();
        if (held.GroupBy(e => e).FirstOrDefault(g => g.Count() >= Many) is { } one) return ("monopoly", one.Key);
        if (held.Length >= SharedSeats && held.Distinct().Count() >= SharedEstates) return ("shared", "");
        return Posts.Count(p => s.Offices.Holder(p.Id)?.Kind == Offices.Merit) >= OwnSeats ? ("own", "") : ("", "");
    }

    // ---- giving and taking ---------------------------------------------------------------

    public string? Blocker(SimState s, string post, string choice)
    {
        if (!s.Works.Enabled || s.GameOver) return "There is no cabinet in this game.";
        if (Posts.All(p => p.Id != post)) return "There is no such seat.";
        var h = s.Offices.Holder(post);
        if (choice == "empty" && h is null) return "Nobody sits there.";
        if (choice != "empty" && choice != "own" && (EstateLoans.Lenders.All(l => l.Part != choice) || s.Works.Local(choice) == "")) return "Unknown answer.";
        if (h is not null && choice != "empty" && (choice == "own" ? h.Kind == Offices.Merit : Held(s, post) == s.Works.Local(choice))) return "They hold it already.";
        if (Rooted && Held(s, post) == Ruler) return "The seat is theirs by custom. Only breaking their rule takes it back.";
        if (BoundUntil.GetValueOrDefault(post) is var until && s.Week < until && Held(s, post) != "") return $"It was given for a debt. {until - s.Week} more weeks.";
        if (h is not null && s.Week < h.Since + Settle && h.Since > 0) return $"He has only just sat down. {h.Since + Settle - s.Week} more weeks.";
        return choice == "own" && s.Treasury < Offices.AppointCost ? $"The treasury needs {Akce(Offices.AppointCost)}." : null;
    }

    public void Act(SimState s, string post, string choice)
    {
        if (post == "cabinet") { Answer(s, choice); return; }
        if (Blocker(s, post, choice) is { } why) throw new InvalidOperationException(why);
        Vacate(s, post, DismissAnger);
        if (choice == "own")
        {
            s.AddTreasury(-Offices.AppointCost);
            Sit(s, post, Offices.Merit, "");
        }
        else if (choice != "empty") Give(s, post, choice, 0);
        Look(s);
    }

    // Seats an estate, over anybody who sat there.
    public void Give(SimState s, string post, string part, int bound)
    {
        Vacate(s, post, DismissAnger);
        Sit(s, post, Estate, s.Works.Local(part));
        if (bound > 0) BoundUntil[post] = s.Week + bound;
        Look(s);
    }

    private void Sit(SimState s, string post, string kind, string estate)
    {
        Roll(s);
        s.Offices.Holders.Add(new() { Post = post, Kind = kind, Estate = estate, Name = Names.Pick(s.CityId, "m", Dice), Since = s.Week });
    }

    private void Vacate(SimState s, string post, int anger)
    {
        if (s.Offices.Holder(post) is not { } h) return;
        s.Offices.Holders.Remove(h);
        BoundUntil.Remove(post);
        if (h.Kind != Offices.Merit) Note(s, h.Estate, anger, 104);
    }

    private static void Note(SimState s, string estate, int points, int weeks)
    {
        if (points != 0 && s.Estates.ContainsKey(estate)) s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = s.Week + weeks });
    }

    private void Roll(SimState s)
    {
        if (!Rolled) (Dice, Rolled) = (new(s.Random.State ^ 0x5ea75UL), true);   // never draws from s.Random
    }

    // The table as it stands now. A new order at the table starts the clock of its own matter.
    private void Look(SimState s)
    {
        var (regime, ruler) = Read(s);
        if (regime == Regime && ruler == Ruler) return;
        (Regime, Ruler, Since, Rooted, Next, Deadline) = (regime, ruler, s.Week, false, regime == "" ? 0 : s.Week + FirstMatter, 0);
        if (regime == "monopoly") s.Notify($"{Capital(Name(s, PartOf(s, ruler)))} hold {Taken(s, ruler)} of the five seats. The others count too.");
        if (regime == "shared") s.Notify("The table is shared. Every estate has somebody to shout at, and nobody shouts at you.");
        if (regime == "own") s.Notify("Your own men sit in the seats. The work goes quickly, and the estates stand outside.");
    }

    // ---- what the rest of the game reads -------------------------------------------------

    // An estate that speaks with one voice does well what it does well, and no better what it does badly.
    private double Points(SimState s, string post)
    {
        if (!s.Works.Enabled || s.Offices.Holder(post) is not { Kind: Estate } h) return 0;
        var skill = Of(post).Skill(PartOf(s, h.Estate));
        return skill > 0 && Regime == "monopoly" && h.Estate == Ruler ? skill * Voice : skill;
    }

    private static bool Merit(SimState s, string post) => s.Works.Enabled && s.Offices.Holder(post)?.Kind == Offices.Merit;
    private double Slow(SimState s) => s.Week < SlowUntil ? SlowPace : 1;

    public double Laws(SimState s) => (1 + Points(s, "naib") * Law) * Regime switch { "shared" => SharedLaws, "own" => OwnLaws, "monopoly" => MonopolyLaws, _ => 1 } * Slow(s);
    public double Works(SimState s) => (1 + Points(s, "muhtesib") * Work) * Slow(s);
    public double Price => Regime == "monopoly" ? MonopolyPrice : 1;
    public double Factor(SimState s, string target) => target == "trade" ? 1 + Points(s, "emin") * Trade : 1;
    public double Danger(SimState s, string id) => id == "raid" ? 1 - Points(s, "subasi") * Raid - (Merit(s, "subasi") ? Raid : 0) : 1;
    // Akçe a week that a good treasurer finds, or a bad one loses.
    public double Weekly(SimState s) => (Points(s, "defterdar") + (Merit(s, "defterdar") ? 1 : 0)) * Money * Size(s);

    public double Opinion(SimState s, string estate)
    {
        if (!s.Works.Enabled) return 0;
        var seats = Posts.Count(p => s.Offices.Holder(p.Id) is { Kind: Estate } h && h.Estate == estate);
        return Math.Min(2, seats) * HeldOpinion + Regime switch
        {
            "shared" => SharedOpinion, "own" => OwnOpinion,
            "monopoly" => estate == Ruler ? 0 : Taken(s, Ruler) == Posts.Length ? WholeOpinion : RivalOpinion, _ => 0,
        };
    }

    public double Influence(SimState s, string estate) => !s.Works.Enabled ? 0 : Taken(s, estate) * HeldInfluence + (Regime == "monopoly" && Ruler == estate ? MonopolyInfluence : 0);

    // What an estate, or one of the governor's men, does with a seat; now: as the table stands, with a ruler's louder voice.
    public static string Effect(SimState s, string post, string who, bool now = false)
    {
        static string Percent(double part, string more, string less) => FormattableString.Invariant($"{Math.Abs(part) * 100:0.#}% {(part > 0 ? more : less)}");
        if (who == "own")
            return post switch
            {
                "defterdar" => $"+{Money * Size(s):0} akçe a week", "subasi" => $"raiders do {Percent(Raid, "less harm", "")}",
                _ => Statecraft.PostText(post, Offices.Merit),
            };
        var n = now ? s.Ministries.Points(s, post) : Of(post).Skill(who);
        if (n == 0) return "neither better nor worse";
        return post switch
        {
            "defterdar" => $"{(n > 0 ? "+" : "−")}{Math.Abs(n) * Money * Size(s):0} akçe a week",
            "emin" => $"trade {Percent(n * Trade, "better", "worse")}",
            "muhtesib" => $"crews build {Percent(n * Work, "faster", "slower")}",
            "naib" => $"laws pass {Percent(n * Law, "faster", "slower")}",
            _ => $"raiders do {Percent(n * Raid, "less harm", "more harm")}",
        };
    }

    // ---- the matter of the table ---------------------------------------------------------

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Deadline > 0;
    public string Title(SimState s) => Regime switch
    {
        "monopoly" => $"{Capital(Name(s, PartOf(s, Ruler)))} want more", "shared" => "Two seats, one quarrel", _ => "A letter about you",
    };
    public string Text(SimState s) => Regime switch
    {
        "monopoly" => $"They hold {Taken(s, Ruler)} of your five seats, and they have begun to speak of \"our city\". Today they did not ask for an audience. They came in and sat down." +
            (Rooted ? " Nobody remembers when it was otherwise." : " If this goes on, nobody will remember that you gave them the seats."),
        "shared" => $"{Capital(Name(s, First))} and {Name(s, Second)} both sit at your table, and since Monday neither lets the other's papers pass. Each has brought you the same story with a different villain.",
        _ => s.Works.Say("The estates have written to Istanbul together, which they never do. One man, they say, sits in five chairs. The clerk who copied the letter has brought you a copy too."),
    };

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        string? Needs(long sum) => s.Treasury < sum ? $"The treasury needs {Akce(sum)}." : null;
        if (Regime == "shared")
            return
            [
                new("first", $"{Capital(Name(s, First))} are right (they +6, {Name(s, Second)} −8 for a year)", null),
                new("second", $"{Capital(Name(s, Second))} are right (they +6, {Name(s, First)} −8 for a year)", null),
                new("neither", $"Let them talk it out (laws and crews 15% slower for {SlowWeeks} weeks)", null),
            ];
        if (Regime == "own")
        {
            var feast = Scaled(s, FeastSum);
            return
            [
                new("two", "Give two seats away (to the two estates that like you least)", null),
                new("feast", $"Invite them all to a feast ({Akce(feast)}. It is forgotten for now)", Needs(feast)),
                new("ignore", "Let them write (reputation −4, and every estate −3 for a year)", null),
            ];
        }
        var (sum, part) = (Scaled(s, DemandSum), PartOf(s, Ruler));
        var list = new List<CoffersAnswer>();
        if (NextSeat(s) is { Length: > 0 } seat) list.Add(new("seat", $"Give them one more: {Of(seat).Title.ToLowerInvariant()} ({Effect(s, seat, part)})", null));
        list.Add(new("pay", $"Pay them to be content ({Akce(sum)})", Needs(sum)));
        if (!s.Loans.Rights.Contains(part)) list.Add(new("right", $"Grant them a right: {EstateLoans.Of(part).Right.Title.ToLowerInvariant()} ({EstateLoans.Terms(s, EstateLoans.Of(part).Right)}. For good)", null));
        list.Add(new("refuse", $"Refuse (they −10 for a year. Laws and crews 15% slower for {SlowWeeks} weeks)", null));
        list.Add(new("break", $"Break their rule (all their seats fall empty. Reputation −{(Rooted ? 8 : 4)}, they {(Rooted ? RootedAnger : BreakAnger).ToString().Replace("-", "−")} for three years, the others +5 for one)", null));
        return [.. list];
    }

    private string NextSeat(SimState s) => Posts.Where(p => Held(s, p.Id) != Ruler && s.Week >= BoundUntil.GetValueOrDefault(p.Id)).OrderBy(p => s.Offices.Holder(p.Id) is null ? 0 : 1)
        .ThenByDescending(p => p.Skill(PartOf(s, Ruler))).Select(p => p.Id).FirstOrDefault("");

    private void Answer(SimState s, string id)
    {
        if (Answers(s).FirstOrDefault(a => a.Id == id) is not { } answer) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (answer.Blocker is { } why) throw new InvalidOperationException(why);
        (Deadline, Next) = (0, s.Week + NextMatter);
        void All(int points, int weeks, string but = "") { foreach (var e in s.Estates.Keys.Where(e => e != but).ToArray()) Note(s, e, points, weeks); }
        switch (id)
        {
            case "first": Note(s, s.Works.Local(First), 6, 52); Note(s, s.Works.Local(Second), -8, 52); break;
            case "second": Note(s, s.Works.Local(Second), 6, 52); Note(s, s.Works.Local(First), -8, 52); break;
            case "neither": SlowUntil = s.Week + SlowWeeks; break;
            case "two":
                foreach (var e in s.Estates.Where(e => PartOf(s, e.Key) != "").OrderBy(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).Take(2).Select(e => PartOf(s, e.Key)).ToArray())
                    Give(s, Posts.Where(p => Held(s, p.Id) == "").OrderByDescending(p => p.Skill(e)).First().Id, e, 0);
                break;
            case "feast": s.AddTreasury(-Scaled(s, FeastSum)); break;
            case "ignore": s.Reputation = Math.Max(0, s.Reputation - 4); All(-3, 52); break;
            case "seat": Give(s, NextSeat(s), PartOf(s, Ruler), 0); break;
            case "pay": s.AddTreasury(-Scaled(s, DemandSum)); break;
            case "right": s.Loans.Rights.Add(PartOf(s, Ruler)); break;
            case "refuse": Note(s, Ruler, -10, 52); SlowUntil = s.Week + SlowWeeks; break;
            case "break":
                var (ruler, rooted) = (Ruler, Rooted);
                foreach (var p in Posts.Where(p => Held(s, p.Id) == ruler).ToArray()) Vacate(s, p.Id, 0);
                s.Reputation = Math.Max(0, s.Reputation - (rooted ? 8 : 4));
                Note(s, ruler, rooted ? RootedAnger : BreakAnger, 156);
                All(5, 52, ruler);
                Look(s);
                break;
        }
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        Look(s);   // an inspector or the older pages may have changed a holder
        if (s.Offices.Holders.Count == 0) return;
        if (Weekly(s) is not 0 and var purse)
            if (purse < 0) FiscalObligations.Pay(s, "bad_treasurer", -purse); else s.AddTreasury((long)Math.Round(purse));
        if (Regime == "") return;
        if (Regime == "monopoly" && !Rooted)
        {
            var name = Name(s, PartOf(s, Ruler));
            if (s.Week + 1 == Since + RootWeeks - 26) s.Notify($"In half a year the seats of {name} will be theirs by custom.");
            if (s.Week + 1 >= Since + RootWeeks) { Rooted = true; s.Notify($"The seats of {name} are theirs by custom now. You can no longer take back a single one."); }
        }
        if (Deadline > 0) { if (s.Week + 1 >= Deadline) Answer(s, Regime switch { "shared" => "neither", "own" => "ignore", _ => "refuse" }); return; }
        if (s.Week + 1 < Next) return;
        if (Regime == "shared")
        {
            Roll(s);
            var parts = Posts.Select(p => PartOf(s, Held(s, p.Id))).Where(p => p != "").Distinct().ToList();
            First = parts[(int)(Dice.NextDouble() * parts.Count)];
            parts.Remove(First);
            Second = parts.Contains(Rival(First)) ? Rival(First) : parts[(int)(Dice.NextDouble() * parts.Count)];
        }
        Deadline = s.Week + 1 + AnswerWeeks;
    }
}
