using Sim.Core;

namespace Sim.Economy;

// Great works. Each answers a question the city can answer only once: the first stone of one closes
// the other for ever. They take years, eat timber, stone and iron, want one costly thing the land
// does not give, keep one crew busy, and stay for good. All numbers are game-balance assumptions.
public sealed record GreatWork(string Id, string Question, string Title, string Text, string Promise, string Study, long Cost,
    (double Timber, double Stone, double Iron) Bill, string[] Rare, double RareNeed,
    (string Target, double Factor)[] Effects, (string Estate, double Points)[] Likes, string InlandTitle = "", string InlandText = "");

public sealed class GreatSite
{
    public string Id { get; set; } = "";
    public int Started { get; set; }
    // Stages finished, and the one in hand: how it is built and the weeks of work left in it.
    public int Stage { get; set; }
    public string Builder { get; set; } = "";
    public double Left { get; set; }
    public string Rare { get; set; } = "";
    // The week the site fell silent, waiting for the next order.
    public int Idle { get; set; }
    public int CrackUntil { get; set; }
    public string Crack { get; set; } = "";
    public int DoneWeek { get; set; }
    public long Paid { get; set; }
}

public sealed partial class CityWorks
{
    public const int GreatStages = 3, GreatChapter = 2, GreatYears = 8, CrackWeeks = 6, GreatIdle = 26, MasterStanding = 60;
    public const double StageWeeks = 44, GreatUpkeep = 90, GreatRise = .7, CrackShare = .25, RedoWeeks = 14, Hidden = .6, LevyAnger = .1, IdleOpinion = -3;
    private static readonly double[] StageShare = [.3, .3, .4];
    public static readonly string[] StageNames = ["The foundations", "The walls", "The last stones"];

    public static readonly (string Id, string Title, string Text)[] GreatQuestions =
    [
        ("gate", "What meets a stranger at the gate?", "An open hand or a closed fist."),
        ("craft", "Who makes the city rich?", "The small masters or the great masters."),
        ("name", "What will they remember?", "What they drank or what they read."),
    ];

    public static readonly (string Id, string Title, string Text, double Pace, double Price)[] Builders =
    [
        ("own", "The city's own masters", "The plain price, the plain pace", 1, 1),
        ("foreign", "Masters from abroad", "40% faster, 30% dearer. A country must like you", 1.4, 1.3),
        ("levy", "Forced labour", "20% faster, 30% cheaper. Peasants pay for it", 1.2, .7),
    ];

    public static readonly GreatWork[] GreatWorks =
    [
        new("harbour", "gate", "The deep harbour", "A stone mole half a mile long, where forty ships lie safe in winter.", "All trade carries 18% more. Room for 2 more trades. Every country +5",
            "charts", 54_000, (620, 760, 110), ["tools", "copperware"], 40, [("trade", 1.18)], [("tuccarlar", 6), ("frenk_konsolosluklari", 4), ("yeniceri", -4), ("ulema", -2)],
            "The great caravan road", "A paved road over the mountains, with a bridge at every river."),
        new("walls", "gate", "The great walls", "Bastions and guns on every side. Nobody will take this city by surprise again.", "Raiders find it half as easy. Anger grows a third slower. Every country −5",
            "powder", 58_000, (480, 1_050, 150), ["gunpowder", "copperware"], 24, [("corsair_defense", 1.8)], [("yeniceri", 7), ("koyluler", 2), ("tuccarlar", -4), ("frenk_konsolosluklari", -4)]),
        new("bazaar", "craft", "The covered bazaar", "Four hundred shops under one roof of lead and glass, every street a trade.", "Room for 3 more trades. All workshops make 4% more. Reputation +4",
            "kilns", 48_000, (560, 620, 90), ["glass", "copperware"], 20, [("production", 1.04)], [("loncalar", 7), ("ulema", 2), ("tuccarlar", -3), ("frenk_konsolosluklari", -3)]),
        new("mills", "craft", "The great mills", "Three hundred people under one roof, one bell, one owner.", "All workshops make 12% more. The working hands live worse for good",
            "manufactory", 62_000, (700, 480, 260), ["tools", "copperware"], 60, [("production", 1.12)], [("tuccarlar", 7), ("loncalar", -8), ("ulema", -2)]),
        new("waters", "name", "The long aqueduct", "Water from the hills to a fountain in every quarter.", "Everybody lives better for good. Harvests +6%",
            "medicine", 56_000, (380, 1_150, 80), ["copperware", "tools"], 30, [("harvest", 1.06)], [("koyluler", 7), ("ulema", 3), ("tuccarlar", -4)]),
        new("library", "name", "The great library", "Ten thousand books and a lamp for every reader.", "Scholars learn half as fast again. Reputation +10",
            "ledgers", 52_000, (460, 700, 70), ["paper", "glass"], 60, [], [("ulema", 7), ("frenk_konsolosluklari", 2), ("yeniceri", -5), ("koyluler", -2)]),
    ];

