using Sim.Core;

namespace Sim.Politics;

// The player's governor: a name, one background and a few traits bought with points, chosen at
// the start (before the first month ends) and then locked. Some traits are earned in play.
// Every effect goes through an existing path, once: estate opinion (EstateSystem target),
// weekly renewed modifiers, diplomatic standing (Diplomacy.Standing), a price factor on the
// governor's own political spending, the agenda's duration and a one-time reputation change.
// Backgrounds and traits are game assumptions inspired by 17th-century provincial careers.
public sealed record Trait(string Id, string Title, string Kind, int Points, string Summary,
    Dictionary<string, int>? Opinion = null, (string Target, double Multiplier)[]? Modifiers = null,
    int Stance = 0, double Price = 1, double AgendaTime = 1, int Reputation = 0, int YearlyReputation = 0);

public sealed class Governor
{
    public const int Budget = 3, HeirBudget = 2, MaxFlaws = 1, SetupWeeks = 4, MaxNameLength = 40;
    // Mortality and succession (game assumptions): yearly death chance 1% at 40, ×e^0.085 per year.
    public const double DeathAt40 = .01, DeathSlope = .085;
    public const int HeirMinParentAge = 38, HeirGap = 25, MinAge = 18, AppointedAge = 40;
    public const int DeathReputation = -5, HeirReputation = 3;
    public static readonly Dictionary<string, int> StartAge = new()
    {
        ["enderun"] = 35, ["tuccar_ailesi"] = 32, ["medrese"] = 40, ["sipahi"] = 30, ["levent"] = 33,
    };
    public static double DeathChance(int age) => Math.Min(1, DeathAt40 * Math.Exp(DeathSlope * (age - 40)));

    private static Dictionary<string, int> O(params (string Estate, int Amount)[] items) => items.ToDictionary(i => i.Estate, i => i.Amount);
    private static readonly string[] AllEstates = ["koyluler", "loncalar", "tuccarlar", "ulema", "yeniceri", "frenk_konsolosluklari"];

    public static readonly Trait[] Backgrounds =
    [
        new("enderun", "Enderun'dan yetişme", "background", 0, "Saray terbiyesi: başlangıç itibarı +10, yeniçeri +3.",
            Opinion: O(("yeniceri", 3)), Reputation: 10),
        new("tuccar_ailesi", "Tüccar ailesinden", "background", 0, "Hesap kitap bilir: tüccar +5, ticaret ×1.03, ulema −2.",
            Opinion: O(("tuccarlar", 5), ("ulema", -2)), Modifiers: [("trade", 1.03)]),
        new("medrese", "Medrese kökenli kadı", "background", 0, "Şeriat ve hukuk: ulema +6, köylü +2.",
            Opinion: O(("ulema", 6), ("koyluler", 2))),
        new("sipahi", "Taşra sipahisi", "background", 0, "Toprağı tanır: hasat ×1.03, köylü +3, tüccar −2.",
            Opinion: O(("koyluler", 3), ("tuccarlar", -2)), Modifiers: [("harvest", 1.03)]),
        new("levent", "Donanmadan gelme", "background", 0, "Deniz adamı: korsan savunması ×1.15, Frenk konsolosları +2.",
            Opinion: O(("frenk_konsolosluklari", 2)), Modifiers: [("corsair_defense", 1.15)]),
    ];

