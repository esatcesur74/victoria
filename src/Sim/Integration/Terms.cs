using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// What the sovereign wants for another three years in office. The old review only looked at the name, and a quiet
// governor kept his for ever. Now every review ends with a charge: three wishes, one of them bold. The governor picks
// one and is measured against it three years later. Every charge that is not met costs patience, and when the patience
// is gone, so is the governor. The wishes grow with the city and with the years. So a term is lost by a promise that
// was too large or a year that was wasted, and it is seen coming.
// Judging governors by term and by what they sent home is of the time; the wishes and all numbers are game assumptions.
public sealed record Charge(string Id, string Title, string Icon, string Text, (string Estate, int Points)[] Felt);

// How much the land gives by itself, and therefore how hard the city is. Level 1 is the easiest and 5 the hardest.
public sealed record Hardship(string City, int Level, string Why);

public sealed class TermWish
{
    public string Id { get; set; } = "";
    public double Need { get; set; }
    public bool Bold { get; set; }
}

public sealed class Terms
{
    public const int Length = 156, Half = 78, AnswerWeeks = 8, WarnWeeks = 26, RowBack = 3;
    public const int MissReputation = 5, NearReputation = 2, MetReputation = 3, BoldReputation = 7;
    public const long CoinSum = 6_000;
    public static readonly string[] Levels = ["Very easy", "Easy", "Medium", "Hard", "Very hard"];
    // By level: how much is asked, and how often the governor may fail.
    private static readonly double[] Asked = [.85, .92, 1, 1.05, 1.08];
    // What a whole year's dues left unpaid cost in reputation.
    private static readonly double[] Debt = [6, 10, 13, 13, 15];
    private static readonly int[] Trust = [5, 5, 5, 5, 4];

    public static readonly Hardship[] Cities =
    [
        new("izmir_1600", 1, "Figs, vines, olives, timber and stone at the gates. Only hemp has to come from elsewhere."),
        new("surat_1600", 1, "Cotton to the horizon, and half the world comes to fetch it. Wine and olives are not missed."),
        new("selanik_1600", 2, "Wheat and wool in plenty. The dyes and the hemp come by sea."),
        new("isfahan_1600", 2, "Everything grows where the river reaches, and nothing where it does not. The sea is a month away."),
        new("agra_1600", 3, "Indigo, cotton and sugar in every village, and wheat besides. The sea is forty days away, and the emperor's camp eats first."),
        new("kahire_1600", 3, "The best wheat in the world and hardly a tree. The sultan expects his caravan of gold."),
        new("lisbon_1600", 2, "Salt, oil and a famous harbour. No timber and no cotton, and the crown is always short."),
        new("paris_1600", 4, "Bread, wine and good stone at the gates. Everything else comes up the river, and the tax farmers are at the quay first."),
        new("istanbul_1600", 3, "Many mouths and little land. Timber and cotton come from abroad, and the sultan looks into the ovens."),
        new("bursa_1600", 4, "Wood, water and wheat, but no harbour. The silk looms wait for the caravans from Persia."),
        new("amsterdam_1600", 4, "Cheese, wool and herring. No stone, no cotton, no wine, and the ground is wet."),
        new("beijing_1600", 4, "Coal in the hills and millet on the plain. The rice comes a thousand miles by canal, and the palace counts every sack."),
        new("osaka_1600", 3, "Rice, timber, cotton and clay come down to the quays by themselves. No wine, no wool, and a castle that every army in the country wants."),
        new("malacca_1600", 3, "Every ship between two oceans passes the door. The rice comes from Java, the cloth from India, and three enemies lie within a day's sail."),
        new("manila_1600", 3, "Rice, timber and the best harbour in Asia. But everything hangs on one ship a year, and the ground shakes."),
        new("mexico_1600", 4, "Silver, silk and a thousand canoes of maize every morning. But the lake lies higher than the streets."),
        new("timbuktu_1600", 3, "Salt, gold and books meet here, and none of it grows here. The grain comes by river, and the soldiers are unpaid."),
        new("venice_1600", 4, "Salt, fish and ships. No fields worth the name, dyes and cotton from abroad, and wages that never sleep."),
        new("london_1600", 5, "Wool, and rain. Timber, stone, cotton and wine all come over the water."),
        new("seville_1600", 5, "Oil, soap and silk. No timber, no stone and no yard of its own, while silver makes everything dear."),
    ];
    public static Hardship Of(string city) => Cities.FirstOrDefault(c => c.City == city) ?? new(city, 3, "");
    public static string Demands(int level) => (Asked[level - 1] switch
    {
        < 1 => FormattableString.Invariant($"Asked for {(1 - Asked[level - 1]) * 100:0}% less"), > 1 => FormattableString.Invariant($"Asked for {(Asked[level - 1] - 1) * 100:0}% more"), _ => "Asked for the usual",
    }) + (Trust[level - 1] - 1 is var n && n == 1 ? ", one failure forgiven" : $", {n} failures forgiven");
    private static int Level(SimState s) => Of(s.CityId).Level - 1;
    public static double DebtReputation(SimState s) => s.Works.Enabled ? Debt[Level(s)] : 15;
    public static int Most(SimState s) => Trust[Level(s)];

