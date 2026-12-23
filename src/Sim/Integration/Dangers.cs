using Sim.Core;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Integration;

// Harm from outside: raiders, plague, fire and hunger. A danger announces itself some weeks ahead
// and may still pass by. What it does then depends on what the city built up in quiet years, on the
// last answer the governor gives, and on luck. Raiders and plague are the events of the older game;
// in a game begun with the construction start they come here instead of striking at once. The poor
// harvest keeps its own card, and the stores of this page are opened for it.
// All numbers are game-balance assumptions.
public sealed record Danger(string Id, string Title, string Icon, string Guard, string GuardText, string Study, string News, (string Estate, int Points)[] Raise);
public sealed record DangerAnswer(string Id, string Label, string? Blocker);

public sealed class DangerRecord
{
    public int Week { get; set; }
    public string Kind { get; set; } = "";
    public double Harm { get; set; }
    public string Text { get; set; } = "";
}

public sealed class Dangers
{
    public const int MostLevels = 3, Grace = 60, Rest = 26, PlagueLead = 5, RaidLead = 7, FireLead = 6, StoneAsked = 6, Closed = 13;
    public const double LevelGuard = .24, MissOdds = .22, FireYears = 7, RaidYears = 6, Serious = .5, Light = .3, StoneGain = .6, WeeklyKeep = 14;
    public const double PlagueDead = .07, RaidShare = .1, RaidMost = 14_000, RaidBales = .5, FireShare = .22, StoreGrain = 260;
    private static readonly long[] LevelCosts = [1_400, 2_800, 4_800];

    public static readonly Danger[] All =
    [
        new("raid", "Raiders", "anchor", "Guard boats", "Fast boats and men who watch the coast.", "powder", "Raiders are gathering", [("yeniceri", 2), ("koyluler", -1)]),
        new("plague", "Plague", "heart", "Quarantine house", "A walled yard where ships and strangers wait.", "medicine", "Sickness across the sea", [("ulema", 2), ("tuccarlar", -2)]),
        new("fire", "Great fire", "candles", "Fire watch", "Men with hooks, buckets and a tower to stand on.", "town", "A dry wind", [("koyluler", 1), ("loncalar", -1)]),
        new("hunger", "Hunger", "wheat", "Grain stores", "Sealed grain that nobody may touch in a good year.", "roads", "A poor harvest", [("koyluler", 2), ("tuccarlar", -2)]),
    ];

