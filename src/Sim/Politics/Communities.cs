using Sim.Core;

namespace Sim.Politics;

// POL-62: religious communities ask for representation or for trade rights, and the law of the
// city decides which answers the governor may give. The same petition reads differently in each
// jurisdiction: a Jewish community may get a shop outside its quarter in İzmir, but not in
// Venice, where the Ghetto charter (condotta) limits it; a Catholic church may stand openly in
// İzmir's Frankish quarter under a consul, but in Amsterdam only as a hidden church.
// Historical frame (statuses below) follows the practice of each state around 1600–1650:
// Ottoman millet heads and capitulations, the Venetian Scuola dei Greci, Ghetto and Fondaco dei
// Turchi (1621), Dutch toleration with public worship for the Reformed church, the Armenian
// kalantar of New Julfa, Mughal mahajans and farmans. The weights, fees and timings are game
// assumptions.
public sealed class Communities
{
    public sealed record Community(string Id, string Name, string Status);
    public sealed record Roles(string? Faith, string Merchant, string? Guild);

    public const string Recognised = "taninan", Tolerated = "hosgorulen", Restricted = "kisitli", Foreign = "yabanci";
    public const string Representation = "temsil", Trade = "ticaret";
    public const int CheckWeeks = 13, AnswerWeeks = 8, EffectWeeks = 104, QuietWeeks = 52;
    public const double PetitionChance = .12;
    public const long GrantFee = 300, LimitedFee = 100;