    public static readonly Charge[] All =
    [
        new("purse", "Fill the chests of Istanbul", "coins", "It is said that you live well.", [("yeniceri", 2), ("koyluler", -2)]),
        new("works", "Build", "anvil", "The map in the palace still shows an empty shore.", [("loncalar", 2), ("ulema", -1)]),
        new("people", "Fill the city", "people", "A city is counted in hearths.", [("koyluler", 2), ("yeniceri", -1)]),
        new("friends", "Make friends abroad", "galleon", "Our envoys are tired of apologising.", [("frenk_konsolosluklari", 2), ("ulema", -2)]),
        new("order", "Keep them quiet", "balance", "Too many petitions arrive here with your seal on the outside and somebody else's on the inside.", [("ulema", 1), ("tuccarlar", -1)]),
        new("food", "Nobody shall go hungry", "wheat", "A hungry street is heard as far as the palace.", [("koyluler", 2), ("tuccarlar", -2)]),
        new("guard", "Be ready for the worst", "anchor", "The last inspector found one guard, and he was asleep.", [("yeniceri", 2), ("tuccarlar", -1)]),
        new("name", "Be spoken well of", "crown", "They would like to hear your name without a sigh.", [("ulema", 1), ("yeniceri", -1)]),
        new("learning", "Send for books", "book", "Other cities write to us about their scholars.", [("ulema", 1), ("koyluler", -1)]),
        new("great", "Raise something that can be seen from the sea", "anvil", "Governors are forgotten. Walls take longer.", [("loncalar", 2), ("koyluler", -2)]),
    ];

    public int Number { get; set; }          // terms that began with a charge
    public int Lost { get; set; }            // patience used up
    public int Met { get; set; }
    public TermWish? Now { get; set; }
    public List<TermWish> Offers { get; set; } = [];
    public string Asking { get; set; } = "";  // "", "choose" or "half"
    public int Deadline { get; set; }
    public int Began { get; set; }
    public bool Halved { get; set; }
    // What the city was when the term began.
    public double People { get; set; }
    public double Fed { get; set; }
    public int Weeks { get; set; }
    // How well the city was fed in the three years before, in hundredths. Nothing at the start.
    public double FedBefore { get; set; }
    // By how much the city grew in the three years before.
    public double? GrewBefore { get; set; }
    public int Built { get; set; }
    public int Pace { get; set; }
    public int Learnt { get; set; }
    public int Reading { get; set; }
    public int Row { get; set; }             // promises kept one after the other
    public long Chest { get; set; }          // before the last year was closed: the inspector counts what the year brought in
    public int Raised { get; set; }
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public static Charge Get(string id) => All.First(c => c.Id == id);
    public int Patience(SimState s) => Math.Max(0, Most(s) - Lost);
    public int Ends => Began + Length;
    private static int Done(SimState s) => s.Works.Projects.Count(p => p.Done);
    private static int Known(SimState s) => s.Works.Known.Count + s.Masters.Founded.Values.Sum();
    private static int Stages(SimState s) => s.Works.Sites.Sum(x => x.DoneWeek > 0 ? CityWorks.GreatStages : x.Stage);
    private static long Coins(double sum) => (long)(Math.Ceiling(sum / 500) * 500);
    private static double Size(SimState s) => Math.Clamp(s.Population / 4_000.0, .7, 2);
    private static long Coin(SimState s) => Coins(CoinSum * Size(s) * (1 + s.Treasury / 200_000.0));

