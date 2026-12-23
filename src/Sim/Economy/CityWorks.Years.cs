using Sim.Core;

namespace Sim.Economy;

public sealed record CityPath(string Id, string Title, string Text, double Food, double Craft, (string Target, double Factor)[] Effects, (string Estate, int Opinion)[] Opinion);
public sealed record YearPlan(string Id, string Title, string Text, long Cost, double Reputation, double Pace, double Price,
    (string Target, double Factor)[] Effects, (string Estate, int Opinion)[] Opinion);
public sealed record ChapterGoal(string Text, double Now, double Target);
public sealed record Chapter(string Id, string Title, string Why, string Reward);

// What follows the first year: an account every New Year with a plan for the next one, chapters
// that give the century a direction, and the one-time choice of what the city lives by.
// All numbers are game-balance assumptions.
public sealed partial class CityWorks
{
    public const int YearWeeks = 6;
    public const double ChapterReputation = 5;
    // Each work finished in the year lifts the governor's standing, up to this many.
    public const int CountedWorks = 4;
    // Istanbul leaves a city its working money and takes a share of what lies idle above it.
    public const long IdleGold = 100_000;
    public const double IdleShare = .4;
    // A hoard draws more than its share: this much on top of it from what lies above RichGold.
    public const long RichGold = 250_000;
    public const double RichShare = .35;
    private static readonly string[] FoodWorks = ["water_mill", "bakery", "wheat_farm", "barley_farm", "olive_grove_press", "fishing_boat"];
    private static readonly string[] FoodGoods = ["wheat", "barley", "flour", "bread", "fish", "olive_oil"];

    public static readonly CityPath[] CityPaths =
    [
        new("granary", "A granary for the empire", "Food works cost a quarter less, workshops a quarter more. Harvests +5% for good", .75, 1.25,
            [("harvest", 1.05)], [("koyluler", 4), ("tuccarlar", -4)]),
        new("workshops", "A city of workshops", "Workshops cost a quarter less, food works 15% more. All workshops make 5% more for good", 1.15, .75,
            [("production", 1.05)], [("loncalar", 5), ("koyluler", -4)]),
        new("harbour", "A harbour for the world", "Every trade line carries 15% more for good, every country +5. All works cost 10% more", 1.1, 1.1,
            [("trade", 1.15)], [("tuccarlar", 5), ("yeniceri", -4)]),
    ];

    public static readonly YearPlan[] YearPlans =
    [
        new("builders", "A year for the builders", "1,500 akçe. Works go 25% faster. Guilds +3, peasants −3", 1_500, 0, 1.25, 1, [], [("loncalar", 3), ("koyluler", -3)]),
        new("dole", "Open the soup kitchens", "2,500 akçe. Reputation +3, peasants +6, merchants −3", 2_500, 3, 1, 1, [], [("koyluler", 6), ("tuccarlar", -3)]),
        new("fair", "Hold a great fair", "1,500 akçe. Trade +12%, every country +3. Merchants +5, guilds −4", 1_500, 0, 1, 1, [("trade", 1.12)], [("tuccarlar", 5), ("loncalar", -4)]),
        new("porte", "Send gifts to the Porte", "3,000 akçe. Reputation +6, peasants −3", 3_000, 6, 1, 1, [], [("koyluler", -3)]),
        new("seed", "Hand out seed corn", "2,000 akçe. Harvests +8%. Peasants +4, janissaries −3", 2_000, 0, 1, 1, [("harvest", 1.08)], [("koyluler", 4), ("yeniceri", -3)]),
        new("guilds", "Let the guilds set the terms", "Free. Works cost 10% less. Guilds +6, merchants −5", 0, 0, 1, .9, [], [("loncalar", 6), ("tuccarlar", -5)]),
    ];

