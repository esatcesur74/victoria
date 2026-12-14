using Sim.Core;

namespace Sim.Politics;

// Timed agreements between Izmir and foreign partners: offered, accepted or rejected,
// active, then ended. Terms are game-balance assumptions.
public sealed class Treaty
{
    public string Partner { get; set; } = "";
    public string Kind { get; set; } = "";
    public string State { get; set; } = "offered";
    public int Offered { get; set; }
    public int Deadline { get; set; }
    public int Until { get; set; }
    public double Delivered { get; set; }
    public double PremiumValue { get; set; }
    public int Start { get; set; }
    public double QuarterDelivered { get; set; }
    public int Breaches { get; set; }
}

public sealed class Diplomacy
{
    public const int ResponseWeeks = 8;
    public const int Term = 104;
    public const int RejectCooldown = 52;
    public const int LapseCooldown = 26;
    public const double DutchPremium = 1.08;

    public const int Quarter = 13;
    public const double QuarterCommitment = 78;
    public const int KeptInfluence = 3;
    public const int BreachInfluence = 8;
    public const int SanctionWeeks = 26;
    public const double SanctionCapacity = .5;
    public const long Indemnity = 600;
    public const int OfferInfluence = 40;
    public const long LicenseFee = 2;
    public const double GrainCommitment = 52;
    public static readonly string[] Pitches = ["grain_license"];

    public List<Treaty> Treaties { get; set; } = [];
    public Dictionary<string, int> Influence { get; set; } = [];
    public Dictionary<string, int> SanctionUntil { get; set; } = [];

    public int InfluenceWith(string partner) => Influence.GetValueOrDefault(partner, 50);
    public bool Sanctioned(string partner, int week) => week < SanctionUntil.GetValueOrDefault(partner);
    private static string SanctionId(string partner) => $"sanction_{partner}";

    private void Shift(string partner, int delta) =>
        Influence[partner] = Math.Clamp(InfluenceWith(partner) + delta, 0, 100);
    public Dictionary<string, int> CooldownUntil { get; set; } = [];

    public Treaty? Offer(string partner) => Treaties.LastOrDefault(t => t.Partner == partner && t.State == "offered");
    public Treaty? Active(string partner, int week) =>
        Treaties.LastOrDefault(t => t.Partner == partner && t.State == "active" && week < t.Until);

    public static string Name(string kind) => kind switch
    {
        "dutch_berth" => "Hollanda iskele ayrıcalığı",
        "grain_license" => "Venedik tahıl ruhsatı",
        _ => kind
    };

    public bool CanOffer(SimState s, string partner) =>
        RouteOpen(s, partner) && Offer(partner) is null && Active(partner, s.Week) is null && s.Week >= CooldownUntil.GetValueOrDefault(partner) &&
        !Sanctioned(partner, s.Week) && InfluenceWith(partner) >= OfferInfluence;

    public void Propose(SimState s, string partner, string kind, string terms)
    {
        if (!CanOffer(s, partner)) return;
        Treaties.Add(new() { Partner = partner, Kind = kind, Offered = s.Week, Deadline = s.Week + ResponseWeeks });
        s.Notify($"{Name(kind)} teklifi: {terms} {ResponseWeeks} hafta içinde yanıt ver.");
    }

    private static bool RouteOpen(SimState s, string partner) =>
        s.Routes.FirstOrDefault(r => r.Id == partner) is { } route && Trade.TradeSystem.IsOpen(s, route);

    // A licence lifts the memnu meta restriction for grain on the partner's own route only.
    // The Frank customs override is untouched, so licensed grain still pays 3%.
    public bool Licensed(SimState s, string route, string good) =>
        VeniceSenate.Grains.Contains(good) && Active(route, s.Week)?.Kind == "grain_license";

    // Izmir's estates feel grain leaving the port: game-balance assumptions.
    public int Opinion(int week, string estate) => !Treaties.Any(t => t.Kind == "grain_license" && t.State == "active" && week < t.Until) ? 0 : estate switch
    {
        "ulema" => -4, "koyluler" => 3, "frenk_konsolosluklari" => 4, _ => 0
    };

    public static double Commitment(string kind) => kind == "grain_license" ? GrainCommitment : QuarterCommitment;

    private static double Weigh(SimState s, string partner, string kind) => partner switch
    {
        "venice" => s.Venice.Weigh(kind, s.Diplomacy.InfluenceWith(partner)),
        "amsterdam" => s.Dutch.Weigh(kind, s.Amsterdam.Trust),
        _ => -1
    };

