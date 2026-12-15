using Sim.Core;

namespace Sim.Politics;

// POL-25: agents the governor keeps on a weekly wage. Each works through one existing path:
// a short-lived modifier renewed every week while employed, an estate opinion term or the
// agenda's diplomatic standing. Nothing is stored twice; dismissing an agent ends its effect
// within two weeks. The smuggling ring risks discovery. All numbers are balance assumptions.
public sealed class Agents
{
    public sealed record Agent(string Id, string Title, long Hire, long Wage, string Summary,
        FocusTree.Effect[] Effects, Dictionary<string, int> Opinion, Dictionary<string, int> Stance, double CatchChance = 0);

    public const int MaxAgents = 2;
    public const double CaughtReputation = 8;
    public const int CaughtOpinion = -6, CaughtWeeks = 52, RehireWeeks = 104;

    private static Dictionary<string, int> O(params (string Key, int Amount)[] terms) => terms.ToDictionary(t => t.Key, t => t.Amount);

    public static readonly Agent[] All =
    [
        new("simsar", "Simsar", 150, 15, "Limandaki alıcı ve satıcıyı buluşturur: ticaret ×1.03.",
            [new("trade", 1.03)], O(("tuccarlar", 2)), []),
        new("kervanbasi", "Kervanbaşı", 200, 20, "İran ve İstanbul kervanlarını düzene sokar: iki hat ×1.08.",
            [new("route:persia", 1.08), new("route:istanbul", 1.08)], O(("yeniceri", -1)), []),
        new("tercuman", "Tercüman", 120, 12, "Konsoloslarla dili ve teşrifatı yürütür: iki tarafla duruş +5, yeni elçiler bir hafta erken kabul edilir.",
            [], O(("frenk_konsolosluklari", 3), ("ulema", -1)), O(("amsterdam", 5), ("venice", 5))),
        new("kapi_kethudasi", "Kapı kethüdası", 300, 25, "İstanbul'da valinin işini takip eder: ulema ve yeniçeri gönlü.",
            [], O(("ulema", 3), ("yeniceri", 3)), []),
        new("kacakci", "Kaçakçı ağı", 100, 10, "Memnu malı gizlice çıkarır: ticaret ×1.06, ama her hafta %1 yakalanma riski.",
            [new("trade", 1.06)], O(("frenk_konsolosluklari", 3), ("tuccarlar", 2)), [], CatchChance: .01),
    ];

    public bool Enabled { get; set; }
    public List<string> Hired { get; set; } = [];
    public Dictionary<string, int> BannedUntil { get; set; } = [];
    public int ScandalUntil { get; set; }
    public long WagesPaid { get; set; }

    public static Agent Get(string id) => All.FirstOrDefault(a => a.Id == id) ?? throw new InvalidOperationException("Ajan bulunamadı.");

    public int Opinion(int week, string estate) =>
        !Enabled ? 0 : Hired.Sum(id => Get(id).Opinion.GetValueOrDefault(estate)) + (week < ScandalUntil && estate == "ulema" ? CaughtOpinion : 0);

    public int Stance(string partner) => !Enabled ? 0 : Hired.Sum(id => Get(id).Stance.GetValueOrDefault(partner));

    public string? Blocker(SimState s, string id)
    {
        var a = Get(id);
        if (!Enabled || !s.Features.Politics) return "Ajanlar bu oyunda kapalı.";
        if (Hired.Contains(id)) return "Bu ajan zaten çalışıyor.";
        if (Hired.Count >= MaxAgents) return $"Aynı anda en çok {MaxAgents} ajan tutulabilir.";
        if (s.Week < BannedUntil.GetValueOrDefault(id)) return $"{BannedUntil[id] - s.Week} hafta boyunca yeniden kurulamaz.";
        if (s.Treasury < s.Governor.Price(a.Hire) + a.Wage) return $"Hazine yetersiz: {s.Governor.Price(a.Hire) + a.Wage} akçe gerekir.";
        return null;
    }

    public void Hire(SimState s, string id)
    {
        if (Blocker(s, id) is { } reason) throw new InvalidOperationException(reason);
        var a = Get(id);
        s.Treasury -= s.Governor.Price(a.Hire);
        Hired.Add(id);
        Renew(s, a);
        s.Notify($"{a.Title} tutuldu: {a.Summary}");
    }

    public void Dismiss(SimState s, string id)
    {
        if (!Hired.Remove(id)) throw new InvalidOperationException("Bu ajan çalışmıyor.");
        s.Modifiers.RemoveAll(m => m.Id.StartsWith($"agent:{id}:"));
        s.Notify($"{Get(id).Title} işten çıkarıldı.");
    }

    private static void Renew(SimState s, Agent a)
    {
        foreach (var (e, i) in a.Effects.Select((e, i) => (e, i)))
        {
            var key = $"agent:{a.Id}:{i}";
            s.Modifiers.RemoveAll(m => m.Id == key);
            s.Modifiers.Add(new() { Id = key, Target = e.Target, Multiplier = e.Multiplier, ExpiresWeek = s.Week + 2 });
        }
    }

    // Weekly: pay wages, renew effects, roll for discovery. An unpaid wage ends the contract.
    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return;
        foreach (var id in Hired.ToArray())
        {
            var a = Get(id);
            if (s.Treasury < a.Wage) { Dismiss(s, id); s.Notify($"{a.Title} ücret alamadı ve ayrıldı."); continue; }
            s.Treasury -= a.Wage; WagesPaid += a.Wage;
            Renew(s, a);
            if (a.CatchChance > 0 && s.Random.NextDouble() < a.CatchChance)
            {
                Hired.Remove(id);
                s.Modifiers.RemoveAll(m => m.Id.StartsWith($"agent:{id}:"));
                BannedUntil[id] = s.Week + RehireWeeks;
                ScandalUntil = s.Week + CaughtWeeks;
                s.Reputation = Math.Max(0, s.Reputation - CaughtReputation);
                s.Flags.Add("smuggling_caught");
                s.Notify($"{a.Title} yakalandı: itibar −{CaughtReputation}, ulema bir yıl küskün, ağ {RehireWeeks} hafta kurulamaz.");
            }
        }
    }
}
