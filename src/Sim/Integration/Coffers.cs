using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// What a full treasury does. Gold that lies idle makes labour dearer and draws people with an open
// hand: the capital, countries abroad, the soldiers, the poor. The governor may also bind money for
// ever in one of two pairs of foundations. Lent money comes back only as long as the borrower wants
// to pay. Only in games begun with the construction start. All numbers are game-balance assumptions.
public sealed record Deed(string Id, string Question, string Title, string Text, string Promise, string Icon, long Cost, (string Estate, int Points)[] Likes);
public sealed record CoffersAnswer(string Id, string Label, string? Blocker);

public sealed class CityLoan
{
    public string To { get; set; } = "";         // "crown" or a country
    public long Lent { get; set; }
    public long Part { get; set; }
    public int Left { get; set; }
    public int Next { get; set; }
    public long Back { get; set; }
    public int Missed { get; set; }
}

public sealed partial class Coffers
{
    public const long Working = 45_000, AskFrom = 35_000, LeastAsk = 5_000;
    public const double GlutScale = 320_000, MostGlut = .7, WageShare = .75, FreeLevy = .5;
    public const int Quiet = 48, QuietSpread = 26, AnswerWeeks = 6, Parts = 4, TrustStanding = 35, FirstWeek = 78;
    public const double CrownForgets = .3, CountryInterest = 1.25, GuildPart = .5, HospitalPlague = .7;
    public const double BankIncome = 110, BankRunOdds = .08, BankCover = 60_000, BankLoss = 18_000, HospitalLiving = 4;
    public const double PalaceName = 10, FreedomName = 6;

    public static readonly Deed[] Deeds =
    [
        new("hospital", "What will they remember?", "An endowed hospital", "Beds, a kitchen and a physician, paid from land that nobody may sell.", "The people live better. Plague does 30% less harm", "heart", 48_000, [("koyluler", 5), ("ulema", 4), ("yeniceri", -3)]),
        new("palace", "What will they remember?", "A palace on the hill", "Marble stairs, forty rooms, and a view over everybody else's roof.", "Reputation +10 now. The poor will always have something to whisper about", "tower", 48_000, [("tuccarlar", 3), ("yeniceri", 4), ("koyluler", -6)]),
        new("bank", "Who holds the gold?", "A bank of the city", "Merchants leave their money here and take yours at interest.", "Pays 110 akçe a week. With less than 60,000 in the treasury a rumour can empty it", "coins", 70_000, [("tuccarlar", 6), ("loncalar", 2), ("ulema", -6)]),
        new("freedom", "Who holds the gold?", "Buy the city's freedoms", "One great sum to Istanbul for a paper with a heavy seal.", "The capital takes half as much of idle gold and never borrows again. Reputation −6 now", "seal", 70_000, [("loncalar", 5), ("koyluler", 2), ("yeniceri", -6)]),
    ];

    public List<string> Done { get; set; } = [];
    public List<CityLoan> Loans { get; set; } = [];
    // The petitioner at the door.
    public string Asking { get; set; } = "";
    public string Who { get; set; } = "";
    public long Sum { get; set; }
    public int Deadline { get; set; }
    public int Next { get; set; } = FirstWeek;
    public string Last { get; set; } = "";
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    public static Deed Of(string id) => Deeds.First(d => d.Id == id);
    public bool Has(string id) => Done.Contains(id);
    private static double Size(SimState s) => Math.Clamp(s.Population / 4_000.0, .7, 1.6);
    public static long CostOf(SimState s, Deed d) => (long)Math.Round(d.Cost * Size(s) / 1_000) * 1_000;

    // ---- gold makes gold cheap -----------------------------------------------------------

