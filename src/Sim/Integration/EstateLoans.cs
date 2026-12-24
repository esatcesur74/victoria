using Sim.Core;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Integration;

// Money from the estates. Each of them lends on its own terms, against workshops of the city or on the governor's
// word alone. On the day it falls due they come to the table: the money, the workshops, a right that is never taken
// back, or a seat in the governor's cabinet. A governor who sends them away finds every door closed for years.
// Creditors who took interest in rights and revenues instead of coin were common in all these cities.
// Only in games begun with the construction start. All numbers are game-balance assumptions.
public sealed record Lender(string Part, string Name, string Icon, long Sum, double Interest, int Term, string Manner, EstateRight Right);
// Weekly is what the treasury loses every week; Factor works on Target for good.
public sealed record EstateRight(string Title, string Text, long Weekly = 0, string Target = "", double Factor = 1, int Room = 0, double Laws = 1);

public sealed class EstateLoan
{
    public string Part { get; set; } = "";
    public long Lent { get; set; }
    public long Owed { get; set; }
    public int Since { get; set; }
    public int Due { get; set; }
    // Workshops that answer for the debt; empty when only the governor's word does.
    public List<string> Pledged { get; set; } = [];
    public bool Extended { get; set; }
    // Set when they stand at the table.
    public int Deadline { get; set; }
}

public sealed class LostWork
{
    public string Part { get; set; } = "";
    public string DefId { get; set; } = "";
    public string BuildingId { get; set; } = "";
    public int Week { get; set; }
}

public sealed class EstateLoans
{
    public const int MostLoans = 2, AnswerWeeks = 6, WarnWeeks = 10, ExtraWeeks = 52, GrudgeWeeks = 156, ShutWeeks = 260, MostPledged = 3;
    public const double LeastTrust = 35, WordPart = .6, WordInterest = .08, SeatInterest = .05, ExtraInterest = .25, PledgeWorth = 1.25;
    public const int RefuseName = 8, ExtraName = 1, RefuseAnger = -14, OthersAnger = -4, RightOpinion = 5, RightInfluence = 250;

    public static readonly Lender[] Lenders =
    [
        new("tuccarlar", "the merchants", "coins", 18_000, .22, 78, "They read the paper twice and lend much.",
            new("Free gates", "Their goods pass the gates untaxed", 45)),
        new("loncalar", "the guilds", "anvil", 9_000, .12, 52, "A small chest, filled by many hands.",
            new("Closed shops", "No new trade opens without their leave", Room: -1)),
        new("ulema", "the ulema", "book", 12_000, .15, 104, "Patient money. They can wait two years.",
            new("Their own court", "They judge their own people", Laws: .9)),
        new("yeniceri", "the janissaries", "shield", 14_000, .28, 52, "Quick money. They do not write letters when it is late.",
            new("The city's table", "The city feeds and houses them", 55)),
        new("koyluler", "the peasants", "wheat", 6_000, .06, 40, "A small sum for a short time. They ask for hardly anything on top.",
            new("First share", "They take their part of the harvest before anybody counts", Target: "harvest", Factor: .97)),
        new("frenk_konsolosluklari", "the consuls", "globe", 22_000, .30, 104, "The largest purse, and the longest memory.",
            new("A flag on the quay", "Their ships load first and pay less", Target: "trade", Factor: .95)),
    ];

    public List<EstateLoan> Loans { get; set; } = [];
    // Parts whose right stands for good.
    public List<string> Rights { get; set; } = [];
    public List<LostWork> Lost { get; set; } = [];
    public int ShutUntil { get; set; }
    public int Repaid { get; set; }

    public static Lender Of(string part) => Lenders.First(l => l.Part == part);
    public static string Name(SimState s, string part) => s.Works.Say(Of(part).Name) is { Length: > 0 } n ? char.ToLowerInvariant(n[0]) + n[1..] : part;
    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
    private static string Money(long sum) => FormattableString.Invariant($"{sum:N0} akçe");
    private static double Size(SimState s) => Math.Clamp(s.Population / 4_000.0, .7, 1.6);
    private static Estate? EstateOf(SimState s, string part) => s.Estates.GetValueOrDefault(s.Works.Local(part));
    public static Lender[] In(SimState s) => [.. Lenders.Where(l => EstateOf(s, l.Part) is not null)];
    public EstateLoan? Open(string part) => Loans.FirstOrDefault(l => l.Part == part);

    // ---- the terms -----------------------------------------------------------------------

