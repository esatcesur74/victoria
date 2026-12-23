using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// An answer that belongs to this one matter: what it costs, what it changes and for how long, and who remembers it.
public sealed record CaseWay(string Label, long Money = 0, int Reputation = 0, string Target = "", double Factor = 1, int Weeks = 52, (string Estate, int Points)[]? Felt = null);
// Target and Factor: what the ordinary answer does to the city. It is the price of a bribe taken, the gain of a petition
// granted, the loss while a rumour lives or a suit lies in court. Of narrows the matter to one rumour or one kind of petition,
// Sea to cities on the water (true) or without it (false).
public sealed record Case(string Id, string Title, string Text, CaseWay Way, string Target = "", double Factor = 1, (string Estate, int Points)[]? Felt = null, string Of = "", bool? Sea = null)
{
    public string Kind => Id.Split(':')[0];
}

// Bribes, rumours, lawsuits, petitions of the communities and leaks come back all through a game, and each kind used to
// have a single text. Here every one that comes gets a story of its own out of a deck that is played to the end before
// it is shuffled again. A story decides what is at stake in the fields, the workshops or the trade, and it opens one more
// way out, which no other story has. The systems below (Bribery, Rumours, LawCourts, Communities, CounterIntel) keep their
// rules. In the texts and marks "who" is the estate that offers, "both" are the parties of a suit. A text says {want|wants}: many people or one community.
// Only in games begun with the construction start. All stories and numbers are game assumptions.
public sealed class Cases
{
    public const int Year = 52, Marks = 52;

