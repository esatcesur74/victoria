using Sim.Core;

namespace Sim.Politics;

// Faith and how a country and a city receive it. Three layers, each used once:
//  1. Country: every jurisdiction ranks each faith (state / zimmi / müstemin / heretic).
//     The rank decides who may hold office and who pays the head tax. In the Ottoman table the
//     zimmi faiths are exactly the millets with pays_cizye in data/millets.json (a test checks it).
//  2. City: the share of the population (pops weighted by size) that shares the governor's
//     faith or birth community gives local acceptance.
//  3. Governor: the faith chosen at creation adds estate opinion, route modifiers and, for a
//     convert, a better cizye register for his birth community.
// Ranks follow Ottoman practice; every number is a game-balance assumption (docs/politics/KARAKTER.md).
public sealed record Faith(string Id, string Title, string Group);

public sealed record FaithChoice(string Id, string Title, string Faith, string Birth, string Summary,
    Dictionary<string, int>? Opinion = null, (string Target, double Multiplier)[]? Modifiers = null);

public static class Religion
{
    public const string State = "devlet", Zimmi = "zimmi", Mustemin = "mustemin", Heretic = "sapkin";
    public const double LowAcceptance = .5, HighAcceptance = .75, CommunityShare = .2, ConvertCizye = 1.10;
    public const double ExposureRisk = .05;
    public const int ExposureReputation = 15, ExposureUlema = 10;

    public static readonly Faith[] Faiths =
    [
        new("sunni", "Sünni İslam", "islam"),
        new("alevi", "Kızılbaş (Alevî)", "islam"),
        new("ortodoks", "Ortodoks Hristiyan", "hristiyan"),
        new("gregoryen", "Ermeni Gregoryen", "hristiyan"),
        new("katolik", "Katolik", "hristiyan"),
        new("yahudi", "Yahudi", "yahudi"),
        new("reformist", "Reformcu Protestan", "hristiyan"),
        new("anglikan", "İngiltere Kilisesi", "hristiyan"),
        new("sii", "On İki İmam Şiîliği", "islam"),
        new("uc_ogreti", "Üç öğreti (Konfüçyüs, Buda, Tao)", "cin"),
        new("buda_kami", "Buda ve kamiler", "japon"),
    ];

    // Millet → faith. Frenk merchants are Catholic or Protestant; Catholic stands for both here.
    public static readonly Dictionary<string, string> MilletFaith = new()
    {
        ["muslim"] = "sunni", ["rum"] = "ortodoks", ["ermeni"] = "gregoryen", ["yahudi"] = "yahudi", ["frenk"] = "katolik",
    };

    public static readonly Dictionary<string, Dictionary<string, string>> Countries = new()
    {
        ["ottoman"] = new()
        {
            ["sunni"] = State, ["alevi"] = Heretic,
            ["ortodoks"] = Zimmi, ["gregoryen"] = Zimmi, ["yahudi"] = Zimmi,
            ["katolik"] = Mustemin,
        },
        ["venetian"] = new() { ["katolik"] = State },
        ["dutch"] = new() { ["reformist"] = State },
        ["english"] = new() { ["anglikan"] = State },
        ["portuguese"] = new() { ["katolik"] = State },
        ["castilian"] = new() { ["katolik"] = State },
        ["french"] = new() { ["katolik"] = State },
        ["safavid"] = new() { ["sii"] = State },
        ["mughal"] = new() { ["sunni"] = State },
        // Muslims commanded Ming armies and passed the examinations, so their faith bars nobody from office.
        ["chinese"] = new() { ["uc_ogreti"] = State, ["sunni"] = State },
        ["japanese"] = new() { ["buda_kami"] = State },
        ["moroccan"] = new() { ["sunni"] = State },
    };

    // Outside the Ottoman lands the same millet stands for the people of that land.
    private static readonly Dictionary<(string Jurisdiction, string Millet), string> LocalFaith = new()
    {
        [("dutch", "frenk")] = "reformist", [("english", "frenk")] = "anglikan", [("safavid", "muslim")] = "sii", [("chinese", "frenk")] = "uc_ogreti", [("japanese", "frenk")] = "buda_kami",
    };

    public static string? FaithOf(SimState s, string millet) =>
        LocalFaith.GetValueOrDefault((s.Defs.City.Jurisdiction, millet)) ?? MilletFaith.GetValueOrDefault(millet);

    public static readonly Dictionary<string, string> StatusText = new()
    {
        [State] = "Devlet dini: makam açık, cizye yok.",
        [Zimmi] = "Zimmî: korunur, cizye öder, askerî sınıfa ve valiliğe giremez.",
        [Mustemin] = "Müstemin: ahidname ile korunan yabancı; makam tutamaz.",
        [Heretic] = "Sapkın sayılır: ancak gizlenerek makam tutulur, ortaya çıkarsa ağır bedel.",
    };