    public static readonly Dictionary<string, Community[]> Table = new()
    {
        ["ottoman"] =
        [
            new("rum", "Rum cemaati", Recognised),
            new("ermeni", "Ermeni cemaati", Recognised),
            new("yahudi", "Yahudi cemaati", Recognised),
            new("frenk", "Frenk tüccarları", Foreign),
        ],
        ["venetian"] =
        [
            new("rum", "Rum cemaati (Scuola dei Greci)", Tolerated),
            new("yahudi", "Yahudi cemaati (Ghetto)", Restricted),
            new("osmanli", "Osmanlı tüccarları", Foreign),
            new("ermeni", "Ermeni cemaati", Tolerated),
        ],
        ["dutch"] =
        [
            new("katolik", "Katolikler", Restricted),
            new("yahudi", "Sefarad Yahudileri", Tolerated),
            new("lutherci", "Lutherciler", Tolerated),
        ],
        ["english"] =
        [
            new("katolik", "Katolikler", Restricted),
            new("fransiz", "Fransız ve Valon Protestanlar", Tolerated),
            new("hollandali", "Felemenk cemaati (Austin Friars)", Tolerated),
            new("puriten", "Püriten cemaatler", Restricted),
        ],
        ["castilian"] =
        [
            new("morisko", "Moriskolar", Restricted),
            new("yeni_hristiyan", "Yeni Hristiyanlar", Restricted),
            new("melekler", "Melekler Meryemi'nin siyah kardeşliği", Tolerated),
            new("alman", "Flaman ve Alman tüccarlar", Tolerated),
        ],
        ["french"] =
        [
            new("huguenot", "Huguenotlar", Restricted),
            new("flaman", "Flaman halı dokumacıları", Tolerated),
            new("italyan", "İtalyan bankerler ve ustalar", Tolerated),
            new("irlandali", "İrlandalı öğrenciler ve rahipler", Tolerated),
        ],
        ["portuguese"] =
        [
            new("yeni_hristiyan", "Yeni Hristiyanlar", Restricted),
            new("afrikali", "Mocambo Afrikalıları ve kardeşlikleri", Tolerated),
            new("alman", "Alman ve Flaman tüccarlar (São Bartolomeu)", Tolerated),
            new("ingiliz", "İngiliz tüccarları", Foreign),
        ],
        ["safavid"] =
        [
            new("ermeni", "Culfa Ermenileri", Recognised),
            new("yahudi", "Yahudi cemaati", Restricted),
            new("katolik", "Katolik misyonerler", Foreign),
            new("zerdust", "Zerdüştîler", Restricted),
        ],
        ["mughal"] =
        [
            new("banya", "Banya mahajanı", Recognised),
            new("parsi", "Parsiler", Tolerated),
            new("bohra", "Bohra cemaati", Recognised),
            new("avrupali", "Avrupa fabrikaları", Foreign),
        ],
        ["chinese"] =
        [
            new("hui", "Niujie'nin Hui Müslümanları", Recognised),
            new("lama", "Tibetli ve Moğol rahipler", Tolerated),
            new("cizvit_pekin", "Batı denizinden gelen Cizvitler", Foreign),
            new("beyaz_nilufer", "Beyaz Nilüfer tarikatı", Restricted),
        ],
        ["japanese"] =
        [
            new("honganji", "Hongan-ji cemaatleri", Recognised),
            new("koreli", "Koreli ustalar ve esirler", Tolerated),
            new("cinli", "Çinli tüccarlar", Foreign),
            new("kirishitan", "Kirishitanlar", Restricted),
        ],
        ["agra_1600"] =
        [
            new("jain", "Caynalar ve keşişleri", Recognised),
            new("khatri", "Khatri tüccarlar", Recognised),
            new("ermeni_agra", "Ermeni tüccarlar", Tolerated),
            new("cizvit", "Cizvitler ve kiliseleri", Foreign),
        ],
        ["mexico_1600"] =
        [
            new("nahua", "San Juan Tenochtitlan ve Santiago Tlatelolco", Recognised),
            new("siyah", "Siyah ve melez cemaatler", Restricted),
            new("yeni_hristiyan", "Portekizli yeni Hristiyanlar", Tolerated),
            new("manilali", "Manila gemisiyle gelen Asyalılar", Foreign),
        ],
        ["manila_1600"] =
        [
            new("tagalog", "Tondo'nun Tagalogları", Recognised),
            new("cinli", "Parián'ın Çinlileri", Restricted),
            new("japon", "Dilao'nun Japonları", Tolerated),
            new("borneo", "Borneolu denizciler", Foreign),
        ],
        ["moroccan"] =
        [
            new("tuareg", "Tuareg obaları", Tolerated),
            new("gadames", "Gadamesli tüccarlar", Foreign),
            new("fulbe", "Masina'nın Fulbe çobanları", Recognised),
            new("bagli", "Kraliyet çiftliklerinin bağlı aileleri", Restricted),
        ],
        ["malacca_1600"] =
        [
            new("keling", "Bendahara'nın Keling cemaati", Recognised),
            new("malay", "Temenggong'un Malayları", Tolerated),
            new("cinli", "Çinli tüccarlar", Tolerated),
            new("cava", "Upeh'in Cavalıları", Restricted),
        ],
    };

    public static readonly Dictionary<string, Roles> RolesBy = new()
    {
        ["ottoman"] = new("ulema", "tuccarlar", "loncalar"),
        ["venetian"] = new("chiesa", "mercanti", "arsenale"),
        ["dutch"] = new("predikanten", "tuccarlar", "loncalar"),
        ["english"] = new("ruhban", "tuccarlar", "loncalar"),
        ["castilian"] = new("iglesia", "cargadores", "gremios"),
        ["french"] = new("sorbonne", "merciers", "metiers"),
        ["portuguese"] = new("igreja", "contratadores", "mesteres"),
        ["safavid"] = new("sii_ulema", "kervan", "esnaf"),
        ["mughal"] = new(null, "tuccar", "dokumaci"),
        ["chinese"] = new("hanlin", "huiguan", "puhang"),
        ["japanese"] = new("jiin", "senba", "shokunin"),
        ["agra_1600"] = new("sadr", "mahajan", "karhane"),
        ["mexico_1600"] = new("mitra", "consulado", "agremiados"),
        ["manila_1600"] = new("frailes", "vecinos", "sangley"),
        ["moroccan"] = new("sankore", "tujjar", "hayyat"),
        ["malacca_1600"] = new("padroado", "quelins", "jaus"),
    };