    public List<GreatSite> Sites { get; set; } = [];
    public bool GreatOpened { get; set; }

    public bool Inland => Style.NoSea != "";
    public static GreatWork GreatOf(string id) => GreatWorks.First(w => w.Id == id);
    public string GreatTitle(GreatWork w) => Inland && w.InlandTitle != "" ? w.InlandTitle : Say(w.Title);
    public string GreatText(GreatWork w) => Inland && w.InlandText != "" ? w.InlandText : Say(w.Text);
    public GreatSite? SiteOf(string id) => Sites.FirstOrDefault(x => x.Id == id);
    public GreatSite? OpenSite => Sites.FirstOrDefault(x => x.DoneWeek == 0);
    // The crew that a stage keeps from every other order.
    private int GreatCrew => OpenSite is { Left: > 0 } ? 1 : 0;
    private double Strength(string id) => SiteOf(id) is { DoneWeek: > 0 } x ? x.Crack == "hide" ? Hidden : 1 : 0;

    private double GreatLiving(string id) => 5 * Strength("waters") - (id == "hands" ? 4 * Strength("mills") : 0);
    private double GreatCalm => 1 - Strength("walls") / 3;
    private double GreatThought => 1 + .5 * Strength("library");
    private int GreatRoom => (int)Math.Round(2 * Strength("harbour") + 3 * Strength("bazaar"));
    private double GreatDues => GreatUpkeep * Sites.Count(x => x.DoneWeek > 0);
    private double GreatOpinion(int week, string part) => Sites.Where(x => x.DoneWeek > 0).Sum(x => GreatOf(x.Id).Likes.Where(l => l.Estate == part).Sum(l => l.Points)) +
        (part is "loncalar" or "koyluler" && OpenSite is { Left: <= 0 } silent && week - silent.Idle >= GreatIdle ? IdleOpinion : 0);

    public static double PaceOf(string builder) => Builders.First(b => b.Id == builder).Pace;
    // Every great work after the first is much dearer than the last: masters, stone and patience run short.
    private double GreatScale(string id) => 1 + GreatRise * Sites.TakeWhile(x => x.Id != id).Count();
    public long GreatCost(string id, string builder)
    {
        var stage = Math.Min(SiteOf(id)?.Stage ?? 0, GreatStages - 1);
        return (long)Math.Round(GreatOf(id).Cost * GreatScale(id) * StageShare[stage] * Builders.First(b => b.Id == builder).Price / 100) * 100;
    }
    public long GreatWhole(string id) => (long)Math.Round(GreatOf(id).Cost * GreatScale(id));
    public long MendCost(GreatSite x) => (long)Math.Round(GreatOf(x.Id).Cost * GreatScale(x.Id) * CrackShare / 100) * 100;

