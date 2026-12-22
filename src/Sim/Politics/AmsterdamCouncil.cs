using Sim.Core;

namespace Sim.Politics;

// Amsterdam's own city politics, ruled by regents (POL-04 "cumhuriyet"). The council reviews
// the cotton trade each quarter and sets the stance behind its next bid to Izmir. It changes
// only the bid factor; cotton and money still move through TradeSystem once.
// Estate mix and reactions are game-balance assumptions.
public sealed class AmsterdamCouncil
{
    public const int Review = 13;
    public static readonly string[] Stances = ["open", "premium", "diversify"];

    public LocalEstates? Estates { get; set; }
    public string Stance { get; set; } = "open";
    public int NextReview { get; set; }
    public int ShortWeeks { get; set; }
    public string LastOffer { get; set; } = "";
    public bool Privileged { get; set; }
    public bool Sanctioning { get; set; }

    public static AmsterdamCouncil Create()
    {
        var estates = LocalEstates.Create(("regentler", .40), ("tuccarlar", .35), ("loncalar", .25));
        estates.Governance = "cumhuriyet";
        return new() { Estates = estates, NextReview = Review };
    }

    public static double BidFactor(string stance) => stance switch
    {
        "premium" => 1.10, "diversify" => .85, _ => 1
    };

    // How each Amsterdam estate judges a stance, given only what Amsterdam can observe:
    // its own cotton shortfall and the trust built through Izmir's deliveries.
    public double Reaction(string estate, string stance, int trust) => estate switch
    {
        "loncalar" => -Math.Min(30, 2 * ShortWeeks) + stance switch
        {
            "premium" => Math.Min(12, ShortWeeks), "diversify" => Math.Min(6, ShortWeeks / 2.0), _ => 0
        },
        "tuccarlar" => (trust - 50) / 2.0 + (Privileged ? 8 : 0) - (Sanctioning ? 10 : 0) + stance switch
        {
            "premium" => -6, "diversify" => Math.Max(0, 50 - trust) / 2.0, _ => 0
        },
        "regentler" => (trust - 50) / 5.0 + (stance == "diversify" ? -5 : 0),
        _ => 0
    };

    public double Score(string stance, int trust) =>
        Estates!.Members.Sum(m => m.Value.Weight * Reaction(m.Key, stance, trust));

    // How the council answers an offer Izmir makes (POL-15). Amsterdam buys Baltic grain,
    // so a Levant grain licence serves none of its estates.
    public double Weigh(string kind, int trust) => Estates is null ? -1 : Estates.Members.Sum(m => m.Value.Weight * (m.Key, kind) switch
    {
        ("regentler", "grain_license") => -8 + (trust - 50) / 10.0,
        ("tuccarlar", "grain_license") => -6 + (trust - 50) / 5.0,
        ("loncalar", "grain_license") => -2,
        _ => -10
    });

    public double Support() => Estates is null ? 0 : Estates.Members.Values.Sum(m => m.Weight * m.Satisfaction);

    public string Choose(int trust)
    {
        var best = "open";
        foreach (var stance in Stances)
            if (Score(stance, trust) > Score(best, trust) + 1e-9) best = stance;
        return best;
    }

    public void Step(SimState s)
    {
        if (Estates is null || !s.Features.Politics || !s.Features.Trade) return;
        var port = s.Routes.FirstOrDefault(r => r.Id == "amsterdam");
        if (port == null || s.Year < port.OpensYear) return;
        var market = s.Amsterdam;
        ShortWeeks = market.Shortfall > 0 ? Math.Min(26, ShortWeeks + 1) : Math.Max(0, ShortWeeks - 1);
        Privileged = s.Diplomacy.Active("amsterdam", s.Week) is not null;
        Sanctioning = s.Diplomacy.Sanctioned("amsterdam", s.Week);
        foreach (var (id, member) in Estates.Members)
        {
            var target = Math.Clamp(LocalEstates.Neutral + Estates.Form().Adjust(id, 0, Reaction(id, Stance, market.Trust)), 0, 100);
            member.Satisfaction = Math.Clamp(member.Satisfaction + Math.Clamp(target - member.Satisfaction, -2, 2), 0, 100);
        }
        market.PolicyFactor = BidFactor(Stance) * s.Diplomacy.BidFactor(s);
        if (s.Week + 1 < NextReview) return;
        NextReview = s.Week + 1 + Review;
        var next = Choose(market.Trust);
        // A council short of cotton that still trusts Izmir asks for a standing berth privilege.
        Counterparts.Consider(s, "amsterdam", "dutch_berth", next == "premium", market.Trust, Support(),
                $"Amsterdam, {Diplomacy.Term} hafta iskele önceliği karşılığında pamuğa %8 ek fiyat öneriyor. Kabul edilirse lonca pamuk önceliği verilemez.");
        if (next == Stance) return;
        Stance = next;
        market.PolicyFactor = BidFactor(Stance) * s.Diplomacy.BidFactor(s);
        LastOffer = Stance switch
        {
            "premium" => "Amsterdam naipleri pamuk açığı yüzünden alış fiyatını %10 artırdı.",
            "diversify" => "Amsterdam naipleri güvensizlik yüzünden başka tedarikçilere yöneldi. İzmir'e teklif %15 düştü.",
            _ => "Amsterdam naipleri pamuk alımını olağan fiyata döndürdü."
        };
        s.Notify(LastOffer);
    }
}
