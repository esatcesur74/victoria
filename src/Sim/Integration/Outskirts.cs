using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// Price is for a city of eight thousand. Weekly is what the finished quarter brings the city, or costs it. Patron is the
// estate that would build it for itself; Likes is felt for as long as the quarter stands.
public sealed record QuarterPlan(string Id, string Title, string Text, string Promise, string Patron, int Weekly,
    (string Target, double Factor)[] Effects, int Reputation, int Countries, (string Estate, int Points)[] Likes, string InlandTitle = "");

public sealed class QuarterSite
{
    public string Id { get; set; } = "";
    public string Holder { get; set; } = "";
    public long Price { get; set; }
    public double Left { get; set; }
    public int DoneWeek { get; set; }
}

// The ground outside the walls. A rich city has more money than a plain year can use, and three times in a century it has
// grown enough to lay out a whole new quarter. What stands on a piece of ground stands there for good, so three of the six
// quarters are never built. Each takes three years of money every week, and timber, stone and iron from the yard. Whoever
// builds it keeps it: an estate pays half and takes the rents, forced labour is cheap and never forgotten.
// A city of ten thousand turns over some 500,000 akçe a year, so a price below this would not be a decision at all.
// All numbers are game assumptions.
public sealed class Outskirts
{
    public const double BuildWeeks = 156, Timber = 2.5, Stone = 3.5, Iron = .3, SlowPace = .5, Base = 180_000, LevyShare = .6, LevyPace = 1.3, EstateShare = .5;
    public const int AnswerWeeks = 12, Rest = 104, HolderLikes = 5, RivalMinds = -3, LevyMinds = -4, LevyShame = 5;
    public static readonly int[] Grounds = [8_000, 11_000, 15_000];

    public static readonly QuarterPlan[] Plans =
    [
        new("harbour", "A quarter for the ships", "Warehouses, ropewalks, an inn on every corner and never a quiet night.", "Trade +6% for good. 240 akçe a week in rents", "tuccarlar", 240,
            [("trade", 1.06)], 0, 0, [("tuccarlar", 4), ("ulema", -3)], "A quarter for the caravans"),
        new("gardens", "A quarter of gardens", "Plots, wells and a bath house. People will say that it smells of beans, and move there.", "Harvests +6% for good. 80 akçe a week in rents", "koyluler", 80,
            [("harvest", 1.06)], 2, 0, [("koyluler", 5), ("loncalar", -3)]),
        new("workshops", "A quarter of workshops", "One street for each trade, and one chimney for each street.", "Workshops +6% for good. 160 akçe a week in rents", "loncalar", 160,
            [("production", 1.06)], 0, 0, [("loncalar", 5), ("koyluler", -3)]),
        new("barracks", "A quarter for the soldiers", "Four hundred rooms round one yard. At last they will all sleep in the same place.", "Defence at sea +25% for good. It costs 280 akçe a week", "yeniceri", -280,
            [("corsair_defense", 1.25)], 0, 0, [("yeniceri", 6), ("tuccarlar", -3)]),
        new("learned", "A quarter of schools", "Courtyards, a library, cheap rooms and expensive opinions.", "Workshops +3% for good, reputation +6. It costs 160 akçe a week", "ulema", -160,
            [("production", 1.03)], 6, 0, [("ulema", 5), ("yeniceri", -3)]),
        new("strangers", "A quarter for the strangers", "Their own houses, their own prayers, their own cooks. One gate, and it is open.", "Trade +3% for good, every country +6. 200 akçe a week in rents", "tuccarlar", 200,
            [("trade", 1.03)], 0, 6, [("frenk_konsolosluklari", 5), ("tuccarlar", 2), ("ulema", -4)]),
    ];
    public static QuarterPlan Of(string id) => Plans.First(p => p.Id == id);
    public static string Title(SimState s, string id) => Of(id) is { InlandTitle.Length: > 0 } p && s.Works.Inland ? p.InlandTitle : Of(id).Title;

    private static Func<SimState, bool> Stands(string id, bool own) => s => s.Outskirts.Sites.Any(x => x.Id == id && x.DoneWeek > 0 && x.Holder != "estate" == own);

