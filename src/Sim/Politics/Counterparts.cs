using Sim.Core;

namespace Sim.Politics;

// POL-18: what a foreign council can see when it decides whether to send an offer.
// Only its own needs, its trust and influence with Izmir, its sanctions, its standing
// commitments and its own estates. Izmir's treasury, estates and stocks are not in it.
public sealed record PartnerView(
    string Partner, string Kind, bool Need, int Trust, int Influence, bool Sanctioning,
    bool Bound, int OffersInWindow, int WeeksSinceOffer, double Support);

public sealed class PartnerDecision
{
    public int Week { get; set; }
    public string Partner { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Choice { get; set; } = "";
    public string Reason { get; set; } = "";
}

public static class Counterparts
{
    // Frequency limits and thresholds are game-balance assumptions.
    public const int Window = 104;
    public const int MaxOffers = 2;
    public const int MinGap = 26;
    public const int RefuseWeeks = 26;
    public const int RefuseInfluence = 30;
    public const int RefuseTrust = 25;
    public const double DividedSupport = 35;
    public const int LogSize = 60;

    public static PartnerView View(SimState s, string partner, string kind, bool need, int trust, double support)
    {
        var d = s.Diplomacy;
        var own = d.Treaties.Where(t => t.Partner == partner && t.Initiator != "izmir").ToList();
        var recent = own.Count(t => s.Week - t.Offered < Window);
        var since = own.Count == 0 ? int.MaxValue : s.Week - own.Max(t => t.Offered);
        var bound = d.Offer(partner) is not null || d.Pending(partner) is not null || d.Active(partner, s.Week) is not null ||
                    s.Week < d.CooldownUntil.GetValueOrDefault(partner);
        return new(partner, kind, need, trust, Diplomacy.Standing(s, partner), d.Sanctioned(partner, s.Week), bound, recent, since, support);
    }

    // Pure: the same view always gives the same answer.
    public static (string Choice, string Reason) Decide(PartnerView v)
    {
        if (v.Sanctioning) return ("refuse", "yaptırım sürüyor");
        if (v.Influence < RefuseInfluence) return ("refuse", "İzmir'e nüfuz çok düşük");
        if (v.Bound) return ("wait", "mevcut teklif, antlaşma ya da bekleme süresi");
        if (!v.Need) return ("wait", "ihtiyaç yok");
        if (v.OffersInWindow >= MaxOffers) return ("wait", $"{Window} haftada en çok {MaxOffers} teklif");
        if (v.WeeksSinceOffer < MinGap) return ("wait", $"son tekliften bu yana {MinGap} hafta geçmedi");
        // Low delivery trust makes a council look elsewhere, not break off talks (POL-20 report).
        if (v.Trust < RefuseTrust) return ("wait", "teslimata güven çok düşük");
        if (v.Trust < Diplomacy.OfferInfluence || v.Influence < Diplomacy.OfferInfluence) return ("wait", "güven yetersiz");
        if (v.Support < DividedSupport) return ("wait", "meclis bölünmüş");
        return ("offer", "ihtiyaç ve güven yeterli");
    }

    public static string Consider(SimState s, string partner, string kind, bool need, int trust, double support, string terms)
    {
        var d = s.Diplomacy;
        var view = View(s, partner, kind, need, trust, support);
        var (choice, reason) = Decide(view);
        d.Decisions.Add(new() { Week = s.Week, Partner = partner, Kind = kind, Choice = choice, Reason = reason });
        if (d.Decisions.Count > LogSize) d.Decisions.RemoveAt(0);
        if (choice == "refuse")
        {
            d.Refusals[partner] = d.Refusals.GetValueOrDefault(partner) + 1;
            if (s.Week >= d.RefusingUntil.GetValueOrDefault(partner))
                s.Notify($"{partner} İzmir'le yeni görüşmeleri {RefuseWeeks} hafta askıya aldı: {reason}.");
            d.RefusingUntil[partner] = s.Week + RefuseWeeks;
        }
        else if (choice == "offer") d.Propose(s, partner, kind, terms);
        return choice;
    }
}