    public static string Jurisdiction(SimState s) => s.Defs.City.Jurisdiction;
    public static Community[] Of(SimState s) => CityProfiles.Local(Table, s.Defs.City) ?? Table["ottoman"];
    public static Roles RolesOf(SimState s) => CityProfiles.Local(RolesBy, s.Defs.City) ?? RolesBy["ottoman"];

    // The law: why "grant" (or even "limited") is not open to this community here, or null.
    public static string? Law(string jurisdiction, Community c, string kind, string answer)
    {
        if (answer == "refuse") return null;
        return (jurisdiction, kind, c.Status, answer) switch
        {
            ("ottoman", Representation, Foreign, "grant") => "Müstemin tüccarları kendi başlarını değil konsoloslarını tanıtır: yalnız konsolos aracılığıyla (sınırlı).",
            ("venetian", Representation, Restricted, "grant") => "Ghetto'nun temsilcileri condotta ile sınırlıdır: yalnız massari'yi tanıyabilirsin (sınırlı).",
            ("venetian", Trade, Restricted, "grant") => "Condotta Yahudilerin Ghetto dışında dükkân açmasını yasaklar: yalnız Ghetto içinde izin (sınırlı).",
            ("dutch", Representation, Restricted, "grant") => "Açık ibadet yalnız Reform kilisesinin: Katolikler ancak gizli kilisede toplanır (sınırlı).",
            ("english", Representation, Restricted, "grant") => "Yasa yalnız İngiltere Kilisesi'nin ibadetini tanır: ancak göz yumulur (sınırlı).",
            ("castilian", Representation, Restricted, "grant") => "Kan temizliği tüzükleri vaftizli Yahudi ve Müslümanların torunlarına makam kapatır: ancak sınırlı temsil.",
            ("french", Representation, Restricted, "grant") => "Nantes Fermanı başkentte Protestan ibadetine izin vermez: tapınak ancak şehrin dışında olur (sınırlı).",
            ("chinese", Representation, Restricted, "grant") => "Ming yasası gizli tarikatları yasaklar: bu cemaate temsil ancak sınırlı olur.",
            ("japanese", Representation, Restricted, "grant") => "Hideyoshi'nin 1587 fermanı papazları kovar: Kirishitanlara ancak göz yumulur (sınırlı).",
            ("moroccan", Representation, Restricted, "grant") => "Askiaların çiftliklerinde çalışan bağlı aileler Paşa'nın malı sayılır: azat edilmeden ancak kendi başlarıyla anılırlar (sınırlı).",
            ("chinese", Representation, Foreign, "grant") => "Yabancılar ancak Törenler Bakanlığı'nın izniyle kalır: yalnız sınırlı izin.",
            ("portuguese", Representation, Restricted, "grant") when c.Id == "cava" => "Goa'daki kilise meclisi cami açılmasına izin vermez: Cavalılar ancak kendi başlarıyla anılır (sınırlı).",
            ("portuguese", Representation, Restricted, "grant") => "Kan temizliği tüzükleri Yeni Hristiyanlara makam kapatır: ancak sınırlı temsil.",
            ("portuguese", Representation, Foreign, "grant") => "Protestan ibadetine izin yok: tüccarları ancak konsolosları temsil eder (sınırlı).",
            ("safavid", Representation, Restricted, "grant") => "Şah yalnız Culfa'nın kalantarını tanır: bu cemaate ancak sınırlı temsil.",
            ("safavid", Representation, Foreign, "grant") => "Misyonerler ancak Şah'ın fermanıyla kalır: yalnız sınırlı izin.",
            _ => null,
        };
    }

    public sealed class Request
    {
        public int Id { get; set; }
        public string Community { get; set; } = "";
        public string Kind { get; set; } = "";
        public int Deadline { get; set; }
    }

    public sealed class Effect
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public sealed class Answered
    {
        public string Community { get; set; } = "";
        public string Kind { get; set; } = "";
        public string Answer { get; set; } = "";
        public int Week { get; set; }
    }

    public SimRandom Dice { get; set; } = new(13);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Request? Pending { get; set; }
    public List<Effect> Effects { get; set; } = [];
    public List<Answered> History { get; set; } = [];
    public int QuietUntil { get; set; }

