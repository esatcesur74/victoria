using Sim.Core;
using Sim.Trade;

namespace Sim.Integration;

// Sums are shares of a year's passing trade. Now is paid in the week of the answer, Year in four parts; a sum
// that has to be given back is fixed on the day it was borrowed. Fades is what is left of the income a year later.
public sealed record Due(string Id, string Label, string Name, double Now = 0, double Year = 0, double Fades = 1, double Price = 1, int Countries = 0, int Reputation = 0);
public sealed record DuesOffice(string City, string Name, string Icon, string Title, string Text, string Effect, string Asks, Due[] Choices);

// The money that belongs to one city and no other. From the second year the governor decides every three years how
// far it is squeezed: the passing ships of Amsterdam, the forbidden cargoes of Izmir, the salt of Venice, the silk of
// Isfahan, the pilgrim ships of Surat, the silk scales of Bursa, the janissary cloth of Salonica, the coffee of Cairo, the flour quay of Istanbul, the measures of London, the sugar chests of Lisbon, the silver of Seville, the wine boats of Paris, the ferry of Agra, the Chongwen Gate of Beijing, the river boats of Osaka, the anchorage of Malacca, the junks of Manila, the salt of Timbuktu, the canoes of Mexico City. All of it follows the goodwill of the countries whose doors are open.
// Amsterdam has few and low fields and cannot pay its wages without it, so even its usual dues bring money. The
// others live from their tithe: there the easy answer brings nothing, and every akçe has its price.
// History: the convooien en licenten of the Dutch admiralties; the export ban that kept western Anatolia for the
// tables of Istanbul, and the smuggling around it; the Venetian Salt Office, whose income paid for loans and
// buildings; the shah's silk monopoly (in fact from 1619); the Mecca fleet of Surat; the silk scales of Bursa, farmed
// out for ready money; the cloth that the Jewish weavers of Salonica owed the janissaries; the Yemen coffee that
// made the merchants of Cairo rich around 1600, and the grain Egypt sent to the holy cities; the one quay (kapan) for the flour of
// Istanbul; the metage of coal and corn that James I confirmed to the City of London; the Brazil sugar
// that passed the customs house of Lisbon on its way north; the silver that the fleets
// brought to Seville, much of it left out of the registers. Numbers and choices are game assumptions.
public sealed class Dues
{
    public const int AskWeek = 12, AnswerWeeks = 6, Years = 3, Quarter = 13;
    public const double PerCountry = 7_000;
    public const double LateFee = .1;
    public const string Flow = "dues";

