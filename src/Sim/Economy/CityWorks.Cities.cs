using System.Text.RegularExpressions;
using Sim.Core;

namespace Sim.Economy;

// What differs from city to city in the construction game: who plays which part, what the
// people and places are called, and the one trade privilege that can be given only once.
// The rules, prices and pace are the same everywhere. All numbers are game-balance assumptions.
public sealed record CityStyle(Dictionary<string, string> Parts, (string From, string To)[] Words, QuayPath[] Quays, string NoSea = "");

public sealed partial class CityWorks
{
    // The rules speak of Izmir's six estates; Parts names the local estate that takes each part.
    private static readonly string[] Own = ["loncalar", "tuccarlar", "ulema", "koyluler", "yeniceri", "frenk_konsolosluklari"];

    public static readonly Dictionary<string, CityStyle> Styles = new()
    {
        ["izmir_1600"] = new(Own.ToDictionary(e => e), [],
        [
            new("venice", "Give the quay to Venice", "Venetian ships trade more from this week on. The Dutch will never get a berth here.",
                [("venice", 1.25), ("amsterdam", .7)], [("frenk_konsolosluklari", 6), ("loncalar", -4)],
                "Venice", "the consul", "frenk_konsolosluklari", "The Dutch never get a berth in Izmir.", "Give it to Venice"),
            new("amsterdam", "Keep the quay for the Dutch", "Nothing changes until the Dutch arrive in 1612, then they trade far more. Venice is offended at once.",
                [("venice", .85), ("amsterdam", 1.4)], [("tuccarlar", 4), ("frenk_konsolosluklari", -5)],
                "The Dutch", "a merchant who waits for 1612", "tuccarlar", "Venice never gets a berth. You wait twelve years for the gain.", "Keep it for the Dutch"),
            new("local", "Keep the quay for local owners", "Istanbul trade grows and the guilds are content. Both foreign fleets stay small for good.",
                [("istanbul", 1.2), ("venice", .8), ("amsterdam", .8)], [("loncalar", 7), ("frenk_konsolosluklari", -6)],
                "Local owners", "the guild warden", "loncalar", "Neither foreign fleet ever gets a berth.", "Keep it for the city"),
        ]),
        ["venice_1600"] = new(new() { ["loncalar"] = "arsenale", ["tuccarlar"] = "mercanti", ["ulema"] = "chiesa", ["koyluler"] = "popolani", ["yeniceri"] = "patrizi" },
            [("the Porte", "the Senate"), ("Istanbul", "the Senate"), ("vakıf", "scuola"), ("ulema", "clergy"), ("Ulema", "Church"), ("guild levy", "craft levy"), ("guilds", "arsenal workers"), ("Guilds", "Arsenal workers"), ("peasants", "popolani"), ("Peasants", "Popolani"),
                ("janissaries", "patricians"), ("the empire", "the lagoon"), ("the Aegean", "the Adriatic"), ("Izmir", "Venice")],
        [
            new("istanbul", "Give the quay to the Ottoman merchants", "Goods from Istanbul flow in from this week on. The Church will not forgive it, and London sails elsewhere.",
                [("istanbul", 1.25), ("london", .7)], [("mercanti", 6), ("chiesa", -6)],
                "The Ottomans", "a merchant from Istanbul", "mercanti", "English ships never get a berth.", "Give it to the Ottomans"),
            new("london", "Give the quay to the English", "Northern ships carry more and ask for less. The old trade with Istanbul shrinks for good.",
                [("london", 1.35), ("istanbul", .85)], [("popolani", 4), ("patrizi", -6)],
                "The English", "a captain of the Levant Company", "patrizi", "The Ottomans never get a berth.", "Give it to the English"),
            new("local", "Keep the quay for the Arsenal", "Alexandria's convoys grow and the Arsenal has work. Both foreign fleets stay small for good.",
                [("alexandria", 1.25), ("istanbul", .85), ("london", .85)], [("arsenale", 7), ("mercanti", -5)],
                "The Arsenal", "the master of the yards", "arsenale", "Neither foreign fleet ever gets a berth.", "Keep it for the city"),
        ]),
        ["amsterdam_1600"] = new(new() { ["loncalar"] = "loncalar", ["tuccarlar"] = "tuccarlar", ["ulema"] = "predikanten", ["koyluler"] = "regentler", ["yeniceri"] = "oranjistler" },
            [("the Porte", "the States"), ("Istanbul", "the States"), ("vakıf", "diaconate"), ("ulema", "preachers"), ("Ulema", "Preachers'"), ("peasants", "regents"), ("Peasants", "Regents"), ("janissaries", "Orangists"),
                ("the empire", "the Republic"), ("the Aegean", "the North Sea"), ("Izmir", "Amsterdam")],
        [
            new("india", "Give the quay to the East Indiamen", "Ships to India take the best berths. The preachers call it greed, and the Levant trade shrinks.",
                [("india", 1.4), ("istanbul", .8)], [("tuccarlar", 6), ("predikanten", -5)],
                "The East Indiamen", "a director of the Company", "tuccarlar", "The Levant traders never get a berth.", "Give it to the Company"),
            new("istanbul", "Give the quay to the Levant traders", "Istanbul and Venice trade more from this week on. The East Indiamen load elsewhere for good.",
                [("istanbul", 1.25), ("venice", 1.15), ("india", .75)], [("regentler", 5), ("tuccarlar", -5)],
                "The Levant traders", "a regent with a share in it", "regentler", "The East Indiamen never get a berth.", "Give it to the Levant"),
            new("local", "Keep the quay for the guild boats", "Trade with London grows and the guilds are content. Both great fleets stay small for good.",
                [("london", 1.2), ("india", .85), ("istanbul", .85)], [("loncalar", 7), ("tuccarlar", -5)],
                "The guild boats", "the guild warden", "loncalar", "Neither great fleet ever gets a berth.", "Keep it for the city"),
        ]),
        ["isfahan_1600"] = new(new() { ["loncalar"] = "esnaf", ["tuccarlar"] = "kervan", ["ulema"] = "sii_ulema", ["koyluler"] = "saray", ["yeniceri"] = "kizilbas" },
            [("the Porte", "the Shah"), ("Istanbul", "the Shah"), ("vakıf", "shrine foundation"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "court"), ("Peasants", "Court"), ("janissaries", "Qizilbash"), ("the empire", "the Safavids"), ("privileged fleet", "privileged company"),
                ("The first harbour of the Aegean", "The first bazaar of the East"), ("Ships go", "Caravans go"), ("A harbour for", "A bazaar for"), ("Captains quarrel over berths", "Caravans quarrel over rooms"), ("quay", "caravanserai"), ("berth", "place"), ("Izmir", "Isfahan")],
        [
            new("izmir", "Give the caravanserai to the silk road west", "Silk leaves for Izmir faster from this week on. The road to India withers.",
                [("izmir", 1.3), ("india", .75)], [("kervan", 6), ("kizilbas", -5)],
                "The western road", "a merchant of Julfa", "kervan", "The Indian traders never get a place.", "Give it to Julfa"),
            new("india", "Give the caravanserai to the Indian traders", "Cotton and spice come in, and the palace takes its share. The silk road west shrinks for good.",
                [("india", 1.4), ("izmir", .8)], [("saray", 5), ("kervan", -5)],
                "The Indian traders", "their friend at the palace", "saray", "The western road never gets a place.", "Give it to the Indians"),
            new("local", "Keep the caravanserai for the bazaar", "The craftsmen sell to China and are content. Both great roads stay small for good.",
                [("china", 1.3), ("izmir", .85), ("india", .85)], [("esnaf", 7), ("kervan", -5)],
                "The bazaar", "the head of the craftsmen", "esnaf", "Neither great road ever gets a place.", "Keep it for the city"),
        ], "Isfahan has no sea."),
        ["surat_1600"] = new(new() { ["loncalar"] = "dokumaci", ["tuccarlar"] = "tuccar", ["ulema"] = "sarraf", ["koyluler"] = "liman", ["yeniceri"] = "fabrikalar" },
            [("the Porte", "the Emperor"), ("Istanbul", "the Emperor"), ("vakıf", "bankers' house"), ("ulema", "bankers"), ("Ulema", "Bankers'"), ("guild levy", "craft levy"), ("guilds", "weavers"), ("Guilds", "Weavers"), ("peasants", "port officials"), ("Peasants", "Port officials"),
                ("janissaries", "European factories"), ("the empire", "the Mughals"), ("the Aegean", "the Indian Ocean"), ("Izmir", "Surat")],
        [
            new("london", "Give the quay to the English", "English ships trade more from this week on. The Dutch will never get a berth here.",
                [("london", 1.3), ("amsterdam", .7)], [("fabrikalar", 6), ("tuccar", -5)],
                "The English", "the factor of the Company", "fabrikalar", "The Dutch never get a berth in Surat.", "Give it to the English"),
            new("amsterdam", "Give the quay to the Dutch", "Dutch ships trade more from this week on. The English will never get a berth here.",
                [("amsterdam", 1.3), ("london", .7)], [("liman", 5), ("dokumaci", -5)],
                "The Dutch", "the harbour master who favours them", "liman", "The English never get a berth in Surat.", "Give it to the Dutch"),
            new("local", "Keep the quay for the Gujarati owners", "Persia and Alexandria trade grows. Both European fleets stay small for good.",
                [("persia", 1.25), ("alexandria", 1.2), ("london", .8), ("amsterdam", .8)], [("tuccar", 7), ("fabrikalar", -6)],
                "Gujarati owners", "a shipowner of Surat", "tuccar", "Neither European fleet ever gets a berth.", "Keep it for the city"),
        ]),
    };

