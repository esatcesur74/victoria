using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Politics;

namespace Sim.Trade;

// The world outside the city (user decision 2026-12-22): every country sells only so much, and it
// serves the buyer it likes best first. Standing with a country is Diplomacy's influence, so every
// political decision that moves it also moves the city's place in the queue; at the bottom the
// doors close and the trade line with them. Some goods can only come from abroad. Expeditions open
// ports in Africa and Asia: cheaper goods, longer and riskier roads, and an offended rival.
// The countries and the goods are of the period; stocks, prices, odds and moods are game assumptions.
public sealed record Country(string Id, string Name, string People, string Region, int Standing, int Weeks,
    (string Good, double Stock)[] Goods, string[] Rivals, string Enemy = "",
    // For ports an expedition has to find first: its price, its danger and who claims the coast.
    long Outfit = 0, double Danger = 0, string Claims = "",
    // Winter ice stops the sales, and a toll on the way makes everything dearer.
    bool Ice = false, double Toll = 0)
{
    public bool Port => Outfit > 0;
}

public sealed class Lot
{
    public string Good { get; set; } = "";
    public double Stock { get; set; }
    // What each rival asks for at the next sale.
    public Dictionary<string, double> Wants { get; set; } = [];
    // The player's standing order, in quarters of the stock. It is repeated at every sale.
    public int Order { get; set; }
}

public sealed class Partner
{
    public string Id { get; set; } = "";
    public Dictionary<string, double> Rivals { get; set; } = [];
    public List<Lot> Lots { get; set; } = [];
    public int NextSale { get; set; }
    public bool Closed { get; set; }
    public int GiftAfter { get; set; }
    public int WhisperAfter { get; set; }
    public int Found { get; set; }
    // How rich the land turned out to be in each good. Nobody knows before a ship has been there.
    public Dictionary<string, double> Riches { get; set; } = [];
    // Money spent there; halves every year, so it tells who the city leans on now.
    public double Bought { get; set; }
}

public sealed class Freight
{
    public string From { get; set; } = "";
    public string Good { get; set; } = "";
    public double Quantity { get; set; }
    public int Arrives { get; set; }
}

public sealed class Expedition
{
    public string Port { get; set; } = "";
    public int Left { get; set; }
    public int Returns { get; set; }
    public double Danger { get; set; }
}

public sealed class Dispute
{
    public string Id { get; set; } = "";
    public string A { get; set; } = "";
    public string B { get; set; } = "";
    public int Deadline { get; set; }
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed record Mood(string Estate, int Value, int Until);
public sealed record Place(string Name, double Standing, double Wants, double Gets, bool Own);
public sealed record DisputeAnswer(string Id, string Label, string? Blocker);

public sealed partial class ForeignMarkets
{
    public const int SaleWeeks = 13, ShutAt = 10, OpenAt = 20, GiftGain = 7, EnemyCost = 3, GiftRest = 20, WhisperRest = 26, AnswerWeeks = 8, MoodWeeks = 78;
    public const long GiftCost = 700, WhisperCost = 900;
    public const double WhisperOdds = .65, WhisperHarm = 16, LeanShare = .55, LeanPrice = .15, Reexport = .8;
    public const double SeedGain = .2, SeedPerLevel = 1, Charted = .15, CargoLoss = .1;
    public const string Seed = "seed";

