using Sim.Core;
using Sim.Politics;

namespace Sim.Trade;

// Other cities want what this one wants. Each has a strength that rises and falls: it bids at two
// foreign markets, draws ships from the line there, and tempts masters, countries and customers away.
// The governor can press them, share the trade with them or, when they are weak, end them for good.
// The cities are real places of the time; their strength and everything they do are game assumptions.
public sealed class Town
{
    public string Id { get; set; } = "";
    public double Strength { get; set; }
    public int TruceUntil { get; set; }
    public int NoTruceBefore { get; set; }
    public int PressAfter { get; set; }
    public int LureAfter { get; set; }
    // Its trade has come here for good.
    public bool Fallen { get; set; }
    // Where it bids in a foreign queue, 5 to 95.
    public double Weight => Math.Clamp(18 + Strength * .7, 5, 95);
}

public sealed record TownDef(string Id, string Name, string Text, string Good, string[] Buys);
public sealed class Challenge
{
    public string Id { get; set; } = "";
    public string Town { get; set; } = "";
    public string Country { get; set; } = "";
    public int Deadline { get; set; }
}

public sealed partial class ForeignMarkets
{
    public const int TownWeeks = 13, PressRest = 30, LureRest = 52, TruceWeeks = 104, TruceBan = 260, ChallengeWeeks = 6;
    // No sovereign lets one harbour swallow all the others.
    public const int MostFallen = 2;
    public const long PressCost = 2_000, LureCost = 1_500, TruceCost = 1_200, RuinCost = 10_000;
    public const double LureHarm = 5, WeakAt = 20, Steady = 40, ShipsPerPoint = .003, WonLine = 1.05, LureThought = 12, AnswerOdds = .35;

