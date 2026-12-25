using Sim.Core;

namespace Sim.Integration;

// What one of the later visitors is given. Part is the share of what he asks; Target moves for two years.
public sealed record Gift(string Id, string Label, double Part = 0, int Name = 0, string Target = "", double Factor = 1, int Countries = 0, params (string Estate, int Points)[] Felt);
public sealed record MoneyCaller(string Id, int From, double Share, long Most, string Title, string Text, Gift[] Gifts);

// The longer a treasury is known to be full, the stranger the people who come to it. They ask for a share of the idle
// gold, so a poor city never meets them. The last answer is always free, because silence gives it.
public sealed partial class Coffers
{
    public const int GiftWeeks = 104;

    public static readonly MoneyCaller[] Callers =
    [
        new("bridge", 520, .3, 45_000, "A bridge that falls every spring", "The river takes the bridge every spring, and every summer the villages build it again out of the same wood. An old carpenter has brought you a bridge of stone. It is as long as your hand.",
            [new("stone", "Build it as he shows it", 1, 2, "trade", 1.05, 0, ("koyluler", 4), ("yeniceri", -2)), new("wood", "Wood, but better wood", .3, 0, "trade", 1.01, 0, ("loncalar", 2), ("koyluler", -1)), new("refuse", "Buy the small one for your table", 0, -2, "", 1, 0, ("koyluler", -4), ("tuccarlar", 1))]),
        new("machine", 780, .25, 40_000, "A man with a covered cart", "Under the cloth is a machine. It does the work of twelve weavers, he says, or it will, once he has the money for the other half of it.",
            [new("half", "Pay for the other half", 1, 0, "production", 1.07, 0, ("tuccarlar", 4), ("loncalar", -6)), new("cloth", "Pay him to put the cloth back on", .3, 0, "", 1, 0, ("loncalar", 5), ("tuccarlar", -3)), new("refuse", "Come back when it weaves", 0, 0, "", 1, 0, ("loncalar", 1), ("tuccarlar", -1))]),
        new("widows", 520, .15, 25_000, "Forty-one widows", "A ship of the city went down in autumn. The owner was insured, the cargo was insured, and forty-one women are standing in front of your door.",
            [new("pension", "A pension for each of them", 1, 5, "", 1, 0, ("koyluler", 6), ("tuccarlar", -3)), new("owner", "The owner pays half and you pay half", .5, 2, "trade", .98, 0, ("koyluler", 4), ("tuccarlar", -5)), new("refuse", "The sea owes nobody anything", 0, -4, "", 1, 0, ("koyluler", -6), ("tuccarlar", 1))]),
        new("alchemist", 1_040, .2, 30_000, "He needs only a little gold to begin", "A gentleman with burned sleeves can make gold. He has letters from three princes. One of them is dead, one is in prison, and one would like to know where he is.",
            [new("begin", "Give him a little gold to begin", 1, -3, "production", 1.03, 0, ("ulema", -5), ("loncalar", 2)), new("prince", "Send him to the third prince, with a guard", .15, 1, "", 1, 4, ("yeniceri", 2), ("ulema", 2), ("koyluler", -1)), new("refuse", "Ask him why his shoes have holes", 0, 0, "", 1, 0, ("koyluler", 1), ("tuccarlar", -1))]),
        new("archive", 1_040, .2, 30_000, "The mice have reached the letter K", "The papers of the city lie in a cellar. The clerk has worked out that the mice read faster than he does. Whoever owns a house whose name begins with L should be worried.",
            [new("house", "A dry house, shelves and four cats", 1, 2, "trade", 1.03, 0, ("ulema", 4), ("tuccarlar", 2), ("yeniceri", -3)), new("cats", "The cats at least", .1, 0, "", 1, 0, ("koyluler", 1), ("ulema", -1)), new("refuse", "What is in the papers is known anyway", 0, -2, "trade", .98, 0, ("ulema", -4), ("yeniceri", 2))]),
        new("rower", 1_300, .3, 45_000, "The price of three hundred men", "Three hundred people of this city row in the galleys of the south. A monk who was there has brought a list and a price. Next to some of the names he has already drawn a cross.",
            [new("all", "Bring all of them home", 1, 6, "production", 1.02, -2, ("koyluler", 7), ("ulema", 3), ("tuccarlar", -3)), new("masters", "Bring back those who have a trade", .4, -1, "production", 1.02, 0, ("loncalar", 4), ("koyluler", -4)), new("refuse", "Whoever pays once will always pay", 0, -4, "", 1, 0, ("koyluler", -6), ("yeniceri", 3))]),
        new("theatre", 1_300, .2, 30_000, "They would only need a roof", "The players have played in barns, in a dry dock and once, by mistake, at a funeral. They would like a house with a roof. They have brought a drawing, and on it you sit in the best place.",
            [new("roof", "Build it", 1, 4, "", 1, 3, ("koyluler", 4), ("ulema", -5)), new("dock", "Rent them the dry dock", .2, 1, "", 1, 0, ("koyluler", 2), ("ulema", -2)), new("refuse", "No roof, and no more funerals", 0, -1, "", 1, 0, ("ulema", 4), ("koyluler", -3))]),
        new("salt", 1_560, .35, 55_000, "All the salt of the coast", "A house of merchants is bankrupt, and its salt pans are for sale: every one along the coast. If you do not buy them, somebody will who has never in his life sold anything cheaply.",
            [new("buy", "Buy them for the city", 1, 1, "production", 1.05, 0, ("koyluler", 4), ("tuccarlar", -6)), new("share", "Buy half, together with the guilds", .5, 0, "production", 1.02, 0, ("loncalar", 5), ("tuccarlar", -3)), new("refuse", "Let him buy them", 0, 0, "production", .97, 0, ("tuccarlar", 5), ("koyluler", -4))]),
        new("statue", 1_560, .15, 25_000, "You, on a horse", "A committee wants to put up a statue of you. You have never owned such a horse. The committee has already collected a tenth of the money, and mostly from people who want something.",
            [new("horse", "It is a very good horse", 1, -2, "", 1, 4, ("tuccarlar", 4), ("loncalar", 3), ("ulema", -4), ("koyluler", -4)), new("fountain", "A fountain instead, without a governor", .6, 4, "", 1, 0, ("koyluler", 5), ("tuccarlar", -2)), new("refuse", "Give them back their tenth", 0, 1, "", 1, 0, ("koyluler", 1), ("tuccarlar", -3))]),
        new("exiles", 1_820, .3, 45_000, "A king without a country", "He came by night with nine trunks and one servant. He was a king until March. He asks for a house, a loan and that nobody turns his back to him.",
            [new("loan", "A house and a loan", 1, 3, "", 1, -4, ("yeniceri", 4), ("koyluler", -4)), new("house", "A house, and a back door", .3, 1, "", 1, -1, ("ulema", 3), ("tuccarlar", -1)), new("refuse", "Turn your back to him", 0, -2, "", 1, 3, ("tuccarlar", 2), ("yeniceri", -3))]),
        new("lottery", 1_820, .15, 25_000, "Everybody can win", "A man in yellow gloves wants to hold a lottery. The city lays down the first prize and keeps a tenth of all the tickets. He has written that everybody can win. He has not written what.",
            [new("hold", "Lay down the prize", 1, -3, "trade", 1.06, 0, ("tuccarlar", 5), ("ulema", -6), ("koyluler", 1)), new("poor", "A small one, for the hospital", .4, 1, "", 1, 0, ("koyluler", 3), ("ulema", -2)), new("refuse", "Everybody can also lose", 0, 1, "", 1, 0, ("ulema", 4), ("koyluler", -2))]),
        new("maps", 2_080, .25, 40_000, "The whole city on one sheet", "A surveyor wants to measure every street, every yard and every wall. In three years you would have a map on which nobody can hide a house any more. Many people have already asked you not to.",
            [new("sheet", "Measure everything", 1, 0, "trade", 1.05, 0, ("ulema", 3), ("yeniceri", 2), ("tuccarlar", -5)), new("streets", "The streets, but not the yards", .4, 1, "trade", 1.02, 0, ("tuccarlar", 1), ("ulema", -1)), new("refuse", "Everybody knows where he lives", 0, 0, "", 1, 0, ("tuccarlar", 3), ("ulema", -3))]),
    ];

