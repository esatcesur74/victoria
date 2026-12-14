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

    public static RivalPort Create(string city) => new() { Enabled = city == "izmir_1600" };

    public int Target(SimState s) =>
        Math.Clamp(Neutral + s.Focus.Completed.Sum(id => Pushes.GetValueOrDefault(id)), 0, 100);

    // Above 1 when Chios is weaker than neutral, below 1 when it draws the ships away.
    public double Factor => Math.Clamp(1 + (Neutral - Pull) / Spread, MinFactor, MaxFactor);

    public string Label => Pull switch { >= 40 => "güçlü", <= 20 => "sönük", _ => "dengede" };

    public void Weekly(SimState s)
    {
        if (!Enabled || !s.Features.Politics || !s.Features.Trade) return;
        if ((s.Week + 1) % Weeks == 0)
        {
            var target = Target(s);
            var before = Label;
            Pull += Math.Sign(target - Pull) * Math.Min(Step, Math.Abs(target - Pull));
            if (Label != before) s.Notify($"Sakız limanı artık {Label}: Batı hatlarında İzmir payı ×{Factor:F2}.");
        }
        foreach (var route in Routes)
        {
            var key = $"rival:sakiz:{route}";
            s.Modifiers.RemoveAll(m => m.Id == key);
            if (Pull != Neutral)
                s.Modifiers.Add(new() { Id = key, Target = $"route:{route}", Multiplier = Factor, ExpiresWeek = s.Week + 2 });
        }
    }
}