    public static readonly DuesOffice[] Offices =
    [
        new("amsterdam_1600", "Convoys and licences", "anchor", "The dues of the passing ships",
            "Grain from the north, salt from the south, and most of it is only passing through. The harbour masters ask what a ship pays for its convoy and its licence in the next three years. The more friends the city has, the more ships come.",
            "What passing ships pay grows with the goodwill of every country whose doors are open.", "The harbour masters ask for the new dues.",
            [
                new("usual", "Take the usual dues", "Usual dues", Year: .6),
                new("high", "Make them pay for the convoy", "High dues", Year: 1, Countries: -5),
                new("open", "Keep the harbour open to all", "Open to all", Price: .93, Countries: 5),
            ]),
        new("izmir_1600", "Forbidden cargoes", "figs", "The boats that load at night",
            "Figs, raisins and cotton are kept for Istanbul, and no foreign ship may load them. Everybody knows the coves where it happens after dark. The customs men ask how closely they should look in the next three years.",
            "The ban keeps the capital content. Those who look away are paid for it.", "The customs men ask about the boats in the coves.",
            [
                new("watch", "Guard the coves", "The coves are guarded", Reputation: 2),
                new("wink", "Look away, for a share", "The guards look away", Year: .3, Countries: 3, Reputation: -5),
                new("licence", "Sell licences for three years", "Licences are sold", Now: .6, Year: -.25),
            ]),
        new("venice_1600", "The Salt Office", "salt", "The price of salt",
            "Nobody in the lagoon or on the mainland may buy salt from anyone but the Republic. The Salt Office asks for its orders for the next three years. Dear salt fills the chest until the smugglers have learnt the way.",
            "Salt is the one tax nobody can avoid, until the smugglers come.", "The Salt Office asks for its orders.",
            [
                new("plain", "Leave the price as it is", "Salt at the old price"),
                new("dear", "Raise the price of salt", "Dear salt", Year: .45, Fades: .5, Reputation: -3),
                new("pawn", "Borrow on the salt to come", "The salt is pawned", Now: .6, Year: -.25),
            ]),
        new("isfahan_1600", "The silk of Gilan", "silk", "Who sells the silk?",
            "The caravans from the Caspian are in, and every bale of raw silk will go abroad. The court wants it all, the merchants of Julfa offer an advance, and the caravan people want to be left alone. It is settled for three years.",
            "Every country wants the silk. Who may sell it decides who is angry.", "The silk caravans are in. Who may sell?",
            [
                new("free", "Let every merchant sell", "Everybody may sell silk"),
                new("court", "All silk belongs to the court", "The court sells all silk", Year: .3, Price: 1.04, Countries: -6),
                new("julfa", "Take the advance from Julfa", "Julfa has the silk", Now: .6, Year: -.25),
            ]),
        new("surat_1600", "The pilgrim ships", "galleon", "The ships to Mecca",
            "Each spring the pilgrims come down to Surat from all over Hindustan, and with them the merchants who sell to them. The ship-owners ask what a place on deck will cost in the next three years.",
            "The road to Mecca begins at this quay, and the emperor's court hears how pilgrims are treated.", "The owners of the pilgrim ships ask for the terms.",
            [
                new("custom", "Leave it to the ship-owners", "The ship-owners set the fare"),
                new("toll", "Ask a toll of every pilgrim", "Every pilgrim pays", Year: .25, Reputation: -5),
                new("alms", "Carry the poor at the city's cost", "The poor travel free", Year: -.2, Countries: 3, Reputation: 5),
            ]),
        new("bursa_1600", "The silk scales", "scales", "Who holds the scales?",
            "Every bale of raw silk that enters Bursa is weighed on the sultan's scales, and every weighing is paid for. The Persians say that the scales are honest. The keeper asks how it shall be for the next three years.",
            "No silk is sold before it has been weighed. Whoever holds the scales holds the road.", "The keeper of the silk scales asks for his orders.",
            [
                new("scales", "One bale, one weighing", "The scales are honest"),
                new("twice", "Weigh it when it comes and when it goes", "Every bale is weighed twice", Year: .3, Price: 1.03, Countries: -5),
                new("farm", "Farm the scales out for three years", "The scales are farmed out", Now: .6, Year: -.25),
            ]),
        new("selanik_1600", "The janissaries' cloth", "cloth", "Cloth for forty thousand coats",
            "Every year the weavers of Salonica owe the janissaries of the capital their winter cloth. It is counted, stamped and felt between two fingers. The elders of the weavers ask how it shall be done in the next three years.",
            "The capital sees this city in the coats of its soldiers.", "The elders ask about the cloth for the janissaries.",
            [
                new("bolts", "Send what is owed", "The cloth goes out as always"),
                new("thin", "Weave it thinner and sell the rest", "Thin cloth, and a full chest", Year: .35, Fades: .8, Reputation: -6),
                new("wool", "Buy the best wool before the foreigners do", "The best wool stays here", Year: -.1, Countries: -4, Reputation: 6),
            ]),
        new("kahire_1600", "The coffee of Yemen", "beans", "The beans from the Red Sea",
            "The caravan from Suez is in, a thousand camels under coffee. The whole empire has begun to drink it, and nearly all of it passes through the inns of Cairo. The merchants ask for the terms of the next three years.",
            "The world drinks what this city lets through.", "The coffee caravan is in. On what terms?",
            [
                new("beans", "Let the merchants sell it", "The merchants sell the coffee"),
                new("corner", "Hold it back until the price has risen", "The city holds the coffee back", Year: .35, Fades: .7, Countries: -5),
                new("holy", "Give a share to Mecca and Medina", "A share goes to the holy cities", Year: -.2, Countries: 2, Reputation: 6),
            ]),
        new("istanbul_1600", "The flour quay", "wheat", "The ships at the flour quay",
            "All grain for the city is landed at one quay, weighed on one pair of scales and shared out among the bakers. Whoever keeps that gate knows a week before the others what bread will cost. The keeper asks for his orders for the next three years.",
            "The sultan can forgive much, but not an empty oven.", "The keeper of the flour quay asks for his orders.",
            [
                new("share", "Share it out as it comes", "The grain is shared out as it comes"),
                new("hold", "Hold grain back until it is dear", "The quay holds grain back", Year: .35, Fades: .7, Reputation: -6),
                new("loaf", "Sell the poor their loaf below cost", "The poor eat below cost", Year: -.2, Reputation: 6),
            ]),
        new("london_1600", "The city's measures", "scales", "Who holds the bushel?",
            "No coal, no corn and no salt may be sold off a ship before the city's own meters have measured it, and every measure has its fee. The meters ask how it shall be done in the next three years.",
            "Everything that comes up the river passes through the city's hands once.", "The meters of the quays ask for their orders.",
            [
                new("bushel", "One fee, one honest bushel", "The bushel is honest"),
                new("heap", "Raise the fee on coal and corn", "The fee on coal and corn is up", Year: .3, Price: 1.03, Reputation: -2),
                new("office", "Sell the meters' places for three years", "The meters' places are sold", Now: .6, Year: -.25),
            ]),
        new("lisbon_1600", "The sugar chests", "sugar", "The chests from Bahia",
            "The sugar fleet is in. Two thousand chests stand on the quay, each as heavy as four men, and all of Europe wants what is in them. The customs house opens, weighs and stamps. Its judge asks how it shall be done in the next three years.",
            "The north has no sugar of its own and has to buy it here, as long as that costs less than taking it.", "The judge of the customs house asks about the sugar chests.",
            [
                new("stamp", "Open them, weigh them, stamp them", "The chests are weighed and stamped"),
                new("heavy", "Weigh with a heavy hand", "The customs house weighs with a heavy hand", Year: .35, Fades: .8, Countries: -5),
                new("contract", "Sell the customs of three years to a contractor", "The sugar customs are farmed out", Now: .6, Year: -.25),
            ]),
        new("seville_1600", "The silver of the fleet", "coin", "The carts from the Arenal",
            "Two hundred ox carts bring the silver up from the river. The registers of the fleet say how much there is. Everybody on the quay can see that the carts are heavier than the registers. The House of Trade asks what the city's gatekeepers have seen.",
            "The merchants forgive a price. They do not forgive a man who counts.", "The House of Trade asks about the silver that is in no register.",
            [
                new("written", "Let the registers speak, and the carts pass", "The carts pass and the registers speak"),
                new("lids", "Open every chest and fine what is not written", "Every chest is opened at the gate", Year: .4, Fades: .7, Countries: -4, Reputation: 2),
                new("genoese", "Pledge the city's share of three fleets to the Genoese", "The city's share is pledged to the Genoese", Now: .65, Year: -.28),
            ]),
        new("paris_1600", "The wine at the Grève", "grapes", "Six hundred boats of wine",
            "The new wine has come down the Yonne and the Marne, and the boats lie so close at the Grève that boys run across the river on them. Every cask pays at the landing before it may be rolled up to a cellar. The gaugers of the Hôtel de Ville ask how it shall be done in the next three years.",
            "A Parisian will talk about the price of bread and riot over the price of wine.", "The gaugers at the Grève ask about the wine.",
            [
                new("gauge", "Gauge every cask and take the old rate", "The casks pay the old rate"),
                new("arrears", "Raise the rate and search the cellars", "The rate on wine is up and the cellars are searched", Year: .35, Fades: .8, Price: 1.02, Reputation: -3),
                new("farmed", "Farm the wine duty out for three years", "The wine duty is farmed out", Now: .6, Year: -.25),
            ]),
        new("agra_1600", "The customs house across the river", "scales", "The bales of Sikandra",
            "Everything that comes from Bengal, Patna and Bhutan is unloaded at Sikandra on the far bank: silk, musk, rice, butter and spikenard. There it waits until the duty is paid, and only then do the ferrymen bring it over. The clerk of the customs house asks for his orders for the next three years.",
            "Whoever holds the far bank holds half the trade of Hindustan.", "The clerk of Sikandra asks for his orders.",
            [
                new("custom_rate", "Take the emperor's rate and let them cross", "The bales cross at the old rate"),
                new("bales", "Open every bale", "Every bale is opened at Sikandra", Year: .38, Fades: .75, Countries: -3, Reputation: -2),
                new("ferrymen", "Lease the crossing for three years", "The crossing is leased out", Now: .62, Year: -.26),
            ]),
        new("beijing_1600", "The toll at the Chongwen Gate", "scales", "The carts before the Chongwen Gate",
            "Of the nine gates only one takes money. Whatever comes up from the canal has to pass under the Chongwen Gate: cloth, tea, wine, pigs, even the bundle on an old woman's back. The queue of carts reaches to the bridge. The clerks ask for their orders for the next three years.",
            "Nine gates, eight carts and one purse, people say in Beijing.", "The clerks of the Chongwen Gate ask for their orders.",
            [
                new("gate_rate", "Take the rate that hangs on the board", "The gate takes the rate on the board"),
                new("every_cart", "Search every cart and every bundle", "Every cart is searched at the gate", Year: .4, Fades: .75, Price: 1.02, Reputation: -3),
                new("palace_men", "Let the palace's eunuchs collect it", "The palace's eunuchs hold the gate", Now: .64, Year: -.28, Reputation: -1),
            ]),
        new("osaka_1600", "The licences of the Yodo boats", "anchor", "The boats at the Hachikenya landing",
            "Everything between the sea and Kyoto goes up the Yodo: rice, salt, fish, oil and travellers asleep on their bundles. Every boat carries a burnt stamp and pays for it once a year. The boatmen's elders kneel in the hall and ask for their orders for the next three years.",
            "Towed up by day and drifting down by night, the boats never stop.", "The elders of the Yodo boats ask for their orders.",
            [
                new("boat_stamp", "Take the price of the stamp", "The boats pay for their stamp"),
                new("every_koku", "Charge for every sack on board", "The boats pay for every sack", Year: .4, Fades: .75, Price: 1.02, Reputation: -3),
                new("one_house", "Sell the river to one house", "One house holds the river", Now: .64, Year: -.28, Reputation: -1),
            ]),
        new("malacca_1600", "The customs house by the bridge", "scales", "The sails off the river mouth",
            "When the wind turns, forty sails stand off the river in one morning: Tamils with cloth, Javanese with rice, the ship of Macau. The Portuguese pay ten in the hundred and everybody else six, and all of them could sail past. The judge of the customs house asks for his orders for the next three years.",
            "Nobody has to come here. The wind only makes it easy.", "The judge of the customs house asks for his orders.",
            [
                new("old_custom", "Take the old custom, ten and six", "The customs house takes ten and six"),
                new("every_sail", "Send the galleys out and bring in every sail", "Every sail in the strait is made to call", Year: .42, Fades: .7, Countries: -5, Reputation: -2),
                new("captains_lease", "Lease the customs to the captain", "The captain holds the customs", Now: .64, Year: -.28, Reputation: -1),
            ]),
        new("manila_1600", "The junks of March", "scales", "Thirty sails off Mariveles",
            "With the new moon of March the junks come in from Fujian, thirty or forty of them, and the bay smells of oranges and tar. They pay three in the hundred on everything they land, and every Chinese who stays behind after they leave needs a licence. The officers of the royal treasury ask for their orders for the next three years.",
            "Nothing that the galleon carries was made in Manila. It all came up the river in a junk.", "The officers of the royal treasury ask for their orders.",
            [
                new("three_in_hundred", "Take three in the hundred, as before", "The junks pay three in the hundred"),
                new("every_licence", "Six in the hundred, and a licence for every head", "The junks pay six, and every Chinese pays for a licence", Year: .42, Fades: .72, Countries: -4, Reputation: -3),
                new("alcalde_lease", "Lease the Parián to its warden", "The warden holds the Parián", Now: .64, Year: -.28, Reputation: -1),
            ]),
        new("mexico_1600", "The canoes of the Acequia", "scales", "A thousand canoes before sunrise",
            "They come out of the dark by torchlight, up the canal from Chalco and Xochimilco, so many that you could cross the water without wetting your feet. Maize, beams, lettuces, ducks, flowers for the altars. At the landing below the palace a clerk of the alcabala counts what is Spanish goods and what is not, for the Indians owe nothing on what they have grown. He asks for his orders for the next three years.",
            "The silver of the city goes out by mule. Its breakfast comes in by canoe.", "The clerk of the alcabala asks for his orders.",
            [
                new("two_in_hundred", "Take two in the hundred, as before", "The alcabala is two in the hundred"),
                new("every_basket", "Take a share of every basket, whoever grew it", "The clerk takes a share of every basket", Year: .42, Fades: .72, Price: 1.02, Countries: -2, Reputation: -3),
                new("consulado_farm", "Lease the alcabala to the Consulado", "The Consulado holds the alcabala", Now: .64, Year: -.28, Reputation: -1),
            ]),
        new("timbuktu_1600", "The salt at the north gate", "salt", "Bells in the dunes",
            "You hear the caravan a day before you see it. Then a line of camels comes over the dunes, each with four white slabs, and children run beside them to lick the crumbs. Every load is counted at the north gate before it goes to market or down to the boats at Kabara. The keeper of the gate asks for his orders for the next three years.",
            "Salt comes from the north, gold from the south, and the word of God from Timbuktu. The first two pay at the gate.", "The keeper of the north gate asks for his orders.",
            [
                new("one_slab", "Take one slab in twenty, as before", "The gate takes one slab in twenty"),
                new("every_load", "Take a slab from every camel", "The gate takes a slab from every camel", Year: .42, Fades: .72, Price: 1.02, Countries: -2, Reputation: -3),
                new("kasbah_lease", "Lease the gate to the Arma", "The Arma hold the north gate", Now: .64, Year: -.28, Reputation: -1),
            ]),
    ];

