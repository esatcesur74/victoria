using Sim.Core;
using Sim.Trade;

namespace Sim.Politics;

// POL-65: a targeted embargo on one foreign line. The governor bans the trade (the line keeps a
// tenth of its capacity: licensed and smuggled goods), may exempt essential goods (half its
// capacity), and lifts it himself or on the partner's offer of an indemnity. Only the embargoed
// line changes: neutral lines keep their capacity, and cargo already at sea when the ban starts
// still arrives (it is never touched here). Lines inside the state cannot be embargoed.
// Historical frame: Ottoman bans on grain and contraband exports, the Spanish embargoes on Dutch
// shipping (1621–48), the Venetian–Ottoman trade halt in the Cretan War (in the route data).
// The capacity shares, the indemnity and the opinion shifts are game assumptions.
public sealed class Embargo
{
    public const double Banned = .1, Exempted = .5;
    public const int MerchantAnger = 4, ExemptAnger = 2, Standing = 10, LiftStanding = 5;
    public const int OfferAfter = 13, OfferAgain = 26, AnswerWeeks = 8;
    public const long Indemnity = 500;

    public static readonly Dictionary<string, string[]> Domestic = new()
    {
        ["ottoman"] = ["istanbul", "alexandria", "north_africa", "nile"],
        ["french"] = ["seine"],
        ["mughal"] = ["yamuna", "ajmer"],
        ["chinese"] = ["jiangnan", "linqing", "shanxi"],
        ["malacca_1600"] = ["goa"],
        ["manila_1600"] = ["acapulco", "provinces"],
        ["mexico_1600"] = ["chalco", "puebla", "guatemala", "veracruz", "galleon", "peru"],
        ["moroccan"] = ["jenne", "taudeni", "tuat"],
        ["japanese"] = ["setouchi", "kinai", "hokuriku", "edo"],
    };

    public sealed class Ban
    {
        public string Route { get; set; } = "";
        public bool Exempt { get; set; }
        public int Since { get; set; }
        public int OfferAt { get; set; }
        public int OfferUntil { get; set; }
    }

    public List<Ban> Bans { get; set; } = [];
    public List<string> Lifted { get; set; } = [];

    public Ban? Get(string route) => Bans.FirstOrDefault(b => b.Route == route);
    public static string Id(string route) => $"embargo:{route}";
    public double Factor(string route) => Get(route) is { } b ? b.Exempt ? Exempted : Banned : 1;

    public int Opinion(SimState s, string estate) =>
        estate != Communities.RolesOf(s).Merchant ? 0 : Bans.Sum(b => b.Exempt ? -ExemptAnger : -MerchantAnger);

    public bool Offered(SimState s, Ban b) => b.OfferUntil > s.Week;

    public string? Blocker(SimState s, string route, string action)
    {
        if (s.GameOver || !s.Features.Politics || !s.Features.Trade) return "Ambargo kararı kullanılamıyor.";
        if (s.Routes.FirstOrDefault(r => r.Id == route) is not { } line) return "Böyle bir ticaret hattı yok.";
        var b = Get(route);
        switch (action)
        {
            case "impose":
                if (CityProfiles.Local(Domestic, s.Defs.City)?.Contains(route) == true) return "Devletin kendi hattına ambargo konamaz.";
                if (!TradeSystem.IsOpen(s, line)) return "Hat zaten kapalı.";
                return b != null ? "Bu hatta zaten ambargo var." : null;
            case "exempt":
                return b == null ? "Bu hatta ambargo yok." : b.Exempt ? "İstisna zaten verildi." : null;
            case "lift":
                return b == null ? "Bu hatta ambargo yok." : null;
            case "accept" or "reject":
                return b == null || !Offered(s, b) ? "Bekleyen bir uzlaşma teklifi yok." : null;
            default:
                return "Geçersiz karar.";
        }
    }

    public void Act(SimState s, string route, string action)
    {
        if (Blocker(s, route, action) is { } why) throw new InvalidOperationException(why);
        switch (action)
        {
            case "impose":
                Bans.Add(new() { Route = route, Since = s.Week, OfferAt = s.Week + OfferAfter });
                s.Diplomacy.Adjust(route, -Standing);
                s.Notify($"{route} hattına ambargo: kapasite %{Banned * 100:0}. Yoldaki yükler varır, öteki hatlar etkilenmez.");
                break;
            case "exempt":
                Get(route)!.Exempt = true;
                s.Notify($"{route} ambargosunda zorunlu mallara istisna: kapasite %{Exempted * 100:0}.");
                break;
            case "lift":
                Lift(s, route, $"{route} ambargosu kaldırıldı.");
                break;
            case "accept":
                s.AddTreasury(Indemnity);
                s.Diplomacy.Adjust(route, LiftStanding);
                Lift(s, route, $"{route} ile uzlaşıldı: {Indemnity} akçe tazminat, ambargo kalktı.");
                break;
            case "reject":
                var b = Get(route)!;
                b.OfferUntil = 0;
                b.OfferAt = s.Week + OfferAgain;
                s.Notify($"{route} uzlaşma teklifi reddedildi; ambargo sürüyor.");
                break;
        }
        Apply(s);
    }

    private void Lift(SimState s, string route, string notice)
    {
        Bans.RemoveAll(b => b.Route == route);
        Lifted.Add(route);
        s.Modifiers.RemoveAll(m => m.Id == Id(route));
        s.Notify(notice);
    }

    public void Step(SimState s)
    {
        if (Bans.Count == 0) return;
        foreach (var b in Bans)
        {
            if (b.OfferUntil > 0 && s.Week >= b.OfferUntil) { b.OfferUntil = 0; b.OfferAt = s.Week + OfferAgain; }
            if (b.OfferUntil == 0 && s.Week >= b.OfferAt)
            {
                b.OfferUntil = s.Week + AnswerWeeks;
                s.Notify($"{b.Route} tarafı ambargonun kalkması için {Indemnity} akçe tazminat öneriyor.");
            }
        }
        Apply(s);
    }

    // One modifier per embargoed line, rebuilt each week.
    private void Apply(SimState s)
    {
        foreach (var b in Bans)
        {
            s.Modifiers.RemoveAll(m => m.Id == Id(b.Route));
            s.Modifiers.Add(new() { Id = Id(b.Route), Target = $"route:{b.Route}", Multiplier = Factor(b.Route), ExpiresWeek = s.Week + 2 });
        }
    }
}