    // What becomes of a quarter depends on who keeps it. Asked by the Aftermath in its own time.
    public static readonly Sequel[] Later =
    [
        new("quarter_harbour_own", Stands("harbour", true), "The inn with two doors", "In the new quarter there is an inn with a door for guests and a door for bales. The bales do not pay. Your own inspector eats there on Thursdays.",
            [new("brick", "Brick up the second door", 7_000, 1, 0, "trade", .99, [("ulema", 3), ("tuccarlar", -4)]), new("inspector", "A new inspector, and a better paid one", -6_000, 3, 0, "trade", 1.02, [("tuccarlar", 1), ("yeniceri", -3)]), new("thursday", "Join him on a Thursday", 0, -4, 0, "trade", 1.02, [("tuccarlar", 5), ("ulema", -4)])]),
        new("quarter_harbour_estate", Stands("harbour", false), "They have put up a gate", "The merchants built the quarter for the ships, and now a chain hangs across its street. Whoever wants to pass gives a coin. The coin goes to them.",
            [new("chain", "Cut the chain", 0, 3, 3, "trade", 1.02, [("koyluler", 3), ("tuccarlar", -7)]), new("half", "Half of every coin", 11_000, -3, -3, Felt: [("tuccarlar", -2), ("loncalar", -3)]), new("street", "It is their street", 0, -2, 0, "trade", .98, [("tuccarlar", 5), ("koyluler", -3)])]),
        new("quarter_gardens_own", Stands("gardens", true), "The governor's beans", "The gardens feed two thousand people. They also feed your kitchen, your guards and, as it now turns out, your kitchen's cousins.",
            [new("cousins", "The cousins may buy like everybody else", 0, 4, Felt: [("koyluler", 4), ("yeniceri", -3)]), new("market", "Sell the harvest at the gate", 8_000, 0, 0, "harvest", 1.01, [("tuccarlar", 3), ("koyluler", -3)]), new("poor", "Every tenth basket to the soup kitchen", -3_000, 3, Felt: [("ulema", 4), ("koyluler", 2), ("tuccarlar", -1)])]),
        new("quarter_gardens_estate", Stands("gardens", false), "The well at the corner plot", "The peasants divided the gardens among themselves, and it was fair. Then they divided the water, and since then nobody has slept.",
            [new("wheel", "Pay for a water wheel", -9_000, 2, 0, "harvest", 1.03, [("koyluler", 5), ("tuccarlar", -2)]), new("hours", "An hour of water for each plot, by the bell", 0, 1, 0, "harvest", 1.01, [("ulema", 3), ("koyluler", -2)]), new("shovels", "They have shovels, let them talk", 0, -2, 0, "harvest", .98, [("yeniceri", 1), ("koyluler", -4)])]),
        new("quarter_workshops_own", Stands("workshops", true), "Rent day", "On rent day half of the workshops are closed and the other half have just been burgled. It has been like that every quarter of the year. The burglar must be very punctual.",
            [new("work", "Take the rent in goods", 0, 1, 0, "production", 1.02, [("loncalar", 4), ("tuccarlar", -3)]), new("keys", "Take the keys", 12_000, -2, 0, "production", .98, [("yeniceri", 3), ("loncalar", -6)]), new("lower", "Lower it, and collect it", -4_000, 2, Felt: [("loncalar", 4), ("ulema", 1), ("yeniceri", -1)])]),
        new("quarter_workshops_estate", Stands("workshops", false), "No room for a new man", "In the quarter that the guilds built, every workshop belongs to a master's son. A young smith from the villages has asked at eighty doors. He has started counting them for you.",
            [new("tenth", "Every tenth workshop to a stranger", 0, 2, 0, "production", 1.03, [("koyluler", 4), ("loncalar", -6)]), new("him", "Buy him one", -5_000, 2, Felt: [("koyluler", 3), ("loncalar", -1)]), new("sons", "Sons are cheap to teach", 0, -1, 0, "production", .99, [("loncalar", 5), ("koyluler", -4)])]),
        new("quarter_barracks_own", Stands("barracks", true), "Four hundred men and nothing to do", "The soldiers sleep in one place now. They also wake up in one place, wait in one place and get bored in one place.",
            [new("roads", "Give them shovels and a road", 0, 1, 0, "trade", 1.02, [("tuccarlar", 3), ("yeniceri", -5)]), new("fair", "Wrestling, every week, with a prize", -6_000, 2, 0, "corsair_defense", 1.05, [("yeniceri", 4), ("ulema", -2)]), new("bored", "Boredom is part of the service", 0, -3, Felt: [("yeniceri", -2), ("koyluler", -3), ("ulema", 1)])]),
        new("quarter_barracks_estate", Stands("barracks", false), "The best butcher in the city", "The soldiers own their quarter, and it has shops now. They sell meat for less than the butchers, because they do not pay for the sheep.",
            [new("sheep", "They shall pay for the sheep", 0, 3, Felt: [("koyluler", 5), ("loncalar", 3), ("yeniceri", -7)]), new("shops", "Close the shops and raise the pay", -10_000, 2, 0, "production", 1.01, [("loncalar", 5), ("yeniceri", 1), ("tuccarlar", -2)]), new("meat", "Cheap meat is cheap meat", 0, -4, 0, "production", .98, [("yeniceri", 5), ("loncalar", -5)])]),
        new("quarter_learned_own", Stands("learned", true), "The student who does not leave", "He came to study for four years. That was eleven years ago. He has read everything, passed nothing, and people travel far to hear him talk on the stairs.",
            [new("chair", "Give him a chair and a salary", -5_000, 4, 0, "production", 1.02, [("koyluler", 2), ("ulema", -4)]), new("exam", "Give him an exam", 0, 0, Felt: [("ulema", 4), ("koyluler", -2)]), new("stairs", "Let him have the stairs", 0, 2, Felt: [("ulema", -2), ("tuccarlar", 1)])]),
        new("quarter_learned_estate", Stands("learned", false), "The locked shelf", "The ulema keep the library that they built. One shelf is locked. The list of what stands on it is locked as well.",
            [new("list", "The list at least must be open", 0, 2, 0, "production", 1.01, [("tuccarlar", 2), ("ulema", -3)]), new("open", "Break the lock", 0, 3, 3, "production", 1.03, [("loncalar", 3), ("ulema", -8)]), new("locked", "A lock is also an answer", 0, -2, Felt: [("ulema", 5), ("tuccarlar", -2)])]),
        new("quarter_strangers_own", Stands("strangers", true), "They have built a tower", "The strangers' house of prayer has a tower. You allowed a house. From the tower one sees into forty courtyards, and forty husbands have come to tell you so.",
            [new("lower", "Take off the upper half", 0, 0, -5, Felt: [("ulema", 5), ("frenk_konsolosluklari", -5)]), new("walls", "Pay for forty higher walls", -8_000, 2, 2, Felt: [("koyluler", 4), ("ulema", -1)]), new("view", "Nobody looks at your courtyards", 0, -2, 4, "trade", 1.02, [("frenk_konsolosluklari", 4), ("ulema", -5)])]),
        new("quarter_strangers_estate", Stands("strangers", false), "The rent for a bed", "The merchants let the strangers' quarter by the bed. Then they let it by the half of the night. The consuls have written one letter together, which has never happened before.",
            [new("price", "One price for a bed, on every door", 0, 2, 5, Felt: [("frenk_konsolosluklari", 5), ("tuccarlar", -5)]), new("buy", "Buy the houses back", -16_000, 3, 6, "trade", 1.03, [("koyluler", 2), ("frenk_konsolosluklari", 3), ("tuccarlar", -2)]), new("night", "Nobody has to sleep", 0, -3, -5, "trade", .99, [("tuccarlar", 5), ("frenk_konsolosluklari", -4)])]),
    ];