    // The answer in force; empty until the first one.
    public string Rate { get; set; } = "";
    public int Since { get; set; }
    public long Owed { get; set; }
    // What an empty chest could not pay; it grows until it is paid.
    public long Behind { get; set; }
    public int Deadline { get; set; }
    public int NextAsk { get; set; }

    public static DuesOffice? Of(SimState s) => s.Works.Enabled ? Offices.FirstOrDefault(o => o.City == s.CityId) : null;
    public bool Pending(SimState s) => Of(s) is not null && !s.GameOver && Deadline > 0;
    private static Due? Find(SimState s, string id) => Of(s)?.Choices.FirstOrDefault(c => c.Id == id);

    // A year of passing trade.
    public static double Passing(SimState s) =>
        s.Abroad.Partners.Where(p => s.Abroad.IsOpen(s, p.Id)).Sum(p => PerCountry * ForeignMarkets.Standing(s, p.Id) / 100);

    private static long Sum(SimState s, double share) => (long)Math.Round(Passing(s) * share / 100) * 100;

    // What the first year of an answer brings.
    public static long Yearly(SimState s, string id) => Sum(s, Find(s, id)?.Year ?? 0);
    public static long AtOnce(SimState s, string id) => Sum(s, Find(s, id)?.Now ?? 0);

