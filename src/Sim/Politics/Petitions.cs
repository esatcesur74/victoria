using Sim.Core;
using Sim.Population;

namespace Sim.Politics;

public sealed class Petition
{
    public string District { get; set; } = "";
    public string Kind { get; set; } = "";
    public int Opened { get; set; }
    public int Deadline { get; set; }
    public string State { get; set; } = "open";
    public bool Promised { get; set; }
    public int CalmWeeks { get; set; }
}

// Neighbourhood petitions in Izmir raised from existing indicators: the district bread
// shortage streak and a fall in the share of residents at work. One petition per district and
// grievance; it closes by itself once the problem eases. Effects go through estate opinion.
public sealed class Petitions
{
    public const int Window = 8;
    public const int Cooldown = 13;
    public const int Memory = 26;
    public const int ShortageWeeks = 4;
    public const double JobDrop = .08;
    public const double JobRecovered = .03;
    public const int CalmToClose = 2;
    // POL-30: both districts with the same grievance send one joint petition instead of two.
    public const string Joint = "both";
    public const int JointWindow = 12;
    public static string Place(string district) => district == Joint ? "İki mahalle" : DistrictRelief.Name(district);

    public bool Enabled { get; set; }
    public List<Petition> Items { get; set; } = [];
    public Dictionary<string, double> WorkBaseline { get; set; } = [];
    public Dictionary<string, int> JobWeeks { get; set; } = [];
    public Dictionary<string, int> QuietUntil { get; set; } = [];
    // Estate opinion effects with their end week.
    public List<OpinionEffect> Effects { get; set; } = [];

    public sealed class OpinionEffect
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public static string Estate(string kind) => kind == "bread" ? "ulema" : "loncalar";
    private static string Key(string district, string kind) => $"{district}:{kind}";

    public Petition? Open(string district, string kind) =>
        Items.LastOrDefault(p => p.District == district && p.Kind == kind && p.State == "open");

    public int Opinion(int week, string estate) => Effects.Where(e => e.Estate == estate && week < e.Until).Sum(e => e.Amount);

    private static double WorkShare(SimState s, string district)
    {
        var census = Districts.Census(s, district);
        return census.Residents == 0 ? 0 : (double)census.Workers / census.Residents;
    }