    // ---- where the city stands -----------------------------------------------------------

    public double Reached(SimState s, string id) => id switch
    {
        "purse" => Math.Max(Chest, s.Treasury),
        "works" => Done(s) - Built,
        "people" => s.Population,
        "friends" => s.Abroad.Partners.Count(p => ForeignMarkets.Standing(s, p.Id) >= 60),
        "order" => Math.Floor(s.Estates.Values.Min(e => e.Satisfaction)),
        "food" => Weeks == 0 ? 0 : Math.Floor(Fed / Weeks * 1000) / 10,
        "guard" => Dangers.All.Sum(d => s.Dangers.Level(d.Id)),
        "name" => Math.Floor(s.Reputation),
        "learning" => Known(s) - Learnt,
        _ => Stages(s) - Raised,
    };
    // As good as kept: it costs the row and a little of the name, and no patience.
    // The easy cities always have such masters. The others count to the last coin for twelve years. After that they know
    // the governor and let a hair's breadth pass, but never twice in a row. The hardest cities never do. (Eight people too few ended a term of 54 years.)
    public const double Near = .97, LeastFed = 70, FoodStep = 2.5, LeastGrowth = .01, GrowthHeld = .8, FameHeld = .5, GrowthStep = .006, HighName = 86;
    public const int LenientTo = 2, KnownAfter = 4, NeverFrom = 4;
    public bool Spared { get; set; }         // the last promise was let pass by a hair, in a city that counts
    private bool Forgiving(SimState s) => Level(s) < LenientTo || Level(s) < NeverFrom && Number >= KnownAfter && !Spared;
    public bool Nearly(SimState s) => Now is { } w && Forgiving(s) && !Fulfilled(s) && Reached(s, w.Id) >= w.Id switch
    {
        // Nine tenths of the growth, not of the people. Of many works one may be missing; of a few, none.
        "people" => People + (w.Need - People) * .9,
        "works" when w.Need >= 8 => w.Need - 1,
        "purse" or "food" or "order" or "name" => w.Need * Near,
        _ => w.Need,
    };
    public bool Fulfilled(SimState s) => Now is { } w && Reached(s, w.Id) >= w.Need;

    // What would be asked today; null when it cannot be asked of this city.
    public double? Need(SimState s, string id, bool bold)
    {
        var hard = Asked[Level(s)] * (bold ? 1.2 : 1);
        var years = Math.Min(Number, 12);
        var hardest = Level(s) >= NeverFrom;
        var have = Reached(s, id);
        double? Up(double need, double most) => need <= most ? Math.Ceiling(need) : null;
        return id switch
        {
            "purse" => Coins((Math.Max(30_000, s.LastTaxableRevenue) * (.22 + .02 * years) + Math.Max(0, s.Treasury - 60_000) * .5) * hard),
            "works" => Up(Math.Max(6, Pace) * (.85 + .03 * years) * hard, 90),
            "people" => Math.Ceiling(s.Population * (1 + Growth(.045 + .002 * years, hardest) * hard)),
            "friends" => Up(have + (bold ? 2 : 1) + (years > 5 ? 1 : 0), s.Abroad.Partners.Count - 1),
            "order" => have < 58 ? Math.Ceiling(Math.Min(62, (44 + years) * hard)) : null,
            // The usual measure, but no more than a good step above the last three years: a hungry city was asked for the
            // impossible (Agra kept none of its eleven food promises).
            "food" => Math.Round(Math.Min(Math.Min(99, (89 + .5 * years) * (1 + (hard - 1) / 4)), FedBefore > 0 ? Math.Max(LeastFed, FedBefore + FoodStep * hard) : 99), 1),
            "guard" => Up(have + (bold ? 5 : 4), Dangers.All.Length * 3),
            // Above FameRests a name fades by itself, and faster the higher it is. Holding half of what stands above that line for three
            // years is work enough: asked for more than they had, careful governors broke every second such promise.
            "name" => Up(Math.Max(Math.Min((hardest ? have + 8 : have < Aftermath.FameRests ? Math.Min(have + 8, Aftermath.FameRests + 4) : Aftermath.FameRests + Math.Max(4, (have - Aftermath.FameRests) * FameHeld)) + (bold ? 6 : 0), bold ? HighName + 4 : HighName), (hardest ? 55 : 50) + 2 * years), 95),
            "learning" => Up(Math.Max(2, Math.Ceiling(Reading * .75)) + (bold ? 1 : 0), CityWorks.Studies.Length + CityWorks.Fields.Length * Masteries.Ranks - Known(s)),
            _ => s.Works.GreatOpen(s) ? Up(bold ? 2 : 1, 9 - Stages(s)) : null,
        };
    }

