using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

// How a city is governed changes what the same local decision costs and how estates take it.
// "eyalet" is the default and reproduces the rules before POL-04. All values are game-balance
// assumptions, not historical measurements.
public sealed record GovernanceForm(
    string Id, string Name, string Advantage, string Drawback,
    IReadOnlyDictionary<string, double> Bias, IReadOnlyDictionary<string, double> TaxScale,
    double FavorCost, bool Garrisoned, bool CommandedSuppression)
{
    public const string Default = "eyalet";
    public const long ChangeCost = 800;
    public const int ChangeLock = 156;

    private static readonly Dictionary<string, double> None = [];

    public static readonly GovernanceForm Eyalet = new(Default, "Eyalet idaresi",
        "Dengeli: hiçbir zümreye ayrıcalık yok.", "Bastırma için güçlü bir yeniçeri garnizonu gerekir.",
        None, None, 1, true, false);

    public static readonly GovernanceForm Muhafiz = new("muhafiz", "Muhafız idaresi",
        "Bastırma her zaman tutar, yeniçeri +5.", "Tüccarlar −8, himaye ve taviz %50 pahalı.",
        new Dictionary<string, double> { ["yeniceri"] = 5, ["tuccarlar"] = -8 }, None, 1.5, true, true);

    public static readonly GovernanceForm Cumhuriyet = new("cumhuriyet", "Tüccar naipleri",
        "Tüccar ve lonca vergi tepkisi yarıya iner, himaye ve taviz %30 ucuz.", "Garnizon yok: bastırma seçeneği kapalı.",
        new Dictionary<string, double> { ["tuccarlar"] = 5 },
        new Dictionary<string, double> { ["tuccarlar"] = .5, ["loncalar"] = .5 }, .7, false, false);

    public static IReadOnlyList<GovernanceForm> All { get; } = [Eyalet, Muhafiz, Cumhuriyet];

    // Forms an Ottoman city council can request; regents belong to other states.
    public static IReadOnlyList<string> Selectable { get; } = [Eyalet.Id, Muhafiz.Id];

    public static GovernanceForm Get(string? id) =>
        All.FirstOrDefault(f => f.Id == (string.IsNullOrEmpty(id) ? Default : id))
        ?? throw new InvalidOperationException("Bilinmeyen yönetim biçimi.");

    public double Adjust(string estate, double tax, double rest) =>
        tax * TaxScale.GetValueOrDefault(estate, 1) + rest + Bias.GetValueOrDefault(estate);

    public long Price(long cost) => (long)Math.Round(cost * FavorCost);

    public static string? ChangeBlocker(SimState s, CityEconomy city, string form)
    {
        if (s.GameOver || !s.Features.Politics || city.Estates is not { } estates) return "Yönetim değiştirilemiyor.";
        if (!Selectable.Contains(form) || !Selectable.Contains(estates.Governance)) return "Bu yönetim biçimi seçilemez.";
        if (estates.Governance == form) return "Şehir zaten bu biçimde yönetiliyor.";
        if (s.Week < estates.GovernanceLockedUntil) return $"Yeni değişiklik için {estates.GovernanceLockedUntil - s.Week} hafta kaldı.";
        if (estates.Crisis != null) return "Açık kriz varken yönetim değişmez.";
        return city.Treasury < ChangeCost ? "Yerel hazine yetersiz." : null;
    }

    public static void Change(SimState s, CityEconomy city, string form)
    {
        if (ChangeBlocker(s, city, form) is string reason) throw new InvalidOperationException(reason);
        city.Treasury -= ChangeCost;
        city.Estates!.Governance = form;
        city.Estates.GovernanceLockedUntil = s.Week + ChangeLock;
        s.Notify($"{city.Name} · {Get(form).Name} başladı ({ChangeCost} akçe). {Get(form).Advantage} Bedeli: {Get(form).Drawback}");
    }
}