    public static readonly Trait[] Traits =
    [
        new("comert", "Cömert", "trait", 1, "Bütün zümreler +2.", Opinion: AllEstates.ToDictionary(e => e, _ => 2)),
        new("dindar", "Dindar", "trait", 1, "Ulema +5, Frenk konsolosları −2.", Opinion: O(("ulema", 5), ("frenk_konsolosluklari", -2))),
        new("halk_adami", "Halk adamı", "trait", 1, "Köylü +4, loncalar +2.", Opinion: O(("koyluler", 4), ("loncalar", 2))),
        new("gozupek", "Gözüpek", "trait", 1, "Korsan savunması ×1.2, yeniçeri +3.", Opinion: O(("yeniceri", 3)), Modifiers: [("corsair_defense", 1.2)]),
        new("tuccar_dostu", "Tüccar dostu", "trait", 1, "Ticaret ×1.04, loncalar −2.", Opinion: O(("loncalar", -2)), Modifiers: [("trade", 1.04)]),
        new("diplomat", "Diplomat", "trait", 2, "Bütün ortaklarla duruş +5.", Stance: 5),
        new("hesapli", "Hesaplı", "trait", 2, "Valinin siyasi harcamaları ×0.85.", Price: .85),
        new("isbilir", "İşbilir", "trait", 2, "Gündem odakları %15 daha kısa sürer.", AgendaTime: .85),
    ];

    public static readonly Trait[] Flaws =
    [
        new("huysuz", "Huysuz", "flaw", -1, "Bütün zümreler −2.", Opinion: AllEstates.ToDictionary(e => e, _ => -2)),
        new("savurgan", "Savurgan", "flaw", -1, "Valinin siyasi harcamaları ×1.15.", Price: 1.15),
        new("kuskucu", "Kuşkucu", "flaw", -1, "Bütün ortaklarla duruş −5.", Stance: -5),
        new("rusvetci", "Rüşvetçi", "flaw", -1, "Tüccar +3, her yıl itibar −2.", Opinion: O(("tuccarlar", 3)), YearlyReputation: -2),
    ];

    // Earned in play, never bought.
    public static readonly Trait[] Earned =
    [
        new("sozunun_eri", "Sözünün eri", "earned", 0, "Göreve başlarken verdiği sözü tuttu: bütün zümreler +1.",
            Opinion: AllEstates.ToDictionary(e => e, _ => 1)),
        new("savas_gazisi", "Savaş gazisi", "earned", 0, "Girit Savaşı'nda donanma bedelini en az 5 kez hazineden ödedi: yeniçeri +4, itibar +3.",
            Opinion: O(("yeniceri", 4)), Reputation: 3),
        new("zeki", "Zeki", "earned", 0, "Çocukken zekâsıyla öne çıktı: gündem odakları %10 daha kısa sürer.", AgendaTime: .9),
        new("arabulucu", "Arabulucu", "earned", 0, "Esnaf ile tüccarı en az 5 kez uzlaştırdı: loncalar +2, tüccar +2.",
            Opinion: O(("loncalar", 2), ("tuccarlar", 2))),
    ];

    public static IEnumerable<Trait> Catalogue => Backgrounds.Concat(Traits).Concat(Flaws).Concat(Earned);
    public static Trait Get(string id) => Catalogue.FirstOrDefault(t => t.Id == id) ?? throw new InvalidOperationException("Böyle bir özellik yok.");

    public bool Enabled { get; set; }
    public bool Locked { get; set; }
    public string Name { get; set; } = "";
    public string Background { get; set; } = "";
    public List<string> Picks { get; set; } = [];
    public List<string> Gained { get; set; } = [];
    public string Faith { get; set; } = "";
    public bool Exposed { get; set; }
    public int Mediations { get; set; }
    public int Age { get; set; }
    public int SetupUntil { get; set; } = SetupWeeks;
    public string Succession { get; set; } = "";   // "" first governor, "pending", "ogul", "atama"
    public int Generation { get; set; }
    public int WarPaidAtStart { get; set; }
    public SimRandom Fate { get; set; } = new(1);
    public List<string> Line { get; set; } = [];
    public int LastYearlyWeek { get; set; }

    private IEnumerable<Trait> Active => !Enabled || !Locked ? [] :
        (Background == "" ? Picks : Picks.Prepend(Background)).Concat(Gained).Select(Get);

    public int BudgetNow => Succession == "ogul" ? HeirBudget : Budget;
    public int PointsLeft => BudgetNow - Picks.Sum(id => Get(id).Points);
    public bool Has(string id) => Active.Any(t => t.Id == id);

