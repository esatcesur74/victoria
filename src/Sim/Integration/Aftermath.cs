using Sim.Core;
using Sim.Economy;
using Sim.Trade;

namespace Sim.Integration;

// Money is a sum for a city of ordinary size: positive comes in, negative is paid. Target and Factor stay for good.
public sealed record Outcome(string Id, string Label, long Money = 0, int Reputation = 0, int Countries = 0, string Target = "", double Factor = 1, params (string Estate, int Points)[] Felt);
public sealed record Sequel(string Id, Func<SimState, bool> When, string Title, string Text, Outcome[] Outcomes);

// What was decided once comes back years later. Every great choice of the early years (what the city lives by, the
// great works, the laws, the foundations, a ruined rival, a broken treaty, who paid for the buildings) has a sequel:
// one question, asked once, whose answer stays for good. So the later years of two games differ as much as their
// beginnings did. All stories and numbers are game assumptions.
// A long term has its own price too: people get used to a good governor, and fame above FameRests slowly fades.
public sealed class Aftermath
{
    public const int FirstWeek = 52 * 5, Ripe = 78, Gap = 40, GapSpread = 30, AnswerWeeks = 8;
    public const double LargestCity = 5;
    public const int FameFrom = 52 * 6;
    public const double FameRests = 70, FameFades = .4;

    private static bool Built(SimState s, string id) => s.Works.SiteOf(id) is { DoneWeek: > 0 };
    private static bool Law(SimState s, string id) => s.Works.InForce.ContainsValue(id);
    private static double Paid(SimState s, string funder) => s.Works.Projects.Count(p => p.Done) is >= 10 and var all ? s.Works.Projects.Count(p => p.Done && p.Funder == funder) / (double)all : 0;