    public static readonly Country[] Countries =
    [
        new("istanbul", "The Ottomans", "the Ottomans", "Levant", 50, 3, [("wheat", 900), ("rice", 300), ("copperware", 20), ("coffee", 40), ("hemp", 120)], ["France", "England", "Genoa"], "venice"),
        new("izmir", "The Ottomans", "the Ottomans", "Levant", 45, 6, [("iron", 120), ("tools", 60), ("timber", 200), ("valonia", 60), (Seed, 50), ("paper", 40)], ["France", "England", "Venice"], "india"),
        new("venice", "Venice", "the Venetians", "Europe", 50, 4, [("iron", 90), ("glass", 25), ("paper", 40), ("timber", 160), ("gunpowder", 25), ("silk_cloth", 15)], ["France", "The Empire", "Genoa"], "istanbul"),
        new("marseille", "France", "the French", "Europe", 55, 5, [("wheat", 900), (Seed, 50), ("broadcloth", 20), ("paper", 40), ("dye", 30)], ["Spain", "Genoa", "Venice"], "london"),
        new("london", "England", "the English", "Europe", 45, 9, [("iron", 130), ("tools", 50), ("clay", 60), ("broadcloth", 30), ("gunpowder", 30)], ["France", "Holland", "Spain"], "amsterdam"),
        new("amsterdam", "Holland", "the Dutch", "Europe", 45, 9, [(Seed, 60), ("timber", 250), ("tools", 70), ("hemp", 150), ("sailcloth", 25), ("spices", 25)], ["France", "England", "Venice"], "london"),
        // Masts from the rivers, stone from Gotland: whoever builds on sand buys both here.
        new(Baltic, "The Baltic", "the men of Danzig", "Europe", 40, 12, [("timber", 420), ("hemp", 200), ("iron", 110), ("wheat", 500), ("beeswax", 60), ("stone", 260)], ["Holland", "England", "Spain"], Ice: true, Toll: .15),
        new("alexandria", "Egypt", "the Egyptians", "Africa", 50, 3, [("rice", 400), ("coffee", 50), ("sugar", 30), ("cotton", 300), ("wheat", 500)], ["Venice", "France", "The Ottomans"]),
        new("north_africa", "The Barbary ports", "the Barbary captains", "Africa", 40, 4, [("wheat", 500), ("raw_hides", 80), ("olive_oil", 120), ("wool", 120)], ["France", "England", "Genoa"], "venice"),
        new("persia", "Persia", "the Persians", "Asia", 40, 8, [("raw_silk", 60), ("cotton", 400), ("carpet", 14), ("madder", 60)], ["Venice", "Holland", "India"], "india"),
        new("india", "India", "the Gujaratis", "Asia", 50, 14, [("cotton", 400), ("indigo", 30), ("spices", 25), ("sugar", 30), ("iron", 80)], ["England", "Portugal", "Persia"], "persia"),
        new("china", "China", "the Chinese", "Asia", 40, 24, [("porcelain", 8), ("raw_silk", 60), ("copperware", 20), ("paper", 50)], ["Portugal", "Holland", "Persia"]),
        // Neighbours that only some cities can reach (Reach). The khans fight the Persians for the sultan.
        new("crimea", "The Crimea", "the Tatars", "Europe", 45, 4, [("wheat", 700), ("salt", 260), ("hemp", 160), ("raw_hides", 110), ("beeswax", 50), ("timber", 120)], ["Muscovy", "Poland", "Genoa"], "persia"),
        new("taurus", "The Taurus coast", "the men of Alanya", "Levant", 45, 4, [("timber", 460), ("charcoal", 260), ("iron", 80), ("honey", 60), ("wool", 90)], ["Cyprus", "Syria", "Venice"]),
        new("sennar", "Sennar", "the Funj", "Africa", 40, 14, [("gold", 3), ("ivory", 9), ("raw_hides", 100), ("copperware", 8)], ["The Hejaz", "Abyssinia"]),
        new("newcastle", "The Tyne", "the hostmen of Newcastle", "Europe", 50, 2, [("charcoal", 420), ("salt", 260), ("glass", 14), ("iron", 60)], ["Scotland", "Holland", "Hull"]),
        new("danube", "The Danube lands", "the Wallachians", "Europe", 45, 3, [("wheat", 900), ("timber", 260), ("salt", 200), ("honey", 80), ("beeswax", 70), ("raw_hides", 90)], ["Poland", "The Empire", "Venice"]),
        // The crown's own coast across the ocean. Its mills are worked by enslaved people brought from Africa.
        new("brazil", "Brazil", "the planters of Bahia", "America", 50, 12, [("sugar", 90), ("dye", 45), ("raw_hides", 110), ("tobacco", 60), ("timber", 90)], ["Holland", "France", "England"], "amsterdam"),
        // The two fleets of the Indies: one ladder to Veracruz, one to Cartagena and Portobelo. One voyage a year.
        new("new_spain", "New Spain", "the merchants of Mexico", "America", 55, 22, [("dye", 70), ("indigo", 35), ("raw_hides", 130), ("sugar", 45), ("copperware", 15)], ["Holland", "England", "France"], "amsterdam"),
        new("tierra_firme", "Tierra Firme", "the merchants of Peru", "America", 50, 24, [("gold", 6), ("tobacco", 90), ("raw_hides", 110), ("wool", 90)], ["Holland", "France", "England"], "amsterdam"),
        // Wool, oil and the silver that pays for everything: the linen of Rouen and the fancy goods of Paris go there.
        new("seville", "Spain", "the merchants of Seville", "Europe", 45, 5, [("wool", 260), ("olive_oil", 170), ("raisins", 60), ("indigo", 22), ("raw_hides", 80)], ["England", "Holland", "Genoa"], "amsterdam"),
        // The post under the cliff at Québec. The furs are hunted, cured and brought down by the Innu, the Algonquin and the Huron.
        new("new_france", "New France", "the Innu and the men of Québec", "America", 45, 14, [("raw_hides", 170), ("fish", 260), ("timber", 180)], ["Holland", "England"], "london"),
        // The three roads out of Agra: to the ships, to the kingdoms of the south, and over the snow of the Hindu Kush.
        new("surat", "Surat", "the captains of Surat", "Asia", 55, 6, [("broadcloth", 25), ("spices", 35), ("coffee", 40), ("copperware", 25), ("ivory", 10), ("porcelain", 6)], ["Portugal", "Persia", "England"]),
        new("deccan", "The Deccan", "the sultans of the Deccan", "Asia", 35, 5, [("spices", 30), ("iron", 160), ("cotton_yarn", 60), ("gold", 5), ("hint_cloth", 50)], ["Portugal", "Persia", "The Hejaz"]),
        new("bukhara", "Bukhara", "the Uzbeks", "Asia", 40, 12, [("paper", 60), ("raw_hides", 120), ("raw_silk", 40), ("honey", 50), ("copperware", 12)], ["Muscovy", "Persia", "China"], "persia"),
        // Whom Beijing deals with: the khans who swore peace in 1571, the kingdom that sends an embassy every year, and the only
        // foreigners who may live on the coast. China is the city's own country and has no page.
        new("mongols", "The Mongols", "the khans beyond the wall", "Asia", 45, 3, [("wool", 260), ("raw_hides", 210), ("sheep", 70), ("tallow", 120), ("cheese", 60)], ["Muscovy", "The Oirats", "Tibet"]),
        new("korea", "Korea", "the court at Seoul", "Asia", 55, 7, [("paper", 90), ("raw_hides", 80), ("fish", 220), ("honey", 50), ("gold", 3), ("iron", 150)], ["Japan", "The Jurchens"]),
        new("macao", "Canton and Macau", "the merchants of Canton and the Portuguese", "Asia", 40, 14, [("iron", 160), ("spices", 40), ("glass", 8), ("ivory", 9), ("broadcloth", 20), ("sugar", 70)], ["Japan", "Spain", "Holland"]),
        // Whom Osaka deals with: the black ship of Macau and the Chinese junks at Nagasaki, the island kingdom that the men of
        // Satsuma conquered in 1609, and the court of Siam, whose deer hides came in the shogun's licensed ships until 1635.
        new("kyushu", "Nagasaki", "the captains at Nagasaki", "Asia", 50, 4, [("raw_silk", 70), ("sugar", 60), ("raw_hides", 80), ("spices", 25), ("broadcloth", 15), ("copperware", 9), ("glass", 6)], ["Holland", "China"]),
        new("ryukyu", "The Ryukyus", "the court at Shuri", "Asia", 50, 6, [("sugar", 90), ("porcelain", 6), ("dye", 30), ("paper", 30), ("spices", 15)], ["China", "Holland"]),
        new("siam", "Siam", "the court at Ayutthaya", "Asia", 40, 20, [("raw_hides", 260), ("dye", 60), ("timber", 160), ("spices", 25), ("ivory", 7), ("sugar", 40)], ["Holland", "Portugal", "China"]),
        // Whom Malacca deals with: the ports of Java that feed it, the islands where cloves and nutmeg grow, the cloth towns of the
        // Tamil coast, and the sultans of Johor, whose grandfathers ruled in Malacca. Goa is the crown's own and has no page.
        new("java", "Java", "the lords of Japara and Banten", "Asia", 50, 10, [("rice", 900), ("salt", 260), ("spices", 45), ("timber", 220), ("sugar", 40)], ["Holland", "China", "England"]),
        new("moluccas", "The Moluccas", "the sultans of Ternate and Tidore", "Asia", 40, 20, [("spices", 90), ("beeswax", 60), ("honey", 60), ("wheat", 500)], ["Holland", "Spain", "England"], "amsterdam"),
        new("coromandel", "The Tamil coast", "the merchants of Nagapattinam", "Asia", 50, 12, [("hint_cloth", 60), ("rice", 500), ("cotton", 350), ("iron", 60), ("indigo", 20)], ["Holland", "England", "Persia"]),
        new("johor", "Johor", "the sultan of Johor", "Asia", 35, 3, [("timber", 380), ("wheat", 600), ("fish", 260), ("beeswax", 50), ("gold", 3), ("spices", 25)], ["Holland", "Aceh"]),
        // Whom Manila deals with: the junks of Fujian have China's page and the cloves have the Moluccas'. Japan sends flour, copper and blades
        // until it shuts out the Spaniards in 1624; the sultan of Brunei sends mats, wax and the canes of the forest. New Spain is the crown's own.
        new("japan", "Japan", "the captains of Nagasaki", "Asia", 45, 8, [("wheat", 500), ("copperware", 30), ("tools", 70), ("iron", 110), ("silk_cloth", 12), ("paper", 40)], ["Portugal", "Holland", "China"]),
        new("borneo", "Borneo", "the sultan of Brunei", "Asia", 40, 6, [("beeswax", 80), ("timber", 320), ("spices", 20), ("rice", 300), ("gold", 2)], ["Holland", "Portugal"]),
        // Whom Timbuktu deals with: the oasis that owns half the desert, the kingdom that sells the gold and lost a battle at Djenné in 1599, and
        // the walled towns of the Hausa. Djenné, the salt road and the road to Tuat and Morocco are the pasha's or the sultan's own.
        new("ghadames", "Ghadames", "the elders of Ghadames", "Africa", 50, 14, [("paper", 60), ("glass", 14), ("iron", 110), ("copperware", 18), ("gunpowder", 22), ("broadcloth", 15)], ["Venice", "The Ottomans", "Bornu"]),
        new("mali", "Mali", "the mansa of Mali", "Africa", 35, 8, [("gold", 5), ("timber", 280), ("coffee", 60), ("honey", 80), ("beeswax", 50), ("ivory", 9), ("olive_oil", 90)], ["The Portuguese", "Songhay"]),
        new("hausa", "Hausaland", "the kings of Katsina and Kano", "Africa", 45, 9, [("cotton", 380), ("indigo", 34), ("raw_hides", 130), ("dye", 45), ("tools", 60), ("hemp", 140), ("salt", 120)], ["Bornu", "Kebbi"]),
        // Whom Mexico deals with: the peoples of the north, who fought the silver road for forty years and have kept the peace since the 1590s for
        // meat, cloth and maize; the kingdom of the Itza on its island in the forest, which bent to nobody until 1697; and the Japanese,
        // who came to Acapulco in 1610 and 1614 to ask for a trade of their own. Everything else on its roads is the crown's own.
        new("zacatecas", "The northern peoples", "the captains of the Zacatecos and Guachichiles", "America", 40, 5, [("raw_hides", 210), ("salt", 260), ("honey", 60), ("timber", 180), ("tallow", 110)], ["New Biscay", "The Pueblos"]),
        new("itza", "The Itza", "the lords of the Itza", "America", 35, 10, [("coffee", 60), ("honey", 90), ("beeswax", 70), ("cotton", 320), ("dye", 30)], ["Yucatán", "England"]),
        // Ports somebody has to find first.
        new("mocha", "Mocha", "the men of Mocha", "Arabia", 40, 12, [("coffee", 90), ("spices", 20), ("copperware", 10)], ["Holland", "England"], Outfit: 4_000, Danger: .25, Claims: "istanbul"),
        new("massawa", "Massawa", "the Abyssinians", "Africa", 40, 14, [("ivory", 12), ("raw_hides", 90), ("cotton", 250), ("honey", 60)], ["Portugal", "India"], Outfit: 4_500, Danger: .3, Claims: "alexandria"),
        new("mombasa", "Mombasa", "the Swahili", "Africa", 35, 20, [("ivory", 20), ("timber", 300), ("iron", 120), ("rice", 300)], ["Portugal", "India"], Outfit: 6_500, Danger: .4, Claims: "india"),
        new("guinea", "The Guinea coast", "the Akan", "Africa", 35, 18, [("gold", 9), ("ivory", 15), ("sugar", 50)], ["Portugal", "Holland"], Outfit: 7_000, Danger: .45, Claims: "amsterdam"),
        new("golconda", "Golconda", "the men of Golconda", "Asia", 40, 20, [("iron", 220), ("tools", 90), ("indigo", 50), ("hint_cloth", 60)], ["Holland", "England"], Outfit: 7_500, Danger: .4, Claims: "london"),
        new("bengal", "Bengal", "the Bengalis", "Asia", 40, 22, [("rice", 700), ("raw_silk", 90), ("sugar", 60), ("cotton", 500)], ["Portugal", "Holland"], Outfit: 8_000, Danger: .4, Claims: "india"),
        new("aceh", "Aceh", "the Acehnese", "Asia", 35, 26, [("spices", 70), ("gold", 5), ("timber", 250)], ["Holland", "Portugal"], Outfit: 9_000, Danger: .45, Claims: "amsterdam"),
        new("nagasaki", "Nagasaki", "the Japanese", "Asia", 30, 32, [("copperware", 45), ("silk_cloth", 40), ("porcelain", 16)], ["Holland", "China"], Outfit: 12_000, Danger: .5, Claims: "china"),
    ];