    public List<QuarterSite> Sites { get; set; } = [];
    // The quarters that would suit the ground now open, drawn once.
    public List<string> Drawn { get; set; } = [];
    // "" no question, "what" which quarter, or the quarter whose builder is to be named.
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; }
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public QuarterSite? Open => Sites.FirstOrDefault(x => x.DoneWeek == 0);
    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    // The size at which the next piece of ground is needed; nothing when all three are taken.
    public int? NextGround => Sites.Count < Grounds.Length ? Grounds[Sites.Count] : null;
    public bool Ready(SimState s) => s.Works.Enabled && !s.GameOver && Open is null && NextGround is { } size && s.Population >= size;

    // Builders look at the houses and at the purse: the plain price follows the people, and a city that takes in much pays more.
    public const double TaxShare = .45;
    private static double LastTaxes(SimState s) => s.CashBook.Years.LastOrDefault(y => y.Number < s.Year)?.Flows.Where(f => f.Key.StartsWith("tax:")).Sum(f => Math.Max(0, f.Value)) ?? 0;
    public static long Price(SimState s, string how) => (long)Math.Round(Math.Max(Base * Math.Clamp(s.Population / 8_000.0, .8, 3), LastTaxes(s) * TaxShare) * (how == "levy" ? LevyShare : how == "estate" ? EstateShare : 1) / 1_000) * 1_000;
    private static double Pace(QuarterSite x) => x.Holder == "levy" ? LevyPace : 1;
    // One plain week of building.
    private static double Part(QuarterSite x) => x.Price / BuildWeeks * Pace(x);
    public static double Rent(QuarterSite x) => x.DoneWeek > 0 && x.Holder != "estate" ? Of(x.Id).Weekly : 0;
    // What all of it takes from the treasury in a week; below nothing it brings money.
    public double Weekly(SimState s) => (Open is { } x ? Part(x) : 0) - Sites.Sum(Rent);
    // What the yard must still give.
    public double Need(string good) => Open is { } x ? x.Left * PerWeek(good) : 0;
    private static double PerWeek(string good) => good switch { "timber" => Timber, "stone" => Stone, "iron" => Iron, _ => 0 };

    public double Factor(string target)
    {
        if (Sites.Count == 0) return 1;
        var value = 1.0;
        foreach (var x in Sites) if (x.DoneWeek > 0) foreach (var (t, f) in Of(x.Id).Effects) if (t == target) value *= f;
        return value;
    }

    public int Opinion(SimState s, string estate)
    {
        var sum = 0;
        foreach (var x in Sites.Where(x => x.DoneWeek > 0))
        {
            var plan = Of(x.Id);
            sum += plan.Likes.Where(l => s.Works.Local(l.Estate) == estate).Sum(l => l.Points);
            if (x.Holder == "estate") sum += s.Works.Local(plan.Patron) == estate ? HolderLikes : s.Works.Local(Ministries.Rival(plan.Patron)) == estate ? RivalMinds : 0;
            if (x.Holder == "levy" && s.Works.Local("koyluler") == estate) sum += LevyMinds;
        }
        return sum;
    }

    private static string Who(string part) => part switch { "tuccarlar" => "merchants", "ulema" => "ulema", "yeniceri" => "janissaries", "loncalar" => "guilds", _ => "peasants" };
    public string Question(SimState s) => Asking == "what" ? "The ground outside the walls" : $"Who builds it: {Title(s, Asking).ToLowerInvariant()}?";
    public string Text(SimState s) => Asking == "what"
        ? FormattableString.Invariant($"The city has {s.Population:N0} people and no room for the next thousand. Outside the walls lies one good piece of ground. A quarter costs the city about {Price(s, "city"):N0} akçe, and it will still stand when nobody knows your name any more.")
        : $"{Of(Asking).Text} It takes three years, money every week, and timber, stone and iron from the yard. Whoever builds it keeps it for good.";

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        if (Asking == "what")
            return [.. Drawn.Select(id => new CoffersAnswer(id, $"{Title(s, id)} ({Of(id).Promise})", null)), new("later", "Leave the ground empty for now (the next question comes in two years. You can ask for the builders yourself on the Affairs page)", null)];
        var plan = Of(Asking);
        string? Lack(string how) => Math.Max(0, s.Treasury) < Price(s, how) / 4 ? FormattableString.Invariant($"The builders begin when the treasury holds a quarter of it, {Price(s, how) / 4:N0} akçe.") : null;
        string Sum(string how) => FormattableString.Invariant($"{Price(s, how):N0} akçe in three years");
        return
        [
            new("city", $"The city, for itself ({Sum("city")}{(plan.Weekly > 0 ? ", and the rents are yours" : "")})", Lack("city")),
            new("estate", $"The {Who(plan.Patron)}, for themselves ({Sum("estate")}, they pay as much again and keep {(plan.Weekly > 0 ? "the rents" : "the quarter up")})", Lack("estate")),
            new("levy", $"Forced labour ({Sum("levy")}, a third faster. Reputation −{LevyShame} now, and the peasants never forget it)", Lack("levy")),
            new("later", "Send the builders home for now", null),
        ];
    }

    public string? Blocker(SimState s, string choice)
    {
        if (choice == "ask")
            return !s.Works.Enabled || s.GameOver ? "Construction is not open in this game." : Pending(s) ? "The builders are waiting for your answer."
                : Open is not null ? "One quarter at a time." : NextGround is not { } size ? "All the ground outside the walls is taken."
                : s.Population < size ? FormattableString.Invariant($"The city must have {size:N0} people.") : null;
        return Answers(s).FirstOrDefault(a => a.Id == choice) is { } answer ? answer.Blocker : "Nobody is waiting for this answer.";
    }

    public void Act(SimState s, string target, string choice)
    {
        if (target != (choice == "ask" ? "" : Asking)) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        if (choice == "ask") { Ask(s); return; }
        if (choice == "later") { (Asking, Deadline, Next) = ("", 0, s.Week + Rest); return; }
        if (Asking == "what") { (Asking, Deadline) = (choice, s.Week + AnswerWeeks); return; }
        Sites.Add(new() { Id = Asking, Holder = choice, Price = Price(s, choice), Left = BuildWeeks });
        if (choice == "levy") s.Reputation = Math.Max(0, s.Reputation - LevyShame);
        s.Notify($"{Title(s, Asking)}. The first stakes are in the ground, and this cannot be undone.");
        (Asking, Deadline, Next) = ("", 0, s.Week + Rest);
        Drawn.Clear();
    }

    private void Ask(SimState s)
    {
        if (Drawn.Count == 0)
        {
            var left = Plans.Where(p => Sites.All(x => x.Id != p.Id)).Select(p => p.Id).ToList();
            while (Drawn.Count < 3 && left.Count > 0) { var id = left[(int)(Dice.NextDouble() * left.Count)]; left.Remove(id); Drawn.Add(id); }
        }
        (Asking, Deadline) = ("what", s.Week + 1 + AnswerWeeks);
    }

    public static (string, int)[] Heard(string id, string choice) => Plans.Any(p => p.Id == id) ? choice switch
    {
        "city" => [("loncalar", 2), (Of(id).Patron == "loncalar" ? "tuccarlar" : Of(id).Patron, -2)], "estate" => [(Of(id).Patron, 4), (Ministries.Rival(Of(id).Patron), -3)],
        "levy" => [("koyluler", -7), ("tuccarlar", 2)], _ => [],
    } : [];

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (!Rolled) { Rolled = true; Dice = new(unchecked((s.Random.State ^ 0x9a7e5UL) * 0x9e3779b97f4a7c15UL)); }
        if (Sites.Sum(Rent) is not 0 and var rent) if (rent > 0) s.AddTreasury(rent); else FiscalObligations.Pay(s, "quarters", -rent);
        if (Open is { } x) Build(s, x);
        s.Works.OutsideNeed = Open is null ? [] : new() { ["timber"] = Need("timber"), ["stone"] = Need("stone"), ["iron"] = Need("iron") };
        if (Asking != "") { if (s.Week + 1 >= Deadline) { Act(s, Asking, "later"); s.Notify("The builders waited for your answer, and then they went home."); } return; }
        // Nobody asks a poor city what it wants to build.
        if (s.Features.Events && s.Week >= Next && Ready(s) && s.Treasury >= Price(s, "city") * .4) { Ask(s); s.Notify("The ground outside the walls."); }
    }

    private void Build(SimState s, QuarterSite x)
    {
        // No money, no work. Without stone and timber it goes on at half the pace with what can be carried from far away.
        if (s.Treasury < Part(x)) return;
        var works = s.Works;
        var full = new[] { "timber", "stone", "iron" }.All(g => works.YardOf(g) >= PerWeek(g));
        if (full) foreach (var g in new[] { "timber", "stone", "iron" }) works.Yard[g] = works.YardOf(g) - PerWeek(g);
        var done = Math.Min(x.Left, (full ? 1 : SlowPace) * Pace(x));
        s.AddTreasury(-x.Price / BuildWeeks * done);
        x.Left -= done;
        if (x.Left > .001) return;
        (x.Left, x.DoneWeek) = (0, s.Week + 1);
        var plan = Of(x.Id);
        s.Reputation = Math.Clamp(s.Reputation + plan.Reputation, 0, 100);
        if (plan.Countries != 0) s.Abroad.Everyone(s, plan.Countries);
        s.Notify($"{Title(s, x.Id)} is finished. {plan.Promise}.");
    }
}
