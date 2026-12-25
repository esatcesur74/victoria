using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// The times the city lives in. From the sixth year on an age comes every few years and changes the ground rules for
// four of them: cold summers, a long war, money that loses its weight. The governor chooses a stance at its beginning,
// may change it once half way, and is measured against one aim. What the city makes of the age stays with it for good,
// for better or for worse. So a late year is not an early year with more houses.
// The ages themselves are of the time: the cold decades around 1600, the price rise, the wars of 1618 to 1648, coffee and
// tobacco, the corsairs of Barbary, plague, village looms, the preachers against novelty, and the ships of the north.
// Their order, length and all numbers are game assumptions.
public sealed record Stance(string Id, string Label, (string Target, double Factor)[] Moves, long Weekly, int Reputation, (string Estate, int Points)[] Felt);
public sealed record Aim(string Kind, string Text, double Need);
public sealed record Age(string Id, string Title, string Icon, string Text, (string Target, double Factor)[] Harm, Aim Aim, (string Text, string Target, double Factor) Good, (string Text, string Target, double Factor) Bad, Stance[] Stances);

public sealed class AgePast
{
    public string Id { get; set; } = "";
    public string Stance { get; set; } = "";
    public bool Met { get; set; }
    public int Week { get; set; }
}

public sealed class Ages
{
    public const int FirstWeek = 52 * 6, Length = 208, Rest = 78, RestSpread = 78, AnswerWeeks = 8;
    public const long EaseSum = 9_000;