    public static readonly Sequel[] Sequels =
    [
        new("granary", s => s.Works.Path == "granary", "The capital has got used to your grain",
            "Years ago you made this city a granary. Now the capital counts on it, and the order for this autumn is twice as large as the last one.",
            [new("give", "Send what they ask", Reputation: 6, Target: "harvest", Factor: .97, Felt: [("koyluler", -5), ("yeniceri", 2)]),
             new("sell", "Send it, for the market price", 9_000, -4, Felt: [("tuccarlar", 4), ("koyluler", -2)]),
             new("refuse", "Our own barns come first", 0, -7, Target: "harvest", Factor: 1.02, Felt: [("koyluler", 6), ("ulema", 1)])]),
        new("workshops", s => s.Works.Path == "workshops", "Nobody can drink from the lower wells",
            "Dyers, tanners and soap boilers came because you called them. What they pour away runs downhill, and the poor live there.",
            [new("drains", "Dig drains to the sea", -9_000, 2, Target: "production", Factor: 1.02, Felt: [("koyluler", 5), ("loncalar", 2)]),
             new("move", "Send the dirty trades out of town", 0, 1, Target: "production", Factor: .97, Felt: [("koyluler", 4), ("ulema", 2), ("loncalar", -6)]),
             new("smoke", "Smoke is the smell of bread", Felt: [("loncalar", 3), ("koyluler", -7), ("ulema", -2)])]),
        new("harbour", s => s.Works.Path == "harbour", "Half the quay speaks another language",
            "You opened the harbour to the world, and part of the world has stayed. The sailors' quarter has its own taverns, its own quarrels and nobody who judges them.",
            [new("judge", "Give them a magistrate of their own", -3_000, 0, 5, Felt: [("frenk_konsolosluklari", 5), ("ulema", -5)]),
             new("tax", "Tax every bed on the quay", 8_000, 0, -3, "trade", .98, [("yeniceri", 3), ("frenk_konsolosluklari", -4)]),
             new("bell", "A bell at night, and the gates are shut", 0, 3, -2, Felt: [("ulema", 4), ("yeniceri", 3), ("tuccarlar", -5)])]),
        new("mole", s => Built(s, "harbour"), "A company wants the best berths",
            "The great work at your gate made this the easiest road for goods. One house of merchants offers a fortune if its goods always go first.",
            [new("lease", "Sign with them", 14_000, 0, -3, "trade", .96, [("tuccarlar", 5), ("loncalar", -4)]),
             new("open", "Who comes first goes first", 0, 1, 3, "trade", 1.02, [("frenk_konsolosluklari", 3), ("tuccarlar", -3)]),
             new("own", "Our own people go first", 0, 0, -6, "production", 1.03, [("loncalar", 6), ("frenk_konsolosluklari", -5)])]),
        new("walls", s => Built(s, "walls"), "The city has grown over its own walls",
            "Houses stand against the bastions, inside and out. The master of the guns says that he can no longer see the road.",
            [new("clear", "Pull the houses down", 0, 2, Target: "corsair_defense", Factor: 1.1, Felt: [("yeniceri", 6), ("koyluler", -7)]),
             new("gate", "Break a new gate and build outside", -8_000, 0, 2, "trade", 1.03, [("tuccarlar", 5), ("koyluler", 3), ("yeniceri", -5)]),
             new("sell", "Sell the ground under the guns", 11_000, -3, Target: "corsair_defense", Factor: .85, Felt: [("tuccarlar", 3), ("yeniceri", -7)])]),
        new("bazaar", s => Built(s, "bazaar"), "The old streets are empty",
            "Everybody buys under the great roof. In the old shopping streets every second shutter stays down, and those shopkeepers had fathers there.",
            [new("rent", "Pay their rent for five years", -8_000, 2, Felt: [("koyluler", 4), ("loncalar", 3), ("tuccarlar", -2)]),
             new("work", "Give the empty shops to workshops", 0, 0, Target: "production", Factor: 1.02, Felt: [("loncalar", 5), ("ulema", -3), ("tuccarlar", -3)]),
             new("homes", "Sell them as houses", 7_000, 0, Felt: [("tuccarlar", 4), ("loncalar", -6)])]),
        new("mills", s => Built(s, "mills"), "Small hands in the great mills",
            "The bell of the mills rings before sunrise, and one in four of those who come is a child. A preacher has written down their names.",
            [new("forbid", "No child before twelve", 0, 4, Target: "production", Factor: .97, Felt: [("koyluler", 5), ("ulema", 5), ("tuccarlar", -6)]),
             new("school", "Half a day of work, half a day of school", -7_000, 3, Felt: [("koyluler", 4), ("ulema", 3), ("tuccarlar", -2)]),
             new("let", "Their parents need the money", 0, -4, Target: "production", Factor: 1.02, Felt: [("tuccarlar", 5), ("ulema", -6), ("koyluler", -3)])]),
        new("waters", s => Built(s, "waters"), "Water in some gardens",
            "The long aqueduct reaches every fountain. Some of it reaches marble basins behind high walls first, and the fields want their part too.",
            [new("pipes", "Sell pipes to those who can pay", 12_000, -2, Target: "harvest", Factor: .97, Felt: [("tuccarlar", 5), ("koyluler", -6)]),
             new("fields", "Lead what is left to the fields", -6_000, 0, Target: "harvest", Factor: 1.04, Felt: [("koyluler", 5), ("loncalar", -2)]),
             new("close", "Break every private pipe", 0, 3, Felt: [("koyluler", 4), ("ulema", 3), ("tuccarlar", -7)])]),
        new("library", s => Built(s, "library"), "A book that should not be read",
            "In the great library lies a book that says the earth moves. Scholars come from abroad to see it. The preachers have come too, with a torch.",
            [new("burn", "Give them the book", 0, 0, -5, Felt: [("koyluler", 2), ("yeniceri", 3), ("ulema", -6), ("frenk_konsolosluklari", -5)]),
             new("lock", "Lock it away and lose the key", 0, -1, Felt: [("ulema", 1), ("frenk_konsolosluklari", -1)]),
             new("copy", "Have it copied and sold", 5_000, -4, 5, Felt: [("frenk_konsolosluklari", 6), ("ulema", 2), ("yeniceri", -5), ("koyluler", -3)])]),
        new("open", s => Law(s, "open"), "The last guild master",
            "Since the trades are open, the guild has no pupils and no money. Its old masters sit in the guild house with their banners and ask what they were for.",
            [new("pension", "Pay them a pension", -7_000, 2, Felt: [("loncalar", 7), ("tuccarlar", -2)]),
             new("inspect", "Let them inspect what others make", 0, 0, 3, "production", .98, [("loncalar", 5), ("tuccarlar", -5)]),
             new("sell", "Sell the guild house", 8_000, -1, Target: "production", Factor: 1.01, Felt: [("tuccarlar", 4), ("loncalar", -8)])]),
        new("estates", s => Law(s, "estates"), "Villages without villagers",
            "The fields have new owners, who need shepherds and not ploughmen. Those who used to live there are camping outside the gate.",
            [new("settle", "Give them work and a street", -6_000, 0, Target: "production", Factor: 1.03, Felt: [("koyluler", 5), ("loncalar", -3)]),
             new("buy", "Buy some of the land back", -12_000, 3, Target: "harvest", Factor: 1.04, Felt: [("koyluler", 8), ("tuccarlar", -4)]),
             new("drive", "Close the gate", 0, -5, Felt: [("tuccarlar", 3), ("yeniceri", 2), ("koyluler", -8)])]),
        new("ruined", s => s.Abroad.Towns.Any(t => t.Fallen), "They come from the harbour you ruined",
            "You took the trade of a neighbour until nothing was left of it. Now its people stand at your gate with their tools and their children.",
            [new("in", "Let them in", 0, 1, Target: "production", Factor: 1.03, Felt: [("tuccarlar", 4), ("loncalar", -4), ("koyluler", -3)]),
             new("help", "Send money, so that they can go home", -9_000, 5, 5, Felt: [("ulema", 5), ("tuccarlar", -3)]),
             new("away", "That is how trade is", 0, -3, -4, Felt: [("yeniceri", 2), ("ulema", -5)])]),
        new("word", s => s.Abroad.Broken.Count > 0, "They remember the broken word",
            "You broke a treaty once. No envoy says it aloud, but every new paper has one page more than before, and somebody must pay for it.",
            [new("pledge", "Leave gold with them as a pledge", -8_000, 2, 7, Felt: [("tuccarlar", 4), ("yeniceri", -2)]),
             new("swear", "Swear in public, before everybody", 0, -4, 4, Felt: [("ulema", 4), ("yeniceri", -4)]),
             new("shrug", "Everybody breaks treaties", 0, 0, -5, "trade", .98, [("yeniceri", 4), ("tuccarlar", -5)])]),
        new("hospital", s => s.Coffers.Has("hospital"), "The sick of three provinces",
            "Your hospital turns nobody away, and the news has travelled. People die on the stairs while they wait for a bed.",
            [new("wing", "Build a second house", -11_000, 5, Felt: [("koyluler", 5), ("ulema", 4)]),
             new("ours", "Only those who live here", 0, -4, Felt: [("koyluler", 1), ("ulema", -4), ("yeniceri", 2)]),
             new("pay", "Whoever can pay lies in front", 7_000, -3, Felt: [("tuccarlar", 4), ("koyluler", -7)])]),
        new("palace", s => s.Coffers.Has("palace"), "A song about your palace",
            "The whole town hums it. It rhymes your name with marble, bread and shame, and the children sing the third verse loudest.",
            [new("garden", "Open the garden to everybody on feast days", -2_000, 2, Felt: [("koyluler", 6), ("yeniceri", -3)]),
             new("singer", "Find the singer", 0, -3, Felt: [("yeniceri", 4), ("koyluler", -7), ("ulema", -2)]),
             new("gold", "Take the gold from the ceilings", 12_000, -6, Felt: [("koyluler", 4), ("tuccarlar", -3)])]),
        new("bank", s => s.Coffers.Has("bank"), "The bank knows everything",
            "Your bank keeps the books of every house in town. A clerk has found out who is about to go under, and asks what to do with it.",
            [new("silence", "A bank says nothing", 0, 3, Felt: [("tuccarlar", 5), ("yeniceri", -2)]),
             new("use", "Buy their houses before they know", 13_000, -5, Felt: [("tuccarlar", -7), ("yeniceri", 2)]),
             new("save", "Lend to them quietly", -7_000, 0, Target: "production", Factor: 1.02, Felt: [("loncalar", 6), ("tuccarlar", 2), ("ulema", -3)])]),
        new("lords", s => Paid(s, "merchants") >= .4, "Four families own half the city",
            "You let the merchants pay for the building, and what they paid for is theirs. At the feast they sat above the judges, and nobody dared to say a word.",
            [new("seat", "Give them a seat in the council", 0, 0, 2, "trade", 1.03, [("tuccarlar", 6), ("loncalar", -5), ("ulema", -3)]),
             new("levy", "One great levy on great houses", 14_000, 0, Target: "trade", Factor: .97, Felt: [("koyluler", 4), ("tuccarlar", -8)]),
             new("marry", "Sit them lower and say nothing", 0, 1, Felt: [("ulema", 3), ("tuccarlar", -3)])]),
        new("pious", s => Paid(s, "vakif") >= .4, "Land that nobody may sell",
            "The endowments built much of this city, and what is endowed pays no tax and can never be sold. Their stewards live very well.",
            [new("audit", "Go through their books", 9_000, 1, Felt: [("tuccarlar", 3), ("ulema", -8)]),
             new("kitchen", "Let them feed the poor for it", 0, 2, Felt: [("koyluler", 6), ("ulema", -2)]),
             new("leave", "What is given to God is given", 0, 0, Target: "production", Factor: .98, Felt: [("ulema", 6), ("tuccarlar", -3)])]),
        new("sums", s => Dues.Of(s)?.Choices.FirstOrDefault(c => c.Id == s.Dues.Rate) is { } due && (due.Now > 0 || due is { Year: > 0 } && (due.Reputation < 0 || due.Countries < 0)), "Somebody has added it up",
            "For years the city has made money beside the ordinary taxes. A clerk has added up all of it, to the last coin. His paper is good, and he would like to know who should read it.",
            [new("show", "Read it aloud and give a part back", -8_000, 6, Felt: [("koyluler", 5), ("tuccarlar", -2)]),
             new("clerk", "Give the clerk a house and a garden", -3_000, 0, Felt: [("tuccarlar", 2), ("ulema", -3)]),
             new("far", "The clerk will like a far village", 0, -5, Felt: [("yeniceri", 2), ("ulema", -5)])]),
        // The sugar of Brazil and the gold of Guinea rested on people who were bought and sold. The books of the time counted them as cargo.
        new("hold", s => s.Abroad.Of("brazil") is not null || s.Abroad.Of("tierra_firme") is not null || s.Abroad.Partners.Any(p => p.Id == "guinea"), "What the ship carries",
            "A ship on her way from Africa to the plantations has put in for water. There are three hundred people chained below her deck, and the captain's book counts them as pieces. What the fleets bring you is dug and cut by people like them, and a friar asks you what you mean to do.",
            [new("forbid", "Close your waters to such ships", 0, -2, -3, "trade", .97, [("tuccarlar", -7), ("ulema", 3), ("yeniceri", -1)]),
             new("free", "Pay the captain, and let these people go free", -9_000, 2, Felt: [("ulema", 4), ("koyluler", 2), ("tuccarlar", -3)]),
             new("silent", "Give her water, and ask nothing", 0, -4, Felt: [("tuccarlar", 3), ("ulema", -5), ("koyluler", -1)])]),
        new("machine", s => s.Works.Known.Count >= 16, "A young man with a drawing",
            "You paid the scholars for years. One of their pupils has drawn a wheel that does the work of twelve men. The twelve men have heard of it.",
            [new("build", "Build it", -6_000, 0, Target: "production", Factor: 1.04, Felt: [("tuccarlar", 5), ("loncalar", -6), ("koyluler", -3)]),
             new("sell", "Sell the drawing abroad", 8_000, 0, 4, Felt: [("frenk_konsolosluklari", 4), ("loncalar", 2), ("ulema", -3)]),
             new("hide", "Put it in a drawer", 0, 0, Felt: [("loncalar", 5), ("tuccarlar", -3), ("ulema", -3)])]),
        .. GrowingPains.Later,
        .. Outskirts.Later,
        .. CrownShops.Later,
        .. Century.Cards,
    ];