    // Rivals who are countries the city deals with as well.
    private static readonly Dictionary<string, string> Homes = new()
    {
        ["France"] = "marseille", ["England"] = "london", ["Holland"] = "amsterdam", ["Venice"] = "venice", ["Persia"] = "persia",
        ["India"] = "india", ["The Ottomans"] = "istanbul", ["China"] = "china", ["Japan"] = "osaka",
        ["Spain"] = "seville", ["Portugal"] = "lisbon",
    };

    public bool Enabled { get; set; }
    // The player has dealt with the outside at least once.
    public bool Met { get; set; }
    public SimRandom Dice { get; set; } = new();
    public List<Partner> Partners { get; set; } = [];
    public List<Freight> AtSea { get; set; } = [];
    public Expedition? Voyage { get; set; }
    // Ports whose road is known from an expedition that came back empty.
    public List<string> Maps { get; set; } = [];
    public Dispute? Quarrel { get; set; }
    public int NextQuarrel { get; set; }
    // What the last quarrels were about, so that none comes back before the others had their turn.
    public List<string> LastQuarrels { get; set; } = [];
    private const int FirstQuarrels = 5;
    public List<Mood> Moods { get; set; } = [];
    // What the last sales brought, newest first; the page shows them.
    public List<string> Log { get; set; } = [];

