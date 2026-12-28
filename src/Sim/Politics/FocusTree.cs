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
        int FromYear = 0, bool Capstone = false, int ToYear = 0, Dictionary<string, int>? Stance = null);

    public const int CancelCooldown = 13;
    public const int Friendly = 10, Rival = -10;

    private static Dictionary<string, int> O(params (string Estate, int Amount)[] terms) =>
        terms.ToDictionary(t => t.Estate, t => t.Amount);

    private static readonly Focus[] Liman =
    [
        new("liman_iskele", "liman", "İskeleyi genişlet", 400, 26, [], [], [],
            [new("trade", 1.05)], O(("tuccarlar", 3), ("koyluler", -2))),
        new("liman_konsolos", "liman", "Konsoloslara kapı aç", 300, 26, ["liman_iskele"], [], ["lonca_gedik"],
            [], O(("frenk_konsolosluklari", 6), ("tuccarlar", 3), ("ulema", -4)), Stance: O(("amsterdam", 5), ("venice", 5))),
        new("liman_kadirga", "liman", "Korsana karşı kadırga", 600, 26, ["liman_iskele"], [], [],
            [new("corsair_defense", 1.25)], O(("yeniceri", 3), ("tuccarlar", 2))),
        new("liman_venedik", "liman", "Venedik hattını kolla", 300, 26, ["liman_konsolos"], [], ["liman_hollanda"],
            [new("route:venice", 1.10), new("route:amsterdam", 0.95)], O(("frenk_konsolosluklari", 2)), Stance: O(("venice", 12), ("amsterdam", -8))),
        new("liman_hollanda", "liman", "Hollanda'ya yaslan", 300, 26, ["liman_konsolos"], [], ["liman_venedik"],
            [new("route:amsterdam", 1.10), new("route:venice", 0.95)], O(("frenk_konsolosluklari", 2)), Stance: O(("amsterdam", 12), ("venice", -8))),
        new("liman_levant", "liman", "Levant'ın kapısı", 1200, 52, ["liman_kadirga"], ["liman_venedik", "liman_hollanda"], [],
            [new("trade", 1.07)], O(("tuccarlar", 5), ("frenk_konsolosluklari", 5), ("loncalar", -6), ("ulema", -4)),
            FromYear: 1620, Capstone: true, Stance: O(("amsterdam", 5), ("venice", 5))),
        // POL-26: İzmir only, outside the three ending branches.
        new("rakip_sakiz", "rakip", "Sakız tüccarlarını çek", 300, 26, ["liman_iskele"], [], [],
            [], O(("frenk_konsolosluklari", 2), ("ulema", -2)), Stance: O(("venice", -3))),
    ];

    private static readonly Focus[] Iase =
    [
        new("iase_ambar", "iase", "Ambar defteri", 300, 13, [], [], [],
            [new("production:flour", 1.05)], O(("koyluler", 3), ("tuccarlar", -2))),
        new("iase_narh", "iase", "Narhı sıkılaştır", 200, 26, ["iase_ambar"], [], [],
            [], O(("koyluler", 5), ("ulema", 3), ("tuccarlar", -5)), Stance: O(("amsterdam", -3), ("venice", -3))),
        new("iase_asevi", "iase", "Vakıf aşevleri", 500, 26, ["iase_ambar"], [], [],
            [], O(("ulema", 5), ("koyluler", 3)), Reputation: 3),
        new("iase_tarla", "iase", "Ova tarlalarını aç", 600, 52, ["iase_ambar"], [], [],
            [new("production:wheat", 1.08), new("production:barley", 1.08)], O(("koyluler", 2), ("yeniceri", -3))),
        new("iase_kethuda", "iase", "Mahalle kethüdaları", 300, 26, ["iase_asevi"], [], [],
            [], O(("loncalar", 2), ("frenk_konsolosluklari", -2)), Reputation: 4),
        new("iase_ambari", "iase", "İstanbul'un ambarı", 1000, 52, ["iase_narh", "iase_tarla"], [], [],
            [new("production:wheat", 1.10), new("production:barley", 1.05)],
            O(("koyluler", 5), ("tuccarlar", -6), ("frenk_konsolosluklari", -3)), Reputation: 5, FromYear: 1620, Capstone: true),
    ];

    private static readonly Focus[] Lonca =
    [
        new("lonca_gedik", "lonca", "Gedikleri tanı", 300, 26, [], [], ["liman_konsolos"],
            [], O(("loncalar", 6), ("tuccarlar", -3)), Stance: O(("amsterdam", -4), ("venice", -4))),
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
            FromYear: 1620, Capstone: true, Stance: O(("amsterdam", -6), ("venice", -6))),
    ];

    // POL-23: open in every city, only inside their (possibly shifted) historical window.
    private static readonly Focus[] Period =
    [
        new("donem_sekban", "donem", "Kervan yollarına sekban", 400, 26, [], [], [],
            [new("route:istanbul", 1.05)], O(("yeniceri", 3), ("koyluler", 3)), Reputation: 2, FromYear: 1600, ToYear: 1610),
        new("donem_tutun_sik", "donem", "Tütün yasağını sıkı uygula", 200, 13, [], [], ["donem_tutun_goz"],
            [], O(("ulema", 6), ("tuccarlar", -4)), Reputation: 2, FromYear: 1633, ToYear: 1640),
        new("donem_tutun_goz", "donem", "Tütüne göz yum", 100, 13, [], [], ["donem_tutun_sik"],
            [new("production:tobacco", 1.10)], O(("tuccarlar", 4), ("ulema", -6)), FromYear: 1633, ToYear: 1640),
        new("donem_girit", "donem", "Girit ordusuna erzak", 800, 26, [], [], [],
            [], O(("yeniceri", 4), ("tuccarlar", -2)), Reputation: 6, FromYear: 1645, ToYear: 1669, Stance: O(("venice", -15))),
        new("donem_koprulu", "donem", "Köprülü teftişine hazırlan", 500, 26, [], [], [],
            [], O(("tuccarlar", -2), ("loncalar", -2)), Reputation: 4, FromYear: 1656, ToYear: 1676),
        new("donem_viyana", "donem", "Sefer imdadını topla", 1000, 26, [], [], [],
            [], O(("yeniceri", 4), ("koyluler", -3)), Reputation: 5, FromYear: 1683, ToYear: 1699, Stance: O(("venice", -10))),
        new("donem_malikane", "donem", "Malikâne mukataasına gir", 600, 26, [], [], [],
            [], O(("tuccarlar", 5), ("koyluler", -2)), FromYear: 1695, ToYear: 1700),
    ];

    // POL-23: one city branch for each other starting city (INT-17).
    private static readonly Focus[] Bursa =
    [
        new("ipek_kozahan", "ipek", "Koza Han'ı düzenle", 400, 26, [], [], [],
            [new("production:silk_cloth", 1.05)], O(("tuccarlar", 3))),
        new("ipek_iran", "ipek", "İran ipeğine yol aç", 500, 26, ["ipek_kozahan"], [], [],
            [new("route:persia", 1.10)], O(("tuccarlar", 3), ("yeniceri", -2)), Stance: O(("venice", 6))),
        new("ipek_kemha", "ipek", "Kemha tezgâhları", 600, 26, ["ipek_kozahan"], [], [],
            [new("production:silk_cloth", 1.08)], O(("loncalar", 4), ("tuccarlar", -2))),
        new("ipek_sehir", "ipek", "İpek yolunun şehri", 1200, 52, ["ipek_iran", "ipek_kemha"], [], [],
            [new("production:silk_cloth", 1.10), new("trade", 1.03)], O(("tuccarlar", 5), ("koyluler", -4)),
            FromYear: 1620, Capstone: true),
    ];

    private static readonly Focus[] Selanik =
    [
        new("cuha_yun", "cuha", "Yün kotası", 300, 26, [], [], [],
            [new("production:wool_yarn", 1.05)], O(("loncalar", 3), ("koyluler", -2))),
        new("cuha_usta", "cuha", "Sefarad ustalarını kolla", 400, 26, ["cuha_yun"], [], [],
            [new("production:aba", 1.08)], O(("tuccarlar", 3), ("ulema", -3))),
        new("cuha_teslim", "cuha", "Yeniçeri çuhası teslimi", 500, 26, ["cuha_yun"], [], [],
            [], O(("yeniceri", 6), ("tuccarlar", -3)), Reputation: 3),
        new("cuha_tezgah", "cuha", "Çuha tezgâhı", 1200, 52, ["cuha_usta", "cuha_teslim"], [], [],
            [new("production:aba", 1.10), new("production:wool_yarn", 1.05)], O(("loncalar", 5), ("frenk_konsolosluklari", -4)),
            FromYear: 1620, Capstone: true),
    ];

    private static readonly Focus[] Istanbul =
    [
        new("payitaht_kapan", "payitaht", "Kapan hanını denetle", 400, 26, [], [], [],
            [new("production:flour", 1.05)], O(("koyluler", 2), ("tuccarlar", -3))),
        new("payitaht_kapi", "payitaht", "Kapı halkına yakınlaş", 600, 26, ["payitaht_kapan"], [], [],
            [], O(("yeniceri", 3), ("ulema", -2)), Reputation: 4),
        new("payitaht_vakif", "payitaht", "Selâtin vakıfları", 500, 26, ["payitaht_kapan"], [], [],
            [], O(("ulema", 6), ("koyluler", 2))),
        new("payitaht_kalp", "payitaht", "Payitahtın kalbi", 1200, 52, ["payitaht_kapi", "payitaht_vakif"], [], [],
            [new("production:bread", 1.05)], O(("tuccarlar", -4)), Reputation: 6, FromYear: 1620, Capstone: true),
    ];

    private static readonly Focus[] Kahire =
    [
        new("nil_halic", "nil", "Halic kanalını temizlet", 400, 26, [], [], [],
            [new("production:wheat", 1.05)], O(("koyluler", 3), ("loncalar", -2))),
        new("nil_kahve", "nil", "Yemen kahvesine han aç", 500, 26, ["nil_halic"], [], [],
            [new("route:india", 1.08)], O(("tuccarlar", 4), ("ulema", -3))),
        new("nil_hac", "nil", "Hac kervanını donat", 600, 26, ["nil_halic"], [], [],
            [], O(("ulema", 5), ("yeniceri", 2)), Reputation: 4),
        new("nil_kapi", "nil", "İki denizin kapısı", 1200, 52, ["nil_kahve", "nil_hac"], [], [],
            [new("trade", 1.05), new("route:sub_saharan", 1.05)], O(("tuccarlar", 5), ("koyluler", -4)),
            FromYear: 1620, Capstone: true),
    ];

    public static readonly Dictionary<string, Focus[]> Trees = new()
    {
        ["izmir_1600"] = [.. Liman, .. Iase, .. Lonca, .. Period],
        ["bursa_1600"] = [.. Bursa, .. Iase, .. Lonca, .. Period],
        ["selanik_1600"] = [.. Selanik, .. Iase, .. Lonca, .. Period],
        ["istanbul_1600"] = [.. Istanbul, .. Iase, .. Lonca, .. Period],
        ["kahire_1600"] = [.. Kahire, .. Iase, .. Lonca, .. Period],
        // City depth: Venice, Amsterdam, London, Lisbon, Seville, Paris, Agra, İsfahan, Surat, Beijing, Osaka, Malacca, Manila, Timbuktu and Mexico City carry their own trees (CityProfiles).
        [CityProfiles.Venice] = CityProfiles.Trees[CityProfiles.Venice],
        [CityProfiles.Amsterdam] = CityProfiles.Trees[CityProfiles.Amsterdam],
        [CityProfiles.London] = CityProfiles.Trees[CityProfiles.London],
        [CityProfiles.Lisbon] = CityProfiles.Trees[CityProfiles.Lisbon],
        [CityProfiles.Seville] = CityProfiles.Trees[CityProfiles.Seville],
        [CityProfiles.Paris] = CityProfiles.Trees[CityProfiles.Paris],
        [CityProfiles.Agra] = CityProfiles.Trees[CityProfiles.Agra],
        [CityProfiles.Beijing] = CityProfiles.Trees[CityProfiles.Beijing],
        [CityProfiles.Osaka] = CityProfiles.Trees[CityProfiles.Osaka],
        [CityProfiles.Malacca] = CityProfiles.Trees[CityProfiles.Malacca],
        [CityProfiles.Manila] = CityProfiles.Trees[CityProfiles.Manila],
        [CityProfiles.Timbuktu] = CityProfiles.Trees[CityProfiles.Timbuktu],
        [CityProfiles.Mexico] = CityProfiles.Trees[CityProfiles.Mexico],
        [CityProfiles.Isfahan] = CityProfiles.Trees[CityProfiles.Isfahan],
        [CityProfiles.Surat] = CityProfiles.Trees[CityProfiles.Surat],
    };

    public bool Enabled { get; set; }
    public string City { get; set; } = "";
    public string? Active { get; set; }
    public int StartWeek { get; set; }
    public int DoneWeek { get; set; }
    public int CooldownUntil { get; set; }
    public List<string> Completed { get; set; } = [];
    // Alternative event mode: years each period focus moved, drawn once.
    public Dictionary<string, int> Shifts { get; set; } = [];
    // Set once when the term ends (POL-22).
    public Legacy.Ending? Ending { get; set; }

    public static bool Has(string city) => Trees.ContainsKey(city);
    public IReadOnlyList<Focus> All => Trees.TryGetValue(City, out var tree) ? tree : [];
    public Focus Get(string id) => All.FirstOrDefault(f => f.Id == id) ?? throw new InvalidOperationException("Odak bulunamadı.");

    public static FocusTree Create(string city) => new() { Enabled = Has(city), City = city };

    public int Opinion(string estate) =>
        !Enabled ? 0 : Completed.Sum(id => Get(id).Opinion.GetValueOrDefault(estate));

    // POL-24: the agenda's lean towards a foreign partner, from completed focuses only.
    public int Stance(string partner) =>
        !Enabled ? 0 : Completed.Sum(id => Get(id).Stance?.GetValueOrDefault(partner) ?? 0);

    public string StanceLabel(string partner) =>
        Stance(partner) switch { >= Friendly => "dost", <= Rival => "rakip", _ => "tarafsız" };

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
        var shift = Shifts.GetValueOrDefault(f.Id);
        if (s.Year < f.FromYear + shift) return $"{f.FromYear + shift} yılından önce açılmaz.";
        if (f.ToYear > 0 && s.Year > f.ToYear + shift) return $"Bu odağın dönemi {f.ToYear + shift} yılında kapandı.";
        if (s.Treasury < s.Governor.Price(f.Cost)) return $"Hazine yetersiz: {s.Governor.Price(f.Cost)} akçe gerekir.";
        return null;
    }

    public void Start(SimState s, string id)
    {
        var f = Get(id);
        if (Blocker(s, f) is { } reason) throw new InvalidOperationException(reason);
        s.Treasury -= s.Governor.Price(f.Cost);
        var weeks = s.Offices.Weeks(s.Governor.AgendaWeeks(f.Weeks));
        Active = f.Id; StartWeek = s.Week; DoneWeek = s.Week + weeks;
        s.Notify($"Vali Gündemi: {f.Title} başladı ({weeks} hafta).");
    }

    // Drops the running focus. The fee is not returned and the agenda waits a quarter.
    public void Cancel(SimState s)
    {
        if (Active is null) throw new InvalidOperationException("Süren odak yok.");
        s.Notify($"Vali Gündemi: {Get(Active).Title} bırakıldı.");
        Active = null; CooldownUntil = s.Week + CancelCooldown;
    }

    // Period windows move once in alternative event mode and stay inside the campaign.
    private void Schedule(SimState s)
    {
        if (s.EventMode != "alternative" || s.HistoricalShiftYears <= 0) return;
        var n = s.HistoricalShiftYears;
        foreach (var f in All.Where(f => f.ToYear > 0 && !Shifts.ContainsKey(f.Id)))
        {
            var shift = (int)(s.Random.NextDouble() * (2 * n + 1)) - n;
            Shifts[f.Id] = Math.Clamp(shift, s.StartYear - f.FromYear, s.EndYear - f.ToYear);
        }
    }

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics) return;
        Schedule(s);
        if (Active is null || s.Week < DoneWeek) return;
        var f = Get(Active);
        Active = null;
        if (Completed.Contains(f.Id)) return;
        var before = f.Stance?.Keys.ToDictionary(p => p, StanceLabel) ?? [];
        Completed.Add(f.Id);
        foreach (var (partner, label) in before)
            if (StanceLabel(partner) != label)
                s.Notify($"{(partner == "venice" ? "Venedik" : "Amsterdam")} artık İzmir'e {StanceLabel(partner)} gözüyle bakıyor.");
        foreach (var (e, i) in f.Effects.Select((e, i) => (e, i)))
            s.Modifiers.Add(new() { Id = $"focus:{f.Id}:{i}", Target = e.Target, Multiplier = e.Multiplier, ExpiresWeek = int.MaxValue });
        if (f.Reputation != 0) s.Reputation = Math.Clamp(s.Reputation + f.Reputation, 0, 100);
        s.Notify($"Vali Gündemi: {f.Title} tamamlandı.");
    }

    // Completed focuses per branch: the base for POL-22 endings.
    public Dictionary<string, int> BranchCounts() =>
        Completed.GroupBy(id => Get(id).Branch).ToDictionary(g => g.Key, g => g.Count());
}
