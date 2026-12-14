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
        _ => kind
    };

    public bool CanOffer(SimState s, string partner) =>
        Offer(partner) is null && Active(partner, s.Week) is null && s.Week >= CooldownUntil.GetValueOrDefault(partner) &&
        !Sanctioned(partner, s.Week) && InfluenceWith(partner) >= OfferInfluence;

    public void Propose(SimState s, string partner, string kind, string terms)
    {
        if (!CanOffer(s, partner)) return;
        Treaties.Add(new() { Partner = partner, Kind = kind, Offered = s.Week, Deadline = s.Week + ResponseWeeks });
        s.Notify($"{Name(kind)} teklifi: {terms} {ResponseWeeks} hafta içinde yanıt ver.");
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
        offer.State = "active";
        offer.Start = s.Week;
        offer.Until = s.Week + Term;
        if (offer.Kind == "dutch_berth")
        {
            s.Charter.Policy = "dutch";
            s.Charter.UntilWeek = offer.Until;
        }
        s.Notify($"{Name(offer.Kind)} {Term} hafta için kabul edildi.");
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
                if (s.Week + 1 >= t.Until)
                {
                    t.State = "ended";
                    CooldownUntil[t.Partner] = s.Week + 1 + LapseCooldown;
                    s.Notify($"{Name(t.Kind)} sona erdi. {t.Delivered:F0} birim pamuk, tahmini prim {t.PremiumValue:F0} akçe.");
                }
            }
        }
    }

    // Quarterly check of the delivery promise. Returns true when a second breach revoked the treaty.
    private bool Review(SimState s, Treaty t)
    {
        var delivered = t.QuarterDelivered;
        t.QuarterDelivered = 0;
        if (delivered >= QuarterCommitment)
        {
            Shift(t.Partner, KeptInfluence);
            return false;
        }
        t.Breaches++;
        Shift(t.Partner, -BreachInfluence);
        if (t.Breaches < 2)
        {
            s.Notify($"{Name(t.Kind)} · Çeyrek teslimi {delivered:F0}/{QuarterCommitment:F0}. Nüfuz −{BreachInfluence}. İkinci ihlal yaptırım getirir.");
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
                 $"Karşı taraf da pamuktan yoksun kalır. {Indemnity} akçe tazminatla erken kalkar.");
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
