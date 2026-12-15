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
    public const int Budget = 3, MaxFlaws = 1, SetupWeeks = 4, MaxNameLength = 40;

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
    public int LastYearlyWeek { get; set; }

    private IEnumerable<Trait> Active => !Enabled || !Locked ? [] :
        (Background == "" ? Picks : Picks.Prepend(Background)).Concat(Gained).Select(Get);

    public int PointsLeft => Budget - Picks.Sum(id => Get(id).Points);
    public bool Has(string id) => Active.Any(t => t.Id == id);

    // ---- creation --------------------------------------------------------------------------
    public string? Blocker(SimState s, string action, string id = "")
    {
        if (!Enabled || !s.Features.Politics || s.GameOver) return "Vali oluşturma bu oyunda kapalı.";
        if (Locked) return "Vali zaten göreve başladı.";
        if (s.Week >= SetupWeeks) return "Vali yalnız ilk ay içinde oluşturulabilir.";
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
            case "confirm":
                Locked = true;
                LastYearlyWeek = s.Week;
                if (Name == "") Name = "İzmir Valisi";
                if (Faith == "") Faith = "sunni";
                foreach (var t in Active) Gain(s, t);
                Renew(s);
                s.Notify($"{Name} göreve başladı: {string.Join(", ", Active.Select(t => t.Title))}.");
                break;
        }
    }

    // A trait's one-time reputation is paid when it starts to count, never again.
    private static void Gain(SimState s, Trait t)
    {
        if (t.Reputation != 0) s.Reputation = Math.Clamp(s.Reputation + t.Reputation, 0, 100);
    }

    // ---- effects ---------------------------------------------------------------------------
    public int Opinion(SimState s, string estate) =>
        Active.Sum(t => t.Opinion?.GetValueOrDefault(estate) ?? 0) + FaithOpinion(s, estate);

    private FaithChoice? Belief => Enabled && Locked ? Religion.Choice(Faith) : null;

    // How much of the city shares the governor's faith; a convert's birth community counts half.
    public double Acceptance(SimState s) => Belief is not { } b ? 0 :
        Religion.Share(s, b.Faith) + (b.Birth != b.Faith ? Religion.Share(s, b.Birth) / 2 : 0);

    private bool CommunityTies(SimState s) => Belief is { } b && b.Birth != b.Faith && Religion.Share(s, b.Birth) >= Religion.CommunityShare;

    private int FaithOpinion(SimState s, string estate)
    {
        if (Belief is not { } b) return 0;
        var v = b.Opinion?.GetValueOrDefault(estate) ?? 0;
        if (estate == "koyluler")
        {
            var a = Acceptance(s);
            v += a < Religion.LowAcceptance ? -2 : a >= Religion.HighAcceptance ? 2 : 0;
        }
        if (estate == "tuccarlar" && CommunityTies(s)) v += 2;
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
        if (!Enabled || !Locked || !s.Features.Politics || s.GameOver) return;
        Renew(s);
        if (s.Week + 1 - LastYearlyWeek >= 52)
        {
            LastYearlyWeek = s.Week + 1;
            var drift = Active.Sum(t => t.YearlyReputation);
            if (drift != 0) s.Reputation = Math.Clamp(s.Reputation + drift, 0, 100);
            // Only a hidden heretic draws from the shared random stream, so other runs are unchanged.
            if (Belief?.Faith is string f && Religion.Status(s, f) == Religion.Heretic && !Exposed && s.Random.NextDouble() < Religion.ExposureRisk)
            {
                Exposed = true;
                s.Reputation = Math.Clamp(s.Reputation - Religion.ExposureReputation, 0, 100);
                s.Notify($"{Name} valinin Kızılbaş olduğu ortaya çıktı: itibar −{Religion.ExposureReputation}, ulema kalıcı −{Religion.ExposureUlema}.");
            }
        }
        if (s.Pledge.Result == "kept") Earn(s, "sozunun_eri");
        if (s.War.Paid >= 5) Earn(s, "savas_gazisi");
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
