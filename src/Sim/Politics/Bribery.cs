using Sim.Core;

namespace Sim.Politics;

// POL-60: bribes and secret deals. About once in two years an estate offers the governor money
// for a favour. Taking it fills the family purse (POL-70), costs the city and leaves evidence;
// refusing quietly cools the estate; reporting it wins reputation and makes an enemy.
// Evidence is exposed by the annual inspection or by an informant, and each piece is charged
// exactly once: reputation, restitution from the family purse first, and a sanction on the office
// (probation the first time, dismissal the second).
// Historical frame: gifts (pişkeş) and bribes (rüşvet) were common and inspections (teftiş)
// real; the amounts, chances and the two-strike rule are game assumptions.
public sealed class Bribery
{
    public const double OfferChance = 1 / 104.0;   // per week
    public const double CorruptOfferChance = 1 / 52.0;   // the "rüşvetçi" flaw invites offers
    public const int AnswerWeeks = 8;
    public const int MinBribe = 300, MaxBribe = 1500;
    public const double PublicLoss = 1.5;          // the favour costs the treasury 1.5 × the bribe
    public const int Favour = 4, Snub = 2, Enmity = 5, OpinionWeeks = 104;
    public const int ReportReputation = 2;
    public const double LeakChance = .08;          // yearly, for each hidden piece of evidence
    public const int ExposureReputation = 6;
    public const int RestitutionFactor = 2;
    public const int ProbationWeeks = 52;

    public static readonly (string Id, string Text)[] Favours =
    [
        ("muafiyet", "bir yıllık vergi muafiyeti"),
        ("ihale", "liman onarım ihalesinin kendilerine verilmesi"),
        ("goz_yumma", "gümrükte bir yüke göz yumulması"),
        ("atama", "bir akrabalarının kadılık katibi yapılması"),
    ];

    public sealed class Offer
    {
        public int Id { get; set; }
        public string Estate { get; set; } = "";
        public string Favour { get; set; } = "";
        public long Amount { get; set; }
        public int Deadline { get; set; }
    }

    public sealed class Deal
    {
        public int Id { get; set; }
        public string Estate { get; set; } = "";
        public string Choice { get; set; } = "";     // accept / refuse / report
        public long Amount { get; set; }
        public int Week { get; set; }
        public string State { get; set; } = "";     // accept: hidden -> exposed (charged once)
    }

    public SimRandom Dice { get; set; } = new(5);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Offer? Pending { get; set; }
    public List<Deal> Deals { get; set; } = [];
    public int Strikes { get; set; }

    public int Hidden => Deals.Count(d => d.State == "hidden");