    // A large city grows more slowly every year. It is asked to keep nearly the pace of the last three years, not to beat it:
    // asked for a step more each time, three such promises in five were broken, whatever the governor did.
    // Only the hardest cities still ask for that step.
    private double Growth(double usual, bool hardest) => GrewBefore is { } before ? Math.Min(usual, Math.Max(LeastGrowth, hardest ? before + GrowthStep : before * GrowthHeld)) : usual;

    public static string Wants(string id, double need) => id switch
    {
        "purse" => FormattableString.Invariant($"{need:N0} akçe in the treasury at the end, and they take it"),
        "works" => FormattableString.Invariant($"{need:0} new works"),
        "people" => FormattableString.Invariant($"{need:N0} people at the end"),
        "friends" => FormattableString.Invariant($"{need:0} countries at 60 or better at the end"),
        "order" => FormattableString.Invariant($"no estate below {need:0} at the end"),
        "food" => FormattableString.Invariant($"{need:0.#}% of all needs met, on average"),
        "guard" => FormattableString.Invariant($"{need:0} ranks of guards and stores at the end"),
        "name" => FormattableString.Invariant($"reputation {need:0} at the end"),
        "learning" => FormattableString.Invariant($"{need:0} new studies or school ranks"),
        _ => FormattableString.Invariant($"{need:0} more stages of a great work"),
    };
    // Where the city stands on the day of the choice, so that a promise is not made blind.
    private string Today(SimState s, string id) => id switch
    {
        "purse" or "people" => FormattableString.Invariant($". Today {Reached(s, id):N0}"),
        "food" => FormattableString.Invariant($". Today {s.Pops.Sum(p => p.BasicFulfillment * p.Size) / Math.Max(1, s.Population) * 100:0.#}%"),
        "works" => FormattableString.Invariant($". In the last three years {Pace:0}"),
        "learning" => FormattableString.Invariant($". In the last three years {Reading:0}"),
        "great" => "",
        _ => FormattableString.Invariant($". Today {Reached(s, id):0}"),
    };
    public string Told(SimState s)
    {
        if (Now is not { } w) return "";
        var got = Reached(s, w.Id);
        return w.Id is "purse" or "people" ? FormattableString.Invariant($"{got:N0} of {w.Need:N0}") : w.Id == "food" ? FormattableString.Invariant($"{got:0.#}% of {w.Need:0.#}%") : FormattableString.Invariant($"{got:0} of {w.Need:0}");
    }

    // Is the city on its way? Counted wishes grow week by week; the others are looked at as they stand.
    public bool Behind(SimState s)
    {
        if (Now is not { } w) return false;
        var gone = Math.Clamp((s.Week - Began) / (double)Length, 0, 1);
        return w.Id is "works" or "learning" or "great" ? Reached(s, w.Id) < Math.Floor(w.Need * gone) : w.Id == "people" ? s.Population < People + (w.Need - People) * gone : !Fulfilled(s);
    }