    private bool Problem(SimState s, string district, string kind) => district == Joint
        ? Problem(s, "port", kind) || Problem(s, "inland", kind)
        : kind == "bread"
        ? (district == "port" ? s.Relief.PortShortage : s.Relief.InlandShortage) >= 1
        : WorkShare(s, district) < WorkBaseline.GetValueOrDefault(district) - JobRecovered;

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.CityId != "izmir_1600") return;
        Effects.RemoveAll(e => s.Week >= e.Until);
        var triggers = new Dictionary<(string, string), bool>();
        foreach (var district in new[] { "port", "inland" })
        {
            var share = WorkShare(s, district);
            var baseline = WorkBaseline.TryGetValue(district, out var b) ? b : share;
            JobWeeks[district] = share < baseline - JobDrop ? JobWeeks.GetValueOrDefault(district) + 1 : 0;
            // The baseline follows employment slowly, so a lasting change becomes the new normal.
            WorkBaseline[district] = baseline + (share - baseline) / 13;
            var shortage = district == "port" ? s.Relief.PortShortage : s.Relief.InlandShortage;
            triggers[(district, "bread")] = shortage >= ShortageWeeks;
            triggers[(district, "jobs")] = JobWeeks[district] >= ShortageWeeks;
        }
        foreach (var kind in new[] { "bread", "jobs" })
        {
            bool port = triggers[("port", kind)], inland = triggers[("inland", kind)];
            if (port && inland && Merge(s, kind)) continue;
            Raise(s, "port", kind, port);
            Raise(s, "inland", kind, inland);
        }
        foreach (var p in Items.Where(p => p.State == "open"))
        {
            p.CalmWeeks = Problem(s, p.District, p.Kind) ? 0 : p.CalmWeeks + 1;
            if (p.CalmWeeks >= CalmToClose) Close(s, p, "resolved");
            else if (s.Week + 1 >= p.Deadline) Close(s, p, p.Promised ? "broken" : "lapsed");
        }
    }

    // Both districts suffer the same grievance: open one joint petition, folding in a district
    // petition that is already open (it closes without a penalty). Returns false when the joint
    // petition is quiet or already open, so nothing new is raised.
    private bool Merge(SimState s, string kind)
    {
        if (Open(Joint, kind) != null) return true;
        if (s.Week < QuietUntil.GetValueOrDefault(Key(Joint, kind))) return true;
        var promised = false;
        foreach (var d in new[] { "port", "inland" })
            if (Open(d, kind) is { } p) { p.State = "merged"; promised |= p.Promised; }
        Items.Add(new() { District = Joint, Kind = kind, Opened = s.Week, Deadline = s.Week + JointWindow, Promised = promised });
        s.Notify($"İki mahalle ortak dilekçe verdi: {(kind == "bread" ? "ekmek yetmiyor" : "iş kaybı artıyor")}. " +
                 $"{JointWindow} hafta içinde söz ver veya reddet. Sonucu iki kat ağır basar.");
        return true;
    }

    private void Raise(SimState s, string district, string kind, bool trigger)
    {
        if (!trigger || Open(district, kind) != null || Open(Joint, kind) != null || s.Week < QuietUntil.GetValueOrDefault(Key(district, kind))) return;
        Items.Add(new() { District = district, Kind = kind, Opened = s.Week, Deadline = s.Week + Window });
        if (Items.Count > 40 && Items.FindIndex(p => p.State != "open") is var oldest and >= 0) Items.RemoveAt(oldest);
        s.Notify($"{Place(district)} dilekçesi: {(kind == "bread" ? "ekmek yetmiyor" : "iş kaybı artıyor")}. " +
                 $"{Window} hafta içinde söz ver veya reddet.");
    }

    // POL-42: open petitions pass to the successor at the end of a term, with no effect.
    public int HandOver(SimState s)
    {
        var open = Items.Where(p => p.State == "open").ToList();
        foreach (var p in open) p.State = TermEnd.HandedOver;
        return open.Count;
    }

    private void Close(SimState s, Petition p, string state)
    {
        p.State = state;
        foreach (var place in p.District == Joint ? new[] { Joint, "port", "inland" } : [p.District])
            QuietUntil[Key(place, p.Kind)] = s.Week + 1 + Cooldown;
        var amount = state switch
        {
            "resolved" when p.Promised => 3,
            "broken" => -6,
            "lapsed" or "dismissed" => -4,
            _ => 0
        };
        if (p.District == Joint) amount = (int)Math.Round(amount * 1.5, MidpointRounding.AwayFromZero);
        if (amount != 0) Effects.Add(new() { Estate = Estate(p.Kind), Amount = amount, Until = s.Week + 1 + Memory });
        var name = s.Defs.Estates.TryGetValue(Estate(p.Kind), out var d) ? d.Name : Estate(p.Kind);
        s.Notify($"{Place(p.District)} dilekçesi {state switch { "resolved" => "çözüldü", "broken" => "sözü tutulmadı", "dismissed" => "reddedildi", _ => "yanıtsız kaldı" }}" +
                 (amount == 0 ? "." : $". {name} {amount:+0;-0} ({Memory} hafta)."));
    }

    public void Answer(SimState s, string target, string choice)
    {
        var parts = target.Split(':');
        if (s.GameOver || parts.Length != 2 || Open(parts[0], parts[1]) is not { } p || choice is not ("promise" or "dismiss") || p.Promised)
            throw new InvalidOperationException("Yanıtlanacak dilekçe yok.");
        if (choice == "promise")
        {
            p.Promised = true;
            s.Notify($"{Place(p.District)} dilekçesine söz verildi. Süre: {p.Deadline - s.Week} hafta.");
        }
        else Close(s, p, "dismissed");
    }
}
