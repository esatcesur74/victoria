using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

// Local institutions that open with the period. Each has a historical year, a sponsoring
// estate whose weight and mood measure local readiness, and an adoption cost. Adopting up to
// EarlyYears before the historical year is allowed at a higher price and a backlash.
// Historical notes are in docs/politics/KURUMLAR.md; numbers are game-balance assumptions.
public sealed record Institution(string Id, string Name, int Year, string Sponsor, long BaseCost, long Upkeep, string Effect, string Loser)
{
    public const int EarlyYears = 20;
    public const double EarlyPerYear = .05;
    public const int BacklashWeeks = 52;
    public const double Backlash = 8;

    public static readonly Institution AvarizVakfi = new("avariz_vakfi", "Avarız vakfı", 1620, "ulema", 500, 4,
        "Yeniçerinin hizmet borcu tepkisi −15 yerine −5, ulema +5. Haftalık 4 akçe gider.", "yeniceri");
    public static readonly Institution Malikane = new("malikane", "Malikâne", 1695, "tuccarlar", 900, 0,
        "Tüccarların ağır vergi tepkisi yarıya iner, tüccar +6, lonca −6.", "loncalar");

    public static IReadOnlyList<Institution> All { get; } = [AvarizVakfi, Malikane];

    public static Institution Get(string id) =>
        All.FirstOrDefault(i => i.Id == id) ?? throw new InvalidOperationException("Bilinmeyen kurum.");

    // 0 (unprepared) to 1 (ready): sponsor weight against 0.30 times its satisfaction against 50.
    public double Readiness(LocalEstates estates) =>
        estates.Members.TryGetValue(Sponsor, out var m)
            ? Math.Clamp(m.Weight / .3, 0, 1) * Math.Clamp(m.Satisfaction / 50, 0, 1) : 0;

    public int YearsEarly(SimState s) => Math.Max(0, Year - s.Year);

    public long Cost(SimState s, LocalEstates estates) =>
        estates.Form().Price((long)Math.Round(BaseCost * (2 - Readiness(estates)) * (1 + EarlyPerYear * YearsEarly(s))));

    public string? Blocker(SimState s, CityEconomy city)
    {
        if (s.GameOver || !s.Features.Politics || city.Estates is not { } estates) return "Kurum kurulamıyor.";
        if (estates.Institutions.Contains(Id)) return "Kurum zaten var.";
        if (YearsEarly(s) > EarlyYears) return $"{Name} en erken {Year - EarlyYears} yılında denenebilir.";
        if (estates.Crisis != null) return "Açık kriz varken kurum kurulmaz.";
        if (estates.Objection is { Opened: false }) return "Önceki kurumun itirazı sürüyor.";
        return city.Treasury < Cost(s, estates) ? "Yerel hazine yetersiz." : null;
    }

    public void Adopt(SimState s, CityEconomy city)
    {
        if (Blocker(s, city) is string reason) throw new InvalidOperationException(reason);
        var estates = city.Estates!;
        var cost = Cost(s, estates);
        var early = YearsEarly(s);
        city.Treasury -= cost;
        // POL-37: the loser objects first; the institution opens only after the objection.
        if (estates.Objections && estates.Members.ContainsKey(Loser))
        {
            estates.Objection = new() { Id = Id, Loser = Loser, Sponsor = Sponsor, Deadline = s.Week + InstitutionObjection.Window, Early = early > 0, Paid = cost };
            s.Notify($"{city.Name} · {Name} için {cost} akçe ayrıldı. {LocalEstates.EstateName(s, Loser)} itiraz ediyor: " +
                     $"{InstitutionObjection.Window} hafta içinde müzakere ({InstitutionObjection.Compensation(cost)} akçe, {InstitutionObjection.NegotiateWeeks} haftada açılır) " +
                     $"ya da erteleme ({InstitutionObjection.PostponeWeeks} hafta). Yanıt yoksa dayatılır.");
            return;
        }
        Open(s, city, early > 0);
    }

    public void Open(SimState s, CityEconomy city, bool early)
    {
        var estates = city.Estates!;
        estates.Institutions.Add(Id);
        if (early) estates.BacklashUntil = Math.Max(estates.BacklashUntil, s.Week + BacklashWeeks);
        s.Notify($"{city.Name} · {Name} kuruldu{(early ? $" (erken: ulema {BacklashWeeks} hafta −{Backlash})" : "")}. {Effect}");
    }

    public static double TaxScale(LocalEstates? estates, string estate) =>
        estate == "tuccarlar" && estates?.Institutions.Contains(Malikane.Id) == true ? .5 : 1;

    public static double Bias(LocalEstates? estates, string estate, int week)
    {
        if (estates is null) return 0;
        double r = 0;
        if (estates.Institutions.Contains(AvarizVakfi.Id) && estate == "ulema") r += 5;
        if (estates.Institutions.Contains(Malikane.Id)) r += estate switch { "tuccarlar" => 6, "loncalar" => -6, _ => 0 };
        if (estate == "ulema" && week >= 0 && week < estates.BacklashUntil) r -= Backlash;
        return r;
    }

    public static double ServiceDebtPenalty(LocalEstates? estates) =>
        estates?.Institutions.Contains(AvarizVakfi.Id) == true ? 5 : 15;

    public static void ChargeUpkeep(CityEconomy city)
    {
        if (city.Estates is not { } estates) return;
        foreach (var id in estates.Institutions)
            city.Treasury = Math.Max(0, city.Treasury - Get(id).Upkeep);
    }
}