    public static readonly FaithChoice[] Choices =
    [
        new("sunni", "Sünni Müslüman", "sunni", "sunni", "Devletin dini: ulema +2.", Opinion: new() { ["ulema"] = 2, ["sadr"] = 2, ["sankore"] = 2 }),
        new("muhtedi_rum", "Mühtedi (Rum asıllı)", "sunni", "ortodoks",
            "Sonradan Müslüman olmuş Rum: ulema −2, Venedik yolu ×1.03, Rum cemaati şehirde güçlüyse tüccar +2 ve Rum cizyesi ×1.10.",
            Opinion: new() { ["ulema"] = -2 }, Modifiers: [("route:venice", 1.03)]),
        new("muhtedi_ermeni", "Mühtedi (Ermeni asıllı)", "sunni", "gregoryen",
            "Sonradan Müslüman olmuş Ermeni: ulema −2, İran ve Çin yolları ×1.03, Ermeni cemaati güçlüyse tüccar +2 ve Ermeni cizyesi ×1.10.",
            Opinion: new() { ["ulema"] = -2 }, Modifiers: [("route:persia", 1.03), ("route:china", 1.03)]),
        new("muhtedi_yahudi", "Mühtedi (Yahudi asıllı)", "sunni", "yahudi",
            "Sonradan Müslüman olmuş Yahudi: ulema −2, tüccar +3, Yahudi cemaati güçlüyse ayrıca tüccar +2 ve Yahudi cizyesi ×1.10.",
            Opinion: new() { ["ulema"] = -2, ["tuccarlar"] = 3 }),
        new("alevi", "Gizli Kızılbaş", "alevi", "alevi",
            "Bektaşi ocağına yakın: yeniçeri +4, köylü +2, ulema −1. Her yıl %5 ihtimalle ortaya çıkar: itibar −15, ulema kalıcı −10.",
            Opinion: new() { ["yeniceri"] = 4, ["koyluler"] = 2, ["ulema"] = -1 }),
        // The faith of the state in the cities outside the Ottoman lands.
        new("katolik", "Katolik", "katolik", "katolik", "Devletin dini: kilise +2.", Opinion: new() { ["chiesa"] = 2, ["igreja"] = 2, ["iglesia"] = 2, ["sorbonne"] = 2, ["padroado"] = 2, ["frailes"] = 2, ["mitra"] = 2 }),
        new("reformist", "Reformcu Protestan", "reformist", "reformist", "Cumhuriyetin dini: vaizler +2.", Opinion: new() { ["predikanten"] = 2 }),
        new("anglikan", "İngiltere Kilisesi'nden", "anglikan", "anglikan", "Krallığın dini: ruhban +2.", Opinion: new() { ["ruhban"] = 2 }),
        new("sii", "On İki İmam Şiîsi", "sii", "sii", "Devletin dini: ulema +2.", Opinion: new() { ["sii_ulema"] = 2 }),
        new("uc_ogreti", "Üç öğreti", "uc_ogreti", "uc_ogreti", "Devletin töreni: bilginler +2.", Opinion: new() { ["hanlin"] = 2 }),
        new("buda_kami", "Buda ve kamiler", "buda_kami", "buda_kami", "Ülkenin dini: tapınaklar +2.", Opinion: new() { ["jiin"] = 2 }),
    ];

    public static Faith Get(string id) => Faiths.FirstOrDefault(f => f.Id == id) ?? throw new InvalidOperationException("Böyle bir din yok.");
    public static FaithChoice? Choice(string id) => Choices.FirstOrDefault(c => c.Id == id);

    public static string Status(SimState s, string faith) =>
        Countries.TryGetValue(s.Defs.City.Jurisdiction, out var table) && table.TryGetValue(faith, out var status) ? status : Mustemin;

    public static bool MayHoldOffice(SimState s, string faith) => Status(s, faith) is State or Heretic;

    // Share of the city's people whose millet follows the given faith.
    public static double Share(SimState s, string faith)
    {
        double all = 0, same = 0;
        foreach (var p in s.Pops)
        {
            all += p.Size;
            if (FaithOf(s, p.Millet) == faith) same += p.Size;
        }
        return all <= 0 ? 0 : same / all;
    }

    // Blocker text for a faith that is not offered as a choice: explains the country's rule.
    public static string Refusal(SimState s, string id)
    {
        if (Faiths.All(f => f.Id != id)) return "Böyle bir din seçeneği yok.";
        return $"{Get(id).Title}: {StatusText[Status(s, id)]} Bu kökenden gelen bir vali için mühtedi seçeneğini kullan.";
    }
}