    public int Opinion(int week, string estate) => Deals
        .Where(d => d.Estate == estate && week - d.Week < OpinionWeeks)
        .Sum(d => d.Choice switch { "accept" => Favour, "refuse" => -Snub, "report" => -Enmity, _ => 0 });

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xb21be5UL); Seeded = true; }   // never draws from s.Random
        if (Pending is { } p && s.Week + 1 >= p.Deadline) Answer(s, "refuse", quiet: true);
        if (Pending == null && s.Estates.Count > 0 && s.Docket.Free(s))
        {
            var chance = s.Governor.Has("rusvetci") ? CorruptOfferChance : OfferChance;
            if (Dice.NextDouble() < chance)
            {
                var estates = s.Estates.Keys.Order().ToList();
                var estate = estates[(int)(Dice.NextDouble() * estates.Count)];
                var favour = Favours[(int)(Dice.NextDouble() * Favours.Length)];
                var amount = (MinBribe + (long)(Dice.NextDouble() * (MaxBribe - MinBribe))) / 50 * 50;
                Pending = new() { Id = NextId++, Estate = estate, Favour = favour.Id, Amount = amount, Deadline = s.Week + AnswerWeeks };
                s.Notify($"{Name(s, estate)} gizlice {amount} akçe teklif ediyor: karşılığında {favour.Text} istiyorlar.");
            }
        }
        if ((s.Week + 1) % 52 == 0)
            foreach (var d in Deals.Where(d => d.State == "hidden").ToList())
                if (Dice.NextDouble() < LeakChance) Charge(s, d, "Bir muhbir rüşveti merkeze bildirdi");
    }

    public static string Name(SimState s, string estate) => s.Defs.Estates.TryGetValue(estate, out var e) ? e.Name : estate;

    public static string FavourText(string id) => Favours.FirstOrDefault(f => f.Id == id).Text ?? id;

    public long Cost(Offer o) => (long)(o.Amount * PublicLoss);

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Pending is not { } o) return "Bekleyen teklif yok.";
        if (choice is not ("accept" or "refuse" or "report")) return "Geçersiz seçim.";
        if (choice == "accept" && s.Treasury < Cost(o)) return $"Hazine bu kaybı karşılayamaz ({Cost(o)} akçe).";
        return null;
    }

    public void Answer(SimState s, string choice, bool quiet = false)
    {
        if (!quiet && Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        var o = Pending!;
        Pending = null;
        var deal = new Deal { Id = o.Id, Estate = o.Estate, Choice = choice, Amount = o.Amount, Week = s.Week };
        Deals.Add(deal);
        var who = Name(s, o.Estate);
        switch (choice)
        {
            case "accept":
                deal.State = "hidden";
                s.Interests.Note(s, "bribe", o.Estate);
                s.Household.Purse += o.Amount;
                s.AddTreasury(-Cost(o));
                s.Notify($"{who} ile gizli anlaşma: aile kesesine {o.Amount} akçe girdi, hazine {Cost(o)} akçe kaybetti.");
                break;
            case "report":
                s.Reputation = Math.Min(100, s.Reputation + ReportReputation);
                s.Notify($"{who} rüşvet teklifi İstanbul'a bildirildi: itibar +{ReportReputation}, {who} küstü.");
                break;
            default:
                s.Notify(quiet ? $"{who} teklifine yanıt verilmedi; geri çekildi." : $"{who} teklifi sessizce geri çevrildi.");
                break;
        }
    }

    // The offer comes to nothing by a way of the governor's own (Integration/Cases).
    public void Settle(SimState s)
    {
        var o = Pending!;
        Pending = null;
        Deals.Add(new() { Id = o.Id, Estate = o.Estate, Choice = "own", Amount = o.Amount, Week = s.Week });
    }

    // Called once per annual inspection that finds anything: every hidden bribe is exposed. One
    // inspection opens one file, however many bribes lie in it: the second file ends the term, so
    // there is always a year on probation in between.
    public void Expose(SimState s)
    {
        var file = Deals.Where(d => d.State == "hidden").ToList();
        for (var i = 0; i < file.Count; i++) Charge(s, file[i], "Müfettiş rüşveti ortaya çıkardı", sameFile: i > 0);
    }

    private void Charge(SimState s, Deal d, string how, bool sameFile = false)
    {
        if (d.State != "hidden" || s.GameOver) return;
        d.State = "exposed";
        var due = d.Amount * RestitutionFactor;
        var fromPurse = Math.Min(due, Math.Max(0, s.Household.Purse));
        s.Household.Purse -= fromPurse;
        s.InspectionRestitution += due - fromPurse;
        if (sameFile)
        {
            s.Notify($"Aynı dosyadan bir rüşvet daha çıktı ({Name(s, d.Estate)}, {d.Amount} akçe): {due} akçe tazmin.");
            return;
        }
        s.Reputation = Math.Max(0, s.Reputation - ExposureReputation);
        Strikes++;
        if (Strikes >= 2)
        {
            s.Notify($"{how} ({Name(s, d.Estate)}, {d.Amount} akçe). İkinci rüşvet kaydı: azledildiniz.");
            GovernanceSystem.Dismiss(s, "Rüşvet kaydı ikinci kez ortaya çıktı; azledildiniz.");
            return;
        }
        s.InspectionProbationUntil = Math.Max(s.InspectionProbationUntil, s.Week + ProbationWeeks);
        s.Notify($"{how} ({Name(s, d.Estate)}, {d.Amount} akçe): itibar −{ExposureReputation}, {due} akçe tazmin " +
                 $"({fromPurse} aile kesesinden), bir yıl gözetim. İkinci kayıt azil getirir.");
    }
}
