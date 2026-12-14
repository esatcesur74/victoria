using Sim.Core;

namespace Sim.Politics;

// POL-21: the governor's agenda ("Vali Gündemi"). The player runs one focus at a time; each
// takes a fee up front and a number of weeks, then applies its gains and costs once. Branches
// partly exclude each other, so the order of focuses sets the city's style of play. The tree is
// chosen by city id, so a new starting city (INT-17) only needs its own entry here (POL-23).
// Every number is a game-balance assumption; historical notes are in docs/politics/VALI_GUNDEMI.md.
public sealed class FocusTree
{
    public sealed record Effect(string Target, double Multiplier);
    public sealed record Focus(
        string Id, string Branch, string Title, long Cost, int Weeks,
        string[] After, string[] AnyOf, string[] Excludes,
        Effect[] Effects, Dictionary<string, int> Opinion, double Reputation = 0,
        int FromYear = 0, bool Capstone = false);

    public const int CancelCooldown = 13;

    private static Dictionary<string, int> O(params (string Estate, int Amount)[] terms) =>
        terms.ToDictionary(t => t.Estate, t => t.Amount);

    private static readonly Focus[] Izmir =
    [
        // Liman ve Ticaret
        new("liman_iskele", "liman", "İskeleyi genişlet", 400, 26, [], [], [],
            [new("trade", 1.05)], O(("tuccarlar", 3), ("koyluler", -2))),
        new("liman_konsolos", "liman", "Konsoloslara kapı aç", 300, 26, ["liman_iskele"], [], ["lonca_gedik"],
            [], O(("frenk_konsolosluklari", 6), ("tuccarlar", 3), ("ulema", -4))),
        new("liman_kadirga", "liman", "Korsana karşı kadırga", 600, 26, ["liman_iskele"], [], [],
            [new("corsair_defense", 1.25)], O(("yeniceri", 3), ("tuccarlar", 2))),
        new("liman_venedik", "liman", "Venedik hattını kolla", 300, 26, ["liman_konsolos"], [], ["liman_hollanda"],
            [new("route:venice", 1.10), new("route:amsterdam", 0.95)], O(("frenk_konsolosluklari", 2))),
        new("liman_hollanda", "liman", "Hollanda'ya yaslan", 300, 26, ["liman_konsolos"], [], ["liman_venedik"],
            [new("route:amsterdam", 1.10), new("route:venice", 0.95)], O(("frenk_konsolosluklari", 2))),
        new("liman_levant", "liman", "Levant'ın kapısı", 1200, 52, ["liman_kadirga"], ["liman_venedik", "liman_hollanda"], [],
            [new("trade", 1.07)], O(("tuccarlar", 5), ("frenk_konsolosluklari", 5), ("loncalar", -6), ("ulema", -4)),
            FromYear: 1620, Capstone: true),

        // İaşe ve Halk
        new("iase_ambar", "iase", "Ambar defteri", 300, 13, [], [], [],
            [new("production:flour", 1.05)], O(("koyluler", 3), ("tuccarlar", -2))),
        new("iase_narh", "iase", "Narhı sıkılaştır", 200, 26, ["iase_ambar"], [], [],
            [], O(("koyluler", 5), ("ulema", 3), ("tuccarlar", -5))),
        new("iase_asevi", "iase", "Vakıf aşevleri", 500, 26, ["iase_ambar"], [], [],
            [], O(("ulema", 5), ("koyluler", 3)), Reputation: 3),
        new("iase_tarla", "iase", "Ova tarlalarını aç", 600, 52, ["iase_ambar"], [], [],
            [new("production:wheat", 1.08), new("production:barley", 1.08)], O(("koyluler", 2), ("yeniceri", -3))),
        new("iase_kethuda", "iase", "Mahalle kethüdaları", 300, 26, ["iase_asevi"], [], [],
            [], O(("loncalar", 2), ("frenk_konsolosluklari", -2)), Reputation: 4),
        new("iase_ambari", "iase", "İstanbul'un ambarı", 1000, 52, ["iase_narh", "iase_tarla"], [], [],
            [new("production:wheat", 1.10), new("production:barley", 1.05), new("trade", 0.95)],
            O(("koyluler", 5), ("tuccarlar", -5)), Reputation: 5, FromYear: 1620, Capstone: true),

        // Lonca ve Zanaat
        new("lonca_gedik", "lonca", "Gedikleri tanı", 300, 26, [], [], ["liman_konsolos"],
            [], O(("loncalar", 6), ("tuccarlar", -3))),
        new("lonca_usta", "lonca", "Usta-çırak nizamı", 200, 13, [], [], [],
            [new("production:cloth", 1.05), new("production:cotton_yarn", 1.05)], O(("loncalar", 3))),
        new("lonca_boyahane", "lonca", "Boyahane imtiyazı", 500, 26, ["lonca_usta"], [], [],
            [new("production:dye", 1.10), new("production:cloth", 1.05)], O(("loncalar", 2), ("koyluler", -2))),
        new("lonca_ipek", "lonca", "Bursa ipeğini getir", 600, 26, ["lonca_usta"], [], [],
            [new("production:silk_cloth", 1.10)], O(("tuccarlar", 2), ("loncalar", 2)), FromYear: 1610),
        new("lonca_esnaf", "lonca", "Esnaf vergisi uzlaşması", 300, 26, ["lonca_gedik"], [], [],
            [], O(("loncalar", 4), ("tuccarlar", -3)), Reputation: 2),
        new("lonca_zanaat", "lonca", "Zanaatkârlar şehri", 1200, 52, ["lonca_boyahane", "lonca_ipek", "lonca_esnaf"], [], [],
            [new("production", 1.06)], O(("loncalar", 6), ("frenk_konsolosluklari", -5)),
            FromYear: 1620, Capstone: true),
    ];

