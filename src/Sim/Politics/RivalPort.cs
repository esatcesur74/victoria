using Sim.Core;

namespace Sim.Politics;

// POL-26: Chios (Sakız) as Izmir's rival port for the Western trade. Its pull moves a point a
// quarter toward a target set by the governor's agenda: an open port draws the ships away
// from Chios, closed guilds, strict price ceilings and the tobacco ban push them back. The pull
// becomes one weekly modifier on the four Western routes, so Venice and Amsterdam keep their
// own accounts and the share is counted once. At the neutral pull nothing changes.
// Numbers are balance assumptions; the historical note is in docs/politics/SAKIZ.md.
public sealed class RivalPort
{
    public const int Neutral = 30, Step = 1, Weeks = 13;
    public const double Spread = 300, MinFactor = 0.9, MaxFactor = 1.1;
    public static readonly string[] Routes = ["venice", "amsterdam", "marseille", "london"];
    public static readonly Dictionary<string, int> Pushes = new()
    {
        ["liman_iskele"] = -3, ["liman_konsolos"] = -4, ["liman_kadirga"] = -3, ["liman_levant"] = -6,
        ["rakip_sakiz"] = -10,
        ["lonca_gedik"] = 4, ["iase_narh"] = 2, ["donem_tutun_sik"] = 3, ["lonca_zanaat"] = 3,
    };

    public bool Enabled { get; set; }
    public int Pull { get; set; } = Neutral;
    // City depth: the other starts have their own rival (CityProfiles.Rivals). Empty for İzmir
    // and older saves, which keep Chios with the routes and pushes above.
    public string City { get; set; } = "";
    private CityProfiles.Rival? Own => CityProfiles.Rivals.GetValueOrDefault(City);
    public string Name => Own?.Name ?? "Sakız";
    private string Key => Own?.Id ?? "sakiz";
    private string[] Lines => Own?.Routes ?? Routes;
    private bool Active(SimState s) => s.Year >= (Own?.FromYear ?? 0);

    // POL-35: a timed understanding with Chios. While it holds, the Sakız factor stays within
    // ±Band of 1, whichever side is ahead; the pull keeps moving underneath, so normal rivalry
    // returns at expiry. Breaking it grabs ships at once but costs standing and closes the door.
    public const int PactWeeks = 104, PactCooldown = 52, BreachCooldown = 156, BreachPull = 5, BreachReputation = 4;
    public const long PactCost = 400;
    public const double Band = 0.02;
    public int PactUntil { get; set; }
    public int PactBarredUntil { get; set; }
    public bool InPact(int week) => week < PactUntil;

    public static RivalPort Create(string city) => new() { Enabled = city == "izmir_1600" || CityProfiles.Rivals.ContainsKey(city), City = CityProfiles.Rivals.ContainsKey(city) ? city : "" };

    public int Target(SimState s) =>
        Math.Clamp(Neutral + s.Focus.Completed.Sum(id => (Own?.Pushes ?? Pushes).GetValueOrDefault(id)), 0, 100);

    // Above 1 when Chios is weaker than neutral, below 1 when it draws the ships away.
    public double Rivalry => Math.Clamp(1 + (Neutral - Pull) / Spread, MinFactor, MaxFactor);
    public double Effective(int week) => InPact(week) ? Math.Clamp(Rivalry, 1 - Band, 1 + Band) : Rivalry;

    public string? PactBlocker(SimState s, string choice)
    {
        if (!Enabled || s.GameOver || !s.Features.Politics || !s.Features.Trade) return $"{Name} ile görüşülemez.";
        if (choice == "break") return InPact(s.Week) ? null : "Bozulacak mutabakat yok.";
        if (choice != "sign") return "Geçersiz seçim.";
        if (InPact(s.Week)) return "Mutabakat zaten sürüyor.";
        if (!Active(s)) return $"{Name} henüz rakip değil.";
        if (s.Week < PactBarredUntil) return $"{Name} {PactBarredUntil - s.Week} hafta görüşmeyecek.";
        return s.Treasury < PactCost ? "Hazine yetersiz." : null;
    }

    public void Pact(SimState s, string choice)
    {
        if (PactBlocker(s, choice) is string reason) throw new InvalidOperationException(reason);
        if (choice == "sign")
        {
            s.Treasury -= PactCost;
            PactUntil = s.Week + PactWeeks;
            s.Notify($"{Name} ile {PactWeeks} haftalık mutabakat: Batı hatlarında pay ×{1 - Band:F2}–×{1 + Band:F2} arasında kalır.");
            Apply(s);
            return;
        }
        PactUntil = s.Week;
        PactBarredUntil = s.Week + BreachCooldown;
        Pull = Math.Max(0, Pull - BreachPull);
        s.Reputation = Math.Max(0, s.Reputation - BreachReputation);
        s.Notify($"{Name} mutabakatı bozuldu: gemiler şehre döndü, itibar −{BreachReputation}. {Name} {BreachCooldown} hafta görüşmeyecek.");
        Apply(s);
    }

    public string Label => Pull switch { >= 40 => "güçlü", <= 20 => "sönük", _ => "dengede" };

    public void Weekly(SimState s)
    {
        if (!Enabled || !s.Features.Politics || !s.Features.Trade || !Active(s)) return;
        if ((s.Week + 1) % Weeks == 0)
        {
            var target = Target(s);
            var before = Label;
            Pull += Math.Sign(target - Pull) * Math.Min(Step, Math.Abs(target - Pull));
            if (Label != before) s.Notify($"{Name} limanı artık {Label}: rakip hatlarda şehrin payı ×{Effective(s.Week):F2}.");
        }
        if (PactUntil > 0 && s.Week + 1 == PactUntil)
        {
            PactBarredUntil = PactUntil + PactCooldown;
            s.Notify($"{Name} mutabakatı süresini doldurdu; olağan rekabet geri döndü.");
        }
        Apply(s);
    }

    // The one Sakız modifier per route, rebuilt each week from the current factor.
    private void Apply(SimState s)
    {
        var factor = Effective(s.Week);
        foreach (var route in Lines)
        {
            var key = $"rival:{Key}:{route}";
            s.Modifiers.RemoveAll(m => m.Id == key);
            // POL-41: a partner's sanction already stands for the trade lost on its route;
            // Chios does not take a second cut of the same ships.
            if (factor < 1 && s.Diplomacy.Sanctioned(route, s.Week)) continue;
            if (factor != 1)
                s.Modifiers.Add(new() { Id = key, Target = $"route:{route}", Multiplier = factor, ExpiresWeek = s.Week + 2 });
        }
    }
}