    // ---- the cards -----------------------------------------------------------------------

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    public string Title(SimState s) => Asking == "half" ? "Half of the term is gone" : Number == 0 ? "Another three years" : $"Another three years, the {Ordinal(Number + 1)} time";
    private static string Ordinal(int n) => n switch { 2 => "second", 3 => "third", 4 => "fourth", 5 => "fifth", 6 => "sixth", 7 => "seventh", 8 => "eighth", 9 => "ninth", _ => n + "th" };
    private string Left(SimState s) => Patience(s) switch { 1 => "Their patience is at its end: the next failure is the last.", var n => $"They will forgive {n - 1} more {(n == 2 ? "failure" : "failures")}." };
    private string Hair(SimState s) => Level(s) < LenientTo ? "A promise missed by a hair costs a little of your name and no patience"
        : Number < KnownAfter || Level(s) >= NeverFrom ? "They count to the last coin, and a promise missed by a hair is a promise missed"
        : Spared ? "Last time they let a hair's breadth pass. They will not do it twice in a row"
        : "They have known you for years: a promise missed by a hair is let pass, but never twice in a row";
    public string Text(SimState s) => Asking == "half"
        ? $"The inspector has unpacked his ink. He was told to look for one thing: {Wants(Now!.Id, Now.Need)}. So far it is {Told(s)}. {Left(s)}"
        : $"Istanbul leaves you in office and wants something for it. Choose what you will answer for in three years. A bold promise, or three kept in a row, gives lost patience back. {Hair(s)}. {Left(s)}";

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        if (Asking == "choose") return [.. Offers.Select(o => new CoffersAnswer(o.Id, $"{Get(o.Id).Title} ({(o.Bold ? "bold: " : "")}{Wants(o.Id, o.Need)}{Today(s, o.Id)})", null))];
        var coin = Coin(s);
        return
        [
            new("hold", "Let him count (nothing changes)", null),
            new("coin", FormattableString.Invariant($"Help him with his ink ({coin:N0} akçe. The wish shrinks to {Shrunk(s, .8)}. Reputation −3)"), s.Treasury < coin ? FormattableString.Invariant($"The treasury needs {coin:N0} akçe.") : null),
            new("press", $"Drive the city harder (every estate −6 until the term ends. The wish shrinks to {Shrunk(s, .87)})", null),
        ];
    }

    private double Smaller(double by)
    {
        var w = Now!;
        return w.Id switch
        {
            "purse" => Coins(w.Need * by),
            "people" => Math.Ceiling(People + (w.Need - People) * by),
            "food" => Math.Round(w.Need - (1 - by) * 25, 1),
            "order" or "name" => Math.Floor(w.Need - (1 - by) * 40),
            _ => Math.Max(1, Math.Min(w.Need - 1, Math.Round(w.Need * by))),
        };
    }
    private string Shrunk(SimState s, double by) => Now!.Id is "purse" or "people" ? FormattableString.Invariant($"{Smaller(by):N0}") : Now.Id == "food" ? FormattableString.Invariant($"{Smaller(by):0.#}%") : FormattableString.Invariant($"{Smaller(by):0}");

    public static (string, int)[] Heard(string choice) => choice switch
    {
        "hold" => [("ulema", 1), ("tuccarlar", -1)], "coin" => [("ulema", -3), ("tuccarlar", 1)], "press" => [("yeniceri", 1), ("koyluler", -1)],
        _ => All.FirstOrDefault(c => c.Id == choice)?.Felt ?? [],
    };

    public void Answer(SimState s, string id)
    {
        if (Answers(s).FirstOrDefault(a => a.Id == id) is not { } answer) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (answer.Blocker is { } why) throw new InvalidOperationException(why);
        if (Asking == "choose") { Now = Offers.First(o => o.Id == id); Offers = []; }
        else if (id == "coin") { s.AddTreasury(-Coin(s)); Now!.Need = Smaller(.8); s.Reputation = Math.Max(0, s.Reputation - 3); }
        else if (id == "press")
        {
            Now!.Need = Smaller(.87);
            foreach (var estate in s.Estates.Keys) s.Chains.Effects.Add(new() { Estate = estate, Amount = -6, Until = Ends });
        }
        (Asking, Deadline) = ("", 0);
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        var week = s.Week + 1;
        if (Now is not null || Asking == "choose")
        {
            Fed += s.Pops.Sum(p => p.BasicFulfillment * p.Size) / Math.Max(1, s.Population);
            Weeks++;
        }
        if (Asking != "" && week >= Deadline) Answer(s, Asking == "half" ? "hold" : Offers[0].Id);
        if (Now is null || week >= Ends) return;
        Chest = Now.Id == "purse" && week == Ends - 1 ? s.Treasury : 0;
        if (!Halved && week >= Began + Half) (Halved, Asking, Deadline) = (true, "half", week + AnswerWeeks);
        if (week == Ends - WarnWeeks && Behind(s)) s.Notify(s.Works.Say($"A letter from Istanbul: half a year is left. {Wants(Now.Id, Now.Need)}. So far it is {Told(s)}."));
    }

    // Called by the review, every three years. False when the patience is gone.
    public bool Review(SimState s)
    {
        if (!s.Works.Enabled) return true;
        if (Now is { } wish)
        {
            var (met, near) = (Fulfilled(s), Nearly(s));
            if (wish.Id == "purse")
            {
                // They take what was promised, or half of what there is.
                var sent = Math.Min(Math.Max(0, s.Treasury), (long)(met ? wish.Need : near ? s.Treasury : Math.Max(0, s.Treasury) / 2));
                s.AddTreasury(-sent);
                s.Council.Credit("izmir", sent);
            }
            Number++;
            Spared = near;
            if (met)
            {
                (Met, Row) = (Met + 1, Row + 1);
                var back = Lost > 0 && (wish.Bold || Row % RowBack == 0);
                s.Reputation = Math.Min(100, s.Reputation + (wish.Bold ? BoldReputation : MetReputation));
                if (back) Lost--;
                s.Notify(s.Works.Say($"Istanbul is satisfied: {Wants(wish.Id, wish.Need)}. {(back ? "Some of the lost patience has come back." : "")}").TrimEnd());
            }
            else if (near)
            {
                Row = 0;
                s.Reputation = Math.Max(0, s.Reputation - NearReputation);
                s.Notify(s.Works.Say($"Istanbul asked for {Wants(wish.Id, wish.Need)}, and only a little was missing. They grumble (reputation −{NearReputation}) and let it pass."));
            }
            else
            {
                (Lost, Row) = (Lost + 1, 0);
                s.Reputation = Math.Max(0, s.Reputation - MissReputation);
                if (Patience(s) == 0) return false;
                s.Notify(s.Works.Say($"Istanbul is not satisfied: it asked for {Wants(wish.Id, wish.Need)}. {Left(s)}"));
            }
        }
        Begin(s);
        return true;
    }

    private void Begin(SimState s)
    {
        if (!Rolled) (Dice, Rolled) = (new(s.Random.State ^ 0x7e2355UL), true);   // never draws from s.Random
        var week = s.Week + 1;
        (Pace, Reading, Chest) = (Done(s) - Built, Known(s) - Learnt, 0);
        var last = Now?.Id;
        if (Weeks > 0 && People > 0) GrewBefore = (double)s.Population / People - 1;
        if (Weeks > 0) FedBefore = Fed / Weeks * 100;
        (Now, Began, Halved, People, Fed, Weeks, Built, Learnt, Raised) = (null, week, false, s.Population, 0, 0, Done(s), Known(s), Stages(s));
        var left = All.Where(c => c.Id != last && Need(s, c.Id, false) is not null).Select(c => c.Id).ToList();
        Offers = [];
        while (Offers.Count < 3 && left.Count > 0)
        {
            var id = left[Math.Min(left.Count - 1, (int)(Dice.NextDouble() * left.Count))];
            left.Remove(id);
            var bold = Offers.Count == 2;
            if (Need(s, id, bold) is { } need) Offers.Add(new() { Id = id, Need = need, Bold = bold });
        }
        (Asking, Deadline) = ("choose", week + AnswerWeeks);
    }
}
