using Sim.Core;

namespace Sim.Politics;

// Political decisions of the Cretan War years (1645–1669) for İzmir. While the Venetian route
// is closed the governor still faces the war: the centre's fleet levies, neutral Ragusan
// carriers, French demands at the quay and the 1656–57 Dardanelles blockade.
// History: the war dates, the Venetian blockade of the Dardanelles (1656–57), Ragusa's
// neutral trade as an Ottoman tributary and the rise of French Levant trade are recorded.
// Game assumptions: the calendar below, every amount, effect and the 8-week answer window.
// An unanswered prompt takes its Lapse option without any reputation gain.
public sealed record WarOption(string Id, string Title, long Cost = 0, int Reputation = 0,
    (string Estate, int Amount, int Weeks)[]? Opinion = null, (string Target, double Multiplier, int Weeks)? Modifier = null,
    (string Partner, int Amount)? Influence = null, bool Delays = false);

public sealed record WarEvent(string Id, string Title, int[] Years, int Offset, string Lapse, WarOption[] Options);

public sealed class WarPrompt
{
    public string Key { get; set; } = "";
    public string Event { get; set; } = "";
    public int Deadline { get; set; }
    public long Cost { get; set; }
}

public sealed class WarYears
{
    public const int FromYear = 1645, ToYear = 1669, Window = 8;
    public const long LevyBase = 400;
    public const double LevyGrowth = .5;

    public static readonly WarEvent[] Events =
    [
        new("levy", "Donanma bedeli: merkez kürekçi ve kadırga bedeli istiyor.",
            [1645, 1647, 1649, 1651, 1653, 1655, 1657, 1659, 1661, 1663, 1665, 1667, 1669], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere sal", Reputation: 1, Opinion: [("koyluler", -5, 52), ("loncalar", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
        ]),
        new("ragusa", "Raguzalı tüccarlar Venedik mallarını tarafsız bayrakla taşımayı öneriyor.",
            [1648, 1655, 1662], 20, "decline",
        [
            new("accept", "Kabul et", Opinion: [("frenk_konsolosluklari", 3, 52), ("ulema", -2, 52)], Modifier: ("trade", 1.03, 52)),
            new("decline", "Düşmanla dolaylı ticarete izin verme", Reputation: 1),
        ]),
        new("french", "Fransız konsolosu iskelede öncelik istiyor.",
            [1651, 1660], 30, "refuse",
        [
            new("grant", "Önceliği ver", Opinion: [("tuccarlar", 2, 52)], Modifier: ("route:marseille", 1.10, 52), Influence: ("amsterdam", -3)),
            new("refuse", "Reddet", Opinion: [("frenk_konsolosluklari", -3, 26)]),
        ]),
        new("dardanelles", "Venedik donanması Çanakkale'yi kapadı; İstanbul İzmir'den zahire istiyor.",
            [1656, 1657], 26, "send",
        [
            new("send", "Zahire gönder", Reputation: 4, Opinion: [("koyluler", -4, 26)], Modifier: ("harvest", 0.97, 26)),
            new("refuse", "Şehri önce doyur", Reputation: -4),
        ]),
    ];

    public bool Enabled { get; set; }
    public WarPrompt? Pending { get; set; }
    public HashSet<string> Done { get; set; } = [];
    public int Delayed { get; set; }
    public List<FiscalReaction> Terms { get; set; } = [];

    public static WarYears Create(string city) => new() { Enabled = city == "izmir_1600" };
    public static WarEvent Get(string id) => Events.FirstOrDefault(e => e.Id == id) ?? throw new InvalidOperationException("Bilinmeyen olay.");

    public long LevyCost => (long)Math.Round(LevyBase * (1 + LevyGrowth * Delayed));
    public long Cost(SimState s, WarOption o) => s.Governor.Price(o.Id == "pay" ? LevyCost : o.Cost);
    // Levies paid from the treasury (for the "war veteran" trait).
    public int Paid { get; set; }

    public int Opinion(int week, string estate) => Terms.Where(t => t.Estate == estate && week < t.Until).Sum(t => t.Amount);

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return;
        Terms.RemoveAll(t => s.Week + 1 >= t.Until);
        if (Pending is { } p)
        {
            if (s.Week + 1 >= p.Deadline) Apply(s, Get(p.Event), Get(p.Event).Lapse, lapsed: true);
            return;
        }
        if (s.Year is < FromYear or > ToYear) return;
        foreach (var e in Events)
            foreach (var year in e.Years)
            {
                var key = $"{e.Id}:{year}";
                var opens = (year - s.StartYear) * 52 + e.Offset;
                if (Done.Contains(key) || s.Week < opens || s.Week >= opens + 52) continue;
                Pending = new() { Key = key, Event = e.Id, Deadline = s.Week + Window, Cost = e.Id == "levy" ? LevyCost : 0 };
                s.Notify($"Girit Savaşı · {e.Title} {Window} hafta içinde karar ver: " +
                         string.Join(" · ", e.Options.Select(o => o.Title + (Cost(s, o) > 0 ? $" ({Cost(s, o)} akçe)" : ""))));
                return;
            }
    }

    public string? Blocker(SimState s, string choice)
    {
        if (!Enabled || s.GameOver || Pending is not { } p) return "Bekleyen savaş kararı yok.";
        var o = Get(p.Event).Options.FirstOrDefault(x => x.Id == choice);
        if (o is null) return "Geçersiz seçim.";
        return s.Treasury < Cost(s, o) ? "Hazine yetersiz." : null;
    }

    public void Choose(SimState s, string choice)
    {
        if (Blocker(s, choice) is string reason) throw new InvalidOperationException(reason);
        Apply(s, Get(Pending!.Event), choice, lapsed: false);
    }

    // Applies one answer exactly once and closes the prompt.
    private void Apply(SimState s, WarEvent e, string choice, bool lapsed)
    {
        var o = e.Options.First(x => x.Id == choice);
        var key = Pending!.Key;
        Pending = null;
        Done.Add(key);
        var cost = Cost(s, o);
        if (!lapsed) s.Treasury -= cost;
        if (!lapsed && o.Id == "pay") Paid++;
        // Without an answer the centre acts on its own: the burden falls, the credit does not.
        if (o.Reputation < 0 || o.Reputation > 0 && !lapsed) s.Reputation = Math.Clamp(s.Reputation + o.Reputation, 0, 100);
        foreach (var (estate, amount, weeks) in o.Opinion ?? [])
            Terms.Add(new() { Estate = estate, Amount = amount, Until = s.Week + 1 + weeks, Key = key });
        if (o.Modifier is { } m)
            s.Modifiers.Add(new() { Id = $"war:{key}", Target = m.Target, Multiplier = m.Multiplier, ExpiresWeek = s.Week + 1 + m.Weeks });
        if (o.Influence is { } i) s.Diplomacy.Adjust(i.Partner, i.Amount);
        if (o.Delays) Delayed++;
        else if (e.Id == "levy") Delayed = 0;
        s.Notify($"Girit Savaşı · {o.Title}{(lapsed ? " (yanıt verilmedi)" : "")}.");
    }
}
