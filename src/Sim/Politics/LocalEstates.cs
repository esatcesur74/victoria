using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

// Local estate balance of a satellite city. The same council decision is judged by a
// different mix of estates in each city, so it can raise support in one city and lower it
// in another. Weights and reactions are game-balance assumptions, not historical figures.
// Kept separate from İzmir's EstateSystem: nothing here changes s.Estates.
public sealed class LocalEstates
{
    public const double Neutral = 50;
    public const double Gain = 1.2;
    public const double Discontent = 30;
    public const double BlockingWeight = .2;
    // Balance pass after the POL-20 report: at 15 no town ever reached a crisis in bot play.
    public const double Unrest = 27;
    public const int UnrestWeeks = 13;

    public Dictionary<string, LocalEstate> Members { get; set; } = [];
    public string Governance { get; set; } = GovernanceForm.Default;
    public int GovernanceLockedUntil { get; set; }
    public GovernanceForm Form() => GovernanceForm.Get(Governance);

    public HashSet<string> Institutions { get; set; } = [];

    // POL-14: temporary mood from recorded migration (CityNetwork.Moves); decays when moves stop.
    public Dictionary<string, double> Migration { get; set; } = [];
    public int SeenMigration { get; set; } = -1;
    public const int SmallMove = 5;
    public const double MigrationDecay = .95;
    public int BacklashUntil { get; set; }

    // POL-31: open or recent guild-merchant dispute; null for older saves.
    public GuildDispute? Dispute { get; set; }

    // POL-37: new games only; older saves open institutions at once.
    public bool Objections { get; set; }
    public InstitutionObjection? Objection { get; set; }

    public string Patron { get; set; } = "";
    public int PatronUntil { get; set; }

    public const int PatronageWeeks = 26;
    public const double Favor = 15;
    public const double Envy = 6;

    public static long PatronageCost(double weight) => 150 + (long)Math.Round(300 * weight);
    public long PatronagePrice(string estate) => Form().Price(PatronageCost(Members[estate].Weight));

    // Courting one estate offends its local rival. Game assumption, not a historical claim.
    public static string Rival(string estate) => estate switch
    {
        "tuccarlar" => "loncalar", "loncalar" => "tuccarlar",
        "yeniceri" => "ulema", "ulema" => "yeniceri",
        _ => ""
    };

    public double Patronage(string estate, int week)
    {
        if (Patron == "" || week < 0 || week >= PatronUntil) return 0;
        return estate == Patron ? Favor : estate == Rival(Patron) ? -Envy : 0;
    }

    public string? PatronageBlocker(SimState s, CityEconomy city, string estate)
    {
        if (s.GameOver || !s.Features.Politics) return "Himaye verilemiyor.";
        if (!Members.TryGetValue(estate, out var member)) return "Bu zümre şehirde temsil edilmiyor.";
        if (s.Week < PatronUntil) return $"Mevcut himaye için {PatronUntil - s.Week} hafta kaldı.";
        if (city.ServiceDebt > 0) return "Önce yerel hizmet borcu kapanmalı.";
        return city.Treasury < PatronagePrice(estate) ? "Yerel hazine yetersiz." : null;
    }

    public void Patronize(SimState s, CityEconomy city, string estate)
    {
        if (PatronageBlocker(s, city, estate) is string reason) throw new InvalidOperationException(reason);
        var cost = PatronagePrice(estate);
        city.Treasury -= cost;
        Patron = estate;
        PatronUntil = s.Week + PatronageWeeks;
        var rival = Rival(estate);
        var envy = Members.ContainsKey(rival) ? $" {EstateName(s, rival)} kıskanıyor." : "";
        s.Notify($"{city.Name} · {EstateName(s, estate)} {PatronageWeeks} hafta himaye görecek ({cost} akçe).{envy}");
        s.Favors.Record(s, $"{city.Name}:{estate}", $"{city.Name} {EstateName(s, estate)}");
    }
    public int SeenExpansions { get; set; }
    public bool SeenRoad { get; set; }

    public static LocalEstates? ForCity(string cityId) => cityId switch
    {
        "istanbul" => Create(("yeniceri", .40), ("ulema", .30), ("loncalar", .20), ("tuccarlar", .10)),
        "bursa" => Create(("tuccarlar", .45), ("loncalar", .35), ("ulema", .15), ("yeniceri", .05)),
        "selanik" => Create(("yeniceri", .50), ("loncalar", .30), ("tuccarlar", .10), ("ulema", .10)),
        _ => null
    };

