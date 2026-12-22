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
    // POL-16: the week the news in flight reaches the other side, and the terms it carries.
    public int Arrives { get; set; }
    public string Terms { get; set; } = "";
    public bool Answer { get; set; }
    // "izmir" for Izmir's own offers; empty for offers a partner sent.
    public string Initiator { get; set; } = "";
    // POL-33: the envoy's papers. One-way sailing time and the agents' stance are fixed when the
    // envoy leaves, so hiring or dismissing a tercüman later changes only new assignments.
    // Zero and null mean an older save: the live values are used, as before.
    public int Leg { get; set; }
    public int? Credentials { get; set; }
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
    // Weekly licensed quantity per grain (POL-21 balance pass). Above it the memnu meta rule applies as usual.
    public const double LicenseQuota = 4;
    public const double GrainCommitment = 26;
    public static readonly string[] Pitches = ["grain_license", "venice_berth"];
    public const long BerthRent = 100;
    public const int RenegotiationInfluence = 4;
    public const long MinimumBuyout = 150;

    // States in flight (POL-16): travelling (partner's offer on its way to Izmir),
    // accepting (Izmir's yes on its way back), pitched (Izmir's envoy on the way out),
    // answering (the partner's answer on its way home).
    public static readonly string[] InFlight = ["travelling", "accepting", "pitched", "answering"];

    public List<Treaty> Treaties { get; set; } = [];
    // POL-18: each partner's recent decisions, and how long it refuses new talks.
    public List<PartnerDecision> Decisions { get; set; } = [];
    public Dictionary<string, int> RefusingUntil { get; set; } = [];
    // POL-20: whole-game count of refusals per partner (the decision log keeps only the last 60).
    public Dictionary<string, int> Refusals { get; set; } = [];
    // New games only. Older saves keep instant news.
    public bool Envoys { get; set; }
    // POL-34: new games only. Older saves revoke without a repair offer.
    public bool RepairOffers { get; set; }
    public List<Repair> Repairs { get; set; } = [];

    // Sailing time for an envoy or a letter, one way. Game-balance assumptions.
    public static int TravelWeeks(string partner) => partner switch { "venice" => 4, "amsterdam" => 8, _ => 6 };
    public int Travel(string partner) => Envoys ? TravelWeeks(partner) : 0;
    // POL-33: a tercüman handles protocol at the other end, so new envoys and letters are
    // received a week sooner. Game-balance assumption.
    public const int InterpreterWeeks = 1;
    public int Travel(SimState s, string partner) =>
        Travel(partner) is var t && t > 0 && s.Agents.Enabled && s.Agents.Hired.Contains("tercuman") ? Math.Max(1, t - InterpreterWeeks) : Travel(partner);
    private int Leg(Treaty t) => t.Leg > 0 ? t.Leg : Travel(t.Partner);
    public Treaty? Pending(string partner) => Treaties.LastOrDefault(t => t.Partner == partner && InFlight.Contains(t.State));
    public Dictionary<string, int> Influence { get; set; } = [];
    public Dictionary<string, int> SanctionUntil { get; set; } = [];

    public int InfluenceWith(string partner) => Influence.GetValueOrDefault(partner, 50);
    // POL-24: what the partner weighs in its decisions. The agenda's stance is added here
    // only, never stored in Influence, so it is counted once and vanishes with the tree.
    public static int Standing(SimState s, string partner, int? credentials = null) =>
        Math.Clamp(s.Diplomacy.InfluenceWith(partner) + s.Focus.Stance(partner) + (credentials ?? s.Agents.Stance(partner)) + s.Governor.Stance, 0, 100);
    public bool Sanctioned(string partner, int week) => week < SanctionUntil.GetValueOrDefault(partner);
    private static string SanctionId(string partner) => $"sanction_{partner}";

    public void Adjust(string partner, int delta) => Shift(partner, delta);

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
        "venice_berth" => "Venedik iskele önceliği",
        _ => kind
    };

    public bool CanOffer(SimState s, string partner) =>
        RouteOpen(s, partner) && Offer(partner) is null && Pending(partner) is null && Active(partner, s.Week) is null && s.Week >= CooldownUntil.GetValueOrDefault(partner) &&
        !Sanctioned(partner, s.Week) && Standing(s, partner) >= OfferInfluence;

    public void Propose(SimState s, string partner, string kind, string terms)
    {
        if (!CanOffer(s, partner)) return;
        var travel = Travel(partner);
        // Izmir hears nothing until the envoy lands; the response window opens on arrival.
        var treaty = new Treaty { Partner = partner, Kind = kind, Offered = s.Week, Terms = terms, Leg = travel,
            Arrives = s.Week + travel, Deadline = s.Week + travel + ResponseWeeks, State = travel > 0 ? "travelling" : "offered" };
        Treaties.Add(treaty);
        if (travel == 0) Announce(s, treaty);
    }

    private void Announce(SimState s, Treaty t) =>
        s.Notify($"{Name(t.Kind)} teklifi: {t.Terms} {ResponseWeeks} hafta içinde yanıt ver." +
                 (Travel(s, t.Partner) > 0 ? $" Yanıt {Travel(s, t.Partner)} haftada ulaşır." : ""));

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

    public static double Commitment(string kind) => kind switch
    {
        "grain_license" => GrainCommitment, "venice_berth" => 0, _ => QuarterCommitment
    };

    // POL-17: what Izmir actually grants. The quay can give berth priority to one partner only.
    public static string Privilege(string kind) => kind switch
    {
        "dutch_berth" or "venice_berth" => "berth", "grain_license" => "grain", _ => kind
    };

    // Another partner already holding, or about to hold, the same privilege.
    public Treaty? Holder(SimState s, string kind, string partner) => Treaties.LastOrDefault(t =>
        t.Partner != partner && Privilege(t.Kind) == Privilege(kind) &&
        (t.State == "active" && s.Week < t.Until || t.State == "accepting"));

    public long Buyout(SimState s, Treaty t) =>
        Math.Max(MinimumBuyout, Indemnity * Math.Max(0, t.Until - s.Week) / Term);

    // The existing obligation and what breaking it would cost, shown before the player chooses.
    public string Conflict(SimState s, Treaty holder) => holder.State == "accepting"
        ? $"{Name(holder.Kind)} kabulü {holder.Partner} yolunda; aynı ayrıcalık ikinci kez verilemez."
        : $"{Name(holder.Kind)} {holder.Partner} ile {holder.Until - s.Week} hafta daha sürüyor" +
          (Commitment(holder.Kind) > 0 ? $", çeyrek taahhüdü {Commitment(holder.Kind):F0} birim" : "") +
          $". Bozmak: nüfuz −{BreachInfluence}, {SanctionWeeks} hafta %{(1 - SanctionCapacity) * 100:F0} hat yaptırımı. " +
          $"Seçenekler: vazgeç (yeni teklifi reddet) ya da yeniden müzakere ({Buyout(s, holder)} akçe, nüfuz −{RenegotiationInfluence}).";

    public string? RenegotiateBlocker(SimState s, string partner)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (Active(partner, s.Week) is not { } t) return "Yeniden müzakere edilecek antlaşma yok.";
        return s.Treasury < Buyout(s, t) ? "Hazine yetersiz." : null;
    }

    // Mutual early end: Izmir buys the partner out, no breach and no sanction.
    public void Renegotiate(SimState s, string partner)
    {
        if (RenegotiateBlocker(s, partner) is string reason) throw new InvalidOperationException(reason);
        var t = Active(partner, s.Week)!;
        var price = Buyout(s, t);
        s.Treasury -= price;
        t.State = "renegotiated";
        t.Until = s.Week;
        Withdraw(s, t);
        Shift(partner, -RenegotiationInfluence);
        CooldownUntil[partner] = s.Week + LapseCooldown;
        s.Notify($"{Name(t.Kind)} {price} akçe karşılığında karşılıklı sona erdi. {partner} nüfuzu −{RenegotiationInfluence}.");
    }

    // Removes a treaty's standing effects when it ends early.
    private static void Withdraw(SimState s, Treaty t)
    {
        if (t.Kind == "dutch_berth") s.Charter.UntilWeek = Math.Min(s.Charter.UntilWeek, s.Week + 1);
        if (t.Kind == "venice_berth") s.Modifiers.RemoveAll(m => m.Id == BerthId(t.Partner));
    }

    private static string BerthId(string partner) => $"berth_{partner}";

    private static double Weigh(SimState s, Treaty t) => t.Partner switch
    {
        "venice" => s.Venice.Weigh(t.Kind, Standing(s, t.Partner, t.Credentials)),
        "amsterdam" => s.Dutch.Weigh(t.Kind, s.Amsterdam.Trust),
        _ => -1
    };

    public string? PitchBlocker(SimState s, string partner, string kind)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (!Pitches.Contains(kind)) return "Bu teklif önerilemez.";
        if (!RouteOpen(s, partner)) return "Bu hat kapalı.";
        if (Sanctioned(partner, s.Week)) return "Yaptırım sürerken teklif götürülemez.";
        if (Offer(partner) is not null || Pending(partner) is not null || Active(partner, s.Week) is not null) return "Bu tarafla açık bir teklif ya da antlaşma var.";
        if (s.Week < CooldownUntil.GetValueOrDefault(partner)) return "Karşı taraf henüz yeni teklif dinlemiyor.";
        if (kind == "venice_berth" && s.Works.Shuts("venice")) return "The quay was given away for good.";
        if (Holder(s, kind, partner) is { } holder) return Conflict(s, holder);
        return null;
    }

    // Izmir makes the offer; the partner's own estates decide. The same terms can be welcome in
    // one capital and refused in another.
    // With envoys, the partner decides when the envoy arrives, on its state at that time,
    // and the answer takes the same time to come home. Returns the treaty in its current state.
    public Treaty Pitch(SimState s, string partner, string kind)
    {
        if (PitchBlocker(s, partner, kind) is string reason) throw new InvalidOperationException(reason);
        var leg = Travel(s, partner);
        var treaty = new Treaty { Partner = partner, Kind = kind, Offered = s.Week, Deadline = s.Week, State = "pitched",
            Arrives = s.Week + leg, Initiator = "izmir", Leg = leg, Credentials = s.Agents.Stance(partner) };
        Treaties.Add(treaty);
        if (leg == 0) { Decide(s, treaty); Conclude(s, treaty, s.Week); }
        else s.Notify($"{partner} için elçi yola çıktı: {Name(kind)}. Yanıt en erken {2 * leg} haftada gelir.");
        return treaty;
    }

    private void Decide(SimState s, Treaty t)
    {
        var score = Weigh(s, t);
        var refusing = s.Week < RefusingUntil.GetValueOrDefault(t.Partner);
        t.Answer = score > 0 && !refusing;
        t.Terms = refusing ? "görüşmeler askıda" : $"zümre puanı {score:F1}";
        t.State = "answering";
        t.Arrives += Leg(t);
    }

    private void Conclude(SimState s, Treaty t, int start)
    {
        if (!t.Answer)
        {
            t.State = "rejected";
            CooldownUntil[t.Partner] = start + LapseCooldown;
            s.Notify($"{t.Partner} {Name(t.Kind)} teklifini reddetti ({t.Terms}). {LapseCooldown} hafta yeni teklif dinlemeyecek.");
            return;
        }
        if (ActivationBlocker(s, t) is string reason) { Lose(s, t, start, reason); return; }
        Activate(s, t, start);
        s.Notify($"{t.Partner} {Name(t.Kind)} teklifini kabul etti ({t.Terms}). {Term} hafta sürecek.");
    }

    // Conditions that must still hold when the news arrives.
    private string? ActivationBlocker(SimState s, Treaty t)
    {
        if (!RouteOpen(s, t.Partner)) return "hat kapandı";
        if (Holder(s, t.Kind, t.Partner) is { } holder) return $"ayrıcalık {holder.Partner} tarafına verildi";
        if (t.Kind == "dutch_berth" && s.Week < s.Charter.UntilWeek) return "liman imtiyazı başka bir yere verildi";
        return null;
    }

    private void Lose(SimState s, Treaty t, int week, string reason)
    {
        t.State = "lost";
        CooldownUntil[t.Partner] = week + LapseCooldown;
        s.Notify($"{Name(t.Kind)} yürürlüğe giremedi: {reason}.");
    }

    public string? AcceptBlocker(SimState s, string partner)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (Offer(partner) is not { } offer || s.Week >= offer.Deadline) return "Açık bir teklif yok.";
        if (PrivilegeCrisis.Berths.Contains(offer.Kind) && s.Works.Shuts(partner)) return "The quay was given away for good.";
        if (offer.Kind == "dutch_berth")
        {
            // The privilege works through the port charter, so it cannot overlap one.
            if (s.Week < s.Charter.UntilWeek) return "Mevcut liman imtiyazı sürüyor; aynı etki iki kez uygulanamaz.";
            if (!s.Routes.Any(r => r.Id == "amsterdam" && Trade.TradeSystem.IsOpen(s, r))) return "Amsterdam hattı kapalı.";
        }
        if (!RouteOpen(s, partner)) return "Bu hat kapalı.";
        if (Holder(s, offer.Kind, partner) is { } holder) return Conflict(s, holder);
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
        if (Travel(s, partner) is var leg && leg > 0)
        {
            // An answer sent inside the window counts even if it lands after the deadline.
            offer.State = "accepting";
            offer.Leg = leg;
            offer.Arrives = s.Week + leg;
            s.Notify($"{Name(offer.Kind)} kabul mektubu yola çıktı. {leg} hafta sonra yürürlüğe girer.");
            return;
        }
        Activate(s, offer, s.Week);
        s.Notify($"{Name(offer.Kind)} {Term} hafta için kabul edildi.");
    }

    private static void Activate(SimState s, Treaty treaty, int start)
    {
        treaty.State = "active";
        treaty.Start = start;
        treaty.Until = start + Term;
        if (treaty.Kind == "dutch_berth")
        {
            s.Charter.Policy = "dutch";
            s.Charter.UntilWeek = treaty.Until;
        }
        // Venetian ships load first at the quay. Game-balance assumption: +15% route capacity.
        if (treaty.Kind == "venice_berth")
            s.Modifiers.Add(new() { Id = BerthId(treaty.Partner), Target = $"route:{treaty.Partner}", Multiplier = 1.15, ExpiresWeek = treaty.Until });
    }

    public void Step(SimState s)
    {
        Settle(s);
        Deliver(s);
        DiplomaticRepair.Weekly(s);
    }

    // News in flight lands at the end of its week and takes effect from the next one.
    // Each state moves forward once, so arrival effects apply exactly once.
    private void Deliver(SimState s)
    {
        var next = s.Week + 1;
        foreach (var t in Treaties.Where(t => InFlight.Contains(t.State)).ToArray())
        {
            if (!RouteOpen(s, t.Partner))
            {
                if (t.State == "travelling") { t.State = "lost"; CooldownUntil[t.Partner] = next + LapseCooldown; }
                else Lose(s, t, next, "hat kapandı, haber ulaşmadı");
                continue;
            }
            if (next < t.Arrives) continue;
            switch (t.State)
            {
                case "travelling": t.State = "offered"; Announce(s, t); break;
                case "pitched": Decide(s, t); break;
                case "answering": Conclude(s, t, next); break;
                case "accepting":
                    if (ActivationBlocker(s, t) is string reason) Lose(s, t, next, reason);
                    else { Activate(s, t, next); s.Notify($"{Name(t.Kind)} karşı tarafa ulaştı ve {Term} hafta için yürürlükte."); }
                    break;
            }
        }
    }

    private void Settle(SimState s)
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
                else if (t.Kind == "venice_berth")
                {
                    if (!RouteOpen(s, t.Partner))
                    {
                        t.State = "ended";
                        Withdraw(s, t);
                        CooldownUntil[t.Partner] = s.Week + 1 + LapseCooldown;
                        s.Notify($"{Name(t.Kind)} hat kapandığı için askıya alındı.");
                        continue;
                    }
                    if ((s.Week + 1 - t.Start) % Quarter == 0)
                    {
                        s.AddTreasury(BerthRent);
                        t.PremiumValue += BerthRent;
                        Review(s, t);
                    }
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
                    s.Notify(t.Kind switch
                    {
                        "grain_license" => $"{Name(t.Kind)} sona erdi. {t.Delivered:F0} birim tahıl, {t.PremiumValue:F0} akçe ruhsat resmi.",
                        "venice_berth" => $"{Name(t.Kind)} sona erdi. {t.PremiumValue:F0} akçe iskele kirası.",
                        _ => $"{Name(t.Kind)} sona erdi. {t.Delivered:F0} birim pamuk, tahmini prim {t.PremiumValue:F0} akçe."
                    });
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
        Withdraw(s, t);
        Impose(s, t.Partner);
        DiplomaticRepair.Offer(s, t);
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