    public static readonly Chapter[] Chapters =
    [
        new("feed", "A city that feeds itself", "A hungry city obeys nobody. Fill the shelves first.", "Reputation +5, and you decide what the city lives by"),
        new("craft", "Smoke over the workshops", "Raw goods leave cheap and come back dear. Make things here.", "Reputation +5 and a third building crew's wage paid for good"),
        new("harbour", "The first harbour of the Aegean", "Ships go where cargo waits and nobody riots.", "Reputation +5 and 5,000 akçe"),
        new("century", "A city for the century", "What stands when you are gone is your name.", "Reputation +5 and 2,000 points of legacy"),
    ];

    public string Path { get; set; } = "";
    public int ChaptersDone { get; set; }
    public bool FreeCrew { get; set; }
    // The week of the open yearly account, 0 when none is open.
    public int YearAsked { get; set; }
    public string Year { get; set; } = "";
    public int YearUntil { get; set; }
    // Last New Year's figures, so that the account can say what changed.
    public int LastPeople { get; set; }
    public long LastTreasury { get; set; }
    public int LastWorks { get; set; }

    private CityPath? Chosen => CityPaths.FirstOrDefault(p => p.Id == Path);
    private YearPlan? Running => YearPlans.FirstOrDefault(p => p.Id == Year);
    private double PathCost(string def) => Chosen is not { } p ? 1 : FoodWorks.Contains(def) ? p.Food : p.Craft;
    private double YearCost => Running?.Price ?? 1;
    private double YearPace => Running?.Pace ?? 1;

    private double YearOpinion(int week, string estate) =>
        (Chosen?.Opinion.Where(o => o.Estate == estate).Sum(o => o.Opinion) ?? 0) +
        (Running?.Opinion.Where(o => o.Estate == estate).Sum(o => o.Opinion) ?? 0);

    // ---- chapters ----------------------------------------------------------------------

    // The chapters begin when the first-year tasks are over, done or not.
    public Chapter? CurrentChapter(SimState s) => Enabled && (CurrentTask is null || s.Week >= Began + 53) && ChaptersDone < Chapters.Length ? Chapters[ChaptersDone] : null;

    public ChapterGoal[] Goals(SimState s, string chapter) => chapter switch
    {
        "feed" =>
        [
            new("The scarcest food, percent supplied", Math.Floor(FoodGoods.Where(g => g != "fish" || Style.NoSea == "").Min(g => Supply(s, g)) * 100), 75),
            new("People", s.Population, 3_000), new("Works finished", Projects.Count(p => p.Done), 6),
        ],
        "craft" =>
        [
            new("Different workshops opened", Projects.Where(p => p.Done && !FoodWorks.Contains(p.DefId)).Select(p => p.DefId).Distinct().Count(), 4),
            new("People", s.Population, 4_500), new("Works finished", Projects.Count(p => p.Done), 14),
        ],
        "harbour" =>
        [
            new("Goods traded in all", Math.Floor(s.TotalTradeVolume), 30_000), new("People", s.Population, 6_500),
            new("Least content estate", Math.Floor(s.Estates.Values.Min(e => e.Satisfaction)), 40),
        ],
        _ =>
        [
            new("People", s.Population, 10_000), new("Works finished", Projects.Count(p => p.Done), 40), new("Reputation", Math.Floor(s.Reputation), 70),
        ],
    };

    public void StepChapters(SimState s)
    {
        if (CurrentChapter(s) is not { } chapter || Goals(s, chapter.Id).Any(g => g.Now < g.Target)) return;
        ChaptersDone++;
        Politics.FiscalObligations.Recover(s, ChapterReputation);
        switch (chapter.Id)
        {
            case "craft": FreeCrew = true; Crews = Math.Max(Crews, OpeningCrews + 1); break;
            case "harbour": s.AddTreasury(5_000); break;
            case "century": s.GoalScore += 2_000; break;
        }
        s.Notify(Say($"Chapter complete: {chapter.Title}."));
    }

    public bool PathPending(SimState s) => Enabled && !s.GameOver && ChaptersDone >= 1 && Path == "";