    public static readonly Dictionary<string, TownDef[]> TownsOf = new()
    {
        ["izmir_1600"] = [new("aleppo", "Aleppo", "The old end of the silk road. The consuls live there, not here.", "raw_silk", ["venice", "london"]),
            new("scala_nova", "Scala Nova", "Two days south, with deep water and lower dues.", "raisins", ["marseille", "amsterdam"]),
            new("sidon", "Sidon", "Cotton, French friends and an emir who does as he likes.", "cotton", ["marseille", "persia"])],
        ["venice_1600"] = [new("ragusa", "Ragusa", "It pays tribute to one empire and trades with all of them.", "salt", ["istanbul", "alexandria"]),
            new("ancona", "Ancona", "The Pope's harbour, open to every merchant and every faith.", "broadcloth", ["istanbul", "north_africa"]),
            new("trieste", "Trieste", "Small, stubborn, and the Emperor stands behind it.", "iron", ["alexandria", Baltic])],
        ["amsterdam_1600"] = [new("antwerp", "Antwerp", "The river is shut, but the money and the craft are still there.", "broadcloth", ["venice", "marseille"]),
            new("hamburg", "Hamburg", "Neutral in every war, and richer after each.", "beeswax", [Baltic, "london"]),
            new("middelburg", "Middelburg", "It counts its own ships in every fleet to the East.", "spices", ["india", "marseille"])],
        ["isfahan_1600"] = [new("tabriz", "Tabriz", "It was the capital once, and has not forgotten it.", "carpet", ["izmir", "india"]),
            new("baghdad", "Baghdad", "Whoever holds it takes a toll from every caravan.", "cotton", ["izmir", "india"]),
            new("kashan", "Kashan", "Velvet and tiles, three days away on the road north.", "silk_cloth", ["india", "china"])],
        ["agra_1600"] = [new("lahore", "Lahore", "The court has lived there before, and its carpets are as good as ours.", "carpet", ["persia", "bukhara"]),
            new("ahmedabad", "Ahmedabad", "Gold cloth, its own indigo, and only a week from the ships.", "silk_cloth", ["surat", "deccan"]),
            new("multan", "Multan", "Its sugar and opium go down the Indus, and its bankers write letters that Persia pays.", "sugar", ["persia", "surat"])],
        ["beijing_1600"] = [new("nanjing", "Nanjing", "It was the capital once, and it still keeps a whole set of ministries in case it is asked again.", "silk_cloth", ["macao", "korea"]),
            new("datong", "Datong", "A fortress on the frontier with a horse fair as large as ours, and nobody there asks for papers.", "raw_hides", ["mongols", "bukhara"]),
            new("dengzhou", "Dengzhou", "From its harbour a junk is in Korea in three days, and the customs of Beijing never see it.", "paper", ["korea", "macao"])],
        ["osaka_1600"] = [new("sakai", "Sakai", "Two hours down the coast, behind its own moat. It armed the whole country and has not forgotten who paid.", "tools", ["kyushu", "siam"]),
            new("kyoto", "Kyoto", "The emperor lives there and does nothing. The weavers of Nishijin buy every bale of white silk that lands.", "silk_cloth", ["kyushu", "korea"]),
            new("hakata", "Hakata", "Old money on the strait. Its merchants lend to every captain who sails west.", "copperware", ["ryukyu", "korea"])],
        ["malacca_1600"] = [new("makassar", "Makassar", "Its king asks no ship for a pass and takes no duty on cloves. Every smuggler in the islands has a house there.", "spices", ["moluccas", "java"]),
            new("patani", "Patani", "A queen rules it, and the Chinese junks like her better than our captain.", "raw_silk", ["china", "siam"]),
            new("banten", "Banten", "Pepper by the shipload, and the Dutch and the English live door to door.", "spices", ["java", "coromandel"])],
        ["manila_1600"] = [new("haicheng", "Haicheng", "The one harbour of China that may send ships abroad. Its merchants know our prices before we do.", "raw_silk", ["china", "japan"]),
            new("hirado", "Hirado", "The lord of Hirado is friends with everybody who brings a ship, and with the Dutch most of all.", "copperware", ["japan", "china"]),
            new("brunei", "Brunei", "The town stands on piles in the river, and the sultan has forgotten nothing of 1578.", "spices", ["borneo", "moluccas"])],
        ["mexico_1600"] = [new("puebla", "Puebla", "The angels drew its streets, they say, and its merchants count better than angels. Flour, soap and good cloth, two days down the road.", "broadcloth", ["zacatecas", "japan"]),
            new("guadalajara", "Guadalajara", "It has its own judges and its own bishop, and it would like its own road to the mines.", "raw_hides", ["zacatecas", "itza"]),
            new("santiago", "Santiago de Guatemala", "A town under two volcanoes, rich in cacao and blue dye. Every load that goes to Peru from there is one that does not pass us.", "indigo", ["itza", "japan"])],
        ["timbuktu_1600"] = [new("agadez", "Agades", "Its sultan sits on a sheepskin, and every road from Egypt to the Niger crosses his square.", "leather", ["ghadames", "hausa"]),
            new("walata", "Walata", "It was the end of the desert road before we were. It has more wells than people now, and a long memory.", "salt", ["mali", "ghadames"]),
            new("katsina", "Katsina", "Walls of red earth, looms in every yard, and merchants who no longer see why they should come to us.", "cloth", ["hausa", "alexandria"])],
        ["surat_1600"] = [new("cambay", "Cambay", "The gulf fills with silt, but its weavers are the best on the coast.", "cotton", ["persia", "istanbul"]),
            new("diu", "Diu", "A Portuguese fort that asks every ship for its pass.", "spices", ["persia", "alexandria"]),
            new("goa", "Goa", "The viceroy's city, golden and tired.", "sugar", ["china", "london"])],
        ["bursa_1600"] = [new("aleppo", "Aleppo", "The Persian silk can take another road, and it ends there.", "raw_silk", ["persia", "venice"]),
            new("chios", "Chios", "An island of silk weavers, with a consul on every corner.", "silk_cloth", ["marseille", "venice"]),
            new("tokat", "Tokat", "It dyes, it hammers copper, and it sits astride the caravan road.", "copperware", ["india", "crimea"])],
        ["selanik_1600"] = [new("ragusa", "Ragusa", "Its merchants buy up the wool of the Balkans before it reaches the coast.", "wool", ["venice", "marseille"]),
            new("rodosto", "Rodosto", "The granary at the gate of the straits, and the capital's favourite.", "wheat", ["crimea", "persia"]),
            new("negroponte", "Negroponte", "An island with a bridge, a fortress and very low dues.", "cotton", ["amsterdam", "london"])],
        ["istanbul_1600"] = [new("aleppo", "Aleppo", "The silk stops there, and so do half the consuls.", "raw_silk", ["persia", "london"]),
            new("trebizond", "Trebizond", "The old end of the Persian road, with nuts, copper and a long memory.", "copperware", ["persia", "crimea"]),
            new("chios", "Chios", "Silk, mastic and a harbour where nobody asks questions.", "silk_cloth", ["venice", "marseille"])],
        ["london_1600"] = [new("bristol", "Bristol", "It looks west, and its merchants say that London eats everything.", "raisins", ["marseille", "north_africa"]),
            new("antwerp", "Antwerp", "The river is shut, but the money and the craft are still there.", "broadcloth", ["amsterdam", "venice"]),
            new("hamburg", "Hamburg", "It lets English cloth in by the back door, and buys the masts first.", "beeswax", [Baltic, "amsterdam"])],
        ["lisbon_1600"] = [new("seville", "Seville", "All the silver of the Indies, and the same king.", "olive_oil", ["venice", "north_africa"]),
            new("setubal", "Setúbal", "White hills of salt, and a hundred Dutch ships that never ask for the governor.", "salt", [Baltic, "amsterdam"]),
            new("porto", "Porto", "Wine, stubborn merchants, and caravels that go to Brazil on their own account.", "wine", ["brazil", "london"])],
        ["seville_1600"] = [new("cadiz", "Cádiz", "Deep water, no bar and no river. The captains would rather unload there, and one day they will.", "salt", ["new_spain", "tierra_firme"]),
            new("lisbon", "Lisbon", "Pepper and sugar, and the same king, whatever its people say about that.", "sugar", ["amsterdam", "venice"]),
            new("malaga", "Málaga", "Raisins, sweet wine and northern ships that never see your customs house.", "raisins", ["london", "north_africa"])],
        ["paris_1600"] = [new("rouen", "Rouen", "Every ship for Paris has to stop there first, and it lets nobody forget it.", "broadcloth", ["seville", "london"]),
            new("lyon", "Lyon", "Four fairs a year, Italian bankers and the best silk looms in the kingdom.", "silk_cloth", ["venice", "istanbul"]),
            new("la_rochelle", "La Rochelle", "Salt, stubborn Protestants, and ships that trade in Canada without asking.", "salt", ["new_france", "amsterdam"])],
        ["kahire_1600"] = [new("aleppo", "Aleppo", "The other road from the East, and the older consuls.", "raw_silk", ["venice", "marseille"]),
            new("jeddah", "Jeddah", "Every ship from India lies there first, and the sharif takes his half.", "coffee", ["india", "china"]),
            new("tripoli", "Tripoli", "Corsairs at sea, and gold caravans out of the desert.", "raw_hides", ["taurus", "sennar"])],
    };

