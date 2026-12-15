using Sim.Core;
using Sim.Economy;

namespace Sim.Politics;

public sealed class GuildDispute
{
    public int Opened { get; set; }
    public int Deadline { get; set; }
    // "", or the chosen settlement; "lapsed" when nobody answered.
    public string Choice { get; set; } = "";
    public int Until { get; set; }
    public int Ended { get; set; } = -1;
}

// POL-31: guildsmen and merchants of a town fall out when their moods drift apart. The governor
// picks one of three settlements; each tilts the two estates for a different length of time and
// lapses early if either side turns hostile. Balance assumptions.
public static class GuildMediation
{
    public sealed record Option(string Id, string Title, int Guilds, int Merchants, int Weeks, long Cost);

    public static readonly Option[] Options =
    [
        new("narh", "Narhta uzlaştır: fiyatı loncalar korur", 6, -3, 52, 0),
        new("ortaklik", "Tüccara ortaklık payı ver", -3, 6, 26, 0),
        new("kadi", "Kadı hakemliği (200 akçe)", 3, 3, 78, 200),
    ];

    public const double Gap = 12, BreakBelow = 25;
    public const int Window = 8, Cooldown = 104, LapsePenalty = -4, LapseWeeks = 26;

    public static Option Get(string id) => Options.FirstOrDefault(o => o.Id == id) ?? throw new InvalidOperationException("Geçersiz uzlaşma.");

    public static double Term(LocalEstates e, string estate, int week)
    {
        if (e.Dispute is not { } d || d.Choice == "" || week >= d.Until || estate is not ("loncalar" or "tuccarlar")) return 0;
        if (d.Choice == "lapsed") return LapsePenalty;
        var o = Get(d.Choice);
        return estate == "loncalar" ? o.Guilds : o.Merchants;
    }

    public static void Review(SimState s, CityEconomy city)
    {
        var e = city.Estates!;
        if (!e.Members.TryGetValue("loncalar", out var guilds) || !e.Members.TryGetValue("tuccarlar", out var merchants)) return;
        var d = e.Dispute;
        if (d is { Choice: "" } && s.Week >= d.Deadline)
        {
            d.Choice = "lapsed"; d.Until = s.Week + LapseWeeks;
            s.Notify($"{city.Name} · Esnaf ile tüccar anlaşmazlığı çözümsüz kaldı: ikisi de {LapseWeeks} hafta küskün.");
        }
        if (d is { Choice: not "" } && d.Ended < 0)
        {
            var broke = d.Choice != "lapsed" && (guilds.Satisfaction < BreakBelow || merchants.Satisfaction < BreakBelow);
            if (broke || s.Week >= d.Until)
            {
                d.Ended = s.Week;
                if (broke) { d.Until = s.Week; s.Notify($"{city.Name} · Esnaf ile tüccar uzlaşması bozuldu."); }
            }
        }
        if (d != null && d.Ended < 0 && d.Choice != "") return;
        if (d is { Choice: "" }) return;
        if (d != null && s.Week < d.Ended + Cooldown) return;
        if (Math.Abs(guilds.Satisfaction - merchants.Satisfaction) < Gap) return;
        e.Dispute = new() { Opened = s.Week, Deadline = s.Week + Window };
        s.Notify($"{city.Name} · Esnaf ile tüccar arasında anlaşmazlık: {Window} hafta içinde uzlaştır. " +
                 string.Join(" · ", Options.Select(o => o.Title)));
    }

    public static void Settle(SimState s, string cityId, string choice)
    {
        var o = Get(choice);
        if (!s.Cities.TryGetValue(cityId, out var city) || city.Estates?.Dispute is not { Choice: "" } d || s.GameOver)
            throw new InvalidOperationException("Uzlaştırılacak anlaşmazlık yok.");
        if (s.Treasury < o.Cost) throw new InvalidOperationException("Hazine yetersiz.");
        s.Treasury -= o.Cost;
        d.Choice = choice; d.Until = s.Week + o.Weeks;
        s.Governor.Mediations++;
        s.Notify($"{city.Name} · {o.Title}: {o.Weeks} hafta geçerli.");
    }
}