    // What a workshop is worth to a lender: what it would cost to put it there today, without the rise in price.
    private static long Worth(SimState s, Building b) => s.Works.Projects.Where(p => p.BuildingId == b.Id && p.Done).Sum(p => p.Cost) is > 0 and var paid ? paid : CityWorks.Plan(b.DefId)?.Cost ?? 0;

    // Finished workshops of the city that answer for no other debt, the dearest first.
    public Building[] Free(SimState s) => [.. s.Buildings.Where(b => b.OwnerId == "state" && b.ConstructionWeeks == 0 && !s.Defs.Buildings[b.DefId].PublicWorks && CityWorks.Plan(b.DefId) is not null
        && !Loans.Any(l => l.Pledged.Contains(b.Id)) && !s.Works.Active.Any(p => p.BuildingId == b.Id)).OrderByDescending(b => Worth(s, b)).ThenBy(b => b.Id, StringComparer.Ordinal)];

    // The most a lender has to give: a content estate opens its chest wider.
    private static double Purse(SimState s, Lender l) => l.Sum * Size(s) * (.5 + (EstateOf(s, l.Part)?.Satisfaction ?? 0) / 120);
    private static long Round(double sum) => (long)Math.Floor(sum / 500) * 500;

    public Building[] Pledge(SimState s, string part)
    {
        var (take, worth, most) = (new List<Building>(), 0L, Purse(s, Of(part)));
        foreach (var b in Free(s))
        {
            if (take.Count >= MostPledged || worth * PledgeWorth >= most) break;
            take.Add(b);
            worth += Worth(s, b);
        }
        return [.. take];
    }

    public long Sum(SimState s, string part, bool shop) => shop ? Round(Math.Min(Purse(s, Of(part)), Pledge(s, part).Sum(b => Worth(s, b)) * PledgeWorth)) : Round(Purse(s, Of(part)) * WordPart);
    public static double Interest(SimState s, string part, bool shop) => Math.Max(0, Of(part).Interest + (shop ? 0 : WordInterest) - (s.Ministries.Held(s, "defterdar") == s.Works.Local(part) ? SeatInterest : 0));
    public static long Back(long sum, double interest) => (long)Math.Round(sum * (1 + interest) / 50) * 50;

    public string? Blocker(SimState s, string part, string choice)
    {
        if (!s.Works.Enabled || s.GameOver) return "Nobody lends in this game.";
        if (Lenders.All(l => l.Part != part) || EstateOf(s, part) is not { } estate) return "Unknown lender.";
        if (choice == "pay")
            return Open(part) is not { } open ? "Nothing is owed to them." : s.Treasury < open.Owed ? $"The treasury needs {Money(open.Owed)}." : null;
        if (choice is not ("shop" or "word")) return "Unknown answer.";
        if (Open(part) is not null) return "They wait for their money already.";
        if (s.Week < ShutUntil) return $"You did not pay the last one. Nobody lends for {ShutUntil - s.Week} more weeks.";
        if (Loans.Count >= MostLoans) return "Two debts are open. Nobody lends to a man with three creditors.";
        if (estate.Satisfaction < LeastTrust) return "They do not trust you enough to lend.";
        if (choice == "shop" && Free(s).Length == 0) return "The city has no workshop of its own to pledge.";
        return Sum(s, part, choice == "shop") < 1_000 ? "What you can pledge is worth too little." : null;
    }

    // ---- borrowing and paying ------------------------------------------------------------

    public void Act(SimState s, string part, string choice)
    {
        if (choice.StartsWith("due:")) { Answer(s, part, choice[4..]); return; }
        if (Blocker(s, part, choice) is { } why) throw new InvalidOperationException(why);
        if (choice == "pay") { Pay(s, Open(part)!); return; }
        var shop = choice == "shop";
        var (sum, interest) = (Sum(s, part, shop), Interest(s, part, shop));
        Loans.Add(new() { Part = part, Lent = sum, Owed = Back(sum, interest), Since = s.Week, Due = s.Week + Of(part).Term, Pledged = shop ? [.. Pledge(s, part).Select(b => b.Id)] : [] });
        s.AddTreasury(sum);
        s.Notify($"{Capital(Name(s, part))} lent the city {Money(sum)}. They want {Money(Open(part)!.Owed)} back in {Of(part).Term} weeks.");
    }

    private void Pay(SimState s, EstateLoan loan)
    {
        s.AddTreasury(-loan.Owed);
        Loans.Remove(loan);
        Repaid++;
        Note(s, loan.Part, 4, 52);
        s.Notify($"{Capital(Name(s, loan.Part))} have their money back, and they say so in the market.");
    }