    // Who has been here last, so that the others get their turn.
    public List<string> Lately { get; set; } = [];

    private static MoneyCaller? Caller(string id) => Array.Find(Callers, c => c.Id == id);
    public static (string, int)[] Heard(string who, string answer) => Caller(who)?.Gifts.FirstOrDefault(g => g.Id == answer)?.Felt ?? [];
    private long PartOf(Gift g) => (long)Math.Round(Sum * g.Part / 100) * 100;

    private CoffersAnswer Offered(SimState s, Gift g)
    {
        static string Sign(int n) => $"{(n < 0 ? "−" : "+")}{Math.Abs(n)}";
        var sum = PartOf(g);
        var parts = new List<string>();
        if (sum > 0) parts.Add($"{Money(sum)} to pay");
        if (g.Target != "") parts.Add($"{(g.Target == "production" ? "all works" : g.Target)} {Sign((int)Math.Round((g.Factor - 1) * 100))}% for two years");
        if (g.Countries != 0) parts.Add($"every country {Sign(g.Countries)}");
        if (g.Name != 0) parts.Add($"reputation {Sign(g.Name)}");
        return new(g.Id, $"{g.Label} ({(parts.Count == 0 ? "it costs nothing" : string.Join(", ", parts))})", s.Treasury < sum ? $"The treasury needs {Money(sum)}." : null);
    }

    private void Give(SimState s, Gift g)
    {
        s.AddTreasury(-PartOf(g));
        s.Reputation = Math.Clamp(s.Reputation + g.Name, 0, 100);
        if (g.Countries != 0) s.Abroad.Everyone(s, g.Countries);
        if (g.Target == "") return;
        s.Modifiers.RemoveAll(m => m.Id == $"caller_{Asking}");
        s.Modifiers.Add(new() { Id = $"caller_{Asking}", Target = g.Target, Multiplier = g.Factor, ExpiresWeek = s.Week + GiftWeeks });
    }
}