    public static Country Get(string id) => Countries.First(c => c.Id == id);
    /// A coast that this city has to look for. Nobody in Osaka needs an expedition to find Nagasaki, and the pilots of Malacca know every harbour from there to Golconda.
    public static bool Unknown(SimState s, Country c) => c.Port && !(s.CityId == "osaka_1600" && c.Id is "nagasaki") && !(s.CityId == "malacca_1600" && c.Id is ("nagasaki" or "aceh" or "bengal" or "golconda")) && !(s.CityId == "manila_1600" && c.Id is "nagasaki");
    public Partner? Of(string id) => Partners.FirstOrDefault(p => p.Id == id);
    public static int Standing(SimState s, string id) => s.Diplomacy.InfluenceWith(id);

    // ---- start -------------------------------------------------------------------------

    public void Open(SimState s)
    {
        Enabled = true;
        Dice = new(unchecked((s.Random.State ^ 0x5ea0f7a11ce5UL) * 0x9e3779b97f4a7c15UL));
        NextQuarrel = s.Week + 38;
        var home = CityProfiles.Local(Embargo.Domestic, s.Defs.City) ?? [];
        foreach (var c in Countries.Where(c => !c.Port && !home.Contains(c.Id) && s.Routes.Any(r => r.Id == c.Id)))
        {
            s.Diplomacy.Influence[c.Id] = c.Standing;
            Add(s, c, Partners.Count);
        }
        Widen(s);
    }

    private void Add(SimState s, Country c, int place)
    {
        var p = new Partner { Id = c.Id, Found = s.Week, NextSale = s.Week + 6 + place * 3 % SaleWeeks };
        var own = s.CityId.Split('_')[0];
        foreach (var r in c.Rivals.Where(r => Homes.GetValueOrDefault(r) is not { } home || home != own && !(home == "istanbul" && own == "izmir") && !(home == "marseille" && own == "paris") && !(home == "india" && own == "agra") && !(home == "china" && own == "beijing") && !(home == "lisbon" && own == "malacca") && !(home == "seville" && own is "manila" or "mexico")).Take(c.Port ? 1 : 3)) p.Rivals[r] = Base(c, r);
        if (c.Port) foreach (var (good, _) in c.Goods) p.Riches[good] = .5 + 1.2 * Dice.NextDouble();
        Partners.Add(p);
        Stock(s, p);
    }

    // The first rival on the list is the country's oldest friend.
    private double Base(Country c, string rival) => TownNamed(rival) is { } town ? town.Weight : c.Port ? 45 : 66 - 11 * Array.IndexOf(c.Rivals, rival);

    private void Stock(SimState s, Partner p)
    {
        var size = Math.Max(1, s.Population / 2_500.0);
        foreach (var (good, stock) in Get(p.Id).Goods)
        {
            if (s.Defs.Goods.TryGetValue(good, out var g) && s.Year < g.AvailableFrom) continue;
            var lot = p.Lots.FirstOrDefault(l => l.Good == good);
            if (lot is null) p.Lots.Add(lot = new() { Good = good });
            lot.Stock = Math.Round(Math.Max(1, stock * size * p.Riches.GetValueOrDefault(good, 1) * (.6 + .8 * Dice.NextDouble())));
            if (HoldingIn(p.Id) is { } held && held.Good == good) Fill(held, p);
            lot.Wants = p.Rivals.Keys.ToDictionary(r => r, r => Math.Round(lot.Stock * (.35 + .4 * Dice.NextDouble()) * (TownNamed(r) is { } town ? s.Week < town.TruceUntil ? .25 : .5 : 1)));
        }
    }

    // ---- the queue ---------------------------------------------------------------------

    public bool IsOpen(SimState s, string id) => Of(id) is { Closed: false } && !s.Embargo.Bans.Any(b => b.Route == id) &&
        (s.Routes.FirstOrDefault(r => r.Id == id) is not { } r || TradeSystem.IsOpen(s, r));

    public string? Shut(SimState s, string id) => Of(id) is not { } p ? "Nobody has sailed there yet."
        : p.Closed ? $"{Get(id).Name} has closed its doors to the city."
        : s.Embargo.Bans.Any(b => b.Route == id) ? "The city itself has an embargo on this trade."
        : s.Routes.FirstOrDefault(r => r.Id == id) is { } r && !TradeSystem.IsOpen(s, r)
            ? s.Year < r.OpensYear ? FormattableString.Invariant($"Their ships come only from {r.OpensYear} on.") : "War has closed the road." : null;

    // Who is served, in what order, and what is left for whom.
    public List<Place> Queue(SimState s, string id, string good)
    {
        var p = Of(id)!;
        var lot = p.Lots.First(l => l.Good == good);
        var kept = Math.Min(lot.Stock * lot.Order / 4, lot.Stock * KeptShare(id));
        var left = lot.Stock - kept;
        var list = new List<Place>();
        foreach (var (name, standing, wants, own) in lot.Wants.Select(w => (w.Key, p.Rivals.GetValueOrDefault(w.Key), w.Value, false))
            .Append(("You", (double)Standing(s, id), lot.Stock * lot.Order / 4, true)).OrderByDescending(x => x.Item2).ThenBy(x => x.Item4 ? 0 : 1))
        {
            // What a treaty keeps for the city nobody else can take.
            var gets = Math.Min(left, own ? wants - kept : wants);
            left -= gets;
            if (own) gets += kept;
            list.Add(new(name, standing, wants, gets, own));
        }
        return list;
    }

    public int Rank(SimState s, string id) => 1 + Of(id)!.Rivals.Values.Count(r => r > Standing(s, id));

    // The share of the city's foreign spending that goes to this country.
    public double Leaning(string id) => Partners.Sum(p => p.Bought) is var all and > 3_000 ? Of(id)!.Bought / all : 0;

    public double Price(SimState s, string id, string good)
    {
        var c = Get(id);
        var basis = good == Seed ? 14 : s.Defs.Goods[good].BasePrice;
        // A country that knows the city has nobody else asks for more.
        // Where the ships cannot come in, boats carry everything ashore, and somebody pays the boatmen.
        return basis * (2 - s.Ground.Factor(s, "trade")) * s.Dues.Price(s) * (c.Port ? .6 : 1.2) * (1.25 - .5 * Standing(s, id) / 100) * (Leaning(id) > LeanShare ? 1 + LeanPrice : 1) * (1 + (PactWith(id)?.Kind == "open" ? 0 : c.Toll)) * (PactWith(id)?.Kind == "supply" ? 1 - SupplyDiscount : 1) / s.CurrencyValue;
    }