    // What the answer in force brings in a year, as things stand.
    public long Current(SimState s) => Find(s, Rate) is not { } due ? 0
        : due.Now > 0 ? -Owed : Sum(s, due.Year * Math.Pow(due.Fades, (s.Week - Since) / 52));

    public double Price(SimState s) => Find(s, Rate)?.Price ?? 1;

    public CoffersAnswer[] Answers(SimState s) => [.. Of(s)!.Choices.Select(c => new CoffersAnswer(c.Id, $"{c.Label} ({Terms(s, c)})", null))];

    private static string Terms(SimState s, Due c)
    {
        var list = new List<string>();
        if (c.Now > 0) list.Add(FormattableString.Invariant($"{Sum(s, c.Now):N0} akçe now, {-Sum(s, c.Year):N0} to give back each year"));
        else if (c.Year > 0) list.Add(FormattableString.Invariant($"about {Sum(s, c.Year):N0} akçe a year") + (c.Fades <= .5 ? ", half as much each year after" : c.Fades < 1 ? ", less each year after" : ""));
        else if (c.Year < 0) list.Add(FormattableString.Invariant($"costs about {-Sum(s, c.Year):N0} akçe a year"));
        else list.Add("no income");
        if (c.Price != 1) list.Add(FormattableString.Invariant($"foreign goods {Math.Abs(c.Price - 1) * 100:0}% {(c.Price < 1 ? "cheaper" : "dearer")}"));
        if (c.Countries != 0) list.Add($"every country {Signed(c.Countries)}");
        if (c.Reputation != 0) list.Add($"reputation {Signed(c.Reputation)}");
        return string.Join(", ", list);
    }