    public static readonly Age[] All =
    [
        new("cold", "The years without summer", "wheat", "Snow lay on the hills until May, and the old men have stopped saying that they remember worse. The almanac makers are certain that it will last.",
            [("harvest", .88)], new("food", "Feed the city: nine of ten needs met, on average", .9),
            ("Deep ploughs and dry barns: harvests +3%", "harvest", 1.03), ("Empty farms: harvests −3%", "harvest", .97),
            [new("barns", "Pay for barns and seed", [("harvest", 1.07)], -70, 0, [("koyluler", 4), ("tuccarlar", -2)]),
             new("ships", "Let the ships feed us", [("trade", 1.05)], -30, 0, [("tuccarlar", 4), ("koyluler", -3)]),
             new("prayers", "Pray, and share what there is", [], 0, 2, [("ulema", 4), ("koyluler", -1), ("tuccarlar", -1)])]),
        new("silver", "Money that loses its weight", "coins", "A loaf costs twice what the baker's father took for it. The coins are the same size and ring a little duller. Everybody blames somebody else's mint.",
            [("price", 1.12)], new("works", "Turn money into walls: twelve new works", 12),
            ("Built while money was cheap: workshops +3%", "production", 1.03), ("Savings that melted: trade −3%", "trade", .97),
            [new("fix", "Fix prices and watch the scales", [("price", .93), ("trade", .95)], 0, 1, [("koyluler", 4), ("tuccarlar", -5)]),
             new("spend", "Pay in full and ask no questions", [("work", 1.08)], -60, 0, [("loncalar", 4), ("ulema", -2)]),
             new("good", "Take only good silver at the gates", [("trade", 1.03)], 40, -1, [("tuccarlar", 2), ("koyluler", -4), ("frenk_konsolosluklari", -2)])]),
        new("war", "The long war", "gunpowder", "It began over a window in a far city and has forgotten why. Every month somebody else joins it. Half of the harbour sells to one side, and the other half to both.",
            [("trade", .92)], new("name", "Come out with a name: reputation 65 at the end", 65),
            ("A city that both sides trust: trade +3%", "trade", 1.03), ("Listed among the losers: trade −3%", "trade", .97),
            [new("arm", "Sell powder and boots", [("production", 1.05)], 60, -3, [("loncalar", 3), ("yeniceri", 3), ("ulema", -5)]),
             new("neutral", "Trade with nobody who shoots", [("trade", .98)], 0, 3, [("ulema", 3), ("tuccarlar", -4)]),
             new("escort", "Send every ship out under guard", [("trade", 1.05)], -80, 0, [("tuccarlar", 3), ("yeniceri", 2), ("koyluler", -2)])]),
        new("smoke", "Smoke and black water", "tobacco", "In one winter forty rooms have opened where men drink something black, blow smoke, and talk about you. They stay until midnight, and they are quite sober.",
            [("laws", .88)], new("purse", "Let the new habit pay: 40,000 akçe in the treasury at the end", 40_000),
            ("Rooms where business is done: trade +3%", "trade", 1.03), ("Rooms where plots are made: laws 6% slower", "laws", .94),
            [new("tax", "Tax every cup and every pipe", [], 90, 0, [("ulema", -2), ("koyluler", -3), ("yeniceri", 1)]),
             new("ban", "Close the rooms", [("laws", 1.1)], -30, 1, [("ulema", 5), ("yeniceri", -5), ("tuccarlar", -1)]),
             new("sit", "Sit down and listen", [("trade", 1.03)], 0, 0, [("yeniceri", 3), ("tuccarlar", 2), ("ulema", -4)])]),
        new("corsairs", "Nobody's sea", "anchor", "The captains used to fear one flag. Now they count eleven, and some of them are changed at noon. Insurance costs more than the cargo of salt it covers.",
            [("trade", .95), ("raid", 1.35)], new("guard", "Guard the coast: guard boats of the third rank", 3),
            ("A coast that is left alone: trade +3%", "trade", 1.03), ("A coast that pays: trade −3%", "trade", .97),
            [new("hunt", "Hunt them", [("raid", .7)], -80, 1, [("yeniceri", 5), ("koyluler", -2)]),
             new("pay", "Pay them to sail past", [("raid", .8), ("trade", 1.03)], -50, -2, [("tuccarlar", 3), ("yeniceri", -4)]),
             new("letters", "Give your own captains a letter and a black flag", [("raid", .9)], 60, -4, [("yeniceri", 4), ("frenk_konsolosluklari", -6), ("ulema", -2)])]),
        new("fever", "The fever years", "heart", "It goes away in winter and comes back with the figs. The rich have found that they love the countryside. The gravediggers ask for a guild of their own.",
            [("production", .94), ("plague", 1.25)], new("people", "Keep the city full: more people at the end than at the beginning", 1.02),
            ("Clean wells and wide streets: workshops +3%", "production", 1.03), ("Empty streets: workshops −3%", "production", .97),
            [new("doctors", "Bring physicians and dig wells", [("plague", .75)], -80, 1, [("koyluler", 4), ("ulema", -1), ("tuccarlar", -1)]),
             new("gates", "Shut the gates to strangers", [("plague", .65), ("trade", .94)], 0, 0, [("koyluler", 2), ("tuccarlar", -5), ("frenk_konsolosluklari", -3)]),
             new("work", "Keep everybody at work", [("production", 1.05)], 0, -3, [("tuccarlar", 3), ("loncalar", 2), ("koyluler", -5)])]),
        new("looms", "Looms in the villages", "spindle", "The merchants have found out that a farmer's wife weaves at night for half of what a master asks by day. The masters have found it out as well.",
            [("production", .95)], new("guilds", "Keep the masters: guilds at 55 or better at the end", 55),
            ("Town and village weave together: workshops +4%", "production", 1.04), ("The best masters have left: workshops −3%", "production", .97),
            [new("seal", "Only cloth with a guild's seal may be sold", [("trade", .97)], 0, 0, [("loncalar", 6), ("tuccarlar", -5)]),
             new("free", "Let them weave where they like", [("production", 1.08)], 0, 0, [("tuccarlar", 5), ("koyluler", 2), ("loncalar", -7)]),
             new("teach", "Pay masters to teach in the villages", [("production", 1.04)], -60, 1, [("loncalar", 1), ("koyluler", 3)])]),
        new("zeal", "The loud preachers", "candles", "A young man preaches in the square against everything his grandfather did not have. He began with coffee. By the third week he had reached the window glass of the rich.",
            [("laws", .9), ("trade", .97)], new("peace", "Hold them together: no estate below 45 at the end", 45),
            ("A city that has learnt to argue: laws 6% faster", "laws", 1.06), ("A city that looks over its shoulder: trade −3%", "trade", .97),
            [new("listen", "Give him a pulpit and some of what he asks", [("laws", 1.05), ("trade", .97)], 0, 1, [("ulema", 6), ("tuccarlar", -4), ("frenk_konsolosluklari", -4)]),
             new("quiet", "Send him to a quiet village", [("trade", 1.02)], 0, -2, [("ulema", -5), ("tuccarlar", 3), ("yeniceri", 1)]),
             new("bread", "Feed the square, and it will go home", [], -70, 1, [("koyluler", 4), ("ulema", 1), ("tuccarlar", -1)])]),
        new("north", "Tall ships from the north", "galleon", "They need nine men where ours need thirty. They ask no favours, pay in good silver and measure the depth of your harbour while they wait.",
            [("trade", .94)], new("friends", "Make friends abroad: two countries at 60 or better at the end", 2),
            ("Their captains winter here: trade +4%", "trade", 1.04), ("They found a deeper harbour: trade −3%", "trade", .97),
            [new("welcome", "Rent them a quay", [("trade", 1.05)], 50, 0, [("frenk_konsolosluklari", 4), ("tuccarlar", -3), ("loncalar", -2)]),
             new("copy", "Pay a shipwright to copy them", [("trade", 1.05)], -70, 0, [("loncalar", 4), ("tuccarlar", 1), ("ulema", -1)]),
             new("close", "Our goods in our ships", [("production", 1.04)], 0, -1, [("tuccarlar", 3), ("loncalar", 2), ("frenk_konsolosluklari", -6)])]),
    ];

