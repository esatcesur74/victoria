using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// What a city becomes known for. When its scholars have learnt everything in one field, they can go further, but only
// in one direction: each field has two schools of thought, and to found one is to close the other for good. A school
// grows through three ranks, each dearer than the last. A famous school has a master, and a master has offers from
// abroad, pupils, debts and enemies. So the last twenty years still ask for decisions.
// The subjects are of the time: drainage and rotation, dye gardens, guild masterpieces, putting work out by the
// hundred, pilots' books, coast watches, codes of law, printed news. Ranks, costs and effects are game assumptions.
public sealed record Mastery(string Id, string Field, string Title, string Text, (string Target, double Step)[] Moves, int Weekly, (string Estate, int Points)[] Felt, string Master);

public sealed class Masteries
{
    public const int Ranks = 3, AnswerWeeks = 10, FirstOffer = 40, FamousGain = 8, OfferRest = 70, OfferSpread = 60;
    public static readonly double[] Cost = [260, 420, 640];

    public static readonly Mastery[] All =
    [
        new("deep", "land", "The school of deep soil", "Drains, clover and dung carts. Nothing about it is beautiful except the bread.",
            [("harvest", .015)], 8, [("koyluler", 1), ("tuccarlar", -1)], "the drain master"),
        new("gardens", "land", "The school of gardens", "Dyes, vines and leaves that sell by the ounce. The bread will have to come from somebody else.",
            [("trade", .025), ("harvest", -.01)], 8, [("tuccarlar", 1), ("koyluler", -1)], "the head gardener"),
        new("piece", "craft", "The school of the masterpiece", "One bowl in a year, and a king waits for it. The masters decide who may call himself one.",
            [("production", .015), ("trade", .01)], 10, [("loncalar", 1), ("tuccarlar", -1)], "the old master"),
        new("hundred", "craft", "The school of the hundred hands", "One man cuts, one man folds, and nobody knows how to make a shoe. There are a great many shoes.",
            [("production", .03)], 6, [("tuccarlar", 1), ("loncalar", -1)], "the overseer"),
        new("pilots", "sea", "The school of pilots", "Every rock between here and the Indies, with its depth, its currents and its bad reputation.",
            [("trade", .025)], 10, [("tuccarlar", 1), ("yeniceri", -1)], "the chief pilot"),
        new("watch", "sea", "The school of the coast watch", "Towers, signal fires and boys with good eyes. Merchants call it a waste until the first sail.",
            [("raid", -.1), ("laws", .01)], 8, [("yeniceri", 1), ("koyluler", -1)], "the captain of the watch"),
        new("code", "state", "The school of law", "They have found four thousand decisions that contradict each other, and they are happy.",
            [("laws", .04)], 9, [("ulema", 1), ("yeniceri", -1)], "the first jurist"),
        new("news", "state", "The school of letters", "Printed news, twice a week. Half of it is true, and the other half is about you.",
            [("work", .03), ("trade", .01)], 6, [("tuccarlar", 1), ("ulema", -1)], "the printer"),
    ];