    public static readonly Case[] All =
    [
        // ---- money under the table: {who} offer {sum} ----
        new("bribe:scales", "A thumb on the scales", "The {who} offer you {sum}. All they ask is that the market inspector looks at the sky while they weigh.",
            new("Weigh their goods yourself, in the open market", -800, 1, Felt: [("who", -3), ("koyluler", 3)]), "trade", .97, [("koyluler", -2)]),
        new("bribe:quay", "The rotten planks", "The {who} offer you {sum} for the contract to mend the landing stage. The planks they mean to use are lying behind the tannery, and one can push a finger into them.",
            new("Give the work to whoever builds it best", -2_500, Target: "trade", Factor: 1.02, Felt: [("who", -2), ("loncalar", 3)]), "trade", .96, [("loncalar", -2)], Sea: true),
        new("bribe:pasture", "A fence in one night", "The {who} have put a fence around the common pasture, and offer you {sum} to have seen it there as long as you can remember.",
            new("Let them rent it, and mend the village wells with the rent", 1_500, Felt: [("who", 1), ("koyluler", -2)]), "harvest", .96, [("koyluler", -5)]),
        new("bribe:cousin", "A cousin who can write", "The {who} offer you {sum} for a seat at the court for a cousin. The cousin can write his name, and is proud of it.",
            new("Let him sit the examination like everybody else", 0, Felt: [("who", -1), ("ulema", 2), ("yeniceri", -1)]), "trade", .98, [("ulema", -4)]),
        new("bribe:fire", "A warehouse burns down empty", "A warehouse of the {who} has burnt to the ground, and it was full, they say. They offer you {sum} to write down that it was lightning. There was not a cloud.",
            new("Ask the night watch, in front of everybody", -500, 2, Felt: [("who", -4), ("tuccarlar", 2)]), "production", .97, [("tuccarlar", -3)]),
        new("bribe:cargo", "One night without guards", "The {who} offer you {sum} for one night without guards at the customs house. They do not say what the boats will bring.",
            new("Let the cargo in, and charge it twice", 3_500, -1, Felt: [("who", -2), ("tuccarlar", -2)]), "trade", .97, [("yeniceri", 1), ("tuccarlar", -2)], Sea: true),
        new("bribe:loom", "The loom that is too good", "A stranger has built a loom that does the work of three. The {who} offer you {sum} to find that his papers are not in order.",
            new("Buy the loom for the city", -3_000, Target: "production", Factor: 1.03, Weeks: 104, Felt: [("who", -2), ("loncalar", -4), ("tuccarlar", 2)]), "production", .97, [("loncalar", 2), ("ulema", -1)]),
        new("bribe:chalk", "White bread", "A mill of the {who} has been mixing chalk into the flour. They offer you {sum}, and remark that nobody has died of it.",
            new("Have a loaf baked from it, and ask them to dinner", 0, 1, Felt: [("who", -5), ("yeniceri", 3)]), "production", .98, [("yeniceri", -5), ("koyluler", -2)]),

        // ---- talk of the town ----
        new("rumour:rusvet", "What the governor's hand is doing", "In every coffee-house somebody knows somebody who has paid you. The sum grows with every table.",
            new("Lay your accounts open in the market", 0, 1, Felt: [("tuccarlar", 2), ("yeniceri", -2)]), "trade", .98, Of: "rusvet"),
        new("rumour:veba", "The ship with the yellow face", "A sailor was carried off a ship with a cloth over his face. By evening it was ten sailors, and by night it was the plague.",
            new("Keep the ship at anchor for forty days", -700, Felt: [("tuccarlar", -3), ("ulema", 2)]), "trade", .96, Of: "veba", Sea: true),
        new("rumour:fever", "The caravan with the yellow face", "A driver was carried off his camel with a cloth over his face. By evening it was ten drivers, and by night it was the plague.",
            new("Keep the caravan outside the walls for forty days", -700, Felt: [("tuccarlar", -3), ("ulema", 2)]), "trade", .96, Of: "veba", Sea: false),
        new("rumour:komplo", "Dinner without the governor", "The notables dined together, and you were not asked. Now the whole city knows what they talked about, except you.",
            new("Invite them all, and seat them by your side", -1_200, Felt: [("yeniceri", 4), ("koyluler", -2)]), "production", .98, Of: "komplo"),
        new("rumour:vergi", "The tax that nobody has seen", "A new tax is coming. Nobody has read the order, but everybody knows the rate, and the good cloth has vanished from the shops.",
            new("Swear in public that there will be none this year", 0, Felt: [("tuccarlar", 2), ("koyluler", 2), ("yeniceri", -4)]), "trade", .97, Of: "vergi"),
        new("rumour:kitlik", "Somebody has counted the sacks", "A porter says that he swept the floor of the granary, and that there was a floor to sweep. Those who can are buying two loaves.",
            new("Sell bread at half price for a week", -1_800, Felt: [("yeniceri", 4), ("tuccarlar", -2)]), "production", .98, Of: "kitlik"),
        new("rumour:define", "Gold under the building site", "They say the diggers have hit an old jar full of gold, and that you had the place closed. Half the workshops are empty, and the hills are full of spades.",
            new("Let them dig, and take a fifth of what they find", 1_500, Target: "production", Factor: .98, Weeks: 13, Felt: [("loncalar", 2), ("ulema", -2)]), "production", .96, Of: "define"),
        new("rumour:azil", "They have already packed your chests", "They say that you will be recalled before the spring. Nobody signs anything with you any more, and two merchants have asked when your furniture will be sold.",
            new("Order a new roof for your house", -1_800, Felt: [("loncalar", 3), ("koyluler", -2)]), "trade", .97, Of: "azil"),
        new("rumour:kuyu", "Something in the well", "A dog drank from the well by the tannery and fell over. The dog has been seen since, but nobody will draw water there, and the works stand dry.",
            new("Drink from the well in front of everybody", 0, 1, Felt: [("koyluler", 2), ("ulema", -1), ("loncalar", 1)]), "production", .97, Of: "kuyu"),
        new("rumour:tercuman", "Your interpreter's new house", "Your interpreter has bought a house with a view of the harbour. They say that three embassies have paid for it, a floor each.",
            new("Send him away", 0, Felt: [("frenk_konsolosluklari", -3), ("tuccarlar", -2), ("yeniceri", 2)]), "trade", .97, Of: "tercuman"),

        // ---- two parties, one property: {a} sue {b}, worth {sum}, the register names {deed} ----
        new("lawsuit:well", "The well between two walls", "The {a} say that the well is theirs, the {b} have it inside their wall. It is worth {sum}. The register names the {deed}. Meanwhile nobody may draw from it.",
            new("Buy it, and open it to everybody", -3_000, Target: "production", Factor: 1.02, Weeks: 104, Felt: [("both", -1), ("koyluler", 3)]), "production", .98),
        new("lawsuit:shed", "The shed on the quay", "The {a} claim a shed worth {sum}, and the {b} have stored their goods in it for years. The register names the {deed}. Until it is settled, the door is sealed.",
            new("Pull it down and make room for the carts", -2_000, Target: "trade", Factor: 1.03, Weeks: 104, Felt: [("both", -3), ("tuccarlar", 2)]), "trade", .97),
        new("lawsuit:oven", "One oven, two bakers", "The {a} built the oven, the {b} have baked in it since the fire. It is worth {sum}, and the register names the {deed}. The oven is cold, and the street is not amused.",
            new("They bake on alternate days, and you eat the first loaf", 0, 1, "production", .99, 26, [("both", -1), ("yeniceri", 2)]), "production", .98, [("yeniceri", -2)]),
        new("lawsuit:ship", "Half a ship", "The {a} own the front half of a ship, the {b} the back half, and one of the halves wants to sail. She is worth {sum}. The register names the {deed}.",
            new("Sell her, and keep a tenth for the trouble", 1_200, Target: "trade", Factor: .98, Felt: [("both", -1), ("koyluler", 1)]), "trade", .98, Sea: true),
        new("lawsuit:garden", "A garden with a grave in it", "The {a} say that the garden was left to them, the {b} show you their grandfather's grave under the fig tree. It is worth {sum}. The register names the {deed}.",
            new("Buy it, and let a school be built around the grave", -3_500, Felt: [("both", -1), ("ulema", 5), ("koyluler", 1)]), "harvest", .98),
        new("lawsuit:yard", "Forty looms in one yard", "The {a} want back a weavers' yard worth {sum} that the {b} have rented to half the street. The register names the {deed}. Forty looms wait to hear who their landlord is.",
            new("Divide it down the middle, loom by loom", 0, Target: "production", Factor: .98, Weeks: 26, Felt: [("both", 1), ("ulema", -3)]), "production", .97, [("loncalar", -2)]),
        new("lawsuit:mill", "The mill that changed sides", "The stream has moved, and now the mill of the {b} stands on the land of the {a}. It is worth {sum}, and the register, which knows nothing of streams, names the {deed}.",
            new("The city takes the mill and pays both a rent", -2_500, Target: "harvest", Factor: 1.03, Weeks: 104, Felt: [("both", -1), ("koyluler", 2)]), "harvest", .97),
        new("lawsuit:chest", "The locked chest", "The {a} left a chest with the {b} twenty years ago. Now it holds stones. They ask for {sum}, the {b} swear that it always held stones, and the note names the {deed}. Every merchant with a deposit is listening.",
            new("Pay it from the treasury, so that a deposit stays a deposit", -1_500, 1, "trade", 1.02, Felt: [("tuccarlar", 4), ("koyluler", -3)]), "trade", .97),

        // ---- the communities ask: {who} ----
        new("community:procession", "A procession through the main street", "{who} {want|wants} to walk through the main street on their feast day, with their own banners and their own elder in front.",
            new("Let them walk, at dawn and without drums", 0, Felt: [("tuccarlar", 1), ("ulema", -1), ("yeniceri", -1)]), Of: Communities.Representation, Felt: [("yeniceri", -3)], Target: "trade", Factor: 1.02),
        new("community:graves", "A place for the dead", "{who} {have|has} no more room to bury their dead. They ask for a field, and for a man of their own who speaks for them in such matters.",
            new("Give them a field outside the walls", -1_200, Felt: [("tuccarlar", 3), ("koyluler", -2)]), Of: Communities.Representation, Target: "harvest", Factor: .99),
        new("community:school", "Children who read from the other side", "{who} {want|wants} a school where their children learn in their own letters, and a master whom you recognise.",
            new("A school, if they learn our letters as well", -2_000, Target: "production", Factor: 1.03, Weeks: 104, Felt: [("tuccarlar", 2), ("ulema", -2)]), Of: Communities.Representation, Target: "production", Factor: 1.02),
        new("community:roof", "The roof of their house of prayer", "The roof of their house of prayer has come down. {who} {want|wants} to build it up again, and they want their elder to sign for it, not you.",
            new("Repair it, not one brick higher than before", 800, Felt: [("loncalar", 2), ("tuccarlar", -1)]), Of: Communities.Representation, Felt: [("loncalar", 2)], Target: "production", Factor: 1.01),
        new("community:market", "Shut on the wrong day", "{who} {keep|keeps} a different day holy from their neighbours. They ask to open their shops when everybody else rests.",
            new("Give them a market of their own on that day", -900, Target: "trade", Factor: 1.03, Weeks: 104, Felt: [("ulema", -4), ("loncalar", -2), ("tuccarlar", 2)]), Of: Communities.Trade, Target: "trade", Factor: 1.02),
        new("community:masters", "The best locksmith is not a master", "{who} {have|has} craftsmen as good as any, and no guild will take them. They ask to work under their own name.",
            new("Let ten of them sit the masters' test", 0, Target: "production", Factor: 1.02, Felt: [("loncalar", -3), ("tuccarlar", 1), ("ulema", 1)]), Of: Communities.Trade, Target: "production", Factor: 1.03),
        new("community:doctor", "A doctor whom nobody may call", "One of them is the best doctor in the city, and half your guests have been to him at night. {who} {ask|asks} that he and others may keep a shop by daylight.",
            new("Let him, if he sees the poor for nothing on Mondays", 0, 1, Felt: [("yeniceri", 3), ("ulema", -3)]), Of: Communities.Trade, Target: "trade", Factor: 1.02),
        new("community:cellars", "Empty cellars, full of water", "{who} {offer|offers} to drain the old cellars near the market, if they may keep their stores in them.",
            new("Let them drain, and rent the cellars out yourself", 2_500, Felt: [("tuccarlar", -2), ("loncalar", 1)]), Of: Communities.Trade, Target: "trade", Factor: 1.03),

        // ---- somebody is talking ----
        new("intel:letter", "Your letter, in another hand", "One of your agents has brought you a copy of a letter. It is your own, written yesterday and sent to nobody.",
            new("Leave a false letter on the desk", -900, Target: "trade", Factor: 1.03, Weeks: 26, Felt: [("frenk_konsolosluklari", -3), ("tuccarlar", 1)])),
        new("intel:map", "The empty place on the shelf", "The map with your roads and warehouses on it is gone. The dust still shows where it lay.",
            new("Have it copied, and sell it to everybody", 2_000, Felt: [("tuccarlar", -5), ("frenk_konsolosluklari", 2)])),
        new("intel:pay", "A clerk with silver buckles", "Someone in your office lives better than you do. Your rivals know your prices before your own ships do.",
            new("Pay the clerks what they are worth", -2_500, Target: "production", Factor: 1.01, Felt: [("ulema", 2), ("koyluler", -1)])),
        new("intel:bid", "One coin more", "For the third time somebody has offered a single coin more than you. Nobody guesses that well.",
            new("Do every deal yourself, on foot and in the open", 0, 1, "trade", .98, 26, [("tuccarlar", -1), ("koyluler", 1)])),
        new("intel:tavern", "Secrets by the jug", "What is decided in your house in the morning is sung in the tavern at night, and the foreign captains buy the wine.",
            new("Close the tavern", 0, Felt: [("yeniceri", -5), ("ulema", 4)])),
        new("intel:cook", "The new cook", "The new cook makes an excellent soup, asks who is coming to dinner, and writes letters to an aunt in another country.",
            new("Eat what the soldiers eat", 0, Felt: [("yeniceri", 3), ("frenk_konsolosluklari", -3), ("tuccarlar", -1)])),
    ];