    public string? PitchBlocker(SimState s, string partner, string kind)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (!Pitches.Contains(kind)) return "Bu teklif önerilemez.";
        if (!RouteOpen(s, partner)) return "Bu hat kapalı.";
        if (Sanctioned(partner, s.Week)) return "Yaptırım sürerken teklif götürülemez.";
        if (Offer(partner) is not null || Active(partner, s.Week) is not null) return "Bu tarafla açık bir teklif ya da antlaşma var.";
        if (s.Week < CooldownUntil.GetValueOrDefault(partner)) return "Karşı taraf henüz yeni teklif dinlemiyor.";
        return null;
    }

    // Izmir makes the offer; the partner's own estates decide. The same terms can be welcome in
    // one capital and refused in another.
    public bool Pitch(SimState s, string partner, string kind)
    {
        if (PitchBlocker(s, partner, kind) is string reason) throw new InvalidOperationException(reason);
        var score = Weigh(s, partner, kind);
        if (score <= 0)
        {
            CooldownUntil[partner] = s.Week + LapseCooldown;
            s.Notify($"{partner} {Name(kind)} teklifini reddetti (zümre puanı {score:F1}). {LapseCooldown} hafta yeni teklif dinlemeyecek.");
            return false;
        }
        var treaty = new Treaty { Partner = partner, Kind = kind, Offered = s.Week, Deadline = s.Week };
        Treaties.Add(treaty);
        Activate(s, treaty);
        s.Notify($"{partner} {Name(kind)} teklifini kabul etti (zümre puanı {score:F1}). {Term} hafta sürecek.");
        return true;
    }

    public string? AcceptBlocker(SimState s, string partner)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (Offer(partner) is not { } offer || s.Week >= offer.Deadline) return "Açık bir teklif yok.";
        if (offer.Kind == "dutch_berth")
        {
            // The privilege works through the port charter, so it cannot overlap one.
            if (s.Week < s.Charter.UntilWeek) return "Mevcut liman imtiyazı sürüyor; aynı etki iki kez uygulanamaz.";
            if (!s.Routes.Any(r => r.Id == "amsterdam" && Trade.TradeSystem.IsOpen(s, r))) return "Amsterdam hattı kapalı.";
        }
        if (!RouteOpen(s, partner)) return "Bu hat kapalı.";
        return null;
    }

    public void Respond(SimState s, string partner, bool accept)
    {
        if (Offer(partner) is not { } offer || s.Week >= offer.Deadline || s.GameOver || !s.Features.Politics)
            throw new InvalidOperationException("Açık bir teklif yok.");
        if (!accept)
        {
            offer.State = "rejected";
            CooldownUntil[partner] = s.Week + RejectCooldown;
            s.Notify($"{Name(offer.Kind)} reddedildi. Karşı taraf bir yıl yeni teklif getirmeyecek.");
            return;
        }
        if (AcceptBlocker(s, partner) is string reason) throw new InvalidOperationException(reason);
        Activate(s, offer);
        s.Notify($"{Name(offer.Kind)} {Term} hafta için kabul edildi.");
    }

    private static void Activate(SimState s, Treaty treaty)
    {
        treaty.State = "active";
        treaty.Start = s.Week;
        treaty.Until = s.Week + Term;
        if (treaty.Kind == "dutch_berth")
        {
            s.Charter.Policy = "dutch";
            s.Charter.UntilWeek = treaty.Until;
        }
    }

    public void Step(SimState s)
    {
        foreach (var t in Treaties)
        {
            if (t.State == "offered" && s.Week + 1 >= t.Deadline)
            {
                t.State = "lapsed";
                CooldownUntil[t.Partner] = s.Week + 1 + LapseCooldown;
                s.Notify($"{Name(t.Kind)} teklifi yanıtsız kaldı.");
            }
            else if (t.State == "active")
            {
                if (t.Kind == "dutch_berth")
                {
                    var received = s.Amsterdam.LastReceived;
                    t.Delivered += received;
                    var route = s.Routes.FirstOrDefault(r => r.Id == "amsterdam");
                    if (route != null && s.Amsterdam.PolicyFactor > 0)
                        t.PremiumValue += received * route.Prices["cotton"] * (DutchPremium - 1);
                    t.QuarterDelivered += received;
                    if ((s.Week + 1 - t.Start) % Quarter == 0 && Review(s, t)) continue;
                }
                else if (t.Kind == "grain_license")
                {
                    // The Cretan war closes the route; the licence ends without a breach.
                    if (!RouteOpen(s, t.Partner))
                    {
                        t.State = "ended";
                        CooldownUntil[t.Partner] = s.Week + 1 + LapseCooldown;
                        s.Notify($"{Name(t.Kind)} hat kapandığı için askıya alındı. {t.Delivered:F0} birim tahıl, {t.PremiumValue:F0} akçe ruhsat resmi.");
                        continue;
                    }
                    var route = s.Routes.First(r => r.Id == t.Partner);
                    var shipped = VeniceSenate.Grains.Sum(g => Math.Max(0, route.SettledVolumes.GetValueOrDefault(g)));
                    t.Delivered += shipped;
                    t.QuarterDelivered += shipped;
                    t.PremiumValue += shipped * LicenseFee;
                    s.AddTreasury(shipped * LicenseFee);
                    if ((s.Week + 1 - t.Start) % Quarter == 0 && Review(s, t)) continue;
                }
                if (s.Week + 1 >= t.Until)
                {
                    t.State = "ended";
                    CooldownUntil[t.Partner] = s.Week + 1 + LapseCooldown;
                    s.Notify(t.Kind == "grain_license"
                        ? $"{Name(t.Kind)} sona erdi. {t.Delivered:F0} birim tahıl, {t.PremiumValue:F0} akçe ruhsat resmi."
                        : $"{Name(t.Kind)} sona erdi. {t.Delivered:F0} birim pamuk, tahmini prim {t.PremiumValue:F0} akçe.");
                }
            }
        }
    }

    // Quarterly check of the delivery promise. Returns true when a second breach revoked the treaty.
    private bool Review(SimState s, Treaty t)
    {
        var delivered = t.QuarterDelivered;
        t.QuarterDelivered = 0;
        var commitment = Commitment(t.Kind);
        if (delivered >= commitment)
        {
            Shift(t.Partner, KeptInfluence);
            return false;
        }
        t.Breaches++;
        Shift(t.Partner, -BreachInfluence);
        if (t.Breaches < 2)
        {
            s.Notify($"{Name(t.Kind)} · Çeyrek teslimi {delivered:F0}/{commitment:F0}. Nüfuz −{BreachInfluence}. İkinci ihlal yaptırım getirir.");
            return false;
        }
        t.State = "revoked";
        CooldownUntil[t.Partner] = s.Week + 1 + SanctionWeeks + LapseCooldown;
        if (t.Kind == "dutch_berth") s.Charter.UntilWeek = Math.Min(s.Charter.UntilWeek, s.Week + 1);
        Impose(s, t.Partner);
        return true;
    }

    private void Impose(SimState s, string partner)
    {
        var until = s.Week + 1 + SanctionWeeks;
        SanctionUntil[partner] = until;
        s.Modifiers.RemoveAll(m => m.Id == SanctionId(partner));
        s.Modifiers.Add(new() { Id = SanctionId(partner), Target = $"route:{partner}", Multiplier = SanctionCapacity, ExpiresWeek = until });
        s.Notify($"Taahhüt ikinci kez bozuldu. {partner} hattına {SanctionWeeks} hafta yaptırım: kapasite yarıya indi. " +
                 $"Karşı taraf da İzmir mallarından yoksun kalır. {Indemnity} akçe tazminatla erken kalkar.");
    }

    public string? CompensateBlocker(SimState s, string partner)
    {
        if (s.GameOver || !s.Features.Politics || !Sanctioned(partner, s.Week)) return "Kaldırılacak yaptırım yok.";
        return s.Treasury < Indemnity ? "Tazminat için hazine yetersiz." : null;
    }

    public void Compensate(SimState s, string partner)
    {
        if (CompensateBlocker(s, partner) is string reason) throw new InvalidOperationException(reason);
        s.Treasury -= Indemnity;
        SanctionUntil[partner] = s.Week;
        s.Modifiers.RemoveAll(m => m.Id == SanctionId(partner));
        Shift(partner, 5);
        s.Notify($"{Indemnity} akçe tazminat ödendi. {partner} yaptırımı kalktı, nüfuz +5.");
    }

    public double BidFactor(SimState s) => Active("amsterdam", s.Week)?.Kind == "dutch_berth" ? DutchPremium : 1;
}