    public string Now { get; set; } = "";
    public string Stance { get; set; } = "";
    public int Began { get; set; }
    // "" , "begin" or "turn": the card on the table.
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public bool Turned { get; set; }
    // Money was spent half way: the harm of the age counts half.
    public bool Eased { get; set; }
    public int Next { get; set; } = FirstWeek;
    public List<AgePast> Past { get; set; } = [];
    // For the aim: what the city was, and the sum of its weeks.
    public double Start { get; set; }
    public double Fed { get; set; }
    public int Weeks { get; set; }
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public static Age Of(string id) => All.First(a => a.Id == id);
    public Age? Current => Now == "" ? null : Of(Now);
    public int Ends => Began + Length;
    private Stance? Held => Current?.Stances.FirstOrDefault(x => x.Id == Stance);
    private static double Size(SimState s) => Math.Clamp(s.Population / 4_000.0, .7, Aftermath.LargestCity);
    private static long Ease(SimState s) => (long)Math.Round(EaseSum * Size(s) / 500) * 500;

    // ---- what the rest of the game reads -------------------------------------------------

    public double Factor(string target)
    {
        var value = Past.Select(p => p.Met ? Of(p.Id).Good : Of(p.Id).Bad).Where(x => x.Target == target).Aggregate(1.0, (v, x) => v * x.Factor);
        if (Current is not { } age) return value;
        foreach (var (t, f) in age.Harm) if (t == target) value *= Eased ? 1 + (f - 1) / 2 : f;
        foreach (var (t, f) in Held?.Moves ?? []) if (t == target) value *= f;
        return value;
    }

    public double Weekly(SimState s) => (Held?.Weekly ?? 0) * Size(s);

    // ---- the aim -------------------------------------------------------------------------