    // The city this game was started in; empty in saves from before the other cities had works.
    public string City { get; set; } = "";
    private CityStyle Style => Styles[City == "" ? "izmir_1600" : City];
    public QuayPath[] Paths => Style.Quays;

    // Istanbul's grain quota and wars press Izmir every year. The other cities had no such weight,
    // so an idle governor there kept a perfect name. Their sovereign calls for supplies instead,
    // more each year, forgets old merits, and does not forgive a year without a single order.
    public const long CallBase = 2_000, CallRise = 400;
    public const double CallReputation = 12, FadeFrom = 60, FadeShare = .15;
    private bool Abroad => City is not ("" or "izmir_1600");
    public long SovereignCall(SimState s) => Enabled && Abroad ? CallBase + CallRise * Math.Max(0, s.Week / 52) : 0;

    public void StepSovereign(SimState s)
    {
        if (!Abroad) return;
        var call = SovereignCall(s);
        if (s.Treasury >= call)
        {
            s.AddTreasury(-call);
            s.Notify(Say(FormattableString.Invariant($"Istanbul called for supplies. The treasury paid {call:N0} akçe.")));
        }
        else
        {
            s.Reputation = Math.Max(0, s.Reputation - CallReputation);
            s.Notify(Say(FormattableString.Invariant($"Istanbul called for {call:N0} akçe of supplies and the treasury could not pay. Your name suffers.")));
        }
        s.Reputation -= Math.Max(0, s.Reputation - FadeFrom) * FadeShare;
    }

    // The local estate that takes the part the rules give to one of Izmir's.
    public string Local(string part) => Style.Parts.GetValueOrDefault(part, "");
    private IEnumerable<string> PartsOf(string estate) => Style.Parts.Where(p => p.Value == estate).Select(p => p.Key);

    // The same sentence in the words of this city.
    public string Say(string text)
    {
        foreach (var (from, to) in Style.Words) text = Regex.Replace(text, $@"(?<!\p{{L}}){Regex.Escape(from)}(?!\p{{L}})", to);
        text = text.Replace("the the ", "the ").Replace("The the ", "The ");
        return Regex.Replace(text, @"(^|[.!?] )(\p{Ll})", m => m.Groups[1].Value + m.Groups[2].Value.ToUpperInvariant());
    }
}
