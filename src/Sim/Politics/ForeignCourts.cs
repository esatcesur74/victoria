using Sim.Core;

namespace Sim.Politics;

// POL-52..57: the inner politics of Izmir's four great trading partners at equal depth.
// Each court has three estates, two recurring internal decisions in which two of them pull
// against each other, a local goal, a ruler who changes over time and a way to bargain with
// Izmir. Izmir watches, may lobby one side once per decision, and feels the outcome through
// one modifier on its own routes. Courts see only their own trade with Izmir, never its
// treasury or estates. Venice and Amsterdam reuse the estates of POL-05/15; Isfahan and Surat
// keep their own. Ruler-change years for Venice, Holland and Safavid Iran follow the record
// (see docs/politics/YABANCI_SARAYLAR.md); every amount, weight and Surat's cycle are game
// assumptions.
public sealed record CourtOption(string Id, string Title, string[] Favour, string Target, double Multiplier);

public sealed record CourtDecision(string Id, string Title, int Every, int Offset, CourtOption A, CourtOption B,
    string Stage = "");

public sealed record CourtDef(string Id, string Name, string Route, string Ruler, (string Id, double Weight)[] Estates,
    int[] Successions, int SuccessionEvery, CourtDecision[] Decisions, string Goal, double GoalGrowth);

public sealed class CourtPrompt
{
    public string Decision { get; set; } = "";
    public int Year { get; set; }
    public int Deadline { get; set; }
    public string Lobbied { get; set; } = "";
}

public sealed class Concession
{
    public string State { get; set; } = "";   // offered, active, rejected, lapsed, expired
    public int Deadline { get; set; }
    public int Until { get; set; }
}

public sealed class Court
{
    public string Id { get; set; } = "";
    public LocalEstates? Own { get; set; }
    public int Ruler { get; set; } = 1;
    public CourtPrompt? Pending { get; set; }
    public HashSet<string> Done { get; set; } = [];
    public List<string> Outcomes { get; set; } = [];
    public double YearVolume { get; set; }
    public double GoalBaseline { get; set; } = -1;
    public int GoalsMet { get; set; }
    public int GoalYear { get; set; }
    public Concession? Concession { get; set; }
}

public sealed class ForeignCourts
{
    public const int Window = 8, EffectWeeks = 104, LobbyCost = 200, Swing = 6, GoalReward = 5, GoalStanding = 3;
    public const double LobbyWeight = .15;
    public const long ConcessionCost = 300;
    public const int ConcessionWeeks = 104;
    public const double ConcessionMultiplier = 1.08;