    // The week a cause was first seen.
    public Dictionary<string, int> Seen { get; set; } = [];
    // The story and what was answered.
    public Dictionary<string, string> Told { get; set; } = [];
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; } = FirstWeek;
    public bool FameTold { get; set; }

    private static Sequel Of(string id) => Sequels.First(x => x.Id == id);
    public Sequel? Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "" ? Of(Asking) : null;

    public static long Sum(SimState s, Outcome o) => (long)Math.Round(o.Money * Math.Clamp(s.Population / 4_000.0, .7, LargestCity) / 500) * 500;

    // What the answers so far have made of the city.
    public double Factor(string target) => Told.Select(t => Of(t.Key).Outcomes.First(o => o.Id == t.Value)).Where(o => o.Target == target).Aggregate(1.0, (v, o) => v * o.Factor);

    public CoffersAnswer[] Answers(SimState s) => Pending(s) is not { } q ? [] :
        [.. q.Outcomes.Select(o => new CoffersAnswer(o.Id, $"{o.Label} ({Terms(s, o)})", -Sum(s, o) > Math.Max(0, s.Treasury) ? FormattableString.Invariant($"The treasury needs {-Sum(s, o):N0} akçe.") : null))];

    private static string Terms(SimState s, Outcome o)
    {
        var list = new List<string>();
        if (Sum(s, o) is not 0 and var sum) list.Add(FormattableString.Invariant($"{Math.Abs(sum):N0} akçe {(sum > 0 ? "for the treasury" : "to pay")}"));
        if (o.Target != "")
            list.Add($"{o.Target switch { "harvest" => "harvests", "trade" => "trade", "production" => "workshops", _ => "defence at sea" }} {(o.Factor < 1 ? "−" : "+")}{Math.Abs(o.Factor - 1) * 100:0}% for good");
        if (o.Countries != 0) list.Add($"every country {Signed(o.Countries)}");
        if (o.Reputation != 0) list.Add($"reputation {Signed(o.Reputation)}");
        return list.Count == 0 ? "it costs nothing" : string.Join(", ", list);
    }

    private static string Signed(int n) => n < 0 ? $"−{-n}" : $"+{n}";

    public void Answer(SimState s, string id)
    {
        if (Pending(s) is not { } q || Answers(s).FirstOrDefault(a => a.Id == id) is not { } a) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (a.Blocker is { } reason) throw new InvalidOperationException(reason);
        var o = q.Outcomes.First(x => x.Id == id);
        s.AddTreasury(Sum(s, o));
        s.Reputation = Math.Clamp(s.Reputation + o.Reputation, 0, 100);
        if (o.Countries != 0) foreach (var p in s.Abroad.Partners) s.Diplomacy.Adjust(p.Id, o.Countries);
        Told[q.Id] = id;
        (Asking, Deadline) = ("", 0);
    }

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        Fade(s);
        foreach (var x in Sequels) if (!Seen.ContainsKey(x.Id) && x.When(s)) Seen[x.Id] = s.Week;
        if (Asking != "")
        {
            if (s.Week + 1 < Deadline) return;
            // Nobody answered: the city takes the way that costs the treasury nothing.
            var silent = Of(Asking).Outcomes.Last(o => o.Money == 0);
            var command = new PlayerCommand("aftermath", Asking, Choice: silent.Id);
            Answer(s, silent.Id);
            s.Echo.Hear(s, command);
            s.Notify("You gave no answer, and the city found its own.");
            return;
        }
        if (s.Week < s.Works.Began + Next) return;
        // The oldest cause first, so that the answer is heard while people still remember the question.
        var ready = Sequels.Where(x => !Told.ContainsKey(x.Id) && Seen.TryGetValue(x.Id, out var since) && s.Week >= since + Ripe && x.When(s)).OrderBy(x => Seen[x.Id]).FirstOrDefault();
        if (ready is null) return;
        Asking = ready.Id;
        Deadline = s.Week + 1 + AnswerWeeks;
        // Spread without a dice of its own: the same game always asks in the same week.
        Next = s.Week - s.Works.Began + Gap + (int)((s.Random.State >> 7) % GapSpread);
        s.Notify(s.Works.Say($"{ready.Title}."));
    }

    private void Fade(SimState s)
    {
        if (s.Week < s.Works.Began + FameFrom || s.Reputation <= FameRests) return;
        s.Names.By("fade", () => s.Reputation -= (s.Reputation - FameRests) * FameFades / 52);
        if (FameTold) return;
        FameTold = true;
        s.Notify($"The city has got used to you. From now on a reputation above {FameRests:0} fades a little every week, unless you give people something new to talk about.");
    }
}
