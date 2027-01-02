using Sim.Core;
using Sim.Data;

namespace Sim.Politics;

// POL-64: a strong, unhappy estate bargains for authority (its own court and guard) or for a tax
// share. The governor concedes, bargains half-way or refuses. A refusal escalates: the demand
// returns as a protest, and in a time of central weakness as a demand to break away from the
// governor's authority altogether. Outside those times the ladder stops at the protest.
// Historical frame: the Celali years and the troubles after 1622 and 1648 in the Ottoman state,
// the Venetian Interdict (1606–07), the Dutch disaster year 1672, Safavid unrest after 1629 and
// in the 1690s, the Mughal war of succession (1657–59) and the Maratha raids on Surat (1664,
// 1670). Which estate asks and every number here are game assumptions.
public sealed class Autonomy
{
    public const int CheckWeeks = 26, AnswerWeeks = 8, ReturnWeeks = 13, TermWeeks = 104, QuietWeeks = 104;
    public const double StartChance = .15, Unhappy = 40;
    public const long TaxWage = 25, AuthorityWage = 10, BreakWage = 60;
    public const double AuthorityRisk = .05;
    public const int ConcedeOpinion = 5, BargainOpinion = 2, RefuseOpinion = 3;
    public const int ProtestReputation = 3, BreakConcedeReputation = 8, BreakRefuseReputation = 4;
    public const long Suppression = 1000;

    public static readonly Dictionary<string, (int From, int To)[]> WeakTimes = new()
    {
        ["ottoman"] = [(1600, 1610), (1622, 1632), (1648, 1656)],
        ["venetian"] = [(1606, 1607)],
        ["dutch"] = [(1672, 1673)],
        ["english"] = [(1642, 1649), (1659, 1660), (1688, 1689)],
        ["castilian"] = [(1640, 1643), (1647, 1652)],
        ["french"] = [(1614, 1617), (1648, 1653)],
        ["portuguese"] = [(1640, 1641), (1667, 1668)],
        ["safavid"] = [(1629, 1632), (1694, 1700)],
        ["mughal"] = [(1657, 1659), (1664, 1664), (1670, 1670)],
        ["chinese"] = [(1620, 1621), (1627, 1628), (1643, 1645), (1661, 1669), (1673, 1674)],   // two short reigns, the fall of the Ming, the regents of Kangxi, the three feudatories
        ["japanese"] = [(1600, 1602), (1614, 1615), (1651, 1652), (1680, 1681)],   // Sekigahara, the sieges of Osaka, a shogun of ten, the next one a brother nobody expected
        ["agra_1600"] = [(1600, 1601), (1605, 1606), (1657, 1659), (1669, 1670), (1685, 1691)],   // Salim, Khusrau, the war of the brothers, the Jats
        ["mexico_1600"] = [(1612, 1613), (1624, 1625), (1629, 1633), (1692, 1693)],   // judges without a viceroy, a viceroy without a palace, a city without dry land, a palace without a roof
        ["manila_1600"] = [(1603, 1604), (1640, 1642), (1645, 1647), (1662, 1663)],   // a rising, two empty years at sea, an earthquake with a Dutch fleet behind it, and Koxinga
        ["moroccan"] = [(1603, 1608), (1612, 1613), (1618, 1619), (1632, 1633), (1659, 1661)],   // brothers at war in Morocco, a pasha thrown out, the sultan's farewell, a pasha beheaded, the last Saadian
        ["malacca_1600"] = [(1606, 1607), (1629, 1629), (1640, 1642), (1667, 1668)],   // two sieges by the Dutch, one by Aceh, and a king sent away in Lisbon
    };

    public static bool Weak(CityDef city, int year) => CityProfiles.Local(WeakTimes, city)?.Any(w => year >= w.From && year <= w.To) ?? false;
    public static bool Weak(string jurisdiction, int year) =>
        WeakTimes.GetValueOrDefault(jurisdiction)?.Any(w => year >= w.From && year <= w.To) ?? false;

    public sealed class Demand
    {
        public int Id { get; set; }
        public string Estate { get; set; } = "";
        public string Kind { get; set; } = "";      // yetki / vergi
        public int Level { get; set; } = 1;         // 1 request, 2 protest, 3 break away
        public int Deadline { get; set; }
        public int Returns { get; set; }            // a refused demand comes back this week
    }

    public sealed class Concession
    {
        public string Estate { get; set; } = "";
        public string Kind { get; set; } = "";
        public long Wage { get; set; }
        public int Opinion { get; set; }
        public int Until { get; set; }
    }

    public sealed class Outcome
    {
        public string Estate { get; set; } = "";
        public int Level { get; set; }
        public string Answer { get; set; } = "";
        public int Week { get; set; }
    }

    public SimRandom Dice { get; set; } = new(17);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Demand? Open { get; set; }
    public List<Concession> Concessions { get; set; } = [];
    public List<Outcome> History { get; set; } = [];
    public int QuietUntil { get; set; }

    public static string KindText(string kind) => kind == "vergi" ? "vergi payı" : "kendi mahkemesi ve muhafızı";
    public static string LevelText(int level) => level switch { 1 => "talep", 2 => "itiraz", _ => "ayrılma talebi" };