    public int Opinion(int week, string estate) => Effects.Where(e => e.Estate == estate && week < e.Until).Sum(e => e.Amount);

    public Community Get(SimState s, string id) => Of(s).First(c => c.Id == id);

    public static string KindText(string kind) => kind == Representation
        ? "kendi temsilcisinin tanınmasını" : "mahallesi dışında dükkân ve depo açma iznini";

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0xc0117eUL); Seeded = true; }   // never draws from s.Random
        if (Pending is { } p) { if (s.Week + 1 >= p.Deadline) Answer(s, "refuse", quiet: true); return; }
        if (!s.Docket.Free(s) || (s.Week + 1) % CheckWeeks != 0 || s.Week < QuietUntil || Dice.NextDouble() >= PetitionChance) return;
        var all = Of(s);
        var c = all[(int)(Dice.NextDouble() * all.Length)];
        var kind = Dice.NextDouble() < .5 ? Representation : Trade;
        // Nobody asks twice for what was granted in full.
        if (History.Any(h => h.Community == c.Id && h.Kind == kind && h.Answer == "grant")) return;
        Pending = new() { Id = NextId++, Community = c.Id, Kind = kind, Deadline = s.Week + AnswerWeeks };
        s.Notify($"{c.Name} dilekçe verdi: {KindText(kind)} istiyor.");
    }

    // What each answer does, by estate role. Restricted communities provoke the faith estate more.
    public static (Dictionary<string, int> Opinion, long Fee) Outcome(SimState s, Community c, string kind, string answer)
    {
        var r = RolesOf(s);
        var o = new Dictionary<string, int>();
        void Add(string? estate, int amount) { if (estate != null && s.Estates.ContainsKey(estate)) o[estate] = o.GetValueOrDefault(estate) + amount; }
        var strict = c.Status is Restricted ? 1 : 0;
        long fee = 0;
        switch (answer)
        {
            case "grant":
                Add(r.Merchant, 3);
                Add(r.Faith, -2 - strict);
                if (kind == Trade) { Add(r.Guild, -2); fee = GrantFee; }
                break;
            case "limited":
                Add(r.Merchant, 1);
                Add(r.Faith, -strict);
                if (kind == Trade) fee = LimitedFee;
                break;
            default:
                Add(r.Merchant, -2);
                Add(r.Faith, 1);
                break;
        }
        return (o, fee);
    }

    // An answer that is neither yes nor no (Integration/Cases).
    public void Settle(SimState s)
    {
        var p = Pending!;
        Pending = null;
        History.Add(new() { Community = p.Community, Kind = p.Kind, Answer = "own", Week = s.Week });
        QuietUntil = s.Week + QuietWeeks;
    }

    public string? Blocker(SimState s, string answer)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Pending is not { } p) return "Bekleyen cemaat dilekçesi yok.";
        if (answer is not ("grant" or "limited" or "refuse")) return "Geçersiz yanıt.";
        return Law(Jurisdiction(s), Get(s, p.Community), p.Kind, answer);
    }

    public void Answer(SimState s, string answer, bool quiet = false)
    {
        if (!quiet && Blocker(s, answer) is { } why) throw new InvalidOperationException(why);
        var p = Pending!;
        Pending = null;
        var c = Get(s, p.Community);
        var (opinion, fee) = Outcome(s, c, p.Kind, answer);
        foreach (var (estate, amount) in opinion) Effects.Add(new() { Estate = estate, Amount = amount, Until = s.Week + EffectWeeks });
        if (fee > 0) s.AddTreasury(fee);
        History.Add(new() { Community = c.Id, Kind = p.Kind, Answer = answer, Week = s.Week });
        QuietUntil = s.Week + QuietWeeks;
        var word = answer switch { "grant" => "kabul edildi", "limited" => "sınırlı olarak kabul edildi", _ => quiet ? "yanıtsız kaldı" : "reddedildi" };
        s.Notify($"{c.Name} dilekçesi {word}" + (fee > 0 ? $"; cemaat {fee} akçe harç ödedi." : "."));
    }
}