    public static LocalEstates Create(params (string Id, double Weight)[] members)
    {
        var total = members.Sum(m => m.Weight);
        if (members.Length == 0 || total <= 0 || members.Any(m => m.Weight < 0))
            throw new ArgumentException("Local estates need positive weights.");
        var result = new LocalEstates { Objections = true };
        foreach (var (id, weight) in members)
            result.Members.Add(id, new() { Weight = weight / total, Satisfaction = Neutral });
        return result;
    }

    // Weekly reaction of one estate to the city's standing decisions and conditions.
    public static double Reaction(string estate, CityEconomy city, string policy, int centralShare)
    {
        var shortage = Shortage(city);
        var tax = estate switch
        {
            "tuccarlar" => Tax(policy, -15, 10),
            "loncalar" => Tax(policy, -8, 6),
            "yeniceri" => Tax(policy, 20, -20),
            "ulema" => Tax(policy, 0, 4),
            "koyluler" => Tax(policy, -12, 10),
            "frenk_konsolosluklari" => Tax(policy, -10, 0),
            _ => 0
        };
        double rest = estate switch
        {
            "tuccarlar" => Share(centralShare, -8, 6) + (city.RoadComplete ? 8 : 0),
            "loncalar" => -Math.Min(10, 100 * shortage) - 4 * city.Expansions,
            "yeniceri" => Share(centralShare, 8, -8) - (city.ServiceDebt > 0 ? Institution.ServiceDebtPenalty(city.Estates) : 0)
                - Math.Min(10, 100 * shortage),
            "ulema" => -Math.Min(15, 150 * shortage) - (city.AdvanceDue > 0 ? 6 : 0),
            "frenk_konsolosluklari" => city.RoadComplete ? 6 : 0,
            _ => 0
        };
        return GovernanceForm.Get(city.Estates?.Governance).Adjust(estate, tax * Institution.TaxScale(city.Estates, estate),
            rest + Institution.Bias(city.Estates, estate, city.Estates?.Week ?? -1)
                + (city.Estates?.Migration.GetValueOrDefault(estate) ?? 0));

        static double Tax(string policy, double levy, double relief) =>
            policy switch { "levy" => levy, "relief" => relief, _ => 0 };
        static double Share(int share, double high, double low) =>
            share switch { 30 => high, 10 => low, _ => 0 };
    }

    public static double Shortage(CityEconomy city) =>
        city.Goods.TryGetValue(city.Product, out var good) && good.Demand > 0
            ? Math.Clamp(city.Shortfall / good.Demand, 0, 1) : 0;

    // Political part of the city's support target. Replaces the uniform tax and central share
    // terms; the economic shortage term stays in CityEconomy.
    public double Target() =>
        60 + Gain * Members.Values.Sum(m => m.Weight * (m.Satisfaction - Neutral));

    // Long-run political target if the given decisions were held, for previews and tests.
    public double Preview(CityEconomy city, string policy, int centralShare, int week = -1) =>
        60 + Gain * Members.Sum(m => m.Value.Weight *
            Math.Clamp(Reaction(m.Key, city, policy, centralShare) + Patronage(m.Key, week), -Neutral, Neutral));

    // Week of the last Step, so reactions can see timed effects without a SimState.
    public int Week { get; set; } = -1;

    public void Step(SimState s, CityEconomy city)
    {
        Week = s.Week;
        Shift(city, s);
        Migrate(s, city);
        Institution.ChargeUpkeep(city);
        foreach (var (id, member) in Members)
        {
            var target = Math.Clamp(Neutral + Reaction(id, city, city.Policy, city.CentralShare)
                + Patronage(id, s.Week) + GuildMediation.Term(this, id, s.Week) + InstitutionObjection.Term(this, id, s.Week), 0, 100);
            var before = member.Satisfaction;
            member.Satisfaction = Math.Clamp(before + Math.Clamp(target - before, -2, 2), 0, 100);
            if (before >= Discontent && member.Satisfaction < Discontent)
                s.Notify($"{city.Name} · {EstateName(s, id)} hoşnutsuz ({member.Satisfaction:F0}/100).");
            member.UnrestWeeks = member.Weight >= BlockingWeight && member.Satisfaction < Unrest
                ? member.UnrestWeeks + 1 : 0;
            if (member.UnrestWeeks < UnrestWeeks || Crisis != null) continue;
            // Thirteen weeks of anger open one decision; the counter restarts only after it.
            member.UnrestWeeks = 0;
            Crisis = new() { Estate = id, Deadline = s.Week + LocalCrisis.Window };
            s.Notify($"{city.Name} · {EstateName(s, id)} ayaklanmanın eşiğinde. {LocalCrisis.Window} hafta içinde karar ver: " +
                string.Join(" · ", LocalCrisis.Options(s, city).Select(o => o.Summary)));
        }
        LocalCrisis.Expire(s, city);
        GuildMediation.Review(s, city);
        InstitutionObjection.Review(s, city);
    }