    public List<Town> Towns { get; set; } = [];
    public string Home { get; set; } = "";
    public Challenge? Dare { get; set; }
    public int NextDare { get; set; }

    public TownDef DefOf(string id) => TownsOf[Home].First(t => t.Id == id);
    public Town? TownOf(string id) => Towns.FirstOrDefault(t => t.Id == id);
    private Town? TownNamed(string name) => Towns.FirstOrDefault(t => !t.Fallen && DefOf(t.Id).Name == name);

    private void SettleTowns(SimState s)
    {
        if (Towns.Count > 0 || !TownsOf.TryGetValue(s.CityId, out var all)) return;
        Home = s.CityId;
        NextDare = s.Week + 56 + (int)(Fate.NextDouble() * 10);
        for (var i = 0; i < all.Length; i++) Towns.Add(new() { Id = all[i].Id, Strength = 58 - 11 * i + Math.Round(6 * Fate.NextDouble()) });
        foreach (var town in Towns) foreach (var p in Markets(town)) p.Rivals[DefOf(town.Id).Name] = town.Weight;
    }

    private IEnumerable<Partner> Markets(Town t) => DefOf(t.Id).Buys.Select(Of).OfType<Partner>();

    // Ships go where the strong harbours are.
    public double TownsOn(string route) => Towns.Where(t => DefOf(t.Id).Buys.Contains(route)).Aggregate(1.0, (x, t) => x * TownFactor(t));
    public static double TownFactor(Town t) => t.Fallen ? WonLine : Math.Clamp(1 - (t.Strength - Steady) * ShipsPerPoint, .85, 1.08);