    public static readonly Dictionary<string, Focus[]> Trees = new() { ["izmir_1600"] = Izmir };

    public bool Enabled { get; set; }
    public string City { get; set; } = "";
    public string? Active { get; set; }
    public int StartWeek { get; set; }
    public int DoneWeek { get; set; }
    public int CooldownUntil { get; set; }
    public List<string> Completed { get; set; } = [];
    // Set once when the term ends (POL-22).
    public Legacy.Ending? Ending { get; set; }

    public static bool Has(string city) => Trees.ContainsKey(city);
    public IReadOnlyList<Focus> All => Trees.TryGetValue(City, out var tree) ? tree : [];
    public Focus Get(string id) => All.FirstOrDefault(f => f.Id == id) ?? throw new InvalidOperationException("Odak bulunamadı.");

    public static FocusTree Create(string city) => new() { Enabled = Has(city), City = city };

    public int Opinion(string estate) =>
        !Enabled ? 0 : Completed.Sum(id => Get(id).Opinion.GetValueOrDefault(estate));

    public bool Blocked(Focus f) =>
        All.Any(o => (Completed.Contains(o.Id) || Active == o.Id) &&
                     (o.Excludes.Contains(f.Id) || f.Excludes.Contains(o.Id) || (o.Capstone && f.Capstone && o.Id != f.Id)));

    // Why the focus cannot start now, or null.
    public string? Blocker(SimState s, Focus f)
    {
        if (!Enabled || !s.Features.Politics) return "Vali Gündemi bu şehirde kapalı.";
        if (s.GameOver) return "Görev dönemi bitti.";
        if (Completed.Contains(f.Id)) return "Bu odak tamamlandı.";
        if (Active is not null) return $"Önce süren odak bitmeli: {Get(Active).Title}.";
        if (s.Week < CooldownUntil) return $"Gündem {CooldownUntil - s.Week} hafta sonra yeniden açılır.";
        if (Blocked(f)) return "Seçilen başka bir odak bunu dışlıyor.";
        var missing = f.After.Where(a => !Completed.Contains(a)).ToArray();
        if (missing.Length > 0) return $"Önce tamamlanmalı: {string.Join(", ", missing.Select(m => Get(m).Title))}.";
        if (f.AnyOf.Length > 0 && !f.AnyOf.Any(Completed.Contains))
            return $"Şunlardan biri gerekli: {string.Join(" / ", f.AnyOf.Select(m => Get(m).Title))}.";
        if (s.Year < f.FromYear) return $"{f.FromYear} yılından önce açılmaz.";
        if (s.Treasury < f.Cost) return $"Hazine yetersiz: {f.Cost} akçe gerekir.";
        return null;
    }

    public void Start(SimState s, string id)
    {
        var f = Get(id);
        if (Blocker(s, f) is { } reason) throw new InvalidOperationException(reason);
        s.Treasury -= f.Cost;
        Active = f.Id; StartWeek = s.Week; DoneWeek = s.Week + f.Weeks;
        s.Notify($"Vali Gündemi: {f.Title} başladı ({f.Weeks} hafta).");
    }

    // Drops the running focus. The fee is not returned and the agenda waits a quarter.
    public void Cancel(SimState s)
    {
        if (Active is null) throw new InvalidOperationException("Süren odak yok.");
        s.Notify($"Vali Gündemi: {Get(Active).Title} bırakıldı.");
        Active = null; CooldownUntil = s.Week + CancelCooldown;
    }

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || Active is null || s.Week < DoneWeek) return;
        var f = Get(Active);
        Active = null;
        if (Completed.Contains(f.Id)) return;
        Completed.Add(f.Id);
        foreach (var (e, i) in f.Effects.Select((e, i) => (e, i)))
            s.Modifiers.Add(new() { Id = $"focus:{f.Id}:{i}", Target = e.Target, Multiplier = e.Multiplier, ExpiresWeek = int.MaxValue });
        if (f.Reputation != 0) s.Reputation = Math.Clamp(s.Reputation + f.Reputation, 0, 100);
        s.Notify($"Vali Gündemi: {f.Title} tamamlandı.");
    }

    // Completed focuses per branch: the base for POL-22 endings.
    public Dictionary<string, int> BranchCounts() =>
        Completed.GroupBy(id => Get(id).Branch).ToDictionary(g => g.Key, g => g.Count());
}