    public static long Idle(SimState s) => Math.Max(0, s.Treasury - Math.Max(Working, s.Works.Reserve(s)));
    // From 0 to MostGlut: how much dearer hands have become.
    public static double Glut(SimState s) => !s.Works.Enabled ? 0 : Math.Min(MostGlut, Math.Max(0, s.Treasury - Working) / GlutScale);
    // Everybody the city hires asks for more, also where it keeps few buildings of its own.
    public const double HiredPart = .35;
    public static double WeeklyWages(SimState s) => Glut(s) * WageShare * Math.Max(s.Population * HiredPart,
        s.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks).Sum(b => b.Employment.Values.Sum() * b.Wage)) / s.CurrencyValue;

    // ---- the four deeds ------------------------------------------------------------------

    public string? DeedBlocker(SimState s, string id)
    {
        if (!s.Works.Enabled || s.GameOver) return "Nothing can be founded in this game.";
        if (Deeds.FirstOrDefault(d => d.Id == id) is not { } deed) return "Unknown foundation.";
        if (Has(id)) return "It stands already.";
        if (Deeds.FirstOrDefault(d => d.Question == deed.Question && Has(d.Id)) is { } other) return s.Works.Say($"The city has chosen: {other.Title}. That cannot be undone.");
        if (s.Works.ChaptersDone < 1) return "The city must first finish its first chapter.";
        return s.Treasury < CostOf(s, deed) ? FormattableString.Invariant($"The treasury needs {CostOf(s, deed):N0} akçe.") : null;
    }

    private void Found(SimState s, string id)
    {
        if (DeedBlocker(s, id) is { } reason) throw new InvalidOperationException(reason);
        s.AddTreasury(-CostOf(s, Of(id)));
        Done.Add(id);
        if (id == "palace") s.Reputation = Math.Min(100, s.Reputation + PalaceName);
        if (id == "freedom")
        {
            s.Reputation = Math.Max(0, s.Reputation - FreedomName);
            if (Asking == "crown") Close(s);
        }
        s.Notify(s.Works.Say($"{Of(id).Title}. It is done and cannot be undone."));
    }

    // ---- people with an open hand --------------------------------------------------------

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    private static string Money(long sum) => FormattableString.Invariant($"{sum:N0} akçe");
    private string Name => ForeignMarkets.Countries.FirstOrDefault(c => c.Id == Who)?.Name ?? "";
    private static string Capital(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    public string Title(SimState s) => s.Works.Say(Asking switch { "crown" => "Istanbul needs money", "country" => $"{Capital(Name)} asks for a loan", "soldiers" => "The janissaries have seen the chests", "poor" => "Bread money", _ => Caller(Asking)!.Title });
    public string Text(SimState s) => s.Works.Say(Asking switch
    {
        "crown" => "The war eats more than the taxes bring. A man with a sealed letter has counted your chests from the door. The capital promises four payments. It has promised before.",
        "country" => $"Their envoy praises your harbour for an hour before he names the sum. They would pay it back in four years with a quarter on top, as long as you stay friends.",
        "soldiers" => "They have kept this city quiet for ten years, they say, and what did they get for it? Tonight they stand in the courtyard without a word.",
        not "poor" => Caller(Asking)!.Text,
        _ => "Three hundred people sit on the steps of the treasury. Somebody told them how much lies inside.",
    });

    public CoffersAnswer[] Answers(SimState s)
    {
        string? Needs(long sum) => s.Treasury < sum ? $"The treasury needs {Money(sum)}." : null;
        var half = Sum / 2;
        CoffersAnswer[] all = Asking switch
        {
            "crown" =>
            [
                new("lend", $"Lend it ({Money(Sum)}. Reputation +1, and four payments, if the capital remembers)", Needs(Sum)),
                new("give", $"Give half and ask for nothing ({Money(half)}. Reputation +3)", Needs(half)),
                new("refuse", "Say the chests are empty (free. Reputation −4, and an inspector will look for himself)", null),
            ],
            "country" =>
            [
                new("lend", $"Lend it ({Money(Sum)}. {Capital(Name)} +10. A quarter more comes back in four years while they stand at {TrustStanding} or better)", Needs(Sum)),
                new("goods", $"Send half for timber and stone ({Money(half)}. They keep the yard full for a year)", Needs(half)),
                new("refuse", $"Refuse ({Capital(Name)} −8)", null),
            ],
            "soldiers" =>
            [
                new("pay", $"Pay them ({Money(Sum)}. They will remember who paid)", Needs(Sum)),
                new("work", $"Pay them to watch the coast ({Money(half)}. One step better prepared against raiders)", s.Dangers.Level("raid") >= Dangers.MostLevels ? "The coast is watched as well as it can be." : Needs(half)),
                new("refuse", "Send them home (reputation −3)", null),
            ],
            "poor" =>
            [
                new("pay", $"Open the chest ({Money(Sum)}. Reputation +1)", Needs(Sum)),
                new("work", $"Pay them to build ({Money(half)}. All works go on, and the yard gets their stone)", Needs(half)),
                new("refuse", "Clear the steps (reputation −2)", null),
            ],
            _ => [.. Caller(Asking)!.Gifts.Select(g => Offered(s, g))],
        };
        return [.. all.Select(a => a with { Label = s.Works.Say(a.Label) })];
    }

    // coffers found <deed>, or coffers answer <who>:<id>.
    public void Act(SimState s, string what, string choice)
    {
        if (what == "found") { Found(s, choice); return; }
        if (choice.Split(':') is not [var asked, var answer] || what != "answer" || !Pending(s) || asked != Asking || Answers(s).FirstOrDefault(a => a.Id == answer) is not { } a) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (a.Blocker is { } reason) throw new InvalidOperationException(reason);
        var half = Sum / 2;
        switch (asked, answer)
        {
            case ("crown", "lend"): Lend(s, "crown", Sum, 1); FiscalObligations.Recover(s, 1); break;
            case ("crown", "give"): s.AddTreasury(-half); FiscalObligations.Recover(s, 3); break;
            case ("crown", _): Lower(s, 4); s.InspectionRisk = Math.Min(1, s.InspectionRisk + .12); break;
            case ("country", "lend"): Lend(s, Who, Sum, CountryInterest); s.Diplomacy.Adjust(Who, 10); break;
            case ("country", "goods"): s.AddTreasury(-half); s.Works.SuppliedUntil = Math.Max(s.Week, s.Works.SuppliedUntil) + 52; s.Diplomacy.Adjust(Who, 3); break;
            case ("country", _): s.Diplomacy.Adjust(Who, -8); break;
            case ("soldiers", "pay"): s.AddTreasury(-Sum); break;
            case ("soldiers", "work"): s.AddTreasury(-half); s.Dangers.Levels["raid"] = s.Dangers.Level("raid") + 1; break;
            case ("soldiers", _): Lower(s, 3); break;
            case ("poor", "pay"): s.AddTreasury(-Sum); FiscalObligations.Recover(s, 1); break;
            case ("poor", "work"): s.AddTreasury(-half); s.Works.Yard["stone"] = s.Works.YardOf("stone") + half / 60.0; break;
            case ("poor", _): Lower(s, 2); break;
            default: Give(s, Caller(asked)!.Gifts.First(g => g.Id == answer)); break;
        }
        Close(s);
    }

    private static void Lower(SimState s, double points) => s.Reputation = Math.Max(0, s.Reputation - points);

    private void Lend(SimState s, string to, long sum, double grown)
    {
        s.AddTreasury(-sum);
        Loans.Add(new() { To = to, Lent = sum, Part = (long)Math.Round(sum * grown / Parts), Left = Parts, Next = s.Week + 52 });
    }

    private void Close(SimState s)
    {
        Last = Asking;
        Lately.Remove(Asking);
        Lately.Add(Asking);
        while (Lately.Count > Callers.Length) Lately.RemoveAt(0);
        (Asking, Who, Sum, Deadline) = ("", "", 0, 0);
        Next = s.Week + 1 + Quiet + (int)(Dice.NextDouble() * QuietSpread);
        // One visitor at a time: the council waits its turn.
        s.Divan.Next = Math.Max(s.Divan.Next, s.Week + 1 + Divan.Rhythm);
    }

    // ---- week by week --------------------------------------------------------------------

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (WeeklyWages(s) is > 0 and var dearer) FiscalObligations.Pay(s, "dear_hands", dearer);
        if (!Rolled) { Rolled = true; Dice = new(unchecked((s.Random.State ^ 0xc0ffe45UL) * 0x9e3779b97f4a7c15UL)); }
        if (Has("bank")) RunBank(s);
        foreach (var loan in Loans.Where(l => l.Left > 0 && s.Week + 1 >= l.Next)) Collect(s, loan);
        if (Asking != "") { if (s.Week + 1 >= Deadline) Act(s, "answer", $"{Asking}:refuse"); return; }
        if (s.Features.Events && s.Docket.Free(s) && s.Week + 1 >= Next && Idle(s) >= AskFrom) Knock(s);
    }

    private void RunBank(SimState s)
    {
        s.AddTreasury(BankIncome);
        if ((s.Week + 1) % 52 != 30 || s.Treasury >= BankCover || Dice.NextDouble() >= BankRunOdds * (1 + s.Works.Unrest(s) * 3)) return;
        var lost = (long)Math.Min(BankLoss, Math.Max(0, s.Treasury) * .6);
        s.AddTreasury(-lost);
        Lower(s, 3);
        s.Notify($"Somebody said the bank was empty, and by noon it nearly was. {Money(lost)} went out of the door.");
    }

    private void Collect(SimState s, CityLoan loan)
    {
        loan.Left--;
        loan.Next = s.Week + 1 + 52;
        var crown = loan.To == "crown";
        var name = crown ? "Istanbul" : Capital(ForeignMarkets.Get(loan.To).Name);
        var pays = crown ? Dice.NextDouble() >= CrownForgets : s.Abroad.IsOpen(s, loan.To) && ForeignMarkets.Standing(s, loan.To) >= TrustStanding;
        if (pays) { loan.Back += loan.Part; s.AddTreasury(loan.Part); }
        else loan.Missed++;
        s.Notify(s.Works.Say(pays ? $"{name} paid back {Money(loan.Part)}." : crown ? "Istanbul forgot this year's payment. Nobody will remind it twice." : $"{name} does not pay a city it no longer trusts. {Money(loan.Part)} are lost."));
    }

    public void Knock(SimState s)
    {
        var kinds = new List<string>();
        if (!Has("freedom")) kinds.Add("crown");
        var friends = s.Abroad.Partners.Where(p => !p.Closed && s.Abroad.IsOpen(s, p.Id) && ForeignMarkets.Standing(s, p.Id) >= 40 && Loans.All(l => l.To != p.Id || l.Left == 0)).Select(p => p.Id).Order(StringComparer.Ordinal).ToArray();
        if (friends.Length > 0) kinds.Add("country");
        kinds.Add("soldiers");
        kinds.Add("poor");
        kinds.AddRange(Callers.Where(c => s.Week >= c.From).Select(c => c.Id));
        // Everybody waits until nearly all the others have been here.
        var fresh = kinds.Where(k => !Lately.Contains(k) && k != Last).ToList();
        if (fresh.Count > 0) kinds = fresh; else if (kinds.Count > 1) kinds.Remove(Last);
        Asking = kinds[(int)(Dice.NextDouble() * kinds.Count)];
        Who = Asking == "country" ? friends[(int)(Dice.NextDouble() * friends.Length)] : "";
        var (share, most) = Asking switch { "crown" => (.45, 70_000), "country" => (.4, 60_000), "soldiers" or "poor" => (.2, 25_000), _ => (Caller(Asking)!.Share, Caller(Asking)!.Most) };
        Sum = Math.Clamp((long)Math.Round(Idle(s) * share / 500) * 500, LeastAsk, most);
        Deadline = s.Week + 1 + AnswerWeeks;
        s.Notify($"{Title(s)}.");
    }

    // ---- what the rest of the game reads -------------------------------------------------

    public long Owed => Loans.Sum(l => l.Left * l.Part);
    public double Levy => Has("freedom") ? FreeLevy : 1;
    public double Living => Has("hospital") ? HospitalLiving : 0;
    public double Opinion(SimState s, string estate) => Done.Sum(d => Of(d).Likes.Where(l => s.Works.Local(l.Estate) == estate).Sum(l => l.Points));
}
