using Sim.Core;
using Sim.Economy;

namespace Sim.Integration;

// What an empty chest does. Unpaid wages and bills used to grow in silence until the governor was dismissed. Now,
// when the city has been unable to pay for some weeks, those it owes come up the stairs and the governor has to
// choose who loses: the men on half pay, the lenders, or something the city can sell only once. What is sold stays
// sold, so every way out makes the next years a little poorer. Selling offices and common land, borrowing the silver
// of the churches and settling with creditors for less were the usual ways out of the time.
// Only in games begun with the construction start. All numbers are game-balance assumptions.
public sealed record Escape(string Id, string Label, string Name, long Cash = 0, int Reputation = 0, int Countries = 0, string Target = "", double Factor = 1);

public sealed class Straits
{
    public const double Empty = 1_000, Late = 5_000, Safe = 8_000;
    public const int WarnAfter = 4, AskAfter = 8, AnswerWeeks = 5, Rest = 52, HarvestNear = 6, HalfWeeks = 52, SettleRest = 156, Offered = 4;
    public const double HalfPay = .6, HalfTrade = .95, Settled = .5, CrownCall = 1.3;

    private static readonly (string Part, int Points)[] Cheated = [("tuccarlar", -12), ("loncalar", -8), ("frenk_konsolosluklari", -8), ("koyluler", -5), ("yeniceri", -5), ("ulema", -4)];

    // In the order in which they come to a governor's mind; the last one is asked for only when little else is left.
    public static readonly Escape[] Ways =
    [
        new("half", "Put the city's men on half pay for a year", "Half pay"),
        new("settle", "Tell everybody you owe that they will get half", "Half of every debt", Reputation: -4, Countries: -6),
        new("offices", "Sell the city's offices to those who can pay", "The offices are sold", 14_000, Target: "production", Factor: .97),
        new("plate", "Melt the silver of the houses of prayer", "The silver is melted", 11_000, -2),
        new("commons", "Sell the common fields", "The common fields are sold", 24_000, Target: "harvest", Factor: .95),
        new("crown", "Ask Istanbul to pay your debts", "Istanbul paid the debts", 6_000, -6),
    ];

    public int Weeks { get; set; }
    public int Deadline { get; set; }
    public int Next { get; set; }
    public int HalfUntil { get; set; }
    public int SettleAfter { get; set; }
    // Sold for good.
    public List<string> Sold { get; set; } = [];

    public static Escape Of(string id) => Ways.First(w => w.Id == id);
    private static bool Once(string id) => id is not ("half" or "settle");
    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Deadline > 0;
    public static long Owed(SimState s) => (long)Math.Ceiling(s.PublicArrears) + s.DeferredRemittance + s.Dues.Behind;
    public static long Cash(SimState s, Escape w) => (long)Math.Round(w.Cash * Math.Clamp(s.Population / 4_000.0, .7, 1.6) / 500) * 500;

    // ---- what the rest of the game reads -------------------------------------------------

    public double Pay(SimState s) => s.Week < HalfUntil ? HalfPay : 1;
    public double Call => Sold.Contains("crown") ? CrownCall : 1;
    public double Factor(int week, string target) => Sold.Select(Of).Where(w => w.Target == target).Aggregate(week < HalfUntil && target == "trade" ? HalfTrade : 1.0, (v, w) => v * w.Factor);

    // ---- the card ------------------------------------------------------------------------

    public static string Title => "The chest is empty";
    public static string Text(SimState s) => FormattableString.Invariant($"The city owes {Owed(s):N0} akçe and has {Math.Max(0, s.Treasury):N0}. ") + (s.Straits.Sold.Count == 0
        ? "The porters have sat down on the quay, the baker wants to see money first, and the clerk has stopped sharpening pens. Nobody shouts yet. They have come up the stairs to hear who will lose."
        : "They know the way up the stairs by now. Somebody has counted what is left to sell, and it is less than last time.");

    private bool Open(SimState s, string id) => id switch
    {
        "half" => s.Week >= HalfUntil && s.Buildings.Any(b => s.Defs.Buildings[b.DefId].PublicWorks),
        "settle" => s.Week >= SettleAfter,
        // Where the capital takes grain and not money there is no call to raise.
        "crown" => !Sold.Contains(id) && s.Works.SovereignCall(s) > 0,
        _ => !Sold.Contains(id),
    };

    public Escape[] Choices(SimState s) => [.. Ways.Where(w => Open(s, w.Id)).Take(Offered)];
    public CoffersAnswer[] Answers(SimState s) => !Pending(s) ? [] : [.. Choices(s).Select(w => new CoffersAnswer(w.Id, $"{w.Label} ({Terms(s, w)})", null))];