    // Rank of every school that was founded; 0 while the first rank is still being worked for.
    public Dictionary<string, int> Founded { get; set; } = [];
    public Dictionary<string, double> Points { get; set; } = [];
    // The school the scholars work for; "" when they follow the ordinary studies.
    public string Now { get; set; } = "";
    // Schools the governor made smaller; the scholars do not go back to them unasked.
    public HashSet<string> Resting { get; set; } = [];
    // Fields whose card has been on the table.
    public List<string> Offered { get; set; } = [];
    // The matter on the table: "found:<field>" or "<story>:<school>"; "" when all is quiet.
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; }
    public string Last { get; set; } = "";
    // Extra pay promised to masters, by school.
    public Dictionary<string, int> Raised { get; set; } = [];
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public static Mastery Of(string id) => All.First(x => x.Id == id);
    public static Mastery Other(string id) => All.First(x => x.Field == Of(id).Field && x.Id != id);
    public int Rank(string id) => Founded.GetValueOrDefault(id);
    public static bool Learnt(SimState s, string field) => CityWorks.Studies.Where(x => x.Field == field).All(x => s.Works.Known.Contains(x.Id));
    public double Left(string id) => Rank(id) >= Ranks ? 0 : Math.Max(0, Cost[Rank(id)] - Points.GetValueOrDefault(id));

    // ---- what the rest of the game reads -------------------------------------------------

    public double Factor(string target)
    {
        var value = 1.0;
        foreach (var (id, rank) in Founded) foreach (var (t, step) in Of(id).Moves) if (t == target) value *= 1 + step * rank;
        return value;
    }

    // The city pays until a school is famous. Then pupils come from everywhere, and the city earns from it.
    // What was promised to a master is paid for ever.
    public double Pay(string id) => Rank(id) >= Ranks ? -Earns(id) : Of(id).Weekly * Rank(id);
    public static int Earns(string id) => Of(id).Weekly * FamousGain;
    public double Weekly => Founded.Keys.Sum(Pay) + Raised.Values.Sum();

    // Schools have friends and enemies for as long as they stand.
    public int Felt(SimState s, string estate) => Founded.Where(x => x.Value > 0).Sum(x => Of(x.Key).Felt.Where(f => s.Works.Local(f.Estate) == estate).Sum(f => f.Points));

    public static string Effect(string id, int rank)
    {
        static string Name(string t) => t switch { "harvest" => "harvests", "production" => "workshops", "laws" => "pace of laws", "raid" => "harm by raiders", "work" => "crews", _ => "trade" };
        return string.Join(", ", Of(id).Moves.Select(m => FormattableString.Invariant($"{Name(m.Target)} {(m.Step < 0 ? "−" : "+")}{Math.Abs(m.Step) * rank * 100:0.#}%")));
    }

    // ---- orders --------------------------------------------------------------------------

    public string? Blocker(SimState s, string id)
    {
        if (!s.Works.Enabled || s.GameOver) return "Construction is not open in this game.";
        if (All.FirstOrDefault(x => x.Id == id) is not { } m) return "Unknown school.";
        if (!Learnt(s, m.Field)) return "First the scholars must learn everything in this field.";
        if (Founded.ContainsKey(Other(id).Id)) return $"The city has chosen. {Other(id).Title} stands, and this one never will.";
        return Rank(id) >= Ranks ? "There is nobody left to learn from." : Now == id ? "The scholars are working on it." : null;
    }

    // mastery:<school> founds or follows a school; mastery:<card> with a choice answers the card on the table.
    public void Act(SimState s, string target, string choice)
    {
        if (choice == "") Follow(s, target);
        else if (choice == "shrink") Shrink(s, target);
        else if (target == Asking) Answer(s, choice);
        else throw new InvalidOperationException("Nobody is waiting for this answer.");
    }

    // A city that cannot pay its masters sends some of them home. What was learnt goes with them.
    public void Shrink(SimState s, string id)
    {
        if (s.GameOver || Rank(id) == 0) throw new InvalidOperationException("There is nobody to send home.");
        Founded[id]--;
        Raised.Remove(id);
        if (Now == id) Now = "";
        Resting.Add(id);
    }

    public void Follow(SimState s, string id)
    {
        if (Blocker(s, id) is { } why) throw new InvalidOperationException(why);
        Founded.TryAdd(id, 0);
        Resting.Remove(id);
        Now = id;
        if (Asking == "found:" + Of(id).Field) (Asking, Deadline) = ("", 0);
        if (Next == 0) Next = s.Week + FirstOffer;
    }

    // The scholars' week. True when it went into a school and not into an ordinary study.
    public bool Learn(SimState s, double thought)
    {
        if (Now == "" || Rank(Now) >= Ranks) return false;
        Points[Now] = Points.GetValueOrDefault(Now) + thought;
        if (Left(Now) > 0) return true;
        var m = Of(Now);
        Points.Remove(Now);
        var rank = ++Founded[Now];
        s.Reputation = Math.Clamp(s.Reputation + 2, 0, 100);
        s.Notify(s.Works.Say(rank == 1 ? $"{m.Title} has opened. {Other(Now).Title} will never be." : rank == 2 ? $"{m.Title} is spoken of in other cities." : $"{m.Title} is famous. Pupils cross the sea for it, and pay for it."));
        // What is still unread comes before the next rank, unless the governor says otherwise.
        if (rank >= Ranks || CityWorks.Studies.Any(x => !s.Works.Known.Contains(x.Id))) Now = "";
        return true;
    }

    // ---- the cards -----------------------------------------------------------------------

    private sealed record Way(string Id, string Label, double Cost, (string Estate, int Points)[] Felt, Action<SimState, Masteries, string>? Do = null);
    private sealed record Tale(string Id, Func<Mastery, bool> Fits, string Title, string Text, Way[] Ways);

    // A rich city is asked for more.
    private static long Coin(SimState s, double sum) => (long)Math.Round(sum * Math.Clamp(1 + s.Treasury / 150_000.0, 1, 3) / 500) * 500;
    private static void Name(SimState s, int by) => s.Reputation = Math.Clamp(s.Reputation + by, 0, 100);
    private static void Stand(SimState s, int by) { if (Suitor(s) is { } p) s.Diplomacy.Adjust(p, by); }
    private void Ahead(string id, double by) => Points[id] = Points.GetValueOrDefault(id) + by;
    private void Raise(string id, int by) => Raised[id] = Raised.GetValueOrDefault(id) + by;
    private void Lose(string id) { Founded[id] = Math.Max(0, Rank(id) - 1); Raised.Remove(id); if (Now == "") Now = id; }
    // The friendliest country that is open.
    private static string? Suitor(SimState s) => s.Abroad.Partners.Where(p => s.Abroad.IsOpen(s, p.Id)).OrderByDescending(p => ForeignMarkets.Standing(s, p.Id)).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault()?.Id;
    private static string Abroad(SimState s) => Suitor(s) is { } id ? ForeignMarkets.Get(id).Name : "a far court";

    private static readonly Tale[] Tales =
    [
        new("offer", _ => true, "A letter with a crest", "{abroad} has written to {master}: a house, a pension and nobody to answer to. The letter was left open on the table where you would see it.",
            [new("raise", "Pay more than they do (20 akçe a week, for good)", 0, [("ulema", 1), ("koyluler", -1)], (_, m, id) => m.Raise(id, 20)),
             new("gate", "Close the gates to one man (reputation −5, {abroad} −10)", 0, [("yeniceri", 2), ("ulema", -2)], (s, _, _) => { Name(s, -5); Stand(s, -10); }),
             new("go", "Let the master go (the school loses a rank, {abroad} +12)", 0, [("yeniceri", 1), ("ulema", -2)], (s, m, id) => { m.Lose(id); Stand(s, 12); })]),
        new("pupils", _ => true, "Pupils on the stairs", "Sixty young men have come to hear {master}, and there are beds for eleven. The neighbours have begun to count windows.",
            [new("house", "Build them a house (reputation +3)", 7_000, [("loncalar", 2), ("koyluler", -1)], (s, _, _) => Name(s, 3)),
             new("fees", "Let them pay for the lesson (3,000 akçe for you, reputation −1)", 0, [("tuccarlar", 1), ("koyluler", -3)], (s, _, _) => { s.AddTreasury(3_000); Name(s, -1); }),
             new("home", "Only sons of this city ({abroad} −6)", 0, [("koyluler", 2), ("tuccarlar", -1)], (s, _, _) => Stand(s, -6))]),
        new("secret", x => x.Field is "craft" or "sea", "A page is missing", "Somebody has cut one leaf out of the book of {master}, very neatly. On the same evening a ship left for {abroad} without waiting for the tide.",
            [new("chase", "Send the fastest boat after it ({abroad} −5)", 4_000, [("yeniceri", 3), ("tuccarlar", -1)], (s, _, _) => Stand(s, -5)),
             new("sell", "Send the other pages after it, with a bill (9,000 akçe for you, the school loses a rank, {abroad} +6)", 0, [("tuccarlar", 2), ("loncalar", -4)], (s, m, id) => { s.AddTreasury(9_000); m.Lose(id); Stand(s, 6); }),
             new("swear", "Make every pupil swear an oath", 0, [("ulema", 2), ("loncalar", -2)])]),
        new("heresy", x => x.Id is "news" or "gardens" or "pilots" or "hundred", "A sermon about {master}", "The sermon named nobody. It only described the hat. On the way home a stone went through a window of the school.",
            [new("stand", "Sit in the front row of the school yourself (reputation +2)", 0, [("tuccarlar", 1), ("ulema", -5)], (s, _, _) => Name(s, 2)),
             new("trim", "Take some subjects off the list (half a year of work is lost)", 0, [("ulema", 4), ("tuccarlar", -2)], (_, m, id) => m.Ahead(id, -130)),
             new("gift", "Repair the preacher's roof", 5_000, [("ulema", 2), ("koyluler", -1)])]),
        new("quarrel", _ => true, "Two chairs, one lecture", "The best pupil has contradicted {master} in public, and was right. Now there are two lectures at the same hour, and fists on the stairs.",
            [new("two", "Pay for both (12 akçe a week for good, reputation +1)", 0, [("ulema", 1), ("yeniceri", -1)], (s, m, id) => { m.Raise(id, 12); Name(s, 1); }),
             new("young", "Give the pupil the chair (half a year of work is saved, reputation −1)", 0, [("tuccarlar", 1), ("loncalar", -3)], (s, m, id) => { m.Ahead(id, 120); Name(s, -1); }),
             new("old", "Stand by the master", 0, [("ulema", 2), ("tuccarlar", -2)])]),
        new("proof", x => x.Id is "deep" or "watch" or "code" or "piece", "Prove it", "The council has asked what the school is for. {Master} proposes a trial before everybody, on a feast day, with a rope around the square.",
            [new("trial", "Pay for the trial (reputation +4)", 6_000, [("tuccarlar", 2), ("ulema", -1)], (s, _, _) => Name(s, 4)),
             new("book", "Offer the council a book instead", 0, [("ulema", 2), ("yeniceri", -2), ("koyluler", -1)]),
             new("cut", "Cut the pay until they are sure (2,500 akçe for you, half a year of work is lost)", 0, [("tuccarlar", 1), ("loncalar", -2)], (s, m, id) => { m.Ahead(id, -100); s.AddTreasury(2_500); })]),
        new("war", x => x.Id is "piece" or "hundred" or "pilots" or "watch", "A buyer who does not give his name", "He wants what {master} knows, and he pays like a man who buys powder. He asks twice whether the governor has to hear of it.",
            [new("sell", "Sell, and hear nothing (12,000 akçe for you, reputation −4)", 0, [("tuccarlar", 2), ("ulema", -3)], (s, _, _) => { s.AddTreasury(12_000); Name(s, -4); }),
             new("report", "Tell {abroad} (standing +8)", 0, [("yeniceri", 1), ("tuccarlar", -2)], (s, _, _) => Stand(s, 8)),
             new("show", "Show him the door, slowly (reputation +1)", 0, [("ulema", 1), ("yeniceri", -1)], (s, _, _) => Name(s, 1))]),
        new("statue", _ => true, "A statue of a living man", "The pupils have collected for a statue of {master}. It is larger than yours would be. They would like you to unveil it.",
            [new("unveil", "Unveil it, and pay the rest (reputation +2)", 3_000, [("loncalar", 3), ("ulema", -3)], (s, _, _) => Name(s, 2)),
             new("fountain", "Turn it into a fountain", 5_000, [("koyluler", 4), ("loncalar", -1)]),
             new("forbid", "Forbid it", 0, [("ulema", 3), ("loncalar", -3)])]),
    ];

    // Who minds an answer, for the marks of the estates: the target of the command names the card or the school.
    public static (string, int)[] Heard(string target, string choice) => choice == "wait" ? [("ulema", -1)] : choice == "shrink" ? [("ulema", -2), ("yeniceri", 1)]
        : All.FirstOrDefault(x => x.Id == (choice == "" ? target : choice)) is { } m ? m.Felt
        : Tales.FirstOrDefault(t => target.StartsWith(t.Id + ":"))?.Ways.FirstOrDefault(w => w.Id == choice)?.Felt ?? [];

    private string About => Asking.Split(':') is [_, var x] ? x : "";
    private Tale? Story => Tales.FirstOrDefault(t => Asking.StartsWith(t.Id + ":"));
    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    private string Fill(SimState s, string text)
    {
        var master = Of(About).Master;
        return text.Replace("{abroad}", Abroad(s)).Replace("{master}", master).Replace("{Master}", char.ToUpperInvariant(master[0]) + master[1..]);
    }

    public string Title(SimState s) => Story is { } t ? Fill(s, t.Title) : About switch
    {
        "land" => "Nothing left to learn about the land", "craft" => "Nothing left to learn about the crafts", "sea" => "Nothing left to learn about the sea", _ => "Nothing left to learn about the city",
    };
    public string Text(SimState s) => Story is { } t ? Fill(s, t.Text) + $" It concerns {char.ToLowerInvariant(Of(About).Title[0])}{Of(About).Title[1..]}."
        : "The scholars have read every book you could buy them. Now they want to write one, and they do not agree which. Each is a school with three ranks, and to found one closes the other for good. They begin when the other books are read, or sooner if you order it.";

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        if (Story is { } t)
            return [.. t.Ways.Select(w =>
            {
                var sum = Coin(s, w.Cost);
                return new CoffersAnswer(w.Id, Fill(s, w.Label) + (sum > 0 ? FormattableString.Invariant($" ({sum:N0} akçe)") : ""), s.Treasury < sum ? FormattableString.Invariant($"The treasury needs {sum:N0} akçe.") : null);
            })];
        return [.. All.Where(x => x.Field == About).Select(x => new CoffersAnswer(x.Id, $"{x.Title} (each rank: {Effect(x.Id, 1)}. Costs {x.Weekly} akçe a week. A famous one earns {Earns(x.Id)})", Blocker(s, x.Id))), new("wait", "Not yet. They can wait on the council page", null)];
    }

    public void Answer(SimState s, string id)
    {
        if (Answers(s).FirstOrDefault(a => a.Id == id) is not { } answer) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (answer.Blocker is { } why) throw new InvalidOperationException(why);
        var (story, about) = (Story, About);
        (Asking, Deadline) = ("", 0);
        if (story is null)
        {
            if (id == "wait") return;
            // The choice is made; the work begins when the ordinary books are read, or when the governor orders it on the council page.
            var reading = s.Works.Studying != "" || CityWorks.Studies.Any(x => !s.Works.Known.Contains(x.Id));
            Follow(s, id);
            if (reading) Now = "";
            return;
        }
        var way = story.Ways.First(w => w.Id == id);
        s.AddTreasury(-Coin(s, way.Cost));
        way.Do?.Invoke(s, this, about);
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (Now == "" && CityWorks.Studies.All(x => s.Works.Known.Contains(x.Id)))
            Now = Founded.Where(x => x.Value < Ranks && !Resting.Contains(x.Key)).OrderBy(x => Left(x.Key)).ThenBy(x => x.Key, StringComparer.Ordinal).FirstOrDefault().Key ?? "";
        if (Weekly > 0) FiscalObligations.Pay(s, "masters", Weekly); else if (Weekly < 0) s.AddTreasury(-Weekly);
        if (Asking != "")
        {
            // Silence costs no money: the last of the answers that ask for none.
            if (s.Week + 1 >= Deadline) Answer(s, Story?.Ways.Last(w => w.Cost == 0).Id ?? "wait");
            return;
        }
        foreach (var (field, _, _) in CityWorks.Fields)
            if (!Offered.Contains(field) && Learnt(s, field))
            {
                Offered.Add(field);
                if (Founded.Keys.Any(k => Of(k).Field == field)) continue;
                (Asking, Deadline) = ("found:" + field, s.Week + 1 + AnswerWeeks);
                return;
            }
        if (Next == 0 || s.Week < Next) return;
        if (!Rolled) (Dice, Rolled) = (new(s.Random.State ^ 0x5c401UL), true);   // never draws from s.Random
        Next = s.Week + OfferRest + (int)(Dice.NextDouble() * OfferSpread);
        var open = Founded.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).SelectMany(x => Tales.Where(t => t.Id != Last && t.Fits(Of(x.Key))).Select(t => (t.Id, x.Key))).ToArray();
        if (open.Length == 0) return;
        var (tale, school) = open[Math.Min(open.Length - 1, (int)(Dice.NextDouble() * open.Length))];
        (Last, Asking, Deadline) = (tale, $"{tale}:{school}", s.Week + 1 + AnswerWeeks);
    }
}