    // The merchants' own trade on the country's line follows the same standing.
    public double LineFactor(SimState s, string route) => !Enabled || Of(route) is not { } p ? 1 : p.Closed ? 0 : (.7 + .006 * Standing(s, route)) * (PactWith(route)?.Kind == "open" ? 1 + OpenGain : 1) * TownsOn(route);

    // True when a standing order or a ship under way will bring the good.
    public bool Coming(string good) => AtSea.Any(f => f.Good == good) || Partners.Any(p => !p.Closed && p.Lots.Any(l => l.Good == good && l.Order > 0));

    public IEnumerable<string> SellersOf(string good) => Partners.Where(p => p.Lots.Any(l => l.Good == good)).Select(p => p.Id);

    private void Sale(SimState s, Partner p)
    {
        var c = Get(p.Id);
        p.NextSale = Thaw(c, s.Week + 1 + SaleWeeks);
        var spent = p.Bought;
        Deliver(s, p);
        if (IsOpen(s, p.Id))
        {
            var bought = new List<string>();
            foreach (var lot in p.Lots.Where(l => l.Order > 0))
            {
                var me = Queue(s, p.Id, lot.Good).First(x => x.Own);
                var price = Price(s, p.Id, lot.Good);
                var quantity = Math.Min(me.Gets * s.Ground.Factor(s, "trade"), Math.Max(0, s.Treasury) / price);
                if (me.Gets > 0 && Math.Max(0, s.Treasury) / price < me.Gets * .9)
                {
                    s.Diplomacy.Adjust(p.Id, -4);
                    s.Notify($"The treasury could not pay for the {Word(lot.Good)} it ordered from {c.People}. They remember it.");
                }
                if (quantity < .5) { if (me.Gets < .5) bought.Add($"{Word(lot.Good)}: nothing left"); continue; }
                s.AddTreasury(-quantity * price);
                p.Bought += quantity * price;
                AtSea.Add(new() { From = p.Id, Good = lot.Good, Quantity = quantity, Arrives = s.Week + 1 + c.Weeks });
                bought.Add(FormattableString.Invariant($"{quantity:0} {Word(lot.Good)} of {me.Wants:0} asked"));
            }
            if (bought.Count > 0)
            {
                // A steady customer is a welcome one.
                s.Diplomacy.Adjust(p.Id, 1);
                Log.Insert(0, $"{c.Name}: {string.Join(", ", bought)}.");
                if (Log.Count > 8) Log.RemoveAt(8);
                s.Notify($"The sale in {c.Name}. {string.Join(", ", bought)}.");
            }
        }
        Honour(s, p, p.Bought - spent);
        foreach (var r in p.Rivals.Keys.ToArray())
            p.Rivals[r] = Math.Clamp(p.Rivals[r] + (Base(c, r) - p.Rivals[r]) * .15 + (Dice.NextDouble() - .5) * 8
                // A rival who has lost his place sends presents of his own.
                + (p.Rivals[r] < Standing(s, p.Id) ? 2.5 : 0), 5, 95);
        // Others hear of a new port sooner or later.
        if (c.Port && p.Rivals.Keys.Count(c.Rivals.Contains) < c.Rivals.Length && s.Week - p.Found > 52 * 5)
        {
            var name = c.Rivals.First(r => !p.Rivals.ContainsKey(r));
            p.Rivals[name] = Base(c, name);
            s.Notify($"{name} has found the way to {c.Name}. There is one more buyer there now.");
        }
        Stock(s, p);
    }

    // ---- what the player does ----------------------------------------------------------

    public static long Gift(SimState s) => GiftCost + 50 * (s.Week / 52);

    // The better friends are, the less a present says.
    public static int GiftWorth(SimState s, string id) => Math.Clamp((int)Math.Round(GiftGain * (110 - Standing(s, id)) / 60.0), 1, GiftGain);

    public string? Blocker(SimState s, string id, string action, int value = 0)
    {
        if (!Enabled || s.GameOver) return "There is no foreign trade in this game.";
        var kind = action.Split(':')[0];
        var what = action.Contains(':') ? action[(action.IndexOf(':') + 1)..] : "";
        if (kind == "call") return CallBlocker(s, what);
        if (kind == "answer") return Answers(s).FirstOrDefault(a => a.Id == what) is not { } a ? "Nobody is waiting for this answer." : a.Blocker;
        if (Countries.All(c => c.Id != id)) return "Unknown country.";
        if (kind == "sail")
            return !Unknown(s, Get(id)) ? "The way there is known." : Of(id) is not null ? "This port is already open."
                : Voyage is not null ? "The city can send out one expedition at a time."
                : what is not ("small" or "strong") ? "Unknown choice."
                : s.Treasury < Outfit(id, what) ? FormattableString.Invariant($"The treasury needs {Outfit(id, what):N0} akçe.") : null;
        if (Of(id) is not { } p) return "Nobody has sailed there yet.";
        return kind switch
        {
            "hold" => HoldBlocker(s, id, what),
            "bring" or "vend" or "calm" or "brave" or "quit" => TenureBlocker(s, kind, id),
            "tale" => TaleBlocker(s, what),
            "pact" => PactBlocker(s, id, what),
            "unpact" => PactWith(id) is null ? "There is no treaty to end." : null,
            "gift" => s.Week < p.GiftAfter ? $"They have just had a gift. Wait {p.GiftAfter - s.Week} weeks." : s.Treasury < Gift(s) ? FormattableString.Invariant($"The treasury needs {Gift(s):N0} akçe.") : null,
            "whisper" => !p.Rivals.ContainsKey(what) ? "Unknown rival." : s.Week < p.WhisperAfter ? $"Your man there must lie low for {p.WhisperAfter - s.Week} weeks."
                : s.Treasury < WhisperCost ? FormattableString.Invariant($"The treasury needs {WhisperCost:N0} akçe.") : null,
            "order" => p.Lots.All(l => l.Good != what) ? "They do not sell this." : value is < 0 or > 4 ? "An order is between nothing and the whole stock." : null,
            _ => "Unknown choice.",
        };
    }

