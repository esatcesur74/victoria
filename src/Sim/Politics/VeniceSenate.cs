using Sim.Core;

namespace Sim.Politics;

// Venice's own politics (POL-15). Where Amsterdam's regents chase cotton, the Senate worries
// about feeding the lagoon: it watches the grain that reaches it from Izmir, most of which
// leaves as contraband under the memnu meta rule. Short of grain, it asks for a licence.
// The Senate changes no trade flow itself; a licence acts through TradeSystem once.
// Estate mix, need and reactions are game-balance assumptions.
public sealed class VeniceSenate
{
    public const int Review = 13;
    public const double GrainNeed = 6;
    public static readonly string[] Grains = ["wheat", "barley"];

    public LocalEstates? Estates { get; set; }
    public int NextReview { get; set; }
    public int ShortWeeks { get; set; }
    public double LastReceived { get; set; }
    public bool Licensed { get; set; }
    public bool Sanctioning { get; set; }

    // POL-45: with sailing time, grain shipped from Izmir reaches the lagoon weeks later. When the
    // ledger feeds arrivals (INT-18), the Senate reacts to what actually landed that week, not to
    // what left Izmir. Without the feed it keeps reading the week's settled shipments, as before.
    public bool ArrivalFeed { get; set; }
    public List<GrainArrival> Arrivals { get; set; } = [];

    // Read-only input from the trade side: grain that will land in Venice in a given week.
    public void Expect(int week, double amount)
    {
        if (amount > 0) Arrivals.Add(new() { Week = week, Amount = amount });
    }

    private double Landed(int week)
    {
        var landed = Arrivals.Where(a => a.Week <= week).Sum(a => a.Amount);
        Arrivals.RemoveAll(a => a.Week <= week);
        return landed;
    }

    public static VeniceSenate Create()
    {
        var estates = LocalEstates.Create(("patrizi", .45), ("mercanti", .35), ("arsenale", .20));
        estates.Governance = "cumhuriyet";
        return new() { Estates = estates, NextReview = Review };
    }

    // Standing mood of each estate, from what Venice can observe.
    public double Reaction(string estate, int influence) => estate switch
    {
        "patrizi" => -Math.Min(30, 2 * ShortWeeks) + (Licensed ? 10 : 0),
        "mercanti" => (influence - 50) / 2.0 - (Sanctioning ? 10 : 0),
        "arsenale" => (influence - 50) / 5.0,
        _ => 0
    };

    // How an estate judges an offer: its interest in the terms plus its present mood.
    public double Judge(string estate, string kind, int influence)
    {
        var mood = Estates!.Members.TryGetValue(estate, out var m) ? (m.Satisfaction - LocalEstates.Neutral) / 5 : 0;
        var terms = (estate, kind) switch
        {
            ("patrizi", "grain_license") => Math.Min(20, 6 + ShortWeeks),
            ("mercanti", "grain_license") => 4 + (influence - 50) / 2.0 - (Sanctioning ? 10 : 0),
            ("arsenale", "grain_license") => -4 + (influence - 50) / 5.0,
            ("patrizi", "venice_berth") => (influence - 50) / 5.0,
            ("mercanti", "venice_berth") => 8 + (influence - 50) / 2.0 - (Sanctioning ? 10 : 0),
            ("arsenale", "venice_berth") => 6,
            _ => -10
        };
        return terms + mood;
    }

    public double Weigh(string kind, int influence) =>
        Estates is null ? -1 : Estates.Members.Sum(m => m.Value.Weight * Judge(m.Key, kind, influence));

    public double Support() => Estates is null ? 0 : Estates.Members.Values.Sum(m => m.Weight * m.Satisfaction);

    public static double Received(SimState s) =>
        s.Routes.FirstOrDefault(r => r.Id == "venice") is { } route ? Grains.Sum(g => Math.Max(0, route.SettledVolumes.GetValueOrDefault(g))) : 0;

    public void Step(SimState s)
    {
        if (Estates is null || !s.Features.Politics || !s.Features.Trade) return;
        var route = s.Routes.FirstOrDefault(r => r.Id == "venice");
        if (route == null || !Trade.TradeSystem.IsOpen(s, route)) return;
        LastReceived = ArrivalFeed ? Landed(s.Week) : Received(s);
        ShortWeeks = LastReceived < GrainNeed ? Math.Min(26, ShortWeeks + 1) : Math.Max(0, ShortWeeks - 1);
        Licensed = s.Diplomacy.Active("venice", s.Week)?.Kind == "grain_license";
        Sanctioning = s.Diplomacy.Sanctioned("venice", s.Week);
        var influence = Diplomacy.Standing(s, "venice");
        foreach (var (id, member) in Estates.Members)
        {
            var target = Math.Clamp(LocalEstates.Neutral + Estates.Form().Adjust(id, 0, Reaction(id, influence)), 0, 100);
            member.Satisfaction = Math.Clamp(member.Satisfaction + Math.Clamp(target - member.Satisfaction, -2, 2), 0, 100);
        }
        if (s.Week + 1 < NextReview) return;
        NextReview = s.Week + 1 + Review;
        // A fed and friendly Senate wants its galleys first at the quay; a hungry one wants grain.
        var berth = ShortWeeks == 0 && influence >= 55 && Weigh("venice_berth", influence) > 0;
        var grain = ShortWeeks >= 8 && Weigh("grain_license", influence) > 0;
        if (berth)
            Counterparts.Consider(s, "venice", "venice_berth", true, influence, Support(),
                $"Venedik Senatosu {Diplomacy.Term} hafta iskele önceliği istiyor. Karşılığında çeyrek başına {Diplomacy.BerthRent} akçe kira öder; " +
                "Venedik hattı kapasitesi %15 artar. Aynı öncelik Amsterdam'a verilemez.");
        else
            Counterparts.Consider(s, "venice", "grain_license", grain, influence, Support(),
                $"Venedik Senatosu {Diplomacy.Term} hafta buğday ve arpa için ihraç ruhsatı istiyor. Karşılığında birim başına " +
                $"{Diplomacy.LicenseFee} akçe ruhsat resmi öder; Frenk gümrüğü %3 kalır. Çeyrekte {Diplomacy.GrainCommitment:F0} birim bekler.");
    }
}

public sealed class GrainArrival
{
    public int Week { get; set; }
    public double Amount { get; set; }
}