    // How far the city is prepared for each danger, 0 to 3.
    public Dictionary<string, int> Levels { get; set; } = [];
    // The danger on its way: what, when it is here, how strong it is, and what was answered.
    public string Coming { get; set; } = "";
    public int Strikes { get; set; }
    public double Force { get; set; }
    public string Answer { get; set; } = "";
    public string Line { get; set; } = "";
    public int QuietUntil { get; set; }
    // Raiders who were paid once come back for more.
    public int Greed { get; set; }
    // Whether the burnt streets were rebuilt in stone, and until when the question is open.
    public bool Stone { get; set; }
    public int StoneUntil { get; set; }
    // The peasants remember how a danger ended.
    public int MemoryUntil { get; set; }
    public int Memory { get; set; }
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }
    public List<DangerRecord> Past { get; set; } = [];

    public static Danger Of(string id) => All.First(d => d.Id == id);
    public int Level(string id) => Levels.GetValueOrDefault(id);
    public double Keep => WeeklyKeep * Levels.Values.Sum(l => l * (l + 1) / 2);

    // ---- quiet years: what the city builds up --------------------------------------------

    private static double Size(SimState s) => Math.Clamp(s.Population / 3_000.0, .7, 3);
    public long LevelCost(SimState s, string id) => (long)Math.Round(LevelCosts[Math.Min(Level(id), MostLevels - 1)] * Size(s) / 100) * 100;

    public string? Blocker(SimState s, string id, string what)
    {
        if (!s.Works.Enabled || s.GameOver) return "Nothing can be prepared in this game.";
        if (All.All(d => d.Id != id)) return "Unknown danger.";
        if (what == "less") return Level(id) == 0 ? "There is nothing to send away." : null;
        if (what != "more") return "Unknown order.";
        if (Level(id) >= MostLevels) return "The city can do no more against this.";
        if (Level(id) >= 1 && !s.Works.Knows(Of(id).Study)) return s.Works.Say($"First the city must learn: {CityWorks.StudyOf(Of(id).Study).Title}.");
        return s.Treasury < LevelCost(s, id) ? FormattableString.Invariant($"The treasury needs {LevelCost(s, id):N0} akçe.") : null;
    }

    public void Prepare(SimState s, string id, string what)
    {
        if (Blocker(s, id, what) is { } reason) throw new InvalidOperationException(reason);
        if (what == "more") s.AddTreasury(-LevelCost(s, id));
        Levels[id] = Level(id) + (what == "more" ? 1 : -1);
    }

    // What still gets through the preparations, from 1 for a city that did nothing.
    public double Through(SimState s, string id)
    {
        double Great(string work, double left) => s.Works.SiteOf(work) is { DoneWeek: > 0 } x ? 1 - (1 - left) * (x.Crack == "hide" ? CityWorks.Hidden : 1) : 1;
        var left = (1 - LevelGuard * Level(id)) * Statecraft.Danger(s, id);
        return id switch
        {
            "raid" => left * Great("walls", .55) / Math.Clamp(s.Multiplier("corsair_defense") / (s.Works.SiteOf("walls") is { DoneWeek: > 0 } ? 1.8 : 1), .8, 1.6),
            "plague" => left * Great("waters", .75),
            "fire" => left * Great("waters", .7) * (Stone ? StoneGain : 1),
            _ => left,
        };
    }

    // ---- a danger on its way -------------------------------------------------------------

    // The events of the older game that come here instead.
    public static string? Takes(SimState s, string id) => !s.Works.Enabled ? null : id switch { "plague" => "plague", "corsairs" => "raid", _ => null };

    private bool Ready(SimState s) => s.Works.Enabled && !s.GameOver && Coming == "" && StoneUntil == 0 && s.Week >= Math.Max(s.Works.Began + Grace, QuietUntil);

    public void Announce(SimState s, string id)
    {
        if (!Ready(s)) return;
        Roll(s);
        (Coming, Answer) = (id, "");
        Strikes = s.Week + 1 + id switch { "plague" => PlagueLead, "raid" => RaidLead, _ => FireLead };
        Force = (.6 + .6 * Dice.NextDouble()) * (id == "raid" ? 1 + .2 * Greed : 1);
        // Raiders lie in wait on the busiest line.
        Line = id != "raid" ? "" : s.Routes.Where(r => r.Sea || s.Works.Inland).OrderByDescending(r => r.SettledVolumes.Values.Sum(Math.Abs)).ThenBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault()?.Id ?? "";
        s.Notify(s.Works.Say($"{Of(id).News}."));
    }

    private void Roll(SimState s)
    {
        if (Rolled) return;
        Rolled = true;
        Dice = new(unchecked((s.Random.State ^ 0x5fa7da26e75UL) * 0x9e3779b97f4a7c15UL));
    }

    public string? Pending(SimState s) => s.Works.Enabled && !s.GameOver && Coming != "" && Answer == "" ? Coming : null;

    public string Text(SimState s) => s.Works.Say(Coming switch
    {
        "plague" => "A captain swears that people are dying in the ports where he took on water. Three ships from there are on their way.",
        "raid" => s.Works.Inland ? "Herdsmen saw two hundred riders without a flag near the caravan road." : "Fishermen counted nine galleys without a flag behind the islands.",
        _ => "It has not rained for two months and the wind comes from the hills. The streets are wood from end to end.",
    }) + $" {Outlook(s, Coming)}";

    // Told in words, as a governor would hear it.
    public string Outlook(SimState s, string id) => (Through(s, id) * (Coming == id ? Force : .9)) switch
    {
        < .25 => "Your people are ready and not afraid.", < .5 => "Your people are prepared, though it will hurt.",
        < .8 => "Little has been prepared.", _ => "Nothing has been prepared.",
    };

    public long AnswerCost(SimState s, string answer) => (long)Math.Round(answer switch { "wait" => 1_100, "galleys" => 1_500, "tribute" => 2_400, "gap" => 1_300, _ => 0 } * Size(s) / 100) * 100;

    // What each answer leaves of the harm.
    private static double Left(string answer) => answer switch { "shut" => .35, "wait" => .6, "galleys" => .5, "port" => .4, "tribute" => 0, "kilns" => .4, "gap" => .5, _ => 1 };

    public DangerAnswer[] Answers(SimState s)
    {
        string? Money(string id) => s.Treasury < AnswerCost(s, id) ? FormattableString.Invariant($"The treasury needs {AnswerCost(s, id):N0} akçe.") : null;
        string Price(string id) => FormattableString.Invariant($"{AnswerCost(s, id):N0} akçe");
        return Pending(s) switch
        {
            "plague" =>
            [
                new("shut", s.Works.Say($"Shut the harbour (all trade −60% for {Closed} weeks. Two thirds of the sick never land)"), null),
                new("wait", $"Make every ship wait forty days ({Price("wait")}. Four in ten fewer fall ill)", Level("plague") == 0 ? "The city has no quarantine house." : Money("wait")),
                new("none", "Say nothing (nobody is frightened, for now)", null),
            ],
            "raid" =>
            [
                new("galleys", s.Works.Say(s.Works.Inland ? $"Send riders against them ({Price("galleys")}. Half the harm)" : $"Send galleys against them ({Price("galleys")}. Half the harm)"), Money("galleys")),
                new("port", s.Works.Inland ? "Keep the caravans at home (all trade −40% for 9 weeks. Little is left to take)" : "Keep the ships in port (all trade −40% for 9 weeks. Little is left to take)", null),
                new("tribute", $"Pay them to go away ({Price("tribute")}, reputation −2. They come back, more of them)", Money("tribute")),
                new("none", "Trust the walls and the men (free)", null),
            ],
            "fire" =>
            [
                new("kilns", "Forbid every kiln and oven at night (all workshops −20% for 8 weeks. Six in ten fewer houses burn)", null),
                new("gap", $"Pull down a row of houses ({Price("gap")}. Half the harm)", Money("gap")),
                new("none", "Pray for rain (free)", null),
            ],
            _ => [],
        };
    }

    // danger <answer>, or stone/wood after a fire.
    public void Decide(SimState s, string answer)
    {
        if (answer is "stone" or "wood")
        {
            if (!StonePending(s)) throw new InvalidOperationException("Nothing has burnt down.");
            if (answer == "stone")
            {
                if (s.Treasury < StoneCost(s)) throw new InvalidOperationException(FormattableString.Invariant($"The treasury needs {StoneCost(s):N0} akçe."));
                s.AddTreasury(-StoneCost(s));
                Stone = true;
            }
            StoneUntil = 0;
            s.Notify(answer == "stone" ? "The burnt streets rise again in stone. They will not burn like that twice." : "The burnt streets rise again in wood, as they always were.");
            return;
        }
        if (Answers(s).FirstOrDefault(a => a.Id == answer) is not { } a) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (a.Blocker is { } reason) throw new InvalidOperationException(reason);
        Answer = answer;
        if (AnswerCost(s, answer) is > 0 and var cost) s.AddTreasury(-cost);
        switch (answer)
        {
            case "shut": Weigh(s, "danger_shut", "trade", .4, Closed); break;
            case "port": Weigh(s, "danger_port", "trade", .6, 9); break;
            case "kilns": Weigh(s, "danger_kilns", "production", .8, 8); break;
            case "tribute": Greed++; s.Reputation = Math.Max(0, s.Reputation - 2); break;
        }
    }

    public bool StonePending(SimState s) => s.Works.Enabled && !s.GameOver && StoneUntil > 0;
    public long StoneCost(SimState s) => (long)Math.Round(6_500 * Size(s) / 100) * 100;

    private static void Weigh(SimState s, string id, string target, double factor, int weeks)
    {
        s.Modifiers.RemoveAll(m => m.Id == id);
        s.Modifiers.Add(new() { Id = id, Target = target, Multiplier = factor, ExpiresWeek = s.Week + 1 + weeks });
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        FiscalObligations.Pay(s, "readiness", Keep);
        if (StoneUntil > 0 && s.Week + 1 >= StoneUntil) Decide(s, "wood");
        if (Coming != "" && s.Week + 1 >= Strikes) { Strike(s); return; }
        if (!s.Features.Events || !Ready(s) || (s.Week + 1) % 4 != 0) return;
        Roll(s);
        // Fire belongs to the dry months. Inland raiders have no event of their own in the older game.
        if (s.WeekOfYear is >= 20 and < 40 && Dice.NextDouble() < 1 / (FireYears * 5)) Announce(s, "fire");
        else if (!s.Defs.City.Events.Contains("corsairs") && Dice.NextDouble() < 1 / (RaidYears * 13)) Announce(s, "raid");
    }

    private void Strike(SimState s)
    {
        var id = Coming;
        var answer = Answer == "" ? "none" : Answer;
        var missed = answer != "tribute" && Dice.NextDouble() < MissOdds;
        var harm = missed ? 0 : Math.Min(1.2, Force * Through(s, id) * Left(answer));
        (Coming, Answer, Strikes, QuietUntil) = ("", "", 0, s.Week + 1 + Rest);
        var text = missed ? id switch { "plague" => "The ships came and nobody was sick.", "raid" => "The raiders were seen, and then never again.", _ => "It rained at last." }
            : answer == "tribute" ? "The raiders took the money and left." : id switch { "plague" => Plague(s, harm), "raid" => Raid(s, harm), _ => Fire(s, harm) };
        text = s.Works.Say(text);
        Past.Insert(0, new() { Week = s.Week + 1, Kind = id, Harm = harm, Text = text });
        if (Past.Count > 12) Past.RemoveAt(12);
        s.Notify(text);
        if (missed || answer == "tribute") return;
        // A danger that was met well is remembered as long as one that was not.
        if (harm < Light) { Memory = 2; FiscalObligations.Recover(s, 2); }
        else if (harm >= Serious) { Memory = -3; if (answer == "none") s.Reputation = Math.Max(0, s.Reputation - 3); }
        else return;
        MemoryUntil = s.Week + 1 + 104;
    }

    private static string Plague(SimState s, double harm)
    {
        var before = s.Population;
        foreach (var p in s.Pops)
        {
            var loss = p.Size * PlagueDead * harm;
            p.Deaths += loss;
            p.DemographicRemainder -= loss;
            var change = (int)Math.Truncate(p.DemographicRemainder);
            p.Size = Math.Max(0, p.Size + change);
            p.DemographicRemainder -= change;
        }
        Weigh(s, "danger_plague", "production", 1 - .25 * Math.Min(1, harm), 12);
        (s.PlagueRecoveryUntil, s.PlagueYearSupplied, s.DisasterReliefUntil) = (s.Week + 52, true, s.Week + 52);
        return FormattableString.Invariant($"The plague is over. {before - s.Population:N0} people are dead and the workshops are half empty.");
    }

    private string Raid(SimState s, double harm)
    {
        var gold = (long)Math.Round(Math.Min(RaidMost, Math.Max(0, s.Treasury) * RaidShare) * harm);
        s.AddTreasury(-gold);
        foreach (var good in s.Works.Bales.Keys.ToArray()) s.Works.Bales[good] *= 1 - RaidBales * Math.Min(1, harm);
        if (Line != "") Weigh(s, "danger_raid", $"route:{Line}", 1 - .7 * Math.Min(1, harm), 20);
        var where = Trade.ForeignMarkets.Countries.FirstOrDefault(c => c.Id == Line)?.Name;
        return FormattableString.Invariant($"The raiders came at dawn. {gold:N0} akçe and part of the goods in store are gone") + (where is null ? "." : $", and they lie across the road to {where} for months.");
    }

    private string Fire(SimState s, double harm)
    {
        var standing = s.Buildings.Where(b => b.ConstructionWeeks == 0 && b.Level > 0 && !s.Defs.Buildings[b.DefId].PublicWorks && s.Defs.Buildings[b.DefId].HarvestWeeks.Length == 0)
            .OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
        var burnt = new List<string>();
        for (var n = (int)Math.Ceiling(standing.Count * FireShare * harm); n > 0 && standing.Count > 0; n--)
        {
            var b = standing[(int)(Dice.NextDouble() * standing.Count)];
            standing.Remove(b);
            b.ConstructionWeeks = 6 + (int)Math.Round(16 * Math.Min(1, harm));
            burnt.Add(CityWorks.Name(b.DefId));
        }
        foreach (var good in s.Works.Yard.Keys.ToArray()) if (good is not ("stone" or "iron")) s.Works.Yard[good] *= 1 - .6 * Math.Min(1, harm);
        s.DisasterReliefUntil = s.Week + 52;
        if (harm >= Serious && !Stone) StoneUntil = s.Week + 1 + StoneAsked;
        return burnt.Count == 0 ? "A fire broke out by the ovens and was put out." : $"The fire burnt for two nights. Closed until they are built again: {string.Join(", ", burnt.Distinct().Take(4))}{(burnt.Distinct().Count() > 4 ? " and more" : "")}.";
    }

    // The poor harvest has its own card. Whatever is answered there, the stores are opened and emptied.
    public void OpenStores(SimState s)
    {
        if (!s.Works.Enabled) return;
        var level = Level("hunger");
        var text = level == 0 ? "The harvest failed and there was nothing in store." : FormattableString.Invariant($"The harvest failed, and the stores were opened: {level * StoreGrain * Size(s):N0} measures of grain.");
        Past.Insert(0, new() { Week = s.Week, Kind = "hunger", Harm = Through(s, "hunger"), Text = text });
        if (Past.Count > 12) Past.RemoveAt(12);
        if (level == 0) return;
        s.Works.Land("wheat", level * StoreGrain * Size(s));
        Levels["hunger"] = 0;
        (Memory, MemoryUntil) = (2, s.Week + 104);
        s.Notify(text);
    }

    // What the city's people think of the way the last danger was met.
    public double Opinion(SimState s, string estate) => s.Week < MemoryUntil && (estate == s.Works.Local("koyluler") || estate == s.Works.Local("loncalar")) ? Memory : 0;
}