    private static int Built(SimState s) => s.Works.Projects.Count(p => p.Done);
    public double Reached(SimState s, Aim aim) => aim.Kind switch
    {
        "food" => Weeks == 0 ? 1 : Fed / Weeks,
        "works" => Built(s) - Start,
        "name" => s.Reputation,
        "purse" => s.Treasury,
        "guard" => s.Dangers.Level("raid"),
        "people" => s.Population / Math.Max(1, Start),
        "guilds" => s.Estates.GetValueOrDefault(s.Works.Local("loncalar"))?.Satisfaction ?? 0,
        "peace" => s.Estates.Values.Min(e => e.Satisfaction),
        _ => s.Abroad.Partners.Count(p => ForeignMarkets.Standing(s, p.Id) >= 60),
    };
    public bool Met(SimState s, Aim aim) => Reached(s, aim) >= aim.Need;
    // Where the city stands, in the measure of the aim.
    public string Told(SimState s, Aim aim) => aim.Kind switch
    {
        "food" => FormattableString.Invariant($"{Reached(s, aim) * 100:0}% so far"), "people" => FormattableString.Invariant($"{(Reached(s, aim) - 1) * 100:+0;−0;0}% so far"),
        "purse" => FormattableString.Invariant($"{Reached(s, aim):N0} now"), "works" => FormattableString.Invariant($"{Reached(s, aim):0} of {aim.Need:0}"),
        "guard" => FormattableString.Invariant($"rank {Reached(s, aim):0} now"), _ => FormattableString.Invariant($"{Reached(s, aim):0} now"),
    };

    // ---- the cards -----------------------------------------------------------------------

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "" && Current is not null;
    public string Title(SimState s) => Asking == "turn" ? $"Half way: {char.ToLowerInvariant(Current!.Title[0])}{Current.Title[1..]}" : Current!.Title;
    public string Text(SimState s)
    {
        var age = Current!;
        var ends = $"Aim: {char.ToLowerInvariant(age.Aim.Text[0])}{age.Aim.Text[1..]}";
        return Asking == "turn"
            ? $"Two years are gone and two are left. {ends} ({Told(s, age.Aim)}). You may change your mind once. The age will not change its own."
            : $"{age.Text} For four years: {Terms(age.Harm, 0, 0, 1)}. {ends}.";
    }

    private static string Terms((string Target, double Factor)[] moves, long weekly, int reputation, double size)
    {
        static string Part(double f) => FormattableString.Invariant($"{(f < 1 ? "−" : "+")}{Math.Abs(f - 1) * 100:0}%");
        var list = moves.Select(m => m.Target switch
        {
            "harvest" => $"harvests {Part(m.Factor)}", "production" => $"workshops {Part(m.Factor)}", "price" => $"buildings cost {Part(m.Factor)}", "work" => $"crews {Part(m.Factor)}",
            "laws" => $"pace of laws {Part(m.Factor)}", "raid" => $"harm by raiders {Part(m.Factor)}", "plague" => $"harm by plague {Part(m.Factor)}", _ => $"trade {Part(m.Factor)}",
        }).ToList();
        if (weekly != 0) list.Add(FormattableString.Invariant($"{(weekly < 0 ? "costs" : "brings")} {Math.Abs(weekly) * size:0} akçe a week"));
        if (reputation != 0) list.Add($"reputation {(reputation < 0 ? "−" : "+")}{Math.Abs(reputation)}");
        return list.Count == 0 ? "it costs nothing" : string.Join(", ", list);
    }