    private static string Terms(SimState s, Escape w)
    {
        var list = new List<string>();
        if (w.Id == "half") list.Add(FormattableString.Invariant($"saves about {Wages(s) * (1 - HalfPay) * HalfWeeks:N0} akçe in a year, and trade is {(1 - HalfTrade) * 100:0}% lower"));
        if (w.Id == "settle") list.Add(FormattableString.Invariant($"{Forgiven(s):N0} akçe of debt is gone"));
        if (w.Id == "crown") list.Add(FormattableString.Invariant($"all debts are paid. The yearly call is {(CrownCall - 1) * 100:0}% higher for good"));
        if (Cash(s, w) is > 0 and var cash) list.Add(FormattableString.Invariant($"{cash:N0} akçe for the treasury"));
        if (w.Target != "") list.Add($"{(w.Target == "harvest" ? "harvests" : "workshops")} −{(1 - w.Factor) * 100:0}% for good");
        if (w.Countries != 0) list.Add($"every country −{-w.Countries}");
        if (w.Reputation != 0) list.Add($"reputation −{-w.Reputation}");
        if (Once(w.Id)) list.Add("only once");
        return string.Join(", ", list);
    }

    // Half pay may also be ordered in time, from the Treasury page, before anybody has come up the stairs.
    // The men get at least a year on full pay in between.
    public string? HalveBlocker(SimState s) => !s.Works.Enabled || s.GameOver ? "There is nobody to pay."
        : Pending(s) ? "They are waiting for your answer already."
        : s.Week < HalfUntil ? "The city's men are on half pay already."
        : HalfUntil > 0 && s.Week < HalfUntil + Rest ? $"They were on half pay not long ago. They will not bear it again for {HalfUntil + Rest - s.Week} more weeks."
        : !Open(s, "half") ? "The city pays nobody."
        : !ChestOutlook.Short(s) ? "The chest reaches the harvest. Nobody would believe you."
        : null;

    private static double Wages(SimState s) => s.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks).Sum(b => b.Employment.Values.Sum() * b.Wage) / s.CurrencyValue;

    private static long Forgiven(SimState s) => (long)(s.PublicArrears * (1 - Settled)) + (long)(s.Dues.Behind * (1 - Settled));

    private static void Forgive(SimState s, double kept)
    {
        s.PublicPayrollArrears *= kept;
        foreach (var job in s.PayrollArrearsByJob.Keys.ToArray()) s.PayrollArrearsByJob[job] *= kept;
        foreach (var debt in s.ObligationArrears.Keys.ToArray())
            if (kept > 0) s.ObligationArrears[debt] *= kept; else s.ObligationArrears.Remove(debt);
        s.Dues.Behind = (long)(s.Dues.Behind * kept);
    }

    public void Answer(SimState s, string id)
    {
        if (id == "half" && !Pending(s))
        {
            if (HalveBlocker(s) is { } why) throw new InvalidOperationException(why);
            HalfUntil = s.Week + HalfWeeks;
            s.Notify("The city's men are on half pay for a year.");
            return;
        }
        if (!Pending(s) || Choices(s).FirstOrDefault(w => w.Id == id) is not { } way) throw new InvalidOperationException("Nobody is waiting for this answer.");
        var cash = Cash(s, way);
        switch (id)
        {
            case "half": HalfUntil = s.Week + HalfWeeks; break;
            case "settle":
                // Smaller arrears weigh less on everybody, so the grudge must be larger than that relief.
                foreach (var (part, points) in Cheated) if (s.Works.Local(part) is { Length: > 0 } estate) s.Chains.Effects.Add(new() { Estate = estate, Amount = points, Until = s.Week + SettleRest });
                Forgive(s, Settled); SettleAfter = s.Week + SettleRest; break;
            case "crown": Forgive(s, 0); s.DeferredRemittance = 0; break;
        }
        if (Once(id)) Sold.Add(id);
        s.AddTreasury(cash);
        if (way.Countries != 0) foreach (var p in s.Abroad.Partners) s.Diplomacy.Adjust(p.Id, way.Countries);
        s.Reputation = Math.Max(0, s.Reputation + way.Reputation);
        Close(s);
    }

    private void Close(SimState s) => (Deadline, Weeks, Next) = (0, 0, s.Week + Rest);

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (s.Week + 1 == HalfUntil) s.Notify("The city's men are back on full pay.");
        if (Deadline > 0)
        {
            // Money came in after all, or nobody spoke: they go down the stairs again.
            if (s.Treasury >= Safe && Owed(s) < Late) { Close(s); s.Notify("The debts are paid, and the stairs are empty again."); }
            else if (s.Week + 1 >= Deadline)
            {
                Close(s);
                s.Reputation = Math.Max(0, s.Reputation - 2);
                s.Notify("You said nothing to those who are owed money. They have told everybody else (reputation −2).");
            }
            return;
        }
        Weeks = s.Treasury < Empty && Owed(s) >= Late ? Weeks + 1 : 0;
        if (s.Week < Next || Weeks == 0) return;
        if (Weeks == WarnAfter) s.Notify(FormattableString.Invariant($"The chest is empty and {Owed(s):N0} akçe are owed. People will not wait much longer."));
        // Everybody can wait for a harvest that already stands in the fields.
        if (Weeks < AskAfter || CityWorks.WeeksToHarvest(s) <= HarvestNear || Choices(s).Length == 0) return;
        Deadline = s.Week + 1 + AnswerWeeks;
        s.Notify($"{Title}.");
    }
}