    public void Act(SimState s, string id, string action, int value)
    {
        if (Blocker(s, id, action, value) is { } reason) throw new InvalidOperationException(reason);
        Met = true;
        var what = action.Contains(':') ? action[(action.IndexOf(':') + 1)..] : "";
        switch (action.Split(':')[0])
        {
            case "answer": Settle(s, what); break;
            case "call": AnswerCall(s, what); break;
            case "hold": Hold(s, id, what); break;
            case "bring" or "vend" or "calm" or "brave" or "quit": Tenure(s, action.Split(':')[0], id); break;
            case "tale": Tell(s, what.Split(':')[1]); break;
            case "pact": Sign(s, id, what); break;
            case "unpact": Break(s, PactWith(id)!); break;
            case "sail": Sail(s, id, what); break;
            case "order": Of(id)!.Lots.First(l => l.Good == what).Order = value; break;
            case "gift":
                s.AddTreasury(-Gift(s));
                Of(id)!.GiftAfter = s.Week + GiftRest;
                Please(s, id, GiftWorth(s, id));
                break;
            case "whisper":
                s.AddTreasury(-WhisperCost);
                Of(id)!.WhisperAfter = s.Week + WhisperRest;
                if (Dice.NextDouble() < WhisperOdds)
                {
                    Of(id)!.Rivals[what] = Math.Max(5, Of(id)!.Rivals[what] - WhisperHarm);
                    s.Notify($"Your man in {Get(id).Name} did his work. {what} is trusted less there.");
                }
                else
                {
                    s.Diplomacy.Adjust(id, -4);
                    if (Homes.TryGetValue(what, out var home) && Of(home) is not null) s.Diplomacy.Adjust(home, -10);
                    s.Notify($"Your man in {Get(id).Name} was found out. {what} knows who sent him.");
                }
                break;
        }
        Doors(s);
    }

    // What pleases one country displeases its enemy.
    public void Please(SimState s, string id, int gain)
    {
        s.Diplomacy.Adjust(id, gain);
        if (gain > 0 && Get(id).Enemy is { Length: > 0 } enemy && Of(enemy) is not null) s.Diplomacy.Adjust(enemy, -EnemyCost);
    }

    public void Everyone(SimState s, int change) { foreach (var p in Partners) s.Diplomacy.Adjust(p.Id, change); }

    // ---- expeditions -------------------------------------------------------------------

    public static long Outfit(string port, string size) => size == "strong" ? Get(port).Outfit * 9 / 5 : Get(port).Outfit;

    // Good ships, rope and powder bring men home. So does a map from an earlier try.
    public double DangerOf(SimState s, string port, string size)
    {
        var ready = (s.Works.CareOf("use:sailcloth") + s.Works.CareOf("use:rope") + s.Works.CareOf("use:gunpowder")) / 3;
        var plain = Get(port).Danger - (Pacts.Any(p => p.Kind == "brothers") ? BrotherSafety : 0) - (size == "strong" ? .15 : 0) - .15 * ready - (Maps.Contains(port) ? Charted : 0);
        return Math.Clamp(plain * (s.Works.Known.Contains("charts") ? 1 - Economy.CityWorks.ChartGain : 1), .05, .9);
    }

    public static int VoyageWeeks(string port) => Get(port).Weeks * 2 + 4;

    private void Sail(SimState s, string port, string size)
    {
        s.AddTreasury(-Outfit(port, size));
        Voyage = new() { Port = port, Left = s.Week, Returns = s.Week + VoyageWeeks(port), Danger = DangerOf(s, port, size) };
        s.Notify($"An expedition has left for {Get(port).Name}. It is expected back in {VoyageWeeks(port)} weeks.");
    }

    private void Land(SimState s, Expedition e)
    {
        var c = Get(e.Port);
        Voyage = null;
        if (Dice.NextDouble() < e.Danger)
        {
            // Half of the lost expeditions still send back a map.
            var map = Dice.NextDouble() < .5 && !Maps.Contains(c.Id);
            if (map) Maps.Add(c.Id);
            s.Reputation = Math.Max(0, s.Reputation - 3);
            Feel(s, "tuccarlar", -5);
            s.Notify($"The expedition to {c.Name} is lost." + (map ? " One boat came back with a map, so the next try is safer." : ""));
            return;
        }
        s.Diplomacy.Influence[c.Id] = c.Standing;
        Add(s, c, 0);
        FiscalObligations.Recover(s, 4);
        Feel(s, "tuccarlar", 6);
        var offended = Of(c.Claims) is not null;
        if (offended) s.Diplomacy.Adjust(c.Claims, -8);
        s.Notify($"The expedition has reached {c.Name}. The port is open to the city. Its land is richest in {Word(Of(c.Id)!.Riches.MaxBy(x => x.Value).Key)}, and its goods are cheap." + (offended ? $" {Get(c.Claims).Name} calls that coast its own and is angry." : ""));
    }

    // ---- quarrels: every one of them pleases somebody and offends somebody ---------------

    private static readonly string[] Kinds = ["berth", "refuge", "cargo", "duty", "hunger", "prize", "map", "masters"];

    public Dispute? Pending(SimState s) => Enabled && !s.GameOver ? Quarrel : null;

    private void Raise(SimState s)
    {
        var open = Partners.Where(p => IsOpen(s, p.Id) && !Get(p.Id).Port).Select(p => p.Id).ToArray();
        NextQuarrel = s.Week + 30 + (int)(Dice.NextDouble() * 20);
        if (open.Length < 2) return;
        var a = open[(int)(Dice.NextDouble() * open.Length)];
        var b = Get(a).Enemy is { Length: > 0 } enemy && open.Contains(enemy) ? enemy : open.Where(x => x != a).ElementAt((int)(Dice.NextDouble() * (open.Length - 1)));
        // The rarer quarrels begin after some years.
        var kind = Deal([.. Kinds.Take(s.Week < 52 * 5 ? FirstQuarrels : Kinds.Length), .. Ripe(s, LateQuarrels)], LastQuarrels, Dice.NextDouble());
        var (first, second) = (Get(a).People, Get(b).People);
        var (title, text) = LateOf(LateQuarrels, kind) is { } late ? (late.Title, Fill(late.Text, first, second)) : kind switch
        {
            "berth" => ("Two traders, one storehouse", $"Traders of {first} and {second} claim the same storehouse. Both have papers, and both wait for your word."),
            "refuge" => ("A hunted captain asks for shelter", $"A captain of {first} has fled into the city. Armed men of {second} stand outside and demand him."),
            "cargo" => ("Powder under the wool", $"Your customs men found hidden gunpowder among goods of {first}. It was meant for the enemies of {second}."),
            "duty" => ("They want lower customs", $"An envoy of {first} asks for lower customs for two years. {Upper(second)} are watching what you say."),
            "prize" => ("A stolen ship at your quay", $"A captain of {second} is selling a ship and its cargo, cheap. The paint is fresh, and under it stands a name in the letters of {first}."),
            "map" => ("A map of your harbour", $"A guest of {first} was found with a map of your harbour, every gun marked on it. An agent of {second} whispered where to look."),
            "masters" => ("Masters who ran away", $"Three glass and cloth masters of {first} have come by night. At home they would hang for it. {Upper(second)} offer them twice what you could pay."),
            _ => ("Hunger abroad", $"The harvest of {first} has failed and they ask to buy your grain. {Upper(second)} would rather see them starve."),
        };
        Quarrel = new() { Id = kind, A = a, B = b, Deadline = s.Week + AnswerWeeks, Title = title, Text = text };
        s.Notify(title + ".");
    }