    // Where a town is heading. The years help it; a famous governor here does not.
    public double Heading(SimState s, Town t) => Math.Clamp(46 + Math.Min(18, s.Week / 52.0) - (s.Reputation - 60) * .25 + 3 * Towns.Count(x => x.Fallen), 15, 85);

    // The weaker a town is, the less there is left to undersell.
    public static double PressHarm(Town t) => Math.Round(4 + t.Strength * .08);

    // Each harbour bought out makes the next one dearer: everybody has seen what it is worth.
    public static long TownCost(SimState s, string what) => (what switch { "press" => PressCost, "lure" => LureCost, "truce" => TruceCost, "ruin" => RuinCost << s.Abroad.Towns.Count(t => t.Fallen), _ => 0 }) * (100 + 4 * (s.Week / 52)) / 100;

    public string? TownBlocker(SimState s, string id, string what)
    {
        if (!Enabled || s.GameOver) return "There is no foreign trade in this game.";
        if (what.StartsWith("answer:")) return DareAnswers(s).FirstOrDefault(a => a.Id == what[7..]) is not { } a ? "Nobody is waiting for this answer." : a.Blocker;
        if (TownOf(id) is not { } t) return "Unknown city.";
        if (t.Fallen) return "Its trade is yours already.";
        var truce = s.Week < t.TruceUntil;
        var reason = what switch
        {
            "press" => truce ? "You have agreed to share the trade." : s.Week < t.PressAfter ? $"Your merchants need {t.PressAfter - s.Week} weeks to recover." : null,
            "lure" => truce ? "You have agreed to share the trade." : s.Week < t.LureAfter ? $"The masters who would come have come. Wait {t.LureAfter - s.Week} weeks." : null,
            "truce" => truce ? "The trade is shared already." : s.Week < t.NoTruceBefore ? $"They remember your last promise. Wait {t.NoTruceBefore - s.Week} weeks." : null,
            "break" => truce ? null : "There is nothing to break.",
            "ruin" => truce ? "You have agreed to share the trade." : Towns.Count(x => x.Fallen) >= MostFallen ? "The court will not let you swallow the last one." : t.Strength > WeakAt ? $"It is too strong. Its strength must fall to {WeakAt:0}." : null,
            _ => "Unknown choice.",
        };
        return reason ?? (s.Treasury < TownCost(s, what) ? FormattableString.Invariant($"The treasury needs {TownCost(s, what):N0} akçe.") : null);
    }

    // Their neighbours in trade notice what is done to them.
    private void Weaken(Town t, double by) => t.Strength = Math.Clamp(t.Strength - by, 0, 100);

    public void Vie(SimState s, string id, string what)
    {
        if (TownBlocker(s, id, what) is { } reason) throw new InvalidOperationException(reason);
        Met = true;
        if (what.StartsWith("answer:")) { AnswerDare(s, what[7..]); Doors(s); return; }
        var t = TownOf(id)!;
        var name = DefOf(id).Name;
        s.AddTreasury(-TownCost(s, what));
        switch (what)
        {
            case "press":
                Weaken(t, PressHarm(t));
                t.PressAfter = s.Week + PressRest;
                if (Fate.NextDouble() < AnswerOdds)
                {
                    foreach (var p in Markets(t)) s.Diplomacy.Adjust(p.Id, -4);
                    s.Notify($"Your merchants sold below {name} until its warehouses filled up. {name} answers with tales about you in every market where it buys.");
                }
                else s.Notify($"Your merchants sold below {name} until its warehouses filled up.");
                break;
            case "lure":
                Weaken(t, LureHarm);
                t.LureAfter = s.Week + LureRest;
                if (s.Works.Studying != "") s.Works.Learned[s.Works.Studying] = s.Works.Learned.GetValueOrDefault(s.Works.Studying) + LureThought;
                s.Notify($"Masters from {name} have moved into the city and brought what they know.");
                break;
            case "truce":
                t.TruceUntil = s.Week + TruceWeeks;
                s.Notify($"The city and {name} share the trade for two years.");
                break;
            case "break":
                t.TruceUntil = s.Week;
                t.NoTruceBefore = s.Week + TruceBan;
                Weaken(t, 6);
                s.Reputation = Math.Max(0, s.Reputation - 4);
                foreach (var other in Towns.Where(x => x != t && !x.Fallen)) other.Strength = Math.Min(100, other.Strength + 3);
                s.Notify($"The city broke its word to {name} and took the ships that were waiting there. The other cities draw closer together.");
                break;
            case "ruin":
                t.Fallen = true;
                foreach (var p in Partners) { p.Rivals.Remove(name); foreach (var lot in p.Lots) lot.Wants.Remove(name); }
                foreach (var other in Towns.Where(x => !x.Fallen)) other.Strength = Math.Min(100, other.Strength + 8);
                s.Reputation = Math.Max(0, s.Reputation - 5);
                if (Dare?.Town == id) Dare = null;
                s.Notify($"The city has bought the warehouses, the debts and the captains of {name}. That harbour is finished, and its trade comes here for good.");
                break;
        }
        Doors(s);
    }

