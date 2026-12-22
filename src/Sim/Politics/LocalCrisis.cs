using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

// Decision raised by thirteen weeks of unrest in a heavy local estate. Each crisis is settled
// once: by the player's choice or, when the window closes, by resistance to central collections.
// Costs and odds are game-balance assumptions.
public sealed class LocalCrisis
{
    public const int Window = 4;
    public const int Resistance = 13;
    public const string Enforcer = "yeniceri";
    public const double EnforcerWeight = .3;
    public const double EnforcerSatisfaction = 40;

    public string Estate { get; set; } = "";
    public int Deadline { get; set; }

    public sealed record Option(string Id, long Cost, double Reputation, string Summary, string? Blocker);

    public static long ConcessionCost(double weight) => 200 + (long)Math.Round(600 * weight);
    public const long SuppressionCost = 150;

    public static bool SuppressionHolds(LocalEstates estates, string rebel) =>
        rebel != Enforcer && estates.Form().Garrisoned && (estates.Form().CommandedSuppression ||
        estates.Members.TryGetValue(Enforcer, out var garrison) &&
        garrison.Weight >= EnforcerWeight && garrison.Satisfaction >= EnforcerSatisfaction);

    public static IReadOnlyList<Option> Options(SimState s, CityEconomy city)
    {
        var estates = city.Estates;
        if (estates?.Crisis is not { } crisis) return [];
        var weight = estates.Members[crisis.Estate].Weight;
        var concession = estates.Form().Price(ConcessionCost(weight));
        var holds = SuppressionHolds(estates, crisis.Estate);
        return
        [
            new("concede", concession, 0,
                $"Taviz: {concession} akçe, zümre yatışır, rakibi −5",
                city.Treasury < concession ? "Yerel hazine yetersiz." : null),
            new("suppress", SuppressionCost, holds ? -1 : -3,
                holds ? $"Bastır: {SuppressionCost} akçe, itibar −1, şehir desteği −5, zümre ağırlığı azalır"
                      : $"Bastır: {SuppressionCost} akçe, garnizon zayıf, başarısız olur: itibar −3, merkez payı {2 * Resistance} hafta yarıda",
                crisis.Estate == Enforcer ? "Yeniçeri kendini bastırmaz." :
                !estates.Form().Garrisoned ? "Şehirde garnizon yok." :
                city.Treasury < SuppressionCost ? "Yerel hazine yetersiz." : null),
            new("ignore", 0, 0, $"Bekle: merkez payı {Resistance} hafta yarıda", null)
        ];
    }

    public static void Resolve(SimState s, CityEconomy city, string choice)
    {
        var estates = city.Estates;
        if (s.GameOver || !s.Features.Politics || estates?.Crisis is not { } crisis || s.Week >= crisis.Deadline)
            throw new InvalidOperationException("Açık bir yerel kriz yok.");
        var option = Options(s, city).SingleOrDefault(o => o.Id == choice)
            ?? throw new InvalidOperationException("Geçersiz kriz seçeneği.");
        if (option.Blocker is string reason) throw new InvalidOperationException(reason);
        var name = s.Defs.Estates.TryGetValue(crisis.Estate, out var d) ? d.Name : crisis.Estate;
        city.Treasury -= option.Cost;
        estates.Crisis = null;
        switch (choice)
        {
            case "concede":
                var member = estates.Members[crisis.Estate];
                member.Satisfaction = Math.Max(member.Satisfaction, 45);
                if (estates.Members.TryGetValue(LocalEstates.Rival(crisis.Estate), out var rival))
                    rival.Satisfaction = Math.Max(0, rival.Satisfaction - 5);
                s.Notify($"{city.Name} · {name} tavizle yatıştı ({option.Cost} akçe).");
                break;
            case "suppress" when SuppressionHolds(estates, crisis.Estate):
                s.Reputation = Math.Max(0, s.Reputation - 1);
                city.Support = Math.Max(0, city.Support - 5);
                estates.Weaken(crisis.Estate, .05);
                s.Notify($"{city.Name} · {name} bastırıldı. İtibar −1, şehir desteği −5.");
                break;
            case "suppress":
                s.Reputation = Math.Max(0, s.Reputation - 3);
                Resist(s, city, 2 * Resistance);
                s.Notify($"{city.Name} · {name} bastırılamadı. İtibar −3, merkez payı {2 * Resistance} hafta yarıda.");
                break;
            default:
                Resist(s, city, Resistance);
                s.Notify($"{city.Name} · {name} direnişe geçti. Merkez payı {Resistance} hafta yarıda.");
                break;
        }
    }

    public static void Expire(SimState s, CityEconomy city)
    {
        if (city.Estates?.Crisis is not { } crisis || s.Week + 1 < crisis.Deadline) return;
        city.Estates.Crisis = null;
        Resist(s, city, Resistance);
        s.Notify($"{city.Name} · Karar verilmedi. Merkez payı {Resistance} hafta yarıya düştü.");
    }

    private static void Resist(SimState s, CityEconomy city, int weeks) =>
        city.ResistanceUntil = Math.Max(city.ResistanceUntil, s.Week + weeks);
}