    public DisputeAnswer[] Answers(SimState s)
    {
        if (Pending(s) is not { } q) return [];
        var (a, b) = (Get(q.A).Name, Get(q.B).Name);
        var merchants = Who(s, "tuccarlar"); var judges = Who(s, "ulema"); var guards = Who(s, "yeniceri"); var farmers = Who(s, "koyluler");
        DisputeAnswer[] all = LateOf(LateQuarrels, q.Id) is { } late ? [.. late.Answers.Select(x => Offer(s, x, Get(q.A), Get(q.B), ""))] : q.Id switch
        {
            "berth" => [new("a", $"Give it to {a} ({a} +8, {b} −10)", null), new("b", $"Give it to {b} ({b} +8, {a} −10)", null), new("none", $"Let the judge decide (both −2, {judges} +3)", null)],
            "refuge" => [new("a", $"Protect him ({a} +10, {b} −12, {guards} +3)", null), new("b", $"Hand him over ({b} +8, {a} −14, {merchants} −4)", null), new("none", $"Let him slip away at night ({a} +2, {b} −4, reputation −2)", null)],
            "cargo" => [new("a", $"Look away ({a} +6, {b} −6, reputation −3)", null), new("b", $"Take it and fine them (1,500 akçe for the treasury, {a} −9, {b} +4)", null), new("none", $"Send it back quietly ({a} −2, {b} −3)", null)],
            "duty" => [new("a", $"Grant it ({a} +12, {b} −5, their trade +10%, {merchants} −5)", null), new("b", $"Refuse ({a} −6, {merchants} +2)", null), new("none", $"Offer a gift instead (600 akçe, {a} +4)", s.Treasury < 600 ? "The treasury needs 600 akçe." : null)],
            "prize" => [new("a", $"Give the ship back ({a} +9, {b} −7)", null), new("b", $"Take it and sell the cargo (3,000 akçe for the treasury, {a} −11, {b} +5, reputation −2)", null), new("none", $"Send it on to the next port ({a} −3, {b} −1)", null)],
            "map" => [new("a", $"Give him back his hat and let him go ({a} +7, {b} −4, {guards} −4)", null), new("b", $"Hang him on the quay ({a} −13, {b} +6, {guards} +4)", null), new("none", $"Send him home with a wrong map ({a} −3, {judges} −1, {guards} +2)", null)],
            "masters" => [new("a", $"Hand them back ({a} +10, {b} −3, {judges} −3)", null), new("b", $"Let them open a workshop (workshops +6% for two years, {a} −12, guild masters −2)", null), new("none", $"Look away while they sail on ({a} −4, {b} +5)", null)],
            _ => [new("a", $"Sell them grain from the granary (1,200 akçe for the treasury, {a} +12, {b} −4, {farmers} −5)", Grain(s) < 200 ? "The granary is too empty." : null), new("b", $"Refuse ({a} −8, {b} +4, {farmers} +3)", null), new("none", $"Say that you regret it ({a} −4)", null)],
        };
        // A sworn friend who is wronged is a friend no more.
        return [.. all.Select(x => PactWith(Hurt(q, x.Id)) is { Kind: "brothers" } pact ? x with { Label = x.Label[..^1] + $", breaks your friendship with {Get(pact.With).Name})" } : x)];
    }

    // The peoples of the city in the words of the country's own estates.
    private static string Who(SimState s, string part) => s.Works.Say(part switch { "tuccarlar" => "merchants", "ulema" => "ulema", "yeniceri" => "janissaries", _ => "peasants" });

    private static string Hurt(Dispute q, string answer) => LateOf(LateQuarrels, q.Id)?.Answers.First(x => x.Id == answer) is { } late
        ? late.A <= -8 ? q.A : late.B <= -8 ? q.B : ""
        : answer == "b" ? q.A : answer == "a" && q.Id is ("berth" or "refuge" or "cargo" or "prize") ? q.B : "";

    private static double Grain(SimState s) => s.Warehouses.Where(w => w.OwnerId == "state").Sum(w => w.Stock.GetValueOrDefault("wheat"));