    public static readonly CourtDef[] Defs =
    [
        new("venice", "Venedik", "venice", "Doge", [],
            [1606, 1612, 1615, 1618, 1623, 1625, 1630, 1631, 1646, 1655, 1656, 1658, 1659, 1675, 1676, 1684, 1688, 1694], 0,
        [
            new("grain_cap", "Senato lagünde ekmek fiyatına tavan koymayı tartışıyor.", 7, 3,
                new("cap", "Tavan konur", ["patrizi", "arsenale"], "route:venice", .97),
                new("free", "Fiyat serbest kalır", ["mercanti"], "route:venice", 1.03)),
            new("arsenal", "Arsenale yeni kadırga mı, tüccar konvoyu mu?", 9, 6,
                new("galleys", "Kadırga yapılır, korsan avlanır", ["arsenale", "patrizi"], "corsair_defense", 1.05),
                new("convoy", "Tüccar konvoyu kurulur", ["mercanti"], "route:venice", 1.04)),
        ], "venice_grain", 0),
        new("amsterdam", "Amsterdam", "amsterdam", "Raadpensionaris", [],
            [1619, 1621, 1629, 1631, 1636, 1651, 1653, 1672, 1689], 0,
        [
            new("levant_directie", "Naipler Levant ticaretini bir müdürlüğe bağlamak istiyor; tüccar çevreleri ayrıcalığa karşı.", 8, 2,
                new("charter", "Ayrıcalıklı müdürlük kurulur", ["regentler"], "route:amsterdam", 1.05),
                new("open", "Ticaret herkese açık kalır", ["tuccarlar", "loncalar"], "route:amsterdam", .98)),
            new("cotton_duty", "Pamuk ithal resmi: lonca ucuz pamuk, naipler gelir istiyor.", 6, 4,
                new("duty", "Resim artar", ["regentler", "tuccarlar"], "route:amsterdam", .96),
                new("relief", "Resim indirilir", ["loncalar"], "route:amsterdam", 1.04)),
        ], "amsterdam_cotton", 0),
        new("isfahan", "İsfahan", "persia", "Şah", [("saray", .45), ("esnaf", .25), ("kervan", .30)],
            [1629, 1642, 1666, 1694], 0,
        [
            new("silk_duty", "Saray ipek tekelinden kervancılara teslim yükümlülüğü koydu; esnaf ve kervan temsilcileri itiraz ediyor.", 7, 1,
                new("enforce", "Yükümlülük uygulanır", ["saray"], "route:persia", .95),
                new("yield", "Saray itiraza boyun eğer", ["esnaf", "kervan"], "route:persia", 1.05), Stage: "itiraz"),
            new("gulf_route", "Saray ipeği Körfez'den Avrupa gemileriyle mi, Halep–İzmir kervanıyla mı göndersin?", 8, 5,
                new("gulf", "Körfez yolu", ["saray"], "route:persia", .94),
                new("caravan", "Kervan yolu", ["kervan", "esnaf"], "route:persia", 1.06)),
        ], "isfahan_caravans", .10),
        new("surat", "Surat", "india", "Mütesellim", [("liman", .40), ("tuccar", .40), ("sarraf", .20)],
            [], 6,
        [
            new("concession", "Liman görevlileri İzmirli tüccarlara gümrük imtiyazı teklif etmek istiyor; yerli tüccarlar rekabetten çekiniyor.", 6, 2,
                new("offer", "İzmir'e imtiyaz teklif edilir", ["liman", "sarraf"], "", 1),
                new("refuse", "Teklif edilmez", ["tuccar"], "route:india", .98)),
            new("pilgrim_escort", "Hac gemileri için Avrupalılardan koruma mı istensin, liman kendi mi korusun?", 9, 5,
                new("escort", "Avrupa koruması", ["tuccar", "sarraf"], "route:india", .97),
                new("own", "Liman kendi korur", ["liman"], "route:india", 1.03)),
        ], "surat_trade", .10),
    ];

    public static CourtDef Def(string id) => Defs.FirstOrDefault(d => d.Id == id) ?? throw new InvalidOperationException("Böyle bir saray yok.");

    public bool Enabled { get; set; }
    public List<Court> Courts { get; set; } = [];

    public static ForeignCourts Create() => new()
    {
        Enabled = true,
        Courts = Defs.Select(d => new Court
        {
            Id = d.Id,
            Own = d.Estates.Length == 0 ? null : WithForm(LocalEstates.Create(d.Estates)),
        }).ToList(),
    };

    private static LocalEstates WithForm(LocalEstates e) { e.Objections = false; return e; }

    public Court Get(string id) => Courts.FirstOrDefault(c => c.Id == id) ?? throw new InvalidOperationException("Böyle bir saray yok.");

    public static LocalEstates? Estates(SimState s, Court c) => c.Id switch
    {
        "venice" => s.Venice.Estates,
        "amsterdam" => s.Dutch.Estates,
        _ => c.Own,
    };

    // ---- decisions -------------------------------------------------------------------------
    public static double Score(SimState s, Court c, CourtOption o, string lobbied)
    {
        var estates = Estates(s, c);
        var score = estates is null ? 0 : o.Favour.Sum(f => estates.Members.TryGetValue(f, out var m) ? m.Weight * m.Satisfaction / LocalEstates.Neutral : 0);
        return score + (lobbied == o.Id ? LobbyWeight : 0);
    }

    public static CourtOption Winner(SimState s, Court c, CourtDecision d, string lobbied) =>
        Score(s, c, d.A, lobbied) > Score(s, c, d.B, lobbied) + 1e-9 ? d.A : d.B;

    private static bool Due(CourtDecision d, int year) => year >= 1600 + d.Offset && (year - 1600 - d.Offset) % d.Every == 0;