    // ---- creation --------------------------------------------------------------------------
    public string? Blocker(SimState s, string action, string id = "")
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return "Vali oluşturma bu oyunda kapalı.";
        if (Locked) return "Vali zaten göreve başladı.";
        if (s.Week >= SetupUntil) return Generation == 0 ? "Vali yalnız ilk ay içinde oluşturulabilir." : "Halef seçme süresi doldu.";
        switch (action)
        {
            case "background":
                return Backgrounds.Any(b => b.Id == id) ? null : "Böyle bir köken yok.";
            case "add":
                var t = Traits.Concat(Flaws).FirstOrDefault(x => x.Id == id);
                if (t is null) return "Seçilebilir bir özellik değil.";
                if (Picks.Contains(id)) return "Bu özellik zaten seçili.";
                if (t.Kind == "flaw" && Picks.Count(p => Get(p).Kind == "flaw") >= MaxFlaws) return $"En çok {MaxFlaws} kusur seçilebilir.";
                return PointsLeft - t.Points < 0 ? $"Puan yetersiz: {PointsLeft} puan kaldı." : null;
            case "remove":
                if (!Picks.Contains(id)) return "Bu özellik seçili değil.";
                return Get(id).Kind == "flaw" && PointsLeft + Get(id).Points < 0 ? "Önce kusurun karşıladığı özelliği çıkar." : null;
            case "faith":
                return Religion.Choice(id) is { } f && Religion.MayHoldOffice(s, f.Faith) ? null : Religion.Refusal(s, id);
            case "heir":
                if (Generation == 0) return "Halef yalnız vali öldüğünde seçilir.";
                if (id == "atama") return null;
                if (!id.StartsWith("ogul")) return "Halef oğul ya da İstanbul ataması olabilir.";
                // POL-59: with a recorded family the heir is one of the dead governor's grown sons.
                if (s.Household.Head != 0)
                {
                    var sons = s.Household.Sons(s, s.Household.Head).ToList();
                    if (sons.Count == 0) return "Ölen valinin yetişkin oğlu yok.";
                    return id == "ogul" || sons.Any(x => id == $"ogul:{x.Id}") ? null : "Bu oğul halef olamaz.";
                }
                if (id != "ogul") return "Halef oğul ya da İstanbul ataması olabilir.";
                return ParentAge >= HeirMinParentAge ? null : $"Ölen valinin yetişkin oğlu yok (en az {HeirMinParentAge} yaşında ölmeli).";
            case "name":
                return id.Trim().Length is > 0 and <= MaxNameLength ? null : $"İsim 1–{MaxNameLength} harf olmalı.";
            case "confirm":
                if (Background == "") return "Önce bir köken seç.";
                return PointsLeft < 0 ? "Puan aşıldı." : null;
            default:
                return "Geçersiz işlem.";
        }
    }

    public void Edit(SimState s, string action, string id)
    {
        if (Blocker(s, action, id) is string reason) throw new InvalidOperationException(reason);
        switch (action)
        {
            case "background": Background = id; break;
            case "add": Picks.Add(id); break;
            case "remove": Picks.Remove(id); break;
            case "name": Name = id.Trim(); break;
            case "faith": Faith = id; break;
            case "heir":
                Succession = id == "atama" ? "atama" : "ogul";
                Heir = 0;
                if (Succession == "ogul" && s.Household.Head != 0)
                {
                    var son = id == "ogul" ? s.Household.Sons(s, s.Household.Head).First() : s.Household.Get(int.Parse(id[5..]))!;
                    Heir = son.Id;
                    Name = son.Name;
                    if (son.Education != "") Background = son.Education;
                }
                while (PointsLeft < 0) Picks.RemoveAt(Picks.Count - 1);
                break;
            case "confirm":
                Lock(s);
                break;
        }
    }

    public int ParentAge { get; set; }
    public int Heir { get; set; }   // POL-59: the son chosen from the family record, 0 if none

    private void Lock(SimState s)
    {
        Locked = true;
        LastYearlyWeek = s.Week;
        if (Name == "") Name = Generation == 0 ? $"{s.Defs.City.Name} Valisi" : $"{s.Defs.City.Name} Valisi ({Generation + 1}.)";
        if (Faith == "") Faith = s.CityId == CityProfiles.Beijing ? "uc_ogreti" : s.CityId == CityProfiles.Osaka ? "buda_kami" : "sunni";
        if (Generation == 0) Fate = new(s.Random.State ^ 0x5eed_9071UL);   // seeded once, never draws from s.Random
        if (Succession == "pending") Succession = "atama";
        Age = Succession switch
        {
            "ogul" when s.Household.Get(Heir) is { } son => son.Age(s.Year),
            "ogul" => Math.Max(MinAge, ParentAge - HeirGap),
            "atama" => AppointedAge,
            _ => StartAge.GetValueOrDefault(Background, 35),
        };
        WarPaidAtStart = s.War.Paid;
        if (Generation > 0) s.Household.Succeeded(s, Succession == "ogul" && Heir != 0);
        s.Household.TakeOffice(s, this, Succession == "ogul" ? Heir : 0);
        if (Succession == "ogul") s.Reputation = Math.Clamp(s.Reputation + HeirReputation, 0, 100);
        foreach (var t in Active) Gain(s, t);
        Renew(s);
        s.Notify($"{Name} ({Age} yaşında) göreve başladı: {string.Join(", ", Active.Select(t => t.Title))}.");
    }

    // A dead governor leaves the office open for SetupWeeks; the player builds the successor
    // with the same commands. If nobody does, Istanbul appoints one at random.
    // POL-59: illness in the family record can end the governor too (cause in the notice).
    public void Die(SimState s, string cause = "")
    {
        Line.Add($"{Name} ({1600 + (s.Week + 1) / 52 - Age}–{1600 + (s.Week + 1) / 52})");
        s.Household.Bury(s);
        s.Notify($"{Name} {Age} yaşında {(cause == "" ? "" : cause + " ")}öldü. Halef için {SetupWeeks} hafta var: oğlu ya da İstanbul'un ataması.");
        s.Reputation = Math.Clamp(s.Reputation + DeathReputation, 0, 100);
        ParentAge = Age;
        Generation++;
        Locked = false; Succession = "pending"; SetupUntil = s.Week + 1 + SetupWeeks;
        Name = ""; Background = ""; Picks = []; Gained = []; Mediations = 0; Exposed = false; Heir = 0;
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("governor:"));
        TermEnd.Succession(s, SetupUntil);
    }

    private void Appoint(SimState s)
    {
        Background = Backgrounds[(int)(Fate.NextDouble() * Backgrounds.Length)].Id;
        var cheap = Traits.Where(t => t.Points == 1).ToArray();
        Picks = [cheap[(int)(Fate.NextDouble() * cheap.Length)].Id];
        Succession = "atama";
        Lock(s);
    }

    // A trait's one-time reputation is paid when it starts to count, never again.
    private static void Gain(SimState s, Trait t)
    {
        if (t.Reputation != 0) s.Reputation = Math.Clamp(s.Reputation + t.Reputation, 0, 100);
    }

    // ---- effects ---------------------------------------------------------------------------
    // The catalogue names the estates of Izmir; in another city the estate that takes the same part answers.
    public int Opinion(SimState s, string estate)
    {
        var parts = s.Works.Enabled ? s.Works.PartsOf(estate).Append(estate).Distinct().ToArray() : [estate];
        return Active.Sum(t => parts.Sum(p => t.Opinion?.GetValueOrDefault(p) ?? 0)) + FaithOpinion(s, estate, parts);
    }

    private FaithChoice? Belief => Enabled && Locked ? Religion.Choice(Faith) : null;

    // How much of the city shares the governor's faith; a convert's birth community counts half.
    public double Acceptance(SimState s) => Belief is not { } b ? 0 :
        Religion.Share(s, b.Faith) + (b.Birth != b.Faith ? Religion.Share(s, b.Birth) / 2 : 0);

    private bool CommunityTies(SimState s) => Belief is { } b && b.Birth != b.Faith && Religion.Share(s, b.Birth) >= Religion.CommunityShare;

    private int FaithOpinion(SimState s, string estate, string[] parts)
    {
        if (Belief is not { } b) return 0;
        var v = b.Opinion?.GetValueOrDefault(estate) ?? 0;
        if (parts.Contains("koyluler"))
        {
            var a = Acceptance(s);
            v += a < Religion.LowAcceptance ? -2 : a >= Religion.HighAcceptance ? 2 : 0;
        }
        if (parts.Contains("tuccarlar") && CommunityTies(s)) v += 2;
        if (estate == "ulema" && Exposed) v -= Religion.ExposureUlema;
        return v;
    }

    // A convert keeps better cizye registers for the community he was born into (TaxSystem).
    public double CizyeFactor(SimState s, string millet) =>
        CommunityTies(s) && Religion.MilletFaith.GetValueOrDefault(millet) == Belief!.Birth ? Religion.ConvertCizye : 1;
    public int Stance => Active.Sum(t => t.Stance);
    public long Price(long cost) => (long)Math.Round(cost * Active.Aggregate(1.0, (f, t) => f * t.Price));
    public int AgendaWeeks(int weeks) => Math.Max(1, (int)Math.Round(weeks * Active.Aggregate(1.0, (f, t) => f * t.AgendaTime)));

    private void Renew(SimState s)
    {
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("governor:"));
        foreach (var t in Active)
            for (var i = 0; i < (t.Modifiers?.Length ?? 0); i++)
                s.Modifiers.Add(new() { Id = $"governor:{t.Id}:{i}", Target = t.Modifiers![i].Target, Multiplier = t.Modifiers[i].Multiplier, ExpiresWeek = s.Week + 2 });
        if (Belief is { Modifiers: { } fm })
            for (var i = 0; i < fm.Length; i++)
                s.Modifiers.Add(new() { Id = $"governor:faith:{i}", Target = fm[i].Target, Multiplier = fm[i].Multiplier, ExpiresWeek = s.Week + 2 });
    }

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return;
        if (!Locked)
        {
            if (Generation > 0 && s.Week + 1 >= SetupUntil) Appoint(s);
            return;
        }
        Renew(s);
        s.Household.Weekly(s);
        if (!Locked) return;
        if (s.Week + 1 - LastYearlyWeek >= 52)
        {
            LastYearlyWeek = s.Week + 1;
            var drift = Active.Sum(t => t.YearlyReputation);
            if (drift != 0) s.Reputation = Math.Clamp(s.Reputation + drift, 0, 100);
            Age++;
            if (Fate.NextDouble() < DeathChance(Age)) { Die(s); return; }
            s.Household.Yearly(s);
            if (!Locked) return;
            // Only a hidden heretic draws from the shared random stream, so other runs are unchanged.
            if (Belief?.Faith is string f && Religion.Status(s, f) == Religion.Heretic && !Exposed && s.Random.NextDouble() < Religion.ExposureRisk)
            {
                Exposed = true;
                s.Reputation = Math.Clamp(s.Reputation - Religion.ExposureReputation, 0, 100);
                s.Notify($"{Name} valinin Kızılbaş olduğu ortaya çıktı: itibar −{Religion.ExposureReputation}, ulema kalıcı −{Religion.ExposureUlema}.");
            }
        }
        if (Generation == 0 && s.Pledge.Result == "kept") Earn(s, "sozunun_eri");
        if (s.War.Paid - WarPaidAtStart >= 5) Earn(s, "savas_gazisi");
        if (Mediations >= 5) Earn(s, "arabulucu");
    }

    private void Earn(SimState s, string id)
    {
        if (Gained.Contains(id)) return;
        Gained.Add(id);
        var t = Get(id);
        Gain(s, t);
        s.Notify($"{Name} yeni bir sıfat kazandı: {t.Title}. {t.Summary}");
    }
}