    private static string Signed(int n) => n < 0 ? $"−{-n}" : $"+{n}";

    public void Answer(SimState s, string id)
    {
        if (!Pending(s) || Find(s, id) is not { } due) throw new InvalidOperationException("Nobody is waiting for this answer.");
        (Rate, Since, Deadline) = (id, s.Week, 0);
        Owed = due.Now > 0 ? -Sum(s, due.Year) : 0;
        if (AtOnce(s, id) is > 0 and var advance) s.CashBook.Measure(s, Flow, () => s.AddTreasury(advance));
        if (due.Countries != 0) foreach (var p in s.Abroad.Partners) s.Diplomacy.Adjust(p.Id, due.Countries);
        s.Reputation = Math.Clamp(s.Reputation + due.Reputation, 0, 100);
    }

    public void Step(SimState s)
    {
        if (Of(s) is not { } office || s.GameOver) return;
        if (Rate != "" && (s.Week + 1) % Quarter == 0) Settle(s, Current(s) / 4);
        if (Deadline > 0)
        {
            if (s.Week + 1 < Deadline) return;
            // Nobody signs for an advance in the governor's name.
            Answer(s, Find(s, Rate) is { Now: 0 } ? Rate : office.Choices[0].Id);
            s.Notify("Nobody gave an order, so everything stayed as custom has it.");
            return;
        }
        if (s.WeekOfYear != AskWeek || s.Week < s.Works.Began + 52 || s.Week < NextAsk) return;
        NextAsk = s.Week + 52 * Years - 1;
        Deadline = s.Week + 1 + AnswerWeeks;
        s.Notify(office.Asks);
    }

    private void Settle(SimState s, long part)
    {
        var due = part - Behind;
        var paid = Math.Max(due, -Math.Max(0, s.Treasury));
        var missing = paid - due;
        Behind = (long)Math.Ceiling(missing * (1 + LateFee));
        if (paid != 0) s.CashBook.Measure(s, Flow, () => s.AddTreasury(paid));
        if (missing == 0) return;
        s.Reputation = Math.Max(0, s.Reputation - 1);
        s.Notify("The chest could not pay what was promised. The rest is written down with a late fee, and people talk (reputation −1).");
    }

    public string Now(SimState s)
    {
        if (Find(s, Rate) is not { } due) return "Nothing is settled yet";
        var sum = Current(s);
        return due.Name + (sum == 0 ? "" : FormattableString.Invariant($", {(sum < 0 ? "−" : "+")}{Math.Abs(sum):N0} a year")) + (Behind > 0 ? FormattableString.Invariant($", {Behind:N0} late") : "");
    }
}