    public int Opinion(int week, string estate) =>
        Concessions.Where(c => c.Estate == estate && week < c.Until).Sum(c => c.Opinion) +
        History.Where(h => h.Estate == estate && h.Answer == "refuse" && week - h.Week < TermWeeks).Sum(_ => -RefuseOpinion);

    public bool Pending(int week) => Open is { Returns: 0 } d && week < d.Deadline;

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xa070UL); Seeded = true; }   // never draws from s.Random
        foreach (var c in Concessions.Where(c => s.Week < c.Until)) FiscalObligations.Pay(s, "autonomy", c.Wage);
        if (Open is { } d)
        {
            if (d.Returns > 0)
            {
                if (s.Week >= d.Returns) { d.Returns = 0; d.Deadline = s.Week + AnswerWeeks; s.Notify($"{Bribery.Name(s, d.Estate)} geri döndü: {LevelText(d.Level)} ({KindText(d.Kind)})."); }
            }
            else if (s.Week + 1 >= d.Deadline) Answer(s, "refuse", quiet: true);
            return;
        }
        if (!s.Docket.Free(s) || (s.Week + 1) % CheckWeeks != 0 || s.Week < QuietUntil) return;
        var estate = s.Estates.Where(e => e.Value.Satisfaction < Unhappy)
            .OrderByDescending(e => e.Value.Power).ThenBy(e => e.Key, StringComparer.Ordinal).Select(e => e.Key).FirstOrDefault();
        if (estate == null || Dice.NextDouble() >= StartChance) return;
        var kind = Dice.NextDouble() < .5 ? "yetki" : "vergi";
        Open = new() { Id = NextId++, Estate = estate, Kind = kind, Deadline = s.Week + AnswerWeeks };
        s.Notify($"{Bribery.Name(s, estate)} {KindText(kind)} istiyor.");
    }

    public (long Wage, int Opinion, int Reputation) Terms(Demand d, string answer)
    {
        var wage = d.Level == 3 ? BreakWage : d.Kind == "vergi" ? TaxWage : AuthorityWage;
        return answer switch
        {
            "concede" => (wage, ConcedeOpinion + (d.Level == 3 ? 3 : 0), d.Level == 3 ? -BreakConcedeReputation : 0),
            "bargain" => (wage / 2, BargainOpinion, d.Level == 3 ? -BreakConcedeReputation / 2 : 0),
            _ => (0, 0, d.Level switch { 2 => -ProtestReputation, 3 => -BreakRefuseReputation, _ => 0 }),
        };
    }

    public string? Blocker(SimState s, string answer)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!Pending(s.Week)) return "Bekleyen özerklik talebi yok.";
        if (answer is not ("concede" or "bargain" or "refuse")) return "Geçersiz yanıt.";
        if (answer == "refuse" && Open!.Level == 3 && s.Treasury < Suppression) return $"Bastırmak için {Suppression} akçe gerekir.";
        return null;
    }

    public void Answer(SimState s, string answer, bool quiet = false, bool recused = false)
    {
        if (!quiet && Blocker(s, answer) is { } why) throw new InvalidOperationException(why);
        var d = Open!;
        var who = Bribery.Name(s, d.Estate);
        var (wage, opinion, reputation) = Terms(d, answer);
        History.Add(new() { Estate = d.Estate, Level = d.Level, Answer = answer, Week = s.Week });
        s.Reputation = Math.Clamp(s.Reputation + reputation, 0, 100);
        if (answer != "refuse")
        {
            if (!recused) s.Interests.Note(s, "autonomy", d.Estate);
            Concessions.Add(new() { Estate = d.Estate, Kind = d.Kind, Wage = wage, Opinion = opinion, Until = s.Week + TermWeeks });
            if (d.Kind == "yetki") s.InspectionRisk = Math.Min(1, s.InspectionRisk + AuthorityRisk * (answer == "bargain" ? .5 : 1));
            Finish(s, $"{who} ile {(answer == "concede" ? "anlaşıldı" : "orta yolda uzlaşıldı")}: 2 yıl haftada {wage} akçe, {who} +{opinion}" +
                (reputation != 0 ? $", itibar {reputation}" : "") + ".");
            return;
        }
        var next = d.Level + 1;
        if (next == 3 && !Weak(s.Defs.City, s.Year)) next = 4;   // no break-away outside times of weakness
        if (d.Level == 3)
        {
            if (!quiet) s.AddTreasury(-Suppression);
            Finish(s, quiet ? $"{who} ayrılma talebi yanıtsız kaldı; kendi başına buyruk davranıyor: itibar −{BreakRefuseReputation}."
                            : $"{who} ayrılma girişimi bastırıldı: {Suppression} akçe, itibar −{BreakRefuseReputation}.");
            return;
        }
        if (next > 3)
        {
            Finish(s, $"{who} {LevelText(d.Level)} reddedildi" + (reputation != 0 ? $" (itibar {reputation})" : "") + "; daha ileri gidecek güçleri yok.");
            return;
        }
        d.Level = next;
        d.Returns = s.Week + ReturnWeeks;
        s.Notify($"{who} talebi reddedildi" + (reputation != 0 ? $" (itibar {reputation})" : "") + $"; {ReturnWeeks} hafta sonra {LevelText(next)} olarak dönecek.");
    }

    private void Finish(SimState s, string notice)
    {
        Open = null;
        QuietUntil = s.Week + QuietWeeks;
        s.Notify(notice);
    }
}