    private void StepTowns(SimState s, int next)
    {
        if (Towns.Count == 0) return;
        foreach (var t in Towns.Where(t => !t.Fallen))
        {
            if (next == t.TruceUntil) s.Notify($"The agreement with {DefOf(t.Id).Name} has run out.");
            if (next % TownWeeks == 0) t.Strength = Math.Clamp(t.Strength + (Heading(s, t) - t.Strength) * .1 + (Fate.NextDouble() - .5) * 5, 0, 100);
        }
        if (Dare is { } dare && next >= dare.Deadline) AnswerDare(s, "none");
        else if (Dare is null && s.Docket.Free(s) && next >= NextDare) Provoke(s, next);
    }

    // ---- what they do to the city --------------------------------------------------------

    private static readonly string[] Dares = ["masters", "court", "fire", "flood"];

    private void Provoke(SimState s, int next)
    {
        NextDare = next + 34 + (int)(Fate.NextDouble() * 22);
        var ready = Towns.Where(t => !t.Fallen && s.Week >= t.TruceUntil).ToArray();
        if (ready.Length == 0) return;
        // The stronger it is, the bolder.
        var roll = Fate.NextDouble() * ready.Sum(t => t.Strength + 5);
        var town = ready.First(t => (roll -= t.Strength + 5) < 0 || t == ready[^1]);
        var market = Markets(town).Where(p => IsOpen(s, p.Id)).Select(p => p.Id).ToArray();
        var kind = Deal([.. Dares, .. Ripe(s, LateDares)], LastDares, Fate.NextDouble());
        if (kind == "court" && market.Length == 0) kind = "masters";
        Dare = new() { Id = kind, Town = town.Id, Deadline = next + ChallengeWeeks, Country = market.Length == 0 ? "" : market[(int)(Fate.NextDouble() * market.Length)] };
        s.Notify(DareTitle() + ".");
    }

    public Challenge? DarePending(SimState s) => Enabled && !s.GameOver ? Dare : null;

    public string DareTitle()
    {
        var name = DefOf(Dare!.Town).Name;
        if (LateOf(LateDares, Dare.Id) is { } late) return Fill(late.Title, "", "", name);
        return Dare.Id switch
        {
            "masters" => $"{name} calls your masters",
            "court" => $"{name} is courting {Get(Dare.Country).Name}",
            "fire" => $"{name} is burning",
            _ => $"Cheap {Word(DefOf(Dare.Town).Good)} from {name}",
        };
    }

    public string DareText()
    {
        var name = DefOf(Dare!.Town).Name;
        if (LateOf(LateDares, Dare.Id) is { } late) return Fill(late.Text, "", "", name);
        return Dare.Id switch
        {
            "masters" => $"Agents of {name} go from shop to shop and promise double pay and a house. Some of your best hands are packing.",
            "court" => $"An envoy of {name} has arrived in {Get(Dare.Country).Name} with better prices than yours, and with stories about you.",
            "fire" => $"Half the warehouses of {name} have burned down. Its people sleep on the quay, and its customers look for another harbour.",
            _ => $"Boats from {name} sell {Word(DefOf(Dare.Town).Good)} on your quay for half of what your people must ask.",
        };
    }