    public string? LobbyBlocker(SimState s, string court, string option)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return "Yabancı saraylar bu oyunda kapalı.";
        var c = Courts.FirstOrDefault(x => x.Id == court);
        if (c?.Pending is not { } p) return "Bu sarayda bekleyen karar yok.";
        var d = Def(court).Decisions.First(x => x.Id == p.Decision);
        if (option != d.A.Id && option != d.B.Id) return "Geçersiz seçenek.";
        if (p.Lobbied != "") return "Bu karar için zaten aracı gönderildi.";
        return s.Treasury < s.Governor.Price(LobbyCost) ? "Hazine yetersiz." : null;
    }

    public void Lobby(SimState s, string court, string option)
    {
        if (LobbyBlocker(s, court, option) is string reason) throw new InvalidOperationException(reason);
        var c = Get(court);
        s.Treasury -= s.Governor.Price(LobbyCost);
        c.Pending!.Lobbied = option;
        s.Notify($"{Def(court).Name}: aracılar \"{option}\" tarafını destekliyor.");
    }

    private void Resolve(SimState s, Court c, CourtDef def)
    {
        var p = c.Pending!;
        var d = def.Decisions.First(x => x.Id == p.Decision);
        var win = Winner(s, c, d, p.Lobbied);
        var lose = win == d.A ? d.B : d.A;
        c.Pending = null;
        c.Done.Add($"{d.Id}:{p.Year}");
        c.Outcomes.Add($"{p.Year}:{d.Id}:{win.Id}");
        if (Estates(s, c) is { } estates)
        {
            foreach (var f in win.Favour) if (estates.Members.TryGetValue(f, out var m)) m.Satisfaction = Math.Clamp(m.Satisfaction + Swing, 0, 100);
            foreach (var f in lose.Favour) if (estates.Members.TryGetValue(f, out var m)) m.Satisfaction = Math.Clamp(m.Satisfaction - Swing, 0, 100);
        }
        s.Modifiers.RemoveAll(m => m.Id == $"court:{c.Id}:{d.Id}");
        if (win.Target != "")
            s.Modifiers.Add(new() { Id = $"court:{c.Id}:{d.Id}", Target = win.Target, Multiplier = win.Multiplier, ExpiresWeek = s.Week + 1 + EffectWeeks });
        if (p.Lobbied != "") s.Diplomacy.Adjust(def.Route, p.Lobbied == win.Id ? 2 : -1);
        var stage = d.Stage == "" ? "" : $" ({d.Stage} sonucu)";
        s.Notify($"{def.Name}{stage}: {win.Title}.");
        if (c.Id == "surat" && d.Id == "concession" && win.Id == "offer" && c.Concession?.State is not ("offered" or "active"))
        {
            c.Concession = new() { State = "offered", Deadline = s.Week + 1 + Window };
            s.Notify($"Surat liman görevlileri {ConcessionWeeks} hafta gümrük imtiyazı teklif ediyor: {ConcessionCost} akçe peşin, Hint yolu ×{ConcessionMultiplier:F2}. {Window} hafta içinde yanıt ver.");
        }
    }

    // ---- Surat concession (accept, reject, lapse, expiry) ----------------------------------
    public string? ConcessionBlocker(SimState s, string choice)
    {
        if (!Enabled || s.GameOver) return "Yabancı saraylar bu oyunda kapalı.";
        if (Get("surat").Concession is not { State: "offered" }) return "Bekleyen imtiyaz teklifi yok.";
        if (choice is not ("accept" or "reject")) return "Geçersiz seçim.";
        return choice == "accept" && s.Treasury < s.Governor.Price(ConcessionCost) ? "Hazine yetersiz." : null;
    }

    public void Answer(SimState s, string choice)
    {
        if (ConcessionBlocker(s, choice) is string reason) throw new InvalidOperationException(reason);
        var c = Get("surat");
        var k = c.Concession!;
        var estates = c.Own!;
        if (choice == "accept")
        {
            s.Treasury -= s.Governor.Price(ConcessionCost);
            k.State = "active"; k.Until = s.Week + 1 + ConcessionWeeks;
            s.Modifiers.Add(new() { Id = "court:surat:concession", Target = "route:india", Multiplier = ConcessionMultiplier, ExpiresWeek = k.Until });
            estates.Members["liman"].Satisfaction = Math.Min(100, estates.Members["liman"].Satisfaction + Swing);
            s.Notify("Surat imtiyazı kabul edildi.");
        }
        else
        {
            k.State = "rejected";
            estates.Members["liman"].Satisfaction = Math.Max(0, estates.Members["liman"].Satisfaction - Swing);
            s.Diplomacy.Adjust("india", -2);
            s.Notify("Surat imtiyazı reddedildi.");
        }
    }

    // ---- goals and rulers ------------------------------------------------------------------
    private static double Volume(SimState s, string route) =>
        s.Routes.FirstOrDefault(r => r.Id == route) is { } r ? r.SettledVolumes.Values.Sum(Math.Abs) : 0;

    // Whether the court met its own goal this year. Venice and Amsterdam judge their supply,
    // Isfahan and Surat the trade they actually did with Izmir against their baseline year.
    public static bool GoalMet(SimState s, Court c, CourtDef def) => def.Goal switch
    {
        "venice_grain" => s.Venice.Estates != null && s.Venice.ShortWeeks == 0,
        "amsterdam_cotton" => s.Dutch.Estates != null && s.Dutch.ShortWeeks == 0 && s.Year >= 1612,
        _ => c.GoalBaseline > 0 && c.YearVolume >= c.GoalBaseline * (1 + def.GoalGrowth),
    };

    public static bool Succeeds(CourtDef def, int year) =>
        def.Successions.Contains(year) || def.SuccessionEvery > 0 && year > 1600 && (year - 1600) % def.SuccessionEvery == 0;

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver || s.CityId != "izmir_1600") return;
        var yearEnd = (s.Week + 1) % 52 == 0;
        foreach (var c in Courts)
        {
            var def = Def(c.Id);
            c.YearVolume += Volume(s, def.Route);
            if (c.Own is { } own)
                foreach (var m in own.Members.Values)
                    m.Satisfaction += Math.Sign(LocalEstates.Neutral - m.Satisfaction) * Math.Min(1, Math.Abs(LocalEstates.Neutral - m.Satisfaction) / 4);
            if (c.Concession is { State: "offered" } k && s.Week + 1 >= k.Deadline)
            {
                k.State = "lapsed";
                s.Notify("Surat imtiyaz teklifi yanıtsız kaldı ve düştü.");
            }
            else if (c.Concession is { State: "active" } a && s.Week + 1 >= a.Until)
            {
                a.State = "expired";
                s.Notify("Surat imtiyazının süresi doldu.");
            }
            if (c.Pending is { } p && s.Week + 1 >= p.Deadline) Resolve(s, c, def);
            if (c.Pending == null)
                foreach (var d in def.Decisions)
                {
                    var key = $"{d.Id}:{s.Year}";
                    if (!Due(d, s.Year) || c.Done.Contains(key) || s.Week % 52 < 13 || s.Week % 52 < 39 && !s.Docket.Free(s)) continue;
                    c.Pending = new() { Decision = d.Id, Year = s.Year, Deadline = s.Week + Window };
                    s.Notify($"{def.Name}: {d.Title} {Window} hafta içinde karar verilecek: {d.A.Title} · {d.B.Title}. Aracı göndermek {LobbyCost} akçe.");
                    break;
                }
            if (!yearEnd) continue;
            if (c.GoalBaseline < 0 && c.YearVolume > 0) c.GoalBaseline = c.YearVolume;
            else if (GoalMet(s, c, def) && c.GoalYear != s.Year)
            {
                c.GoalYear = s.Year;
                c.GoalsMet++;
                if (Estates(s, c) is { } e) foreach (var m in e.Members.Values) m.Satisfaction = Math.Min(100, m.Satisfaction + GoalReward);
                s.Diplomacy.Adjust(def.Route, GoalStanding);
                if (def.GoalGrowth > 0) c.GoalBaseline = c.YearVolume;
                s.Notify($"{def.Name} kendi hedefine ulaştı; İzmir'le duruşu +{GoalStanding}.");
            }
            c.YearVolume = 0;
            // A new ruler keeps the court's goal, pending decision and concession (POL-56).
            if (Succeeds(def, s.Year + 1))
            {
                c.Ruler++;
                s.Notify($"{def.Name}: yeni {def.Ruler} ({c.Ruler}.) iş başında; sarayın hedefleri sürüyor.");
            }
        }
    }
}
