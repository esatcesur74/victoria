using Sim.Core;

namespace Sim.Politics;

// POL-73: property disputes between estates, the competent court, a one-time legal reform and
// appeal. A dispute goes to the competent court of the jurisdiction (or the governor rules on it
// himself, at a cost to his standing). The losing side may appeal to the higher court, which may
// reverse the ruling. The property changes hands exactly once: only the final judgement (no
// appeal within the window, or the appeal's decision) moves the parties' opinion. The
// reform (registered title deeds) makes the court follow the deed and halves new disputes.
// Historical frame: kadı courts and the Imperial Council, the Venetian Giudici del Proprio and
// Quarantia, Dutch schepenbanken and the Hof van Holland, Safavid sharia courts and the divanbegi,
// Mughal qazis and the imperial court of appeal. Odds, costs and opinions are game assumptions.
public sealed class LawCourts
{
    public const int CheckWeeks = 26, AnswerWeeks = 8, CourtWeeks = 4, AppealWindow = 8, AppealWeeks = 13, ReformWeeks = 26, TermWeeks = 52;
    public const double StartChance = .2, AppealChance = .4, ReverseChance = .3, DeedShare = .5;
    public const int WinOpinion = 3, LoseOpinion = 3, DivanReputation = 2, ReformAnger = 3;
    public const long MinValue = 400, MaxValue = 1200, ReformCost = 600;
    public const double DivanRisk = .02;

    public sealed record Bench(string Court, string Appeal);

    public static readonly Dictionary<string, Bench> Benches = new()
    {
        ["ottoman"] = new("Kadı mahkemesi", "Divan-ı Hümayun"),
        ["venetian"] = new("Giudici del Proprio", "Quarantia Civil"),
        ["dutch"] = new("Schepenbank", "Hof van Holland"),
        ["english"] = new("Lord Mayor mahkemesi", "King's Bench"),
        ["castilian"] = new("Alcaldeler", "Real Audiencia"),
        ["french"] = new("Châtelet yargıçları", "Paris Parlement'ı"),
        ["portuguese"] = new("Senado yargıçları", "Casa da Suplicação"),
        ["safavid"] = new("Şer'î mahkeme", "Divanbeyi"),
        ["chinese"] = new("Shuntian yamen'i", "Üç Yargı Dairesi"),
        ["japanese"] = new("Osaka şehir yargıcı", "Edo'daki Yüksek Mahkeme (Hyojosho)"),
        ["moroccan"] = new("Timbuktu kadısı", "Paşa'nın divanı"),
        ["mexico_1600"] = new("Meksika alcaldeleri", "Meksika Real Audienciası"),
        ["manila_1600"] = new("Manila alcaldeleri", "Manila Real Audienciası"),
        ["malacca_1600"] = new("Malakka ouvidoru", "Goa'daki Yüksek Mahkeme (Relação)"),
        ["mughal"] = new("Kazı mahkemesi", "Padişah divanı"),
    };

    public static Bench Of(SimState s) => CityProfiles.Local(Benches, s.Defs.City) ?? Benches["ottoman"];

    public sealed class Case
    {
        public int Id { get; set; }
        public string Plaintiff { get; set; } = "";
        public string Defendant { get; set; } = "";
        public long Value { get; set; }
        public string Deed { get; set; } = "";       // who holds the registered title
        public int AnswerBy { get; set; }
        public string Stage { get; set; } = "open";  // open → court → ruled → appeal → final
        public string Winner { get; set; } = "";
        public int Due { get; set; }
        public bool ByDivan { get; set; }
        public bool Applied { get; set; }
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public SimRandom Dice { get; set; } = new(31);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public List<Case> Cases { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public int ReformAt { get; set; }               // week the reform takes effect (0: none)

    public bool Reformed(SimState s) => ReformAt > 0 && s.Week >= ReformAt;
    public Case? Open => Cases.FirstOrDefault(c => c.Stage == "open");
    public int Opinion(int week, string estate) => Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount);
    public bool Pending(SimState s) => Open is { } c && s.Week < c.AnswerBy;

