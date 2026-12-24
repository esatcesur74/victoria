using Sim.Core;

namespace Sim.Politics;

// POL-69: the governor's own officials. Three posts (court deputy, customs intendant, market
// inspector) are filled either on merit (an outsider who knows the work) or for loyalty (a man of
// a friendly estate, or of a family the governor married into, POL-59). Merit makes the agenda
// move faster and lowers inspection risk; loyalty pleases the patron estate but slows the work
// and raises the risk. An inspection that finds anything may uncover a loyal official's abuses:
// he is removed once, at a cost in reputation. Dismissing a loyal official angers his patron.
// A vacant post changes nothing (older saves and bot runs keep their numbers).
// Historical frame: naib, emin and muhtesib were real offices, and patronage (intisap) against
// merit a constant complaint of the period's advice literature; the numbers are game assumptions.
public sealed class Offices
{
    public sealed record Post(string Id, string Title);

    public static readonly Post[] Posts =
    [
        new("naib", "Kadı naibi"),
        new("emin", "Gümrük emini"),
        new("muhtesib", "Muhtesip"),
    ];

    public const string Merit = "liyakat", Loyal = "sadakat";
    public const double MeritPace = .95, LoyalPace = 1.05;
    public const double MeritRisk = -.0005, LoyalRisk = .001;
    public const int Patronage = 2, DismissAnger = 4, AngerWeeks = 52;
    public const double FoundChance = .5;
    public const int FoundReputation = 2;
    public const long AppointCost = 100;

    public sealed class Official
    {
        public string Post { get; set; } = "";
        public string Kind { get; set; } = "";
        public string Estate { get; set; } = "";    // the patron of a loyal official
        public string Name { get; set; } = "";
        public int Since { get; set; }
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public SimRandom Dice { get; set; } = new(23);
    public bool Seeded { get; set; }
    public List<Official> Holders { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public int Removed { get; set; }

    public Official? Holder(string post) => Holders.FirstOrDefault(h => h.Post == post);

    // Agenda pace: the product over the filled posts.
    public double Pace => Holders.Aggregate(1.0, (f, h) => f * (h.Kind switch { Merit => MeritPace, Loyal => LoyalPace, _ => 1 }));
    public int Weeks(int weeks) => Holders.Count == 0 ? weeks : Math.Max(1, (int)Math.Round(weeks * Pace));

    public int Opinion(int week, string estate) =>
        Holders.Count(h => h.Kind == Loyal && h.Estate == estate) * Patronage +
        Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount);

    // The loyal candidate comes from a family the governor married into, else the happiest estate.
    public static string Patron(SimState s)
    {
        var tie = s.Household.Ties.Where(t => t.Amount > 0 && s.Estates.ContainsKey(t.Estate)).OrderByDescending(t => t.Amount).ThenBy(t => t.Estate, StringComparer.Ordinal).FirstOrDefault();
        if (tie != null) return tie.Estate;
        return s.Estates.OrderByDescending(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).First().Key;
    }

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver || Holders.Count == 0) return;
        var risk = Holders.Sum(h => h.Kind == Merit ? MeritRisk : LoyalRisk);
        s.InspectionRisk = Math.Clamp(s.InspectionRisk + risk, 0, 1);
    }

    public string? Blocker(SimState s, string post, string kind)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!s.Governor.Locked) return "Önce vali göreve başlamalı.";
        if (Posts.All(p => p.Id != post)) return "Böyle bir makam yok.";
        if (kind == "dismiss") return Holder(post) == null ? "Bu makam zaten boş." : null;
        if (kind is not (Merit or Loyal)) return "Geçersiz atama.";
        if (Holder(post) != null) return "Makam dolu; önce görevden al.";
        if (s.Treasury < AppointCost) return $"Berat harcı için {AppointCost} akçe gerekir.";
        return null;
    }

    public void Act(SimState s, string post, string kind)
    {
        if (Blocker(s, post, kind) is { } why) throw new InvalidOperationException(why);
        if (!Seeded) { Dice = new(s.Random.State ^ 0x0ff1ceUL); Seeded = true; }   // never draws from s.Random
        var title = Posts.First(p => p.Id == post).Title;
        if (kind == "dismiss")
        {
            var h = Holder(post)!;
            Holders.Remove(h);
            if (h.Kind == Loyal) Marks.Add(new() { Estate = h.Estate, Amount = -DismissAnger, Until = s.Week + AngerWeeks });
            s.Notify($"{title} {h.Name} görevden alındı" + (h.Kind == Loyal ? $"; {Bribery.Name(s, h.Estate)} −{DismissAnger}." : "."));
            return;
        }
        s.AddTreasury(-AppointCost);
        var patron = kind == Loyal ? Patron(s) : "";
        var name = Names.Pick(s.CityId, "m", Dice);
        Holders.Add(new() { Post = post, Kind = kind, Estate = patron, Name = name, Since = s.Week });
        if (kind == Loyal) s.Interests.Note(s, "office", patron);
        s.Notify(kind == Merit
            ? $"{title}: işini bilen {name} liyakatle atandı (gündem daha hızlı, teftiş riski düşer)."
            : $"{title}: {Bribery.Name(s, patron)} adamı {name} atandı ({Bribery.Name(s, patron)} +{Patronage}; işler yavaşlar, teftiş riski artar).");
    }

    // Called once per annual inspection that finds anything.
    public void Inspect(SimState s)
    {
        if (!Seeded) { Dice = new(s.Random.State ^ 0x0ff1ceUL); Seeded = true; }
        foreach (var h in Holders.Where(h => h.Kind == Loyal).ToList())
        {
            if (Dice.NextDouble() >= FoundChance) continue;
            Holders.Remove(h);
            Removed++;
            s.Reputation = Math.Max(0, s.Reputation - FoundReputation);
            s.Notify($"Müfettiş {Posts.First(p => p.Id == h.Post).Title} {h.Name}'in yolsuzluğunu buldu: azledildi, itibar −{FoundReputation}.");
        }
    }
}