    private static void Note(SimState s, string part, int points, int weeks)
    {
        if (s.Works.Local(part) is { Length: > 0 } estate) s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = s.Week + weeks });
    }

    // ---- the day it falls due ------------------------------------------------------------

    public EstateLoan? Pending(SimState s) => !s.Works.Enabled || s.GameOver ? null : Loans.Where(l => l.Deadline > 0).OrderBy(l => l.Deadline).FirstOrDefault();
    public static string Key(EstateLoan l) => $"loan-due:{l.Part}:{l.Due}";
    public static string Title(SimState s, EstateLoan l) => $"{Capital(Name(s, l.Part))} want their money";
    public string Text(SimState s, EstateLoan l) => $"You owe {Name(s, l.Part)} {Money(l.Owed)}, and the city has {Money(Math.Max(0, s.Treasury))}. " + (l.Extended
        ? "You have asked them to wait once. They have not brought a chair this time." : l.Pledged.Count > 0
        ? "They have already walked past the workshops you pledged, and one of them measured the door." : "They lent on your word alone. Now they would like to see what it weighs.");

    // A house may have fallen down or changed hands since the paper was signed.
    private static Building[] Standing(SimState s, EstateLoan l) => [.. s.Buildings.Where(b => b.OwnerId == "state" && l.Pledged.Contains(b.Id))];

    // The seat they would like best among those that are empty or held by the governor's own men.
    private static string SeatFor(SimState s, string part) => s.Ministries.Taken(s, s.Works.Local(part)) >= Ministries.Many ? "" : Ministries.Posts
        .Where(p => s.Offices.Holder(p.Id) is not { } h || h.Kind == Offices.Merit).OrderByDescending(p => p.Skill(part)).Select(p => p.Id).FirstOrDefault("");

    public CoffersAnswer[] Answers(SimState s)
    {
        if (Pending(s) is not { } l) return [];
        var list = new List<CoffersAnswer> { new("pay", $"Pay them ({Money(l.Owed)}, and they will speak well of you)", s.Treasury < l.Owed ? $"The treasury needs {Money(l.Owed)}." : null) };
        var shops = Standing(s, l);
        if (shops.Length > 0) list.Add(new("shop", $"Hand over {Told(s, shops)} (theirs for good, with all it earns)", null));
        if (!Rights.Contains(l.Part)) list.Add(new("right", $"Grant them a right: {Of(l.Part).Right.Title.ToLowerInvariant()} ({Terms(s, Of(l.Part).Right)}. For good)", null));
        else if (SeatFor(s, l.Part) is { Length: > 0 } seat) list.Add(new("seat", $"Give them a seat: {Ministries.Of(seat).Title.ToLowerInvariant()} ({Ministries.Effect(s, seat, l.Part)}. It cannot be taken back for {Ministries.Bound / 52} years)", null));
        if (!l.Extended) list.Add(new("wait", $"Ask for one more year ({Money(Back(l.Owed, ExtraInterest))} then, reputation −{ExtraName}. Only once)", null));
        list.Add(new("refuse", $"Send them away (reputation −{RefuseName}. They will not forget it for {GrudgeWeeks / 52} years, and nobody lends for {ShutWeeks / 52})", null));
        return [.. list];
    }

    public static string Terms(SimState s, EstateRight r)
    {
        var list = new List<string> { r.Text };
        if (r.Weekly > 0) list.Add($"costs {Weekly(s, r)} akçe a week");
        if (r.Target != "") list.Add($"{(r.Target == "harvest" ? "harvests" : "trade")} −{(1 - r.Factor) * 100:0}%");
        if (r.Room < 0) list.Add("room for one trade less");
        if (r.Laws < 1) list.Add($"laws {(1 - r.Laws) * 100:0}% slower");
        return string.Join(", ", list);
    }

    private static string Told(SimState s, Building[] shops) => shops.Length switch
    {
        1 => $"the {Work(shops[0].DefId)}",
        2 => $"the {Work(shops[0].DefId)} and the {Work(shops[1].DefId)}",
        _ => $"the {Work(shops[0].DefId)} and {shops.Length - 1} more workshops",
    };
    // Put into the player's words on the screen; here only the plain name of the work.
    public static string Work(string def) => def.Replace('_', ' ');

    private void Answer(SimState s, string part, string id)
    {
        if (Pending(s) is not { } l || l.Part != part || Answers(s).FirstOrDefault(a => a.Id == id) is not { } answer) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (answer.Blocker is { } why) throw new InvalidOperationException(why);
        switch (id)
        {
            case "pay": Pay(s, l); return;
            case "shop": Seize(s, l); break;
            case "right": Grant(s, part); break;
            case "seat": s.Ministries.Give(s, SeatFor(s, part), part, Ministries.Bound); break;
            case "wait":
                (l.Owed, l.Due, l.Deadline, l.Extended) = (Back(l.Owed, ExtraInterest), s.Week + ExtraWeeks, 0, true);
                s.Reputation = Math.Max(0, s.Reputation - ExtraName);
                return;
            case "refuse":
                s.Reputation = Math.Max(0, s.Reputation - RefuseName);
                foreach (var other in In(s)) Note(s, other.Part, other.Part == part ? RefuseAnger : OthersAnger, other.Part == part ? GrudgeWeeks : 52);
                ShutUntil = s.Week + ShutWeeks;
                break;
        }
        Loans.Remove(l);
    }

    private void Grant(SimState s, string part)
    {
        Rights.Add(part);
        s.Notify($"{Capital(Name(s, part))} hold a right for good: {Of(part).Right.Title.ToLowerInvariant()}. The debt is gone.");
    }

    private void Seize(SimState s, EstateLoan l)
    {
        var (owner, funder) = l.Part switch { "tuccarlar" => ("merchant", "merchants"), "ulema" => ("vakif", "vakif"), var part => ($"estate_{part}", part) };
        if (s.Owners.All(o => o.Id != owner)) s.Owners.Add(new() { Id = owner, Name = s.Defs.Estates[s.Works.Local(l.Part)].Name, Type = "estate" });
        foreach (var b in Standing(s, l))
        {
            b.OwnerId = owner;
            foreach (var p in s.Works.Projects.Where(p => p.BuildingId == b.Id)) p.Funder = funder;
            foreach (var lot in s.Warehouses.SelectMany(w => w.ProducerLots).Where(x => x.BuildingId == b.Id)) lot.OwnerId = owner;
            Lost.Add(new() { Part = l.Part, DefId = b.DefId, BuildingId = b.Id, Week = s.Week });
            s.Notify($"{Capital(Name(s, l.Part))} took the {Work(b.DefId)} for a debt. It works for them now.");
        }
    }

    // ---- what the rest of the game reads -------------------------------------------------

    public static long Weekly(SimState s, EstateRight r) => (long)Math.Round(r.Weekly * Size(s) / 5) * 5;
    public long Weekly(SimState s) => Rights.Sum(r => Weekly(s, Of(r).Right));
    public double Factor(string target) => Rights.Select(r => Of(r).Right).Where(r => r.Target == target).Aggregate(1.0, (v, r) => v * r.Factor);
    public double Laws => Rights.Aggregate(1.0, (v, r) => v * Of(r).Right.Laws);
    public int Room => Rights.Sum(r => Of(r).Right.Room);
    public double Opinion(SimState s, string estate) => Rights.Count(r => s.Works.Local(r) == estate) * RightOpinion;
    public double Influence(SimState s, string estate) => Rights.Count(r => s.Works.Local(r) == estate) * RightInfluence;
    // Debts that fall due before long are not money to build with.
    public long Soon(SimState s) => Loans.Where(l => l.Due - s.Week <= 26).Sum(l => l.Owed);

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (Weekly(s) is > 0 and var due) FiscalObligations.Pay(s, "estate_rights", due);
        foreach (var l in Loans.ToArray())
        {
            if (l.Deadline == 0 && s.Week + 1 == l.Due - WarnWeeks) s.Notify($"In {WarnWeeks} weeks {Name(s, l.Part)} want {Money(l.Owed)} back.");
            if (l.Deadline == 0 && s.Week + 1 >= l.Due) l.Deadline = s.Week + 1 + AnswerWeeks;
            else if (l.Deadline > 0 && s.Week + 1 >= l.Deadline) Silence(s, l);
        }
    }

    // They help themselves: first to the money, then to what was pledged, then to a right.
    private void Silence(SimState s, EstateLoan l)
    {
        if (s.Treasury >= l.Owed) { Pay(s, l); return; }
        if (Standing(s, l).Length > 0) Seize(s, l);
        else if (!Rights.Contains(l.Part)) Grant(s, l.Part);
        else
        {
            s.Reputation = Math.Max(0, s.Reputation - RefuseName);
            Note(s, l.Part, RefuseAnger, GrudgeWeeks);
            ShutUntil = s.Week + ShutWeeks;
            s.Notify($"{Capital(Name(s, l.Part))} never saw their money again. Everybody knows it (reputation −{RefuseName}).");
        }
        Loans.Remove(l);
    }
}
