using Sim.Core;

namespace Sim.Politics;

// POL-61: a plot against the governor. A deeply unhappy estate gathers other unhappy estates and
// works towards a complaint to Istanbul backed by forged evidence and bribed witnesses. Estates
// tied to the governor's family by marriage (POL-59) never join and serve as informants, and so
// do loyal estates. Once the plot is uncovered the governor investigates (paid, may fail) or
// pardons. A plot that matures makes its attempt: a failed attempt strengthens the governor and
// breaks the leader; a successful one ends the term (dismissal).
// Historical frame: factional complaints (şikâyet, mahzar) and plots against provincial governors
// were common. In a built city (Works) the letters are seen on the road once, half way to the capital, and
// people who have become content again let the matter rest, so nobody falls to a plot unwarned. The thresholds, chances and timings are game assumptions.
public sealed class Plot
{
    public const int CheckWeeks = 13;
    public const double LeaderBelow = 35, SupporterBelow = 45, LoyalAbove = 70;
    public const double StartChance = .25;
    public const double ProgressPerMember = .01;      // per week, leader and each supporter
    public const double InformantChance = .02, InformantPerFriend = .01;
    public const int AnswerWeeks = 6, InvestigationWeeks = 8;
    public const long InvestigationCost = 400;
    public const double InvestigationOdds = .6, InvestigationPerTie = .1, InvestigationMax = .9;
    public const double FailedInvestigationSetback = .2;
    public const double WarnedAt = .5, Cooling = .02;
    public const double AttemptOdds = .3, AttemptPerSupporter = .1, AttemptPerFriend = .1;
    public const int CrushedReputation = 2, FailedAttemptReputation = 3, PardonReputation = 2;
    public const int Resentment = 3, Gratitude = 3, OpinionWeeks = 104;
    public const int QuietWeeks = 156;                // no new plot after one ends

    public sealed class Conspiracy
    {
        public int Id { get; set; }
        public string Leader { get; set; } = "";
        public List<string> Supporters { get; set; } = [];
        public double Progress { get; set; }
        public bool Discovered { get; set; }
        public int AnswerBy { get; set; }
        public int InvestigationEnds { get; set; }
        public int Started { get; set; }
        public bool Warned { get; set; }
    }

    public sealed class Outcome
    {
        public string Leader { get; set; } = "";
        public string Result { get; set; } = "";     // crushed / pardoned / failed / succeeded / dropped
        public int Week { get; set; }
    }

    public SimRandom Dice { get; set; } = new(7);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Conspiracy? Active { get; set; }
    public List<Outcome> History { get; set; } = [];
    public int QuietUntil { get; set; }

    private double Roll() => Dice.NextDouble();

    public static bool Tied(SimState s, string estate) => s.Household.Ties.Any(t => t.Estate == estate && t.Amount > 0);

    // Informants and defenders: estates tied to the family plus loyal estates outside the plot.
    public static int Friends(SimState s, Conspiracy c) => s.Estates.Count(e =>
        e.Key != c.Leader && !c.Supporters.Contains(e.Key) && (Tied(s, e.Key) || e.Value.Satisfaction > LoyalAbove));

    public int TiesCount(SimState s) => s.Household.Ties.Count(t => t.Amount > 0);

    public double InvestigationChance(SimState s) => Math.Min(InvestigationMax, InvestigationOdds + InvestigationPerTie * TiesCount(s));

    public double AttemptChance(SimState s, Conspiracy c) =>
        Math.Clamp(AttemptOdds + AttemptPerSupporter * c.Supporters.Count - AttemptPerFriend * Friends(s, c), .1, .8);