    public void ChoosePath(SimState s, string id)
    {
        if (!PathPending(s)) throw new InvalidOperationException(Path != "" ? "The city has already chosen. This cannot be undone." : "The city cannot choose yet.");
        var p = CityPaths.FirstOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Unknown choice.");
        Path = id;
        foreach (var (target, factor) in p.Effects)
            s.Modifiers.Add(new() { Id = $"path_{target}", Target = target, Multiplier = factor, ExpiresWeek = int.MaxValue });
        if (id == "harbour") s.Abroad.Everyone(s, 5);
        s.Notify(Say($"The city has chosen for good: {p.Title}."));
    }

    // ---- the yearly account ------------------------------------------------------------

    public bool YearPending(SimState s) => Enabled && !s.GameOver && YearAsked > 0;

    // Three of the six plans, never the same three two years running.
    public YearPlan[] YearOffers(SimState s)
    {
        var year = YearAsked / 52;
        return [.. new[] { year, year + 1, year + 3 }.Select(i => YearPlans[i % YearPlans.Length])];
    }

    public string? YearBlocker(SimState s, string id) => !YearPending(s) ? "The account is not open now."
        : YearOffers(s).FirstOrDefault(p => p.Id == id) is not { } plan ? "Unknown choice."
        : s.Treasury < plan.Cost ? FormattableString.Invariant($"The treasury needs {plan.Cost:N0} akçe.") : null;

    public void ChooseYear(SimState s, string id)
    {
        if (YearBlocker(s, id) is { } reason) throw new InvalidOperationException(reason);
        var plan = YearPlans.First(p => p.Id == id);
        s.AddTreasury(-plan.Cost);
        if (plan.Reputation > 0) Politics.FiscalObligations.Recover(s, plan.Reputation);
        if (id == "fair") s.Abroad.Everyone(s, 3);
        (Year, YearUntil) = (id, YearAsked + 52);
        CloseYear(s);
        foreach (var (target, factor) in plan.Effects)
            s.Modifiers.Add(new() { Id = $"year_{target}", Target = target, Multiplier = factor, ExpiresWeek = YearUntil });
        s.Notify(Say($"The plan of the year: {plan.Title}."));
    }

    public string YearReport(SimState s)
    {
        static string Change(long now, long then) => FormattableString.Invariant($"{(now < then ? "−" : "+")}{Math.Abs(now - then):N0}");
        var worst = Shortages(s).FirstOrDefault();
        var works = Projects.Count(p => p.Done && !p.Private);
        return FormattableString.Invariant($"People {s.Population:N0} ({Change(s.Population, LastPeople)}). Treasury {s.Treasury:N0} ({Change(s.Treasury, LastTreasury)}). Works finished this year: {works - LastWorks}. ") +
            (worst is null ? "Nothing is short." : $"Shortest supply: {worst.Good.Replace('_', ' ')}, {worst.Met * 100:0}%.") + " What shall the new year be for?";
    }

    private void StepYears(SimState s)
    {
        StepOvens(s);
        if (Year != "" && s.Week + 1 >= YearUntil) Year = "";
        if (YearAsked > 0 && s.Week + 1 >= YearAsked + YearWeeks) CloseYear(s);
        if ((s.Week + 1 - Began) % 52 == 0)
        {
            YearAsked = s.Week + 1;
            StepSovereign(s);
            Politics.FiscalObligations.Recover(s, Math.Min(CountedWorks, Projects.Count(p => p.Done && !p.Private) - LastWorks));
            if (IdleLevy(s) is > 0 and var levy)
            {
                s.AddTreasury(-levy);
                s.Notify(Say(FormattableString.Invariant($"Istanbul saw idle gold in the treasury and took {levy:N0} akçe.")));
            }
        }
        StepChapters(s);
    }

    // What Istanbul would take at New Year from the treasury as it stands now.
    public static long IdleLevy(SimState s) => (long)((Math.Max(0, s.Treasury - IdleGold) * IdleShare + Math.Max(0, s.Treasury - RichGold) * RichShare) * s.Coffers.Levy);

    // No plan is also a plan: the year simply runs on.
    private void CloseYear(SimState s) { YearAsked = 0; Remember(s); }
    private void Remember(SimState s) => (LastPeople, LastTreasury, LastWorks) = (s.Population, s.Treasury, Projects.Count(p => p.Done && !p.Private));
}