    // What one stage eats.
    public Dictionary<string, double> StageBill(string id, string rare)
    {
        var w = GreatOf(id);
        return new Dictionary<string, double> { ["timber"] = w.Bill.Timber / GreatStages, ["stone"] = w.Bill.Stone / GreatStages, ["iron"] = w.Bill.Iron / GreatStages, [rare] = w.RareNeed / GreatStages };
    }
    // The first of the costly things that some country in reach sells.
    public string RareOf(SimState s, GreatWork w) => SiteOf(w.Id) is { Left: > 0 } site ? site.Rare : w.Rare.FirstOrDefault(g => s.Abroad.Partners.Any(p => !p.Closed && p.Lots.Any(l => l.Good == g))) ?? w.Rare[0];

    private double GreatNeed(string good) => OpenSite is { Left: > 0 } x ? StageBill(x.Id, x.Rare).GetValueOrDefault(good) * x.Left / StageWeeks : 0;
    // The first material that holds the great work up now, or "".
    public string GreatLack(GreatSite x) => x.Left <= 0 ? "" : StageBill(x.Id, x.Rare).Where(n => YardOf(n.Key) < n.Value / StageWeeks * .5).OrderBy(n => YardOf(n.Key)).Select(n => n.Key).FirstOrDefault() ?? "";

    // The country whose masters would come: the one that likes the city best.
    public static string MastersAbroad(SimState s) => s.Abroad.Partners.Where(p => s.Abroad.IsOpen(s, p.Id) && Trade.ForeignMarkets.Standing(s, p.Id) >= MasterStanding)
        .OrderByDescending(p => Trade.ForeignMarkets.Standing(s, p.Id)).Select(p => p.Id).FirstOrDefault() ?? "";

    // A grown city, or one that feeds itself and has had a governor for years.
    public bool GreatOpen(SimState s) => ChaptersDone >= GreatChapter || ChaptersDone >= 1 && s.Week >= Began + 52 * GreatYears;