    private static string? CourtEstate(SimState s) => CityProfiles.Clergy(s);

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xc0a7UL); Seeded = true; }   // never draws from s.Random
        foreach (var c in Cases.Where(c => c.Stage is "court" or "ruled" or "appeal" && s.Week >= c.Due).ToList()) Advance(s, c);
        if (Open is { } open && s.Week + 1 >= open.AnswerBy) Answer(s, "court");
        if (!s.Docket.Free(s) || Cases.Any(c => c.Stage != "final") || (s.Week + 1) % CheckWeeks != 0) return;
        if (Dice.NextDouble() >= StartChance * (Reformed(s) ? DeedShare : 1)) return;
        var estates = s.Estates.Keys.Where(e => e != CourtEstate(s)).Order(StringComparer.Ordinal).ToList();
        if (estates.Count < 2) return;
        var a = estates[(int)(Dice.NextDouble() * estates.Count)];
        var rest = estates.Where(e => e != a).ToList();
        var b = rest[(int)(Dice.NextDouble() * rest.Count)];
        var value = MinValue + (long)(Dice.NextDouble() * (MaxValue - MinValue));
        Cases.Add(new() { Id = NextId++, Plaintiff = a, Defendant = b, Value = value, Deed = Dice.NextDouble() < .5 ? a : b, AnswerBy = s.Week + AnswerWeeks });
        s.Notify($"Mülk davası: {Bribery.Name(s, a)}, {Bribery.Name(s, b)} elindeki {value} akçelik mülkü istiyor.");
    }

    // The court's own ruling: the deed decides after the reform, else the stronger party is favoured.
    private string Rule(SimState s, Case c)
    {
        if (Reformed(s)) return c.Deed;
        var pa = s.Estates[c.Plaintiff].Satisfaction + 10;
        var pb = s.Estates[c.Defendant].Satisfaction + 10;
        return Dice.NextDouble() * (pa + pb) < pa ? c.Plaintiff : c.Defendant;
    }

    private void Advance(SimState s, Case c)
    {
        switch (c.Stage)
        {
            case "court":
                c.Winner = Rule(s, c);
                c.Stage = "ruled";
                c.Due = s.Week + AppealWindow;
                s.Notify($"{Of(s).Court}: mülk {Bribery.Name(s, c.Winner)} lehine. Kaybeden {AppealWindow} hafta içinde temyize gidebilir.");
                break;
            case "ruled":
                var loser = c.Winner == c.Plaintiff ? c.Defendant : c.Plaintiff;
                if (!c.ByDivan && !(Reformed(s) && c.Winner == c.Deed) && Dice.NextDouble() < AppealChance)
                {
                    c.Stage = "appeal";
                    c.Due = s.Week + AppealWeeks;
                    s.Notify($"{Bribery.Name(s, loser)} kararı {Of(s).Appeal} önüne taşıdı.");
                }
                else Final(s, c);
                break;
            case "appeal":
                if (Dice.NextDouble() < ReverseChance) c.Winner = c.Winner == c.Plaintiff ? c.Defendant : c.Plaintiff;
                Final(s, c);
                break;
        }
    }

    private void Final(SimState s, Case c)
    {
        c.Stage = "final";
        if (c.Applied) return;
        c.Applied = true;
        var loser = c.Winner == c.Plaintiff ? c.Defendant : c.Plaintiff;
        Marks.Add(new() { Estate = c.Winner, Amount = WinOpinion, Until = s.Week + TermWeeks });
        Marks.Add(new() { Estate = loser, Amount = -LoseOpinion, Until = s.Week + TermWeeks });
        s.Notify($"Kesin hüküm: mülk {Bribery.Name(s, c.Winner)} tarafına geçti.");
    }

    // Neither side gets the property (Integration/Cases).
    public void Settle()
    {
        var c = Open!;
        c.Stage = "final";
        c.Applied = true;
    }

    public string? Blocker(SimState s, string answer)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (answer == "reform")
        {
            if (ReformAt > 0) return "Tapu kaydı reformu zaten yapıldı.";
            return s.Treasury < ReformCost ? $"Reform için {ReformCost} akçe gerekir." : null;
        }
        // The deadline may pass while the city has no governor; the case still goes to the court.
        if (Open != null && answer == "court") return null;
        if (!Pending(s)) return "Bekleyen dava yok.";
        var c = Open!;
        if (answer.StartsWith("divan:") && answer[6..] is var side && (side == c.Plaintiff || side == c.Defendant)) return null;
        return "Geçersiz seçim.";
    }

    public void Answer(SimState s, string answer)
    {
        if (Blocker(s, answer) is { } why) throw new InvalidOperationException(why);
        if (answer == "reform")
        {
            s.AddTreasury(-ReformCost);
            ReformAt = s.Week + ReformWeeks;
            if (CourtEstate(s) is { } court) Marks.Add(new() { Estate = court, Amount = -ReformAnger, Until = s.Week + TermWeeks });
            s.Notify($"Tapu kaydı reformu: {ReformWeeks} hafta sonra mahkeme tapuya bakacak.");
            return;
        }
        var c = Open!;
        if (answer == "court")
        {
            c.Stage = "court";
            c.Due = s.Week + CourtWeeks;
            return;
        }
        c.Winner = answer[6..];
        c.ByDivan = true;
        s.Reputation = Math.Max(0, s.Reputation - DivanReputation);
        s.InspectionRisk = Math.Min(1, s.InspectionRisk + DivanRisk);
        s.Interests.Note(s, "dava", c.Winner);
        Final(s, c);
    }
}
