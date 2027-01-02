using Sim.Core;

namespace Sim.Politics;

// POL-72: secret societies grow out of local repression. Pressure is the number of estates
// below 35 satisfaction, the autonomy demands refused in the last two years and the governor's
// own crackdowns. Under pressure the most aggrieved estate may found a society; it gathers
// strength week by week and, when full, bursts into disorder. Each week it may be exposed: the
// governor then crushes it (the crackdown itself adds to the pressure), reconciles with its
// founders (the society dissolves over a quarter and does not return for two years unless the
// pressure rises again) or looks away.
// Historical frame: dervish lodges and janissary-artisan networks in Ottoman towns, confraternities
// in Venice, Remonstrant conventicles in the Dutch Republic, Nuqtavi circles in Safavid Iran.
// Every number here is a game assumption.
public sealed class SecretSociety
{
    public const int CheckWeeks = 13, AnswerWeeks = 8, DissolveWeeks = 13, QuietWeeks = 104, MarkWeeks = 104;
    public const double FoundChance = .25, Growth = .02, BaseExposure = .01, TieExposure = .01;
    public const int MinPressure = 2, Unhappy = 35;
    public const int CrushAnger = 5, ReconcileOpinion = 4, BurstReputation = 3, SecretOpinion = 2;
    public const long CrushCost = 300, ReconcileCost = 200;
    public const double BurstRisk = .05;

    public sealed class Cell
    {
        public int Id { get; set; }
        public string Founder { get; set; } = "";
        public double Strength { get; set; }
        public bool Exposed { get; set; }
        public int AnswerBy { get; set; }
        public int Dissolves { get; set; }       // reconciled: gone at this week
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public SimRandom Dice { get; set; } = new(29);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Cell? Active { get; set; }
    public List<Mark> Marks { get; set; } = [];
    public List<int> Crackdowns { get; set; } = [];    // weeks of crushed societies
    public int QuietUntil { get; set; }
    public int QuietPressure { get; set; }
    public int Bursts { get; set; }

    public int Pressure(SimState s) =>
        s.Estates.Count(e => e.Value.Satisfaction < Unhappy) +
        s.Autonomy.History.Count(h => h.Answer == "refuse" && s.Week - h.Week < MarkWeeks) +
        Crackdowns.Count(w => s.Week - w < MarkWeeks) + Integration.Statecraft.Grudges(s);

    public int Opinion(int week, string estate) =>
        Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount) +
        (Active is { Dissolves: 0 } c && c.Founder == estate ? -SecretOpinion : 0);

    public bool Pending(SimState s) => Active is { Exposed: true, Dissolves: 0 } c && s.Week < c.AnswerBy;

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0x50c1e7UL); Seeded = true; }   // never draws from s.Random
        var pressure = Pressure(s);
        if (Active is { } c)
        {
            if (c.Dissolves > 0)
            {
                c.Strength = Math.Max(0, c.Strength - 1.0 / DissolveWeeks);
                if (s.Week >= c.Dissolves) { Active = null; s.Notify("Uzlaşılan gizli cemiyet dağıldı."); }
                return;
            }
            if (c.Exposed && s.Week + 1 >= c.AnswerBy) { Answer(s, "ignore"); return; }
            if (c.Exposed) return;
            c.Strength = Math.Min(1, c.Strength + Growth * Math.Max(1, pressure));
            if (c.Strength >= 1)
            {
                c.Strength = .5;
                Bursts++;
                s.Reputation = Math.Max(0, s.Reputation - BurstReputation);
                s.InspectionRisk = Math.Min(1, s.InspectionRisk + BurstRisk);
                // Everybody saw who they were: from now on they can be answered.
                c.Exposed = true;
                c.AnswerBy = s.Week + AnswerWeeks;
                s.Notify($"Gizli cemiyet sokağa döküldü ({Bribery.Name(s, c.Founder)}): itibar −{BurstReputation}.");
                return;
            }
            var ties = s.Estates.Keys.Count(e => Interests.Tied(s, e));
            if (Dice.NextDouble() < BaseExposure + TieExposure * ties)
            {
                c.Exposed = true;
                c.AnswerBy = s.Week + AnswerWeeks;
                s.Notify($"İhbar: {Bribery.Name(s, c.Founder)} arasında gizli bir cemiyet örgütleniyor.");
            }
            return;
        }
        if (!s.Docket.Free(s) || pressure < MinPressure || (s.Week < QuietUntil && pressure <= QuietPressure) || (s.Week + 1) % CheckWeeks != 0) return;
        if (Dice.NextDouble() >= FoundChance) return;
        var founder = s.Estates.OrderBy(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).First().Key;
        Active = new() { Id = NextId++, Founder = founder };
    }

    public string? Blocker(SimState s, string answer)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!Pending(s)) return "Ortaya çıkmış bir cemiyet yok.";
        if (answer == "crush" && s.Treasury < CrushCost) return $"Baskın için {CrushCost} akçe gerekir.";
        if (answer == "reconcile" && s.Treasury < ReconcileCost) return $"Uzlaşma için {ReconcileCost} akçe gerekir.";
        return answer is "crush" or "reconcile" or "ignore" ? null : "Geçersiz seçim.";
    }

    public void Answer(SimState s, string answer)
    {
        var quiet = answer == "ignore";
        if (!quiet && Blocker(s, answer) is { } why) throw new InvalidOperationException(why);
        var c = Active!;
        var who = Bribery.Name(s, c.Founder);
        switch (answer)
        {
            case "crush":
                s.AddTreasury(-CrushCost);
                Marks.Add(new() { Estate = c.Founder, Amount = -CrushAnger, Until = s.Week + MarkWeeks });
                Crackdowns.Add(s.Week);
                Active = null;
                s.Notify($"Cemiyet basıldı: {who} −{CrushAnger}. Baskı kızgınlığı iki yıl sürecek.");
                break;
            case "reconcile":
                s.AddTreasury(-ReconcileCost);
                Marks.Add(new() { Estate = c.Founder, Amount = ReconcileOpinion, Until = s.Week + MarkWeeks });
                c.Dissolves = s.Week + DissolveWeeks;
                c.Exposed = false;
                QuietUntil = s.Week + QuietWeeks;
                QuietPressure = Pressure(s);
                s.Notify($"{who} ile uzlaşıldı (+{ReconcileOpinion}); cemiyet {DissolveWeeks} haftada dağılacak.");
                break;
            default:
                c.Exposed = false;
                s.Notify($"{who} arasındaki cemiyete göz yumuldu.");
                break;
        }
    }
}