    public DisputeAnswer[] DareAnswers(SimState s)
    {
        if (DarePending(s) is not { } d) return [];
        var name = DefOf(d.Town).Name;
        if (LateOf(LateDares, d.Id) is { } late) return [.. late.Answers.Select(x => Offer(s, x, null, null, name))];
        DisputeAnswer Paid(string id, long cost, string label) => new(id, label, s.Treasury < cost ? FormattableString.Invariant($"The treasury needs {cost:N0} akçe.") : null);
        return d.Id switch
        {
            "masters" => [Paid("a", 900, "Pay them to stay (900 akçe)"), new("b", "Shut the gates (nobody leaves, and nobody forgets it)", null), new("none", $"Let them go (all works make 4% less for a year, {name} +4)", null)],
            "court" => [Paid("a", 800, $"Send a richer present (800 akçe, {Get(d.Country).Name} +3)"), new("b", $"Answer with a story of your own (two in three: {name} −8. Otherwise {Get(d.Country).Name} −10, reputation −2)", null), new("none", $"Let them talk ({Get(d.Country).Name} −7, {name} +2)", null)],
            "fire" => [Paid("a", 600, $"Send timber and bread (600 akçe, reputation +3, {name} +4 and grateful for a year)"), new("b", $"Take their customers ({name} −12, reputation −3)", null), new("none", $"Say a prayer for them ({name} −4)", null)],
            _ => [new("a", "Turn the boats away (trade −5% for half a year)", null), new("b", $"Let the people buy ({name} +3)", null), new("none", "Leave it to the guilds (they settle it on the quay at night. Reputation −1)", null)],
        };
    }

    private void AnswerDare(SimState s, string answer)
    {
        var d = Dare!;
        Dare = null;
        var t = TownOf(d.Town)!;
        void Lasting(string target, double by, int weeks)
        {
            s.Modifiers.RemoveAll(m => m.Id == $"town_{d.Id}");
            s.Modifiers.Add(new() { Id = $"town_{d.Id}", Target = target, Multiplier = by, ExpiresWeek = s.Week + weeks });
        }
        if (LateOf(LateDares, d.Id)?.Answers.First(x => x.Id == answer) is { } late)
        {
            Weaken(t, -late.Town);
            SettleLate(s, late, d.Id);
            return;
        }
        switch ((d.Id, answer))
        {
            case ("masters", "a"): s.AddTreasury(-900); Feel(s, "loncalar", 3); Feel(s, "tuccarlar", -1); break;
            case ("masters", "b"): Feel(s, "loncalar", -5); Feel(s, "yeniceri", 2); break;
            case ("masters", _): Lasting("production", .96, 52); Weaken(t, -4); Feel(s, "loncalar", 1); Feel(s, "tuccarlar", -2); break;
            case ("court", "a"): s.AddTreasury(-800); s.Diplomacy.Adjust(d.Country, 3); Feel(s, "tuccarlar", 1); Feel(s, "koyluler", -1); break;
            case ("court", "b"):
                Feel(s, "ulema", -2); Feel(s, "yeniceri", 1);
                if (Fate.NextDouble() < 2 / 3.0) { Weaken(t, 8); s.Notify($"Your story was the better one. {DefOf(d.Town).Name} is laughed at in {Get(d.Country).Name}."); }
                else { s.Diplomacy.Adjust(d.Country, -10); s.Reputation = Math.Max(0, s.Reputation - 2); s.Notify($"Your story was found out in {Get(d.Country).Name}."); }
                break;
            case ("court", _): s.Diplomacy.Adjust(d.Country, -7); Weaken(t, -2); Feel(s, "tuccarlar", -1); break;
            case ("fire", "a"): s.AddTreasury(-600); FiscalObligations.Recover(s, 3); Weaken(t, -4); t.TruceUntil = s.Week + 52; Feel(s, "ulema", 3); Feel(s, "tuccarlar", -2); break;
            case ("fire", "b"): Weaken(t, 12); s.Reputation = Math.Max(0, s.Reputation - 3); Feel(s, "tuccarlar", 4); Feel(s, "ulema", -4); break;
            case ("fire", _): Weaken(t, 4); Feel(s, "ulema", 1); break;
            case ("flood", "a"): Lasting("trade", .95, 26); Feel(s, "loncalar", 4); Feel(s, "tuccarlar", -2); Feel(s, "frenk_konsolosluklari", -2); break;
            case ("flood", "b"): Weaken(t, -3); Feel(s, "koyluler", 3); Feel(s, "loncalar", -4); break;
            default: s.Reputation = Math.Max(0, s.Reputation - 1); Feel(s, "loncalar", 2); Feel(s, "yeniceri", -2); break;
        }
    }
}