    public SimRandom Dice { get; set; } = new(61);
    public bool Seeded { get; set; }
    // The matter each kind is about now ("kind" or "rumour:id"), and the key of the card it was dealt to.
    public Dictionary<string, string> Dealt { get; set; } = [];
    public Dictionary<string, string> Card { get; set; } = [];
    // How often each story was told.
    public Dictionary<string, int> Told { get; set; } = [];

    // ---- which story -----------------------------------------------------------------------

    private static IEnumerable<(string Slot, string Key, string Of)> Open(SimState s)
    {
        if (s.Bribes.Pending is { } offer) yield return ("bribe", $"{offer.Id}", "");
        if (s.Law.Pending(s)) yield return ("lawsuit", $"{s.Law.Open!.Id}", "");
        if (s.Communities.Pending is { } ask) yield return ("community", $"{ask.Id}", ask.Kind);
        if (s.Intel.Pending(s)) yield return ("intel", $"{s.Intel.Active!.Id}", "");
        foreach (var r in s.Rumours.Live.Where(r => s.Week < r.Until)) yield return ($"rumour:{r.Id}", $"{r.Started}", r.Id);
    }

    // The story of a waiting matter: "bribe", "lawsuit", "community", "intel" or "rumour:id". Null while it has none.
    public Case? Of(SimState s, string slot) => s.Works.Enabled && !s.GameOver && Dealt.TryGetValue(slot, out var id) && Open(s).Any(o => o.Slot == slot && Card.GetValueOrDefault(slot) == o.Key) ? All.First(c => c.Id == id) : null;