    private void Settle(SimState s, string answer)
    {
        var q = Quarrel!;
        Quarrel = null;
        if (PactWith(Hurt(q, answer)) is { Kind: "brothers" } wronged) Break(s, wronged);
        void Move(int a, int b) { s.Diplomacy.Adjust(q.A, a); s.Diplomacy.Adjust(q.B, b); }
        if (LateOf(LateQuarrels, q.Id)?.Answers.First(x => x.Id == answer) is { } late)
        {
            Move(late.A, late.B);
            SettleLate(s, late, q.Id);
            return;
        }
        switch ((q.Id, answer))
        {
            case ("berth", "a"): Move(8, -10); Feel(s, "tuccarlar", 2); break;
            case ("berth", "b"): Move(-10, 8); Feel(s, "loncalar", 2); break;
            case ("berth", _): Move(-2, -2); Feel(s, "ulema", 3); break;
            case ("refuge", "a"): Move(10, -12); Feel(s, "yeniceri", 3); break;
            case ("refuge", "b"): Move(-14, 8); Feel(s, "tuccarlar", -4); break;
            case ("refuge", _): Move(2, -4); s.Reputation = Math.Max(0, s.Reputation - 2); Feel(s, "ulema", -2); break;
            case ("cargo", "a"): Move(6, -6); Feel(s, "tuccarlar", 3); Feel(s, "ulema", -2); s.Reputation = Math.Max(0, s.Reputation - 3); break;
            case ("cargo", "b"): Move(-9, 4); Feel(s, "yeniceri", 2); Feel(s, "tuccarlar", -3); s.AddTreasury(1_500); break;
            case ("cargo", _): Move(-2, -3); Feel(s, "ulema", 1); Feel(s, "yeniceri", -1); break;
            case ("duty", "a"):
                Move(12, -5); Feel(s, "tuccarlar", -5);
                s.Modifiers.RemoveAll(m => m.Id == $"duty_{q.A}");
                s.Modifiers.Add(new() { Id = $"duty_{q.A}", Target = $"route:{q.A}", Multiplier = 1.1, ExpiresWeek = s.Week + 104 });
                break;
            case ("duty", "b"): Move(-6, 0); Feel(s, "tuccarlar", 2); break;
            case ("duty", _): s.AddTreasury(-600); Move(4, 0); Feel(s, "tuccarlar", -1); Feel(s, "ulema", 1); break;
            case ("prize", "a"): Move(9, -7); Feel(s, "ulema", 2); break;
            case ("prize", "b"): Move(-11, 5); Feel(s, "tuccarlar", 3); s.AddTreasury(3_000); s.Reputation = Math.Max(0, s.Reputation - 2); break;
            case ("prize", _): Move(-3, -1); Feel(s, "yeniceri", -1); break;
            case ("map", "a"): Move(7, -4); Feel(s, "yeniceri", -4); break;
            case ("map", "b"): Move(-13, 6); Feel(s, "yeniceri", 4); break;
            case ("map", _): Move(-3, 0); Feel(s, "ulema", -1); Feel(s, "yeniceri", 2); break;
            case ("masters", "a"): Move(10, -3); Feel(s, "ulema", -3); break;
            case ("masters", "b"):
                Move(-12, 0); Feel(s, "loncalar", -2);
                s.Modifiers.RemoveAll(m => m.Id == "runaway_masters");
                s.Modifiers.Add(new() { Id = "runaway_masters", Target = "production", Multiplier = 1.06, ExpiresWeek = s.Week + 104 });
                break;
            case ("masters", _): Move(-4, 5); Feel(s, "tuccarlar", -1); break;
            case ("hunger", "a"):
                Move(12, -4); Feel(s, "koyluler", -5); s.AddTreasury(1_200);
                foreach (var w in s.Warehouses.Where(w => w.OwnerId == "state" && w.Stock.GetValueOrDefault("wheat") > 0))
                {
                    var share = Math.Min(1, 200 / Grain(s));
                    foreach (var lot in w.ProducerLots.Where(l => l.GoodId == "wheat")) lot.Quantity *= 1 - share;
                    w.Stock["wheat"] *= 1 - share;
                    break;
                }
                break;
            case ("hunger", "b"): Move(-8, 4); Feel(s, "koyluler", 3); break;
            default: Move(-4, 0); Feel(s, "ulema", -1); break;
        }
    }

    private void Feel(SimState s, string part, int value)
    {
        if (s.Works.Local(part) is { Length: > 0 } estate) Moods.Add(new(estate, value, s.Week + MoodWeeks));
    }

    public int Opinion(int week, string estate) => Moods.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Value);

    // ---- the week ----------------------------------------------------------------------

    private void Doors(SimState s)
    {
        foreach (var p in Partners)
        {
            var standing = Standing(s, p.Id);
            if (!p.Closed && standing <= ShutAt && PactWith(p.Id)?.Kind != "open") { p.Closed = true; s.Notify($"{Get(p.Id).Name} has closed its doors. Nothing is bought or sold there until they think better of the city."); }
            else if (p.Closed && standing >= OpenAt) { p.Closed = false; s.Notify($"{Get(p.Id).Name} opens its doors again."); }
        }
    }

    public void Step(SimState s)
    {
        if (!Enabled || s.GameOver) return;
        var next = s.Week + 1;
        Widen(s);
        Moods.RemoveAll(m => m.Until <= s.Week);
        foreach (var f in AtSea.Where(f => f.Arrives <= next).ToArray())
        {
            AtSea.Remove(f);
            var c = Get(f.From);
            if (c.Port && Dice.NextDouble() < CargoLoss * (1 - .5 * s.Works.CareOf("use:gunpowder")))
            { s.Notify($"The ship with {Word(f.Good)} from {c.Name} never arrived."); continue; }
            if (f.Good == Seed) Sow(s, f.Quantity); else s.Works.Land(f.Good, f.Quantity);
        }
        if (Voyage is { } v && v.Returns <= next) Land(s, v);
        foreach (var p in Partners.Where(p => p.NextSale <= next).ToArray()) Sale(s, p);
        if (Quarrel is { } q && q.Deadline <= next) Settle(s, q.Id == "duty" ? "b" : "none");
        else if (Quarrel is null && s.Docket.Free(s) && next >= NextQuarrel) Raise(s);
        if (next % 52 == 0)
            foreach (var p in Partners)
            {
                p.Bought *= .5;
                if (PactWith(p.Id)?.Kind == "brothers") continue;
                // Old favours and old insults fade alike.
                s.Diplomacy.Adjust(p.Id, (int)Math.Round((Get(p.Id).Standing - Standing(s, p.Id)) * .12));
            }
        StepPacts(s, next);
        StepTowns(s, next);
        StepHoldings(s, next);
        Doors(s);
    }

    // Good foreign seed lifts the next harvest, in the share of the fields it can cover.
    private static void Sow(SimState s, double quantity)
    {
        var fields = s.Buildings.Where(b => s.Defs.Buildings[b.DefId].HarvestWeeks.Length > 0).Sum(b => b.Level);
        var gain = SeedGain * Math.Min(1, quantity / Math.Max(1, fields * SeedPerLevel));
        var held = s.Modifiers.FirstOrDefault(m => m.Id == "foreign_seed");
        if (held is null) s.Modifiers.Add(held = new() { Id = "foreign_seed", Target = "harvest" });
        held.Multiplier = Math.Min(1 + SeedGain, held.Multiplier + gain);
        held.ExpiresWeek = s.Week + Economy.CityWorks.WeeksToHarvest(s) + 1;
        s.Notify(FormattableString.Invariant($"Foreign seed is in the ground. The next harvest grows by {(held.Multiplier - 1) * 100:0}%."));
    }

    public static string Word(string good) => good == Seed ? "seed corn" : Regex.Replace(good == "hint_cloth" ? "Indian cloth" : good, "_", " ");
    private static string Upper(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
