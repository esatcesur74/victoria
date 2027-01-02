using System.Text.RegularExpressions;
using Sim.Core;

namespace Sim.Economy;

// What differs from city to city in the construction game: who plays which part, what the
// people and places are called.
// The rules, prices and pace are the same everywhere. All numbers are game-balance assumptions.
public sealed record CityStyle(Dictionary<string, string> Parts, (string From, string To)[] Words, string NoSea = "", string[]? Lacks = null, string[]? Rich = null,
    // The capital takes grain from here every year. The other cities are called on for money instead.
    bool Quota = false,
    // How much more than the others: Egypt sent the sultan a caravan of gold every year.
    double Call = 1,
    // The sovereign lives here and sees the bread on the tables.
    bool Capital = false);

public sealed partial class CityWorks
{
    // The rules speak of Izmir's six estates; Parts names the local estate that takes each part.
    private static readonly string[] Own = ["loncalar", "tuccarlar", "ulema", "koyluler", "yeniceri", "frenk_konsolosluklari"];

    public static readonly Dictionary<string, CityStyle> Styles = new()
    {
        ["izmir_1600"] = new(Own.ToDictionary(e => e), [], Lacks: ["hemp_farm"], Rich: ["fig_orchard", "vineyard", "olive_grove_press"], Quota: true),
        // A town of silk and hot springs under a wooded mountain, half a day from its landing place at Mudanya.
        ["bursa_1600"] = new(Own.ToDictionary(e => e),
            [("Boats from", "Caravans from"), ("on your quay", "in your market"), ("on the quay", "in the market"), ("Farmers and fishermen", "Farmers and gardeners"), ("the Aegean", "Anatolia"), ("privileged fleet", "privileged company"),
                ("The first harbour of the Aegean", "The first bazaar of Anatolia"), ("Ships go", "Caravans go"), ("A harbour for", "A bazaar for"), ("Captains quarrel over berths", "Caravans quarrel over rooms"), ("harbour", "bazaar"), ("Izmir", "Bursa")],
            "Bursa has no sea.", ["shipyard", "sailmaker", "saltworks", "cotton_farm", "hemp_farm", "valonia_grove", "tobacco_farm"], ["silk_workshop", "lumberyard", "quarry"]),
        // Wool from the mountains, grain from the plain, and looms that dress the janissaries.
        ["selanik_1600"] = new(Own.ToDictionary(e => e), [("Izmir", "Salonica")], Lacks: ["fig_orchard", "fig_dryer", "valonia_grove", "madder_farm", "hemp_farm"], Rich: ["wheat_farm", "shepherd", "aba_weaver"], Quota: true),
        // The river feeds everybody and nothing on its banks can be built with: Egypt has no forests.
        ["kahire_1600"] = new(Own.ToDictionary(e => e), [("the Aegean", "the Nile"), ("Izmir", "Cairo")],
            Lacks: ["lumberyard", "vineyard", "winery", "raisin_dryer", "molasses_press", "valonia_grove", "madder_farm", "hemp_farm"], Rich: ["wheat_farm", "barley_farm", "cotton_spinner"], Call: 6),
        // The oceans lead here and the king is in Madrid. Salt, oil and shipwrights, but no masts and never enough bread.
        ["lisbon_1600"] = new(new() { ["loncalar"] = "mesteres", ["tuccarlar"] = "contratadores", ["ulema"] = "igreja", ["koyluler"] = "camara", ["yeniceri"] = "ribeira" },
            [("the Porte", "the viceroy"), ("Istanbul", "the viceroy"), ("vakıf", "Misericórdia"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "council"), ("Peasants", "Council"), ("janissaries", "shipyard men"), ("Janissaries", "Shipyard men"),
                ("the empire", "the kingdom"), ("the Aegean", "the Tagus"), ("kadı", "judge"), ("Izmir", "Lisbon")],
            Lacks: ["lumberyard", "cotton_farm", "madder_farm", "valonia_grove", "hemp_farm", "tobacco_farm", "fig_orchard", "fig_dryer", "raisin_dryer", "molasses_press"], Rich: ["saltworks", "olive_grove_press", "shipyard"]),
        // Silk, soap and oil on a river of silver. The hills are bare, the stone comes by sea, and the fleets sail in ships built elsewhere.
        ["seville_1600"] = new(new() { ["loncalar"] = "gremios", ["tuccarlar"] = "cargadores", ["ulema"] = "iglesia", ["koyluler"] = "veinticuatros", ["yeniceri"] = "collaciones" },
            [("the Porte", "the king"), ("Istanbul", "the king"), ("vakıf", "cathedral"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "council"), ("Peasants", "Council"), ("janissaries", "men of the quarters"), ("Janissaries", "Men of the quarters"),
                ("the empire", "Castile"), ("the Aegean", "the Guadalquivir"), ("kadı", "judge"), ("Izmir", "Seville")],
            Lacks: ["lumberyard", "quarry", "shipyard", "cotton_farm", "madder_farm", "valonia_grove", "hemp_farm", "tobacco_farm", "molasses_press"], Rich: ["olive_grove_press", "soapworks", "silk_workshop"]),
        // The stone, the plaster and the wine are at the gates, the bread and the wood come by river, and the king looks out of the Louvre.
        ["paris_1600"] = new(new() { ["loncalar"] = "metiers", ["tuccarlar"] = "merciers", ["ulema"] = "sorbonne", ["koyluler"] = "parlement", ["yeniceri"] = "quartiers" },
            [("Istanbul's", "the king's"), ("the Porte", "the king"), ("Istanbul", "the king"), ("vakıf", "parish"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "men of the Parlement"), ("Peasants", "Men of the Parlement"), ("janissaries", "city militia"), ("Janissaries", "City militia"),
                ("the empire", "the kingdom"), ("the Aegean", "the Seine"), ("kadı", "judge"), ("sultan", "king"), ("Izmir", "Paris")],
            Lacks: ["lumberyard", "shipyard", "sailmaker", "saltworks", "cotton_farm", "madder_farm", "valonia_grove", "tobacco_farm", "fig_orchard", "fig_dryer", "olive_grove_press", "raisin_dryer", "molasses_press"], Rich: ["quarry", "tannery", "vineyard"], Capital: true),
        // The largest city of all. The court eats first, the ships bring the rest.
        ["istanbul_1600"] = new(Own.ToDictionary(e => e), [("Istanbul's", "the palace's"), ("Istanbul", "the palace"), ("the Porte", "the palace"), ("the Aegean", "the empire"), ("Izmir", "Istanbul")],
            Lacks: ["cotton_farm", "madder_farm", "valonia_grove", "hemp_farm", "tobacco_farm", "fig_orchard", "fig_dryer", "lumberyard"], Rich: ["fishing_boat", "tannery", "shipyard"], Call: 3, Capital: true),
        // Woods felled, hills far away, and a river that brings whatever is paid for.
        ["london_1600"] = new(new() { ["loncalar"] = "loncalar", ["tuccarlar"] = "tuccarlar", ["ulema"] = "ruhban", ["koyluler"] = "aldermenler", ["yeniceri"] = "ciraklar" },
            [("the Porte", "the Crown"), ("Istanbul", "the Crown"), ("vakıf", "parish"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("guilds", "livery companies"), ("Guilds", "Livery companies"), ("peasants", "aldermen"), ("Peasants", "Aldermen"), ("janissaries", "apprentices"),
                ("the empire", "the kingdom"), ("the Aegean", "the Thames"), ("kadı", "judge"), ("Izmir", "London")], Lacks: ["cotton_farm", "vineyard", "fig_orchard", "valonia_grove", "madder_farm", "winery", "molasses_press", "raisin_dryer", "fig_dryer", "lumberyard", "quarry"], Rich: ["shepherd", "tannery", "ropewalk"]),
        ["venice_1600"] = new(new() { ["loncalar"] = "arsenale", ["tuccarlar"] = "mercanti", ["ulema"] = "chiesa", ["koyluler"] = "popolani", ["yeniceri"] = "patrizi" },
            [("the Porte", "the Senate"), ("Istanbul", "the Senate"), ("vakıf", "scuola"), ("ulema", "clergy"), ("Ulema", "Church"), ("guild levy", "craft levy"), ("guilds", "arsenal workers"), ("Guilds", "Arsenal workers"), ("peasants", "popolani"), ("Peasants", "Popolani"),
                ("janissaries", "patricians"), ("the empire", "the lagoon"), ("the Aegean", "the Adriatic"), ("kadı", "judge"), ("Izmir", "Venice")], Lacks: ["cotton_farm", "madder_farm", "valonia_grove"], Rich: ["saltworks", "fishing_boat", "shipyard"]),
        ["amsterdam_1600"] = new(new() { ["loncalar"] = "loncalar", ["tuccarlar"] = "tuccarlar", ["ulema"] = "predikanten", ["koyluler"] = "regentler", ["yeniceri"] = "oranjistler" },
            [("the Porte", "the States"), ("Istanbul", "the States"), ("the States needs", "the States need"), ("vakıf", "diaconate"), ("ulema", "preachers"), ("Ulema", "Preachers'"), ("peasants", "regents"), ("Peasants", "Regents"), ("janissaries", "Orangists"),
                ("the empire", "the Republic"), ("the Aegean", "the North Sea"), ("kadı", "judge"), ("Izmir", "Amsterdam")], Lacks: ["cotton_farm", "vineyard", "fig_orchard", "valonia_grove", "quarry", "winery", "molasses_press", "raisin_dryer", "fig_dryer"], Rich: ["shepherd", "cheesemaker", "fishing_boat"]),
        ["isfahan_1600"] = new(new() { ["loncalar"] = "esnaf", ["tuccarlar"] = "kervan", ["ulema"] = "sii_ulema", ["koyluler"] = "saray", ["yeniceri"] = "kizilbas" },
            [("Boats from", "Caravans from"), ("on your quay", "in your market"), ("on the quay", "in the market"), ("Farmers and fishermen", "Farmers and gardeners"), ("the Porte", "the Shah"), ("Istanbul", "the Shah"), ("vakıf", "shrine foundation"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "court"), ("Peasants", "Court"), ("janissaries", "Qizilbash"), ("the empire", "the Safavids"), ("privileged fleet", "privileged company"),
                ("The first harbour of the Aegean", "The first bazaar of the East"), ("Ships go", "Caravans go"), ("A harbour for", "A bazaar for"), ("Captains quarrel over berths", "Caravans quarrel over rooms"), ("harbour", "bazaar"), ("Izmir", "Isfahan")], "Isfahan has no sea.", ["shipyard", "sailmaker", "valonia_grove", "hemp_farm", "lumberyard"], ["madder_farm", "carpet_weaver", "silk_workshop"]),
        // Red stone from the ridge of Fatehpur, indigo at the gates, and the emperor's own workshops inside the fort.
        ["agra_1600"] = new(new() { ["loncalar"] = "karhane", ["tuccarlar"] = "mahajan", ["ulema"] = "sadr", ["koyluler"] = "zemindar", ["yeniceri"] = "mansabdar" },
            [("Istanbul's", "the emperor's"), ("the Porte", "the emperor"), ("Istanbul", "the emperor"), ("vakıf", "endowment"), ("ulema", "scholars"), ("Ulema", "Scholars"), ("guild levy", "workshop levy"), ("guilds", "workshops"), ("Guilds", "Workshops"), ("peasants", "zamindars"), ("Peasants", "Zamindars"),
                ("janissaries", "mansabdars"), ("Janissaries", "Mansabdars"), ("the empire", "Hindustan"), ("the Aegean", "the Yamuna"), ("sultan", "emperor"), ("Izmir", "Agra")],
            "Agra has no sea.", ["shipyard", "sailmaker", "saltworks", "vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "olive_grove_press", "valonia_grove", "madder_farm", "hemp_farm", "lumberyard", "molasses_press"], ["quarry", "carpet_weaver", "wheat_farm"], Capital: true),
        // Marble and coal in the hills, clay at the gates, and rice from a thousand miles away. The emperor lives in the middle of it.
        ["beijing_1600"] = new(new() { ["loncalar"] = "puhang", ["tuccarlar"] = "huiguan", ["ulema"] = "hanlin", ["koyluler"] = "hadim", ["yeniceri"] = "garnizon" },
            [("Istanbul's", "the emperor's"), ("the Porte", "the emperor"), ("Istanbul", "the emperor"), ("vakıf", "charity house"), ("ulema", "scholars"), ("Ulema", "Scholars"), ("guild levy", "craft levy"), ("guilds", "shops"), ("Guilds", "Shops"), ("peasants", "palace eunuchs"), ("Peasants", "Palace eunuchs"),
                ("janissaries", "garrison"), ("Janissaries", "Garrison"), ("coffeehouse", "teahouse"), ("Coffeehouse", "Teahouse"), ("coffee", "tea"), ("Coffee", "Tea"), ("the empire", "the realm"), ("the Aegean", "the Grand Canal"), ("sultan rode through the city", "emperor sent his eunuchs through the city"), ("sultan", "emperor"), ("Izmir", "Beijing")],
            "Beijing has no sea.", ["shipyard", "sailmaker", "saltworks", "lumberyard", "vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "olive_grove_press", "valonia_grove", "madder_farm", "molasses_press"], ["quarry", "brickworks", "charcoal_burner"], Capital: true),
        // Rice and timber down two rivers and an inland sea, roof tiles from the clay of the ridge, copper and iron from the west, and a castle that wants to be fed.
        ["osaka_1600"] = new(new() { ["loncalar"] = "shokunin", ["tuccarlar"] = "senba", ["ulema"] = "jiin", ["koyluler"] = "daimyo", ["yeniceri"] = "hatamoto" },
            [("Istanbul's", "the castle's"), ("the Porte", "the castle"), ("Istanbul", "the castle"), ("vakıf", "temple"), ("ulema", "monks"), ("Ulema", "Monks"), ("guild levy", "craft levy"), ("guilds", "craftsmen"), ("Guilds", "Craftsmen"), ("peasants", "lords' stewards"), ("Peasants", "Lords' stewards"),
                ("janissaries", "samurai of the castle"), ("Janissaries", "Samurai of the castle"), ("coffeehouse", "teahouse"), ("Coffeehouse", "Teahouse"), ("coffee", "tea"), ("Coffee", "Tea"), ("the empire", "the realm"), ("the Aegean", "the Inland Sea"), ("kadı", "magistrate"),
                ("sultan rode through the city in plain clothes and found the ovens cold. There is bread for", "lord of the castle sent a man through the streets, and he found the kettles cold. There are noodles for"), ("sultan rode through the city in plain clothes. The bread was", "lord of the castle sent a man through the streets. The noodles were"),
                ("sultan", "lord of the castle"), ("Bakers cannot bake more bread", "Cooks cannot make more noodles"), ("bread", "noodles"), ("Bread", "Noodles"), ("ovens", "kettles"), ("Izmir", "Osaka")],
            Lacks: ["vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "olive_grove_press", "valonia_grove", "molasses_press", "shepherd", "cheesemaker", "aba_weaver", "quarry"], Rich: ["brickworks", "cotton_farm", "fishing_boat"]),
        // Jungle, coconuts and fish. The rice comes from Java and the cloth from India, and whatever is sold here was grown somewhere else.
        ["malacca_1600"] = new(new() { ["loncalar"] = "jaus", ["tuccarlar"] = "quelins", ["ulema"] = "padroado", ["koyluler"] = "casados", ["yeniceri"] = "soldados" },
            [("Istanbul's", "Goa's"), ("the Porte", "the viceroy"), ("Istanbul", "Goa"), ("vakıf", "Misericórdia"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("guild levy", "craft levy"), ("guilds", "craftsmen"), ("Guilds", "Craftsmen"), ("peasants", "settlers"), ("Peasants", "Settlers"),
                ("janissaries", "soldiers of the fortress"), ("Janissaries", "Soldiers of the fortress"), ("coffeehouse", "betel house"), ("Coffeehouse", "Betel house"), ("coffee", "betel"), ("Coffee", "Betel"), ("the empire", "the Estado da Índia"), ("the Aegean", "the strait"), ("kadı", "judge"),
                ("Bakers cannot bake more bread", "Bakers cannot bake more sago bread"), ("Izmir", "Malacca")],
            Lacks: ["vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "valonia_grove", "madder_farm", "molasses_press", "shepherd", "cheesemaker", "aba_weaver", "cotton_farm", "tobacco_farm"], Rich: ["lumberyard", "olive_grove_press", "fishing_boat"]),
        // Rice, coconuts, abaca and good timber. The craft is Chinese, the silk only passes through.
        ["manila_1600"] = new(new() { ["loncalar"] = "sangley", ["tuccarlar"] = "vecinos", ["ulema"] = "frailes", ["koyluler"] = "principales", ["yeniceri"] = "tercio" },
            [("Istanbul's", "Mexico's"), ("the Porte", "the viceroy in Mexico"), ("Istanbul", "Mexico"), ("vakıf", "Misericordia"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("guild levy", "craft levy"), ("guilds", "Chinese craftsmen"), ("Guilds", "Chinese craftsmen"), ("peasants", "Tagalog chiefs"), ("Peasants", "Tagalog chiefs"),
                ("janissaries", "soldiers"), ("Janissaries", "Soldiers"), ("coffeehouse", "betel house"), ("Coffeehouse", "Betel house"), ("coffee", "betel"), ("Coffee", "Betel"), ("the empire", "the Monarchy"), ("the Aegean", "the islands"), ("kadı", "judge"), ("Izmir", "Manila")],
            Lacks: ["vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "valonia_grove", "madder_farm", "molasses_press", "shepherd", "cheesemaker", "aba_weaver"], Rich: ["lumberyard", "olive_grove_press", "fishing_boat", "brickworks"]),
        // An island in a salt lake, seven thousand feet up. Maize and beams come in by canoe, red stone lies at the gates, salt is scraped from the shore. Wine and oil come from Seville.
        ["mexico_1600"] = new(new() { ["loncalar"] = "agremiados", ["tuccarlar"] = "consulado", ["ulema"] = "mitra", ["koyluler"] = "parcialidades", ["yeniceri"] = "regidores" },
            [("Istanbul's", "Madrid's"), ("the Porte", "the viceroy"), ("Istanbul", "Madrid"), ("vakıf", "convent"), ("ulema", "clergy"), ("Ulema", "Clergy"), ("peasants", "Indian republics"), ("Peasants", "Indian republics"),
                ("janissaries", "councillors"), ("Janissaries", "Councillors"), ("coffeehouse", "chocolate house"), ("Coffeehouse", "Chocolate house"), ("coffee", "chocolate"), ("Coffee", "Chocolate"), ("the empire", "the Monarchy"), ("the Aegean", "the lake"), ("kadı", "judge"), ("Izmir", "Mexico City")],
            Lacks: ["shipyard", "sailmaker", "vineyard", "winery", "raisin_dryer", "fig_dryer", "olive_grove_press", "valonia_grove", "molasses_press"], Rich: ["saltworks", "quarry", "wheat_farm"]),
        // Sand to the north, a river to the south, and mud that turns into walls. Salt, gold and books pass through; grain grows where the flood has been.
        ["timbuktu_1600"] = new(new() { ["loncalar"] = "hayyat", ["tuccarlar"] = "tujjar", ["ulema"] = "sankore", ["koyluler"] = "songhay", ["yeniceri"] = "arma" },
            [("Istanbul's", "the sultan's"), ("the Porte", "the sultan"), ("Istanbul", "Marrakesh"), ("vakıf", "mosque foundation"), ("ulema", "scholars"), ("Ulema", "Scholars"), ("guild levy", "craft levy"), ("guilds", "tailors and masons"), ("Guilds", "Tailors and masons"), ("peasants", "Songhay villages"), ("Peasants", "Songhay villages"),
                ("janissaries", "Arma"), ("Janissaries", "The Arma"), ("coffeehouse", "kola house"), ("Coffeehouse", "Kola house"), ("coffee", "kola"), ("Coffee", "Kola"), ("the empire", "the pashalik"), ("the Aegean", "the Niger"), ("kadı", "qadi"), ("Izmir", "Timbuktu")],
            Lacks: ["shipyard", "sailmaker", "saltworks", "lumberyard", "vineyard", "winery", "raisin_dryer", "fig_orchard", "fig_dryer", "olive_grove_press", "valonia_grove", "madder_farm", "hemp_farm", "molasses_press", "wheat_farm"], Rich: ["shepherd", "brickworks", "fishing_boat"]),
        ["surat_1600"] = new(new() { ["loncalar"] = "dokumaci", ["tuccarlar"] = "tuccar", ["ulema"] = "sarraf", ["koyluler"] = "liman", ["yeniceri"] = "fabrikalar" },
            [("the Porte", "the Emperor"), ("Istanbul", "the Emperor"), ("vakıf", "bankers' house"), ("ulema", "bankers"), ("Ulema", "Bankers'"), ("guild levy", "craft levy"), ("guilds", "weavers"), ("Guilds", "Weavers"), ("peasants", "port officials"), ("Peasants", "Port officials"),
                ("janissaries", "European factories"), ("the empire", "the Mughals"), ("the Aegean", "the Indian Ocean"), ("Izmir", "Surat")], Lacks: ["vineyard", "fig_orchard", "valonia_grove", "hemp_farm", "winery", "molasses_press", "raisin_dryer", "fig_dryer"], Rich: ["cotton_farm", "cotton_spinner", "tobacco_farm"]),
    };

    // The city this game was started in; empty in saves from before the other cities had works.
    public string City { get; set; } = "";
    private CityStyle Style => Styles[City == "" ? "izmir_1600" : City];

    // Istanbul's grain quota and wars press Izmir and Salonica every year. The other cities had no such weight,
    // so an idle governor there kept a perfect name. Their sovereign calls for supplies instead,
    // more each year, forgets old merits, and does not forgive a year without a single order.
    public const long CallBase = 2_000, CallRise = 400, FullChest = 120_000;
    // A sovereign who hears of a full chest asks for a part of it.
    public const double ChestShare = .2;
    public const double CallReputation = 12, FadeFrom = 60, FadeShare = .15;
    private bool Abroad => !Style.Quota;
    // After twenty years the demand grows half as fast: the city does not grow for ever either.
    private static double CallYears(int years) => Math.Max(0, Math.Min(years, 20) + Math.Max(0, years - 20) / 2.0);
    public long SovereignCall(SimState s) => Enabled && Abroad ? (long)((CallBase + CallRise * CallYears(s.Week / 52)) * Style.Call * s.Straits.Call) + (long)(Math.Max(0, s.Treasury - FullChest) * ChestShare) : 0;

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
            // What is there is taken, the rest is owed. An empty chest that already failed to send the
            // yearly share costs the name once, not twice in the same week.
            var paid = Math.Max(0, s.Treasury);
            var missing = call - paid;
            s.AddTreasury(-paid);
            s.DeferredRemittance += missing;
            if (!s.Flags.Contains("remittance_unpaid")) s.Names.By("remittance", () => s.Reputation = Math.Max(0, s.Reputation - CallReputation * missing / call));
            s.Notify(Say(FormattableString.Invariant($"Istanbul called for {call:N0} akçe of supplies and the treasury could pay only {paid:N0}. The rest is owed, and your name suffers.")));
        }
        s.Names.By("fade", () => s.Reputation -= Math.Max(0, s.Reputation - FadeFrom) * FadeShare);
    }

    // In the capital four times a year the sovereign's own bread is compared with that of the street.
    public const int OvenWeeks = 13;
    public const double OvenLow = .6, OvenGood = .95, OvenHarm = 2, OvenPraise = 1;
    public bool AtCourt => Enabled && Style.Capital;
    public static int OvensIn(SimState s) => OvenWeeks - s.Week % OvenWeeks;

    public void StepOvens(SimState s)
    {
        if (!AtCourt || (s.Week + 1) % OvenWeeks != 0 || s.Week + 1 - Began < 2 * OvenWeeks) return;
        var bread = Supply(s, "bread");
        void Felt(string estate, int points) => s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = s.Week + 26 });
        if (bread < OvenLow)
        {
            s.Names.By("ovens", () => s.Reputation = Math.Max(0, s.Reputation - OvenHarm));
            Felt("yeniceri", -4); Felt("koyluler", -2);
            s.Notify(Say(FormattableString.Invariant($"The sultan rode through the city in plain clothes and found the ovens cold. There is bread for {bread * 100:0} of a hundred (reputation −{OvenHarm:0}).")));
        }
        else if (bread >= OvenGood)
        {
            s.Names.By("ovens", () => s.Reputation = Math.Min(100, s.Reputation + OvenPraise));
            Felt("yeniceri", 2);
            s.Notify(Say(FormattableString.Invariant($"The sultan rode through the city in plain clothes. The bread was white and cheap (reputation +{OvenPraise:0}).")));
        }
    }

    // What the land around this city does not bear at all, and what it bears better than others.
    public string[] Lacks => Style.Lacks ?? [];
    public string[] Rich => Style.Rich ?? [];
    public const double RichLand = 1.25;

    // The local estate that takes the part the rules give to one of Izmir's.
    public string Local(string part) => Style.Parts.GetValueOrDefault(part, "");
    public IEnumerable<string> PartsOf(string estate) => Style.Parts.Where(p => p.Value == estate).Select(p => p.Key);

    // The same sentence in the words of this city.
    public string Say(string text)
    {
        foreach (var (from, to) in Style.Words) text = Regex.Replace(text, $@"(?<!\p{{L}}){Regex.Escape(from)}(?!\p{{L}})", to);
        text = text.Replace("the the ", "the ").Replace("The the ", "The ");
        return Regex.Replace(text, @"(^|[.!?] )(\p{Ll})", m => m.Groups[1].Value + m.Groups[2].Value.ToUpperInvariant());
    }
}