    public CoffersAnswer[] Answers(SimState s)
    {
        if (!Pending(s)) return [];
        var age = Current!;
        if (Asking == "begin") return [.. age.Stances.Select(x => new CoffersAnswer(x.Id, $"{x.Label} ({Terms(x.Moves, x.Weekly, x.Reputation, Size(s))})", null))];
        var sum = Ease(s);
        return
        [
            new("hold", $"Stay as we are ({(Held is { } h ? char.ToLowerInvariant(h.Label[0]) + h.Label[1..] : "nothing was decided")})", null),
            new("ease", FormattableString.Invariant($"Spend what it takes ({sum:N0} akçe. The harm of these years is halved from now on)"), s.Treasury < sum ? FormattableString.Invariant($"The treasury needs {sum:N0} akçe.") : null),
            .. age.Stances.Where(x => x.Id != Stance).Select(x => new CoffersAnswer(x.Id, $"{x.Label} ({Terms(x.Moves, x.Weekly, 0, Size(s))}. Reputation −1 for changing your mind)", null)),
        ];
    }

    public void Answer(SimState s, string id)
    {
        if (Answers(s).FirstOrDefault(a => a.Id == id) is not { } answer) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (answer.Blocker is { } why) throw new InvalidOperationException(why);
        if (id == "ease") { s.AddTreasury(-Ease(s)); Eased = true; }
        else if (id != "hold")
        {
            var stance = Current!.Stances.First(x => x.Id == id);
            s.Reputation = Math.Clamp(s.Reputation + (Asking == "begin" ? stance.Reputation : -1), 0, 100);
            // It is lived with for as long as the age lasts, so it is remembered as long.
            s.Chains.Effects.RemoveAll(e => e.Until == Ends && Stance != "" && Current.Stances.First(x => x.Id == Stance).Felt.Any(f => s.Works.Local(f.Estate) == e.Estate && f.Points == e.Amount));
            foreach (var (part, points) in stance.Felt) if (s.Works.Local(part) is { Length: > 0 } estate) s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = Ends });
            Stance = id;
        }
        (Asking, Deadline) = ("", 0);
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        var week = s.Week + 1;
        if (Current is not { } age)
        {
            if (week >= s.Works.Began + Next) Begin(s, week);
            return;
        }
        Fed += s.Pops.Sum(p => p.BasicFulfillment * p.Size) / Math.Max(1, s.Population);
        Weeks++;
        if (Weekly(s) is not 0 and var due) if (due < 0) FiscalObligations.Pay(s, "age", -due); else s.AddTreasury((long)Math.Round(due));
        if (Asking != "" && week >= Deadline) Answer(s, Asking == "turn" ? "hold" : age.Stances.OrderBy(x => Math.Abs(x.Weekly)).First().Id);
        if (!Turned && week >= Began + Length / 2) (Turned, Asking, Deadline) = (true, "turn", week + AnswerWeeks);
        if (week >= Ends) End(s, age, week);
    }

    private void Begin(SimState s, int week)
    {
        if (!Rolled) (Dice, Rolled) = (new(s.Random.State ^ 0xa6e5UL), true);   // never draws from s.Random
        // Every age once before any comes back, and then never the last one again at once.
        var left = All.Where(a => Past.Count(p => p.Id == a.Id) == Past.Count / All.Length && Past.LastOrDefault()?.Id != a.Id).ToArray();
        (Now, Stance, Began, Asking, Deadline, Turned, Eased, Fed, Weeks) = (left[Math.Min(left.Length - 1, (int)(Dice.NextDouble() * left.Length))].Id, "", week, "begin", week + AnswerWeeks, false, false, 0, 0);
        Start = Current!.Aim.Kind == "people" ? s.Population : Built(s);
        s.Notify($"{Current.Title}. A new age has begun.");
    }

    private void End(SimState s, Age age, int week)
    {
        var met = Met(s, age.Aim);
        Past.Add(new() { Id = age.Id, Stance = Stance, Met = met, Week = week });
        s.Reputation = Math.Clamp(s.Reputation + (met ? 3 : -2), 0, 100);
        s.Notify($"{age.Title}: it is over. {(met ? age.Good : age.Bad).Text}, for good.");
        (Now, Stance, Asking, Deadline) = ("", "", "", 0);
        Next = week - s.Works.Began + Rest + (int)(Dice.NextDouble() * RestSpread);
    }
}
