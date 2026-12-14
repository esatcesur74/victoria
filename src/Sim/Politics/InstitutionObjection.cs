using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

// POL-37: a new institution has a local loser. Once the money is committed the loser objects
// and the governor chooses: negotiate (opens soon, compensation, a short grudge) or postpone
// (opens late, the loser calms, the sponsor grows impatient). Ignoring the objection imposes
// the institution and leaves a long grudge. Nothing of the institution works before it opens.
// Numbers are game-balance assumptions; see docs/politics/KURUMLAR.md.
public sealed class InstitutionObjection
{
    public string Id { get; set; } = "";
    public string Loser { get; set; } = "";
    public string Sponsor { get; set; } = "";
    public string Choice { get; set; } = ""; // "", negotiate, postpone, imposed
    public int Deadline { get; set; }
    public int Opens { get; set; }
    public int GrudgeUntil { get; set; }
    public bool Early { get; set; }
    public bool Opened { get; set; }
    public long Paid { get; set; }

    public const int Window = 6, NegotiateWeeks = 8, PostponeWeeks = 26, NegotiateGrudgeWeeks = 26, ImposedWeeks = 52;
    public const double NegotiateShare = .25, NegotiateGrudge = -2, Impatience = -4, Imposed = -8;

    public static long Compensation(long cost) => (long)Math.Round(cost * NegotiateShare);

    // Timed estate terms, summed once into LocalEstates.Step's target.
    public static double Term(LocalEstates e, string estate, int week)
    {
        if (e.Objection is not { } o) return 0;
        if (estate == o.Loser && week < o.GrudgeUntil)
            return o.Choice switch { "negotiate" => NegotiateGrudge, "imposed" => Imposed, _ => 0 };
        if (estate == o.Sponsor && o.Choice == "postpone" && !o.Opened) return Impatience;
        return 0;
    }

    public static void Resolve(SimState s, string cityId, string choice)
    {
        if (!s.Cities.TryGetValue(cityId, out var city) || city.Estates?.Objection is not { Choice: "" } o || s.GameOver)
            throw new InvalidOperationException("Çözülecek itiraz yok.");
        if (choice == "negotiate")
        {
            var extra = Compensation(o.Paid);
            if (city.Treasury < extra) throw new InvalidOperationException("Yerel hazine tazmin için yetersiz.");
            city.Treasury -= extra;
            o.Choice = choice; o.Opens = s.Week + NegotiateWeeks; o.GrudgeUntil = o.Opens + NegotiateGrudgeWeeks;
            s.Notify($"{city.Name} · {Institution.Get(o.Id).Name} için {LocalEstates.EstateName(s, o.Loser)} ile müzakere: {extra} akçe tazmin, {NegotiateWeeks} haftada açılır.");
        }
        else if (choice == "postpone")
        {
            o.Choice = choice; o.Opens = s.Week + PostponeWeeks;
            s.Notify($"{city.Name} · {Institution.Get(o.Id).Name} {PostponeWeeks} hafta ertelendi; {LocalEstates.EstateName(s, o.Sponsor)} sabırsız.");
        }
        else throw new InvalidOperationException("Geçersiz seçim.");
    }

    // Weekly, after the estates moved. Opening happens exactly once.
    public static void Review(SimState s, CityEconomy city)
    {
        var e = city.Estates!;
        if (e.Objection is not { } o || o.Opened) return;
        if (o.Choice == "" && s.Week >= o.Deadline)
        {
            o.Choice = "imposed"; o.Opens = s.Week; o.GrudgeUntil = s.Week + ImposedWeeks;
            s.Notify($"{city.Name} · İtiraz yanıtsız kaldı; {Institution.Get(o.Id).Name} dayatıldı. {LocalEstates.EstateName(s, o.Loser)} {ImposedWeeks} hafta küskün.");
        }
        if (o.Choice == "" || s.Week < o.Opens) return;
        o.Opened = true;
        Institution.Get(o.Id).Open(s, city, o.Early);
    }
}