    public LocalCrisis? Crisis { get; set; }

    // Completed works change who holds local weight: workshops strengthen guilds, roads merchants.
    private void Shift(CityEconomy city, SimState s)
    {
        while (SeenExpansions < city.Expansions)
        {
            SeenExpansions++;
            Grow("loncalar", .05, city, s);
        }
        if (city.RoadComplete && !SeenRoad)
        {
            SeenRoad = true;
            Grow("tuccarlar", .08, city, s);
        }
    }

    private void Migrate(SimState s, CityEconomy city)
    {
        foreach (var key in Migration.Keys.ToArray())
        {
            Migration[key] *= MigrationDecay;
            if (Math.Abs(Migration[key]) < .05) Migration.Remove(key);
        }
        var id = s.Cities.FirstOrDefault(p => ReferenceEquals(p.Value, city)).Key;
        if (id is null) return;
        foreach (var move in s.Network.Moves.Where(m => m.Week > SeenMigration))
        {
            if (move.Count < SmallMove || (move.From != id && move.To != id)) continue;
            var arriving = move.To == id;
            var effects = arriving
                ? new[] { ("loncalar", -Math.Min(10, .4 * move.Count)), ("tuccarlar", Math.Min(5, .2 * move.Count)) }
                : new[] { ("ulema", -Math.Min(10, .4 * move.Count)), ("loncalar", -Math.Min(6, .25 * move.Count)) };
            foreach (var (estate, amount) in effects)
                if (Members.ContainsKey(estate)) Migration[estate] = Math.Clamp(Migration.GetValueOrDefault(estate) + amount, -15, 15);
            s.Notify($"{city.Name} · {move.Count} kişi {(arriving ? "geldi: loncalar rekabetten, tüccarlar ucuz emekten söz ediyor" : "ayrıldı: ulema ve loncalar boşalan mahallelerden yakınıyor")}.");
        }
        if (s.Network.Moves.Count > 0) SeenMigration = Math.Max(SeenMigration, s.Network.Moves.Max(m => m.Week));
    }

    public void Weaken(string id, double amount)
    {
        if (!Members.TryGetValue(id, out var member)) return;
        member.Weight = Math.Max(0, member.Weight - amount);
        var total = Members.Values.Sum(m => m.Weight);
        foreach (var m in Members.Values) m.Weight /= total;
    }

    private void Grow(string id, double amount, CityEconomy city, SimState s)
    {
        if (!Members.ContainsKey(id)) Members.Add(id, new() { Weight = 0, Satisfaction = Neutral });
        Members[id].Weight += amount;
        var total = Members.Values.Sum(m => m.Weight);
        foreach (var m in Members.Values) m.Weight /= total;
        s.Notify($"{city.Name} · {EstateName(s, id)} yerel ağırlığı %{Members[id].Weight * 100:F0} oldu.");
    }

    // A heavy, discontented estate can veto central co-funding in its city.
    public string? Veto(SimState s, string project) =>
        Members.Where(m => m.Value.Weight >= BlockingWeight && m.Value.Satisfaction < Discontent &&
                           Opposes(m.Key, project))
            .OrderBy(m => m.Value.Satisfaction).ThenBy(m => m.Key, StringComparer.Ordinal)
            .Select(m => $"{EstateName(s, m.Key)} karşı çıkıyor ({m.Value.Satisfaction:F0}/100).")
            .FirstOrDefault();

    private static bool Opposes(string estate, string project) => (project, estate) switch
    {
        ("expansion", "loncalar" or "tuccarlar") => true,
        _ => false
    };

    public string MostAggrieved(SimState s) =>
        Members.OrderBy(m => m.Value.Satisfaction - 50 * m.Value.Weight)
            .ThenBy(m => m.Key, StringComparer.Ordinal)
            .Select(m => EstateName(s, m.Key)).FirstOrDefault() ?? "";

    internal static string EstateName(SimState s, string id) =>
        s.Defs?.Estates.TryGetValue(id, out var d) == true ? d.Name : id;
}

public sealed class LocalEstate
{
    public double Weight { get; set; }
    public double Satisfaction { get; set; }
    public int UnrestWeeks { get; set; }
}