    // After every system that can open a matter has had its week.
    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xca5e5UL); Seeded = true; }   // never draws from s.Random
        foreach (var (slot, key, of) in Open(s).ToList())
        {
            if (Card.GetValueOrDefault(slot) == key) continue;
            var fit = All.Where(c => c.Kind == slot.Split(':')[0] && c.Of == of && (c.Sea is null || c.Sea != s.Works.Inland)).ToList();
            if (fit.Count == 0) continue;
            var least = fit.Min(c => Told.GetValueOrDefault(c.Id));
            fit = [.. fit.Where(c => Told.GetValueOrDefault(c.Id) == least)];
            var story = fit[(int)(Dice.NextDouble() * fit.Count)];
            (Dealt[slot], Card[slot]) = (story.Id, key);
            Told[story.Id] = Told.GetValueOrDefault(story.Id) + 1;
            if (of != "" && slot != "community") Told[slot] = Math.Max(Told.GetValueOrDefault(slot), Told[story.Id]);
        }
        // A rumour weighs on the city as long as it lives, a suit as long as the property lies idle.
        foreach (var r in s.Rumours.Live) if (Of(s, $"rumour:{r.Id}") is { } tale) Weigh(s, tale, r.Until - s.Week);
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("case:rumour:") && s.Rumours.Live.All(r => m.Id != $"case:{Dealt.GetValueOrDefault($"rumour:{r.Id}")}"));
        if (s.Law.Cases.FirstOrDefault(c => c.Stage is "court" or "ruled" or "appeal") is { } suit && Card.GetValueOrDefault("lawsuit") == $"{suit.Id}" && All.First(c => c.Id == Dealt["lawsuit"]) is var idle)
            Weigh(s, idle, Year);
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("case:lawsuit:") && s.Law.Cases.All(c => c.Stage == "final"));
    }

    // ---- what follows ----------------------------------------------------------------------

    private static void Weigh(SimState s, Case c, int weeks)
    {
        s.Modifiers.RemoveAll(m => m.Id == $"case:{c.Id}");
        if (c.Target != "" && weeks > 0) s.Modifiers.Add(new() { Id = $"case:{c.Id}", Target = c.Target, Multiplier = c.Factor, ExpiresWeek = s.Week + weeks });
    }

    private static IEnumerable<string> Whose(SimState s, string part) => part switch
    {
        "who" => s.Bribes.Pending is { } offer ? [offer.Estate] : [],
        "both" => s.Law.Open is { } suit ? [suit.Plaintiff, suit.Defendant] : [],
        _ => s.Works.Local(part) is { Length: > 0 } local && s.Estates.ContainsKey(local) ? [local] : [],
    };

    // Who will remember it, in the estates of this city.
    public static (string Estate, int Points)[] Felt(SimState s, (string Estate, int Points)[]? marks) =>
        [.. (marks ?? []).SelectMany(m => Whose(s, m.Estate).Select(e => (Estate: e, m.Points))).GroupBy(x => x.Estate).Select(g => (g.Key, g.Sum(x => x.Points)))];

    // Called in place of the plain answer, so that the ordinary ways also do what the story says.
    public void Follow(SimState s, string slot, string choice, Action answer)
    {
        var story = Of(s, slot);
        var felt = story is null ? [] : Felt(s, story.Felt);
        answer();
        if (story is null || !Applies(slot, choice)) return;
        Weigh(s, story, Year);
        Remember(s, felt);
    }

    // The answer that brings the story's own effect.
    public static bool Applies(string slot, string choice) => (slot, choice) is ("bribe", "accept") or ("community", "grant") or ("lawsuit", "court");

    private static void Remember(SimState s, (string Estate, int Points)[] felt)
    {
        foreach (var (estate, points) in felt) s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = s.Week + Marks });
    }

    public static long Sum(SimState s, CaseWay w) => (long)Math.Round(w.Money * Math.Clamp(s.Population / 4_000.0, .7, 1.6) / 100) * 100;

    public string? Blocker(SimState s, string slot)
    {
        if (Of(s, slot) is not { } story) return "Nobody is waiting for this answer.";
        var due = -Sum(s, story.Way);
        return due > Math.Max(0, s.Treasury) ? FormattableString.Invariant($"The treasury needs {due:N0} akçe.") : null;
    }

    // The way out that only this story has.
    public void Answer(SimState s, string slot)
    {
        if (Blocker(s, slot) is { } why) throw new InvalidOperationException(why);
        var story = Of(s, slot)!;
        var way = story.Way;
        var felt = Felt(s, way.Felt);
        switch (story.Kind)
        {
            case "bribe": s.Bribes.Settle(s); break;
            case "lawsuit": s.Law.Settle(); break;
            case "community": s.Communities.Settle(s); break;
            case "intel": s.Intel.Settle(s); break;
            default: s.Rumours.Live.RemoveAll(r => r.Id == story.Of); break;
        }
        s.Modifiers.RemoveAll(m => m.Id == $"case:{story.Id}");
        s.AddTreasury(Sum(s, way));
        s.Reputation = Math.Clamp(s.Reputation + way.Reputation, 0, 100);
        s.Modifiers.RemoveAll(m => m.Id == $"way:{story.Id}");
        if (way.Target != "") s.Modifiers.Add(new() { Id = $"way:{story.Id}", Target = way.Target, Multiplier = way.Factor, ExpiresWeek = s.Week + way.Weeks });
        Remember(s, felt);
    }

    // ---- told to the player ----------------------------------------------------------------

    private static string Share(string target, double factor) => FormattableString.Invariant($"{target switch { "harvest" => "harvests", "trade" => "trade", _ => "workshops and fields" }} {(factor < 1 ? "−" : "+")}{Math.Abs(factor - 1) * 100:0}%");

    // What the ordinary answer brings with it.
    public static string Effect(Case c) => c.Target == "" ? "" : c.Kind is "bribe" or "community" ? Share(c.Target, c.Factor) + " for a year" : Share(c.Target, c.Factor);

    public static string Label(SimState s, Case c)
    {
        var way = c.Way;
        var notes = new List<string>();
        if (Sum(s, way) is not 0 and var sum) notes.Add(FormattableString.Invariant($"{Math.Abs(sum):N0} akçe {(sum > 0 ? "for the treasury" : "to pay")}"));
        if (way.Target != "") notes.Add(Share(way.Target, way.Factor) + (way.Weeks >= 104 ? " for two years" : way.Weeks >= 52 ? " for a year" : way.Weeks >= 26 ? " for half a year" : " for a season"));
        if (way.Reputation != 0) notes.Add($"reputation {(way.Reputation < 0 ? "−" : "+")}{Math.Abs(way.Reputation)}");
        return s.Works.Say($"{way.Label} ({(notes.Count == 0 ? "it costs nothing" : string.Join(", ", notes))})");
    }
}