    // Why the work itself cannot go on, whoever builds it.
    public string? GreatBlocker(SimState s, string id)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (GreatWorks.FirstOrDefault(w => w.Id == id) is not { } work) return "Unknown work.";
        if (SiteOf(id) is { } site) return site.DoneWeek > 0 ? "It stands." : site.Left > 0 ? "The masters are at work." : null;
        if (Sites.FirstOrDefault(x => GreatOf(x.Id).Question == work.Question) is { } other) return $"The city has chosen: {GreatTitle(GreatOf(other.Id))}. This cannot be undone.";
        if (!GreatOpen(s)) return Say($"First finish the chapter: {Chapters[GreatChapter - 1].Title}. A city that feeds itself may also begin after {GreatYears} years.");
        if (OpenSite is { } open) return $"One great work at a time. {GreatTitle(GreatOf(open.Id))} is not finished.";
        return Knows(work.Study) ? null : $"First the city must learn: {Say(StudyOf(work.Study).Title)}.";
    }

    public string? GreatBlocker(SimState s, string id, string builder) => GreatBlocker(s, id) is { } why ? why
        : Builders.All(b => b.Id != builder) ? "Unknown builders."
        : builder == "foreign" && MastersAbroad(s) == "" ? $"No country likes the city well enough. It takes {MasterStanding} standing."
        : s.Treasury < GreatCost(id, builder) ? FormattableString.Invariant($"The treasury needs {GreatCost(id, builder):N0} akçe.") : null;

    // great <work> with begin:<builders>, or an answer to a crack: mend, redo, hide.
    public void Raise(SimState s, string id, string what)
    {
        if (what is "mend" or "redo" or "hide")
        {
            if (CrackPending(s) is not { } cracked || cracked.Id != id) throw new InvalidOperationException("Nothing is cracked.");
            if (what == "mend" && s.Treasury < MendCost(cracked)) throw new InvalidOperationException(FormattableString.Invariant($"The treasury needs {MendCost(cracked):N0} akçe."));
            Answer(s, cracked, what);
            return;
        }
        if (!what.StartsWith("begin:")) throw new InvalidOperationException("Unknown order.");
        var builder = what[6..];
        if (GreatBlocker(s, id, builder) is { } reason) throw new InvalidOperationException(reason);
        var work = GreatOf(id);
        var cost = GreatCost(id, builder);
        var site = SiteOf(id);
        if (site is null)
        {
            Sites.Add(site = new() { Id = id, Started = s.Week });
            s.Notify($"The first stone is laid: {GreatTitle(work)}. There is no way back.");
        }
        s.AddTreasury(-cost);
        site.Paid += cost;
        // Each stage buys the costly thing from whoever still sells one.
        site.Rare = RareOf(s, work);
        (site.Builder, site.Left) = (builder, StageWeeks);
        if (builder == "foreign") s.Diplomacy.Adjust(MastersAbroad(s), 3);
        if (builder == "levy" && Classes.FirstOrDefault(c => c.Id == "country") is { } folk) folk.Anger = Math.Min(1, folk.Anger + LevyAnger);
    }

    public GreatSite? CrackPending(SimState s) => Enabled && !s.GameOver ? Sites.FirstOrDefault(x => x.CrackUntil > 0 && x.Crack == "") : null;

    private void Answer(SimState s, GreatSite x, string what)
    {
        x.Crack = what;
        var name = GreatTitle(GreatOf(x.Id));
        switch (what)
        {
            case "mend": s.AddTreasury(-MendCost(x)); x.Paid += MendCost(x); s.Notify($"{name}: the crack is cut out and closed with iron."); break;
            case "redo": x.Left += RedoWeeks; s.Notify($"{name}: the cracked wall comes down and is built again."); break;
            default: s.Notify($"{name}: plaster covers the crack. It will never be what it could have been."); break;
        }
    }

    private void StepGreat(SimState s)
    {
        if (!GreatOpened && GreatOpen(s))
        {
            GreatOpened = true;
            s.Notify("The city is large enough for a great work. Open Council, then Great works.");
        }
        if (CrackPending(s) is { } cracked && s.Week + 1 >= cracked.CrackUntil) Answer(s, cracked, "hide");
        if (OpenSite is not { Left: > 0 } x) return;
        var step = Math.Min(x.Left, PaceOf(x.Builder));
        x.Left -= step * DrawFrom(StageBill(x.Id, x.Rare), step / StageWeeks);
        // Once in every great work, halfway up the walls, something gives way.
        if (x.Stage == 1 && x.CrackUntil == 0 && x.Left <= StageWeeks / 2)
        {
            x.CrackUntil = s.Week + 1 + CrackWeeks;
            s.Notify($"{GreatTitle(GreatOf(x.Id))}: a crack runs through the new wall.");
        }
        if (x.Left > 1e-9) return;
        if (CrackPending(s) is { } open) Answer(s, open, "hide");
        (x.Left, x.Idle) = (0, s.Week + 1);
        if (++x.Stage < GreatStages) s.Notify($"{GreatTitle(GreatOf(x.Id))}: {StageNames[x.Stage - 1].ToLowerInvariant()} are done. The masters wait for the next order.");
        else Complete(s, x);
    }

    private void Complete(SimState s, GreatSite x)
    {
        x.DoneWeek = s.Week + 1;
        var strength = Strength(x.Id);
        foreach (var (target, factor) in GreatOf(x.Id).Effects)
            s.Modifiers.Add(new() { Id = $"great_{x.Id}_{target}", Target = target, Multiplier = 1 + (factor - 1) * strength, ExpiresWeek = int.MaxValue });
        if (x.Id is "harbour" or "walls") s.Abroad.Everyone(s, x.Id == "harbour" ? 5 : -5);
        Politics.FiscalObligations.Recover(s, (x.Id switch { "library" => 10, "bazaar" => 4, _ => 0 } + 3) * strength);
        s.GoalScore += (int)(3_000 * strength);
        s.Notify($"It stands: {GreatTitle(GreatOf(x.Id))}. Your name is cut into the stone.");
    }
}