    public int Opinion(int week, string estate) => History
        .Where(h => h.Leader == estate && week - h.Week < OpinionWeeks)
        .Sum(h => h.Result switch { "crushed" or "failed" => -Resentment, "pardoned" => Gratitude, _ => 0 });

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0x9107c0deUL); Seeded = true; }   // never draws from s.Random
        if (Active is not { } c)
        {
            if ((s.Week + 1) % CheckWeeks == 0 && s.Week >= QuietUntil && s.Docket.Free(s)) Begin(s);
            return;
        }
        if (c.InvestigationEnds > 0)
        {
            if (s.Week + 1 >= c.InvestigationEnds) Investigate(s, c);
            return;
        }
        if (s.Works.Enabled)
        {
            c.Supporters.RemoveAll(e => s.Estates[e].Satisfaction >= SupporterBelow);
            if (s.Estates[c.Leader].Satisfaction >= SupporterBelow)
            {
                c.Progress -= Cooling;
                if (c.Progress <= 0) End(s, c, "dropped", $"{Bribery.Name(s, c.Leader)} şikâyetinden vazgeçti: gönülleri alındı.");
                return;
            }
        }
        c.Progress += ProgressPerMember * (1 + c.Supporters.Count) * s.Meddling.Pace(s.Week, c);
        if (c.Progress >= 1) { Attempt(s, c); return; }
        var seen = s.Works.Enabled && !c.Warned && c.Progress >= WarnedAt;
        if (!c.Discovered && (Roll() < InformantChance + InformantPerFriend * Friends(s, c) || seen))
        {
            c.Warned = true;
            c.Discovered = true;
            c.AnswerBy = s.Week + AnswerWeeks;
            s.Notify($"İhbar: {Names(s, c)} sana karşı İstanbul'a şikâyet hazırlıyor (ilerleme %{c.Progress * 100:0}). Soruştur ya da affet.");
        }
    }

    private void Begin(SimState s)
    {
        var leader = s.Estates.Where(e => e.Value.Satisfaction < LeaderBelow && !Tied(s, e.Key))
            .OrderBy(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).Select(e => e.Key).FirstOrDefault();
        if (leader == null || Roll() >= StartChance) return;
        Active = new()
        {
            Id = NextId++, Leader = leader, Started = s.Week,
            Supporters = [.. s.Estates.Where(e => e.Key != leader && e.Value.Satisfaction < SupporterBelow && !Tied(s, e.Key))
                .Select(e => e.Key).Order(StringComparer.Ordinal)],
        };
    }

    public static string Names(SimState s, Conspiracy c) =>
        string.Join(", ", new[] { c.Leader }.Concat(c.Supporters).Select(e => Bribery.Name(s, e)));

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Active is not { Discovered: true, InvestigationEnds: 0 }) return "Ortaya çıkmış bir komplo yok.";
        if (choice is not ("investigate" or "pardon")) return "Geçersiz seçim.";
        if (choice == "investigate" && s.Treasury < InvestigationCost) return $"Soruşturma için {InvestigationCost} akçe gerekir.";
        return null;
    }

    public void Answer(SimState s, string choice)
    {
        if (Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        var c = Active!;
        if (choice == "investigate")
        {
            s.AddTreasury(-InvestigationCost);
            c.InvestigationEnds = s.Week + InvestigationWeeks;
            s.Notify($"Soruşturma başladı: {InvestigationWeeks} hafta, başarı şansı %{InvestigationChance(s) * 100:0}.");
            return;
        }
        s.Reputation = Math.Max(0, s.Reputation - PardonReputation);
        End(s, c, "pardoned", $"{Bribery.Name(s, c.Leader)} affedildi: komplo dağıldı, itibar −{PardonReputation}, {Bribery.Name(s, c.Leader)} +{Gratitude}.");
    }

    private void Investigate(SimState s, Conspiracy c)
    {
        c.InvestigationEnds = 0;
        if (Roll() < InvestigationChance(s))
        {
            s.Reputation = Math.Min(100, s.Reputation + CrushedReputation);
            End(s, c, "crushed", $"Soruşturma komployu çözdü: elebaşı {Bribery.Name(s, c.Leader)} cezalandırıldı, itibar +{CrushedReputation}.");
            return;
        }
        c.Discovered = false;
        c.Progress += FailedInvestigationSetback;
        s.Notify("Soruşturma kanıt bulamadı; komplocular izlerini sildi ve hız kazandı.");
    }

    private void Attempt(SimState s, Conspiracy c)
    {
        if (Roll() < AttemptChance(s, c))
        {
            End(s, c, "succeeded", $"{Names(s, c)} İstanbul'u ikna etti.");
            GovernanceSystem.Dismiss(s, $"Komplo: {Bribery.Name(s, c.Leader)} ve destekçilerinin şikâyetiyle görevden alındınız.");
            return;
        }
        s.Reputation = Math.Min(100, s.Reputation + FailedAttemptReputation);
        End(s, c, "failed", $"{Bribery.Name(s, c.Leader)} komplosu İstanbul'da çürütüldü: itibar +{FailedAttemptReputation}, elebaşı gözden düştü.");
    }

    private void End(SimState s, Conspiracy c, string result, string notice)
    {
        History.Add(new() { Leader = c.Leader, Result = result, Week = s.Week });
        Active = null;
        QuietUntil = s.Week + QuietWeeks;
        s.Notify(notice);
    }
}
