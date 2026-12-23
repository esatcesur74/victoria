using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Lisbon in 1600: a capital without its king. Since 1581 the kings of Spain wear the crown of Portugal and
// rule through viceroys at the Ribeira palace; the city council (Senado da Câmara) governs beside them, with
// four procurators of the craft guilds' House of Twenty-Four in it. The anchors are historical (plague
// 1598-1602, the general pardon 1605, the blockade 1606, the juiz do povo 1620, Bahia 1624, the first of
// December 1640, the Brazil Company 1649, Blake off the Tagus 1650, the pragmatics of 1677, the gold of Minas
// 1699); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Lisbon = "lisbon_1600";

    private static EstateDef[] LisbonEstates() =>
    [
        E("camara", "Senado da Câmara ve saray görevlileri", 2000, ["low_bread_price"], ["high_tithe"], ("order", .15)),
        E("contratadores", "Sözleşmeli tüccarlar", 1400, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("mesteres", "Yirmi Dörtler Meclisi", 900, ["guild_protection"], ["guild_competition"], ("production", .03)),
        E("igreja", "Başpiskopos ve Engizisyon", 1200, ["low_bread_price"], ["free_exports"], ("order", .05)),
        E("ribeira", "Ribeira tersanesi ve denizciler", 800, ["wages_paid_on_time"], ["coin_debasement"], ("corsair_defense", .25)),
    ];

    private static Focus[] LisbonTree() =>
    [
        new("tejo_rihtim", "tejo", "Ribeira rıhtımını onar", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("contratadores", 3), ("ribeira", 2))),
        new("tejo_brezilya", "tejo", "Brezilya şekerine ambar", 400, 26, ["tejo_rihtim"], [], [],
            [new("route:brazil", 1.08)], O(("contratadores", 4), ("mesteres", -2))),
        new("tejo_hindistan", "tejo", "Casa da Índia'ya sermaye", 600, 26, ["tejo_rihtim"], [], [],
            [new("route:india", 1.08)], O(("contratadores", 4), ("camara", 2), ("mesteres", -2))),
        new("tejo_naus", "tejo", "Ribeira das Naus tersanesi", 700, 26, ["tejo_hindistan"], [], [],
            [new("route:india", 1.05), new("corsair_defense", 1.05)], O(("ribeira", 5), ("contratadores", 2))),
        new("tejo_kapi", "tejo", "Okyanusun kapısı", 1200, 52, ["tejo_brezilya", "tejo_naus"], [], [],
            [new("trade", 1.07)], O(("contratadores", 6), ("mesteres", -4), ("igreja", -3)), FromYear: 1620, Capstone: true),
        new("rakip_eskort", "rakip", "Felemenk korsanlarına karşı eskort", 300, 26, ["tejo_rihtim"], [], [],
            [new("corsair_defense", 1.05)], O(("ribeira", 3), ("contratadores", 2)), Stance: O(("amsterdam", -6))),
        new("bandeira_rua_nova", "bandeira", "Rua Nova dükkânları", 400, 26, [], [], [],
            [new("production:silk_cloth", 1.08)], O(("mesteres", 4), ("contratadores", -2))),
        new("bandeira_sabun", "bandeira", "Kraliyet sabunhanesi", 300, 26, ["bandeira_rua_nova"], [], [],
            [new("production:soap", 1.08)], O(("mesteres", 4), ("contratadores", -2))),
        new("bandeira_cini", "bandeira", "Azulejo ocakları", 400, 26, ["bandeira_rua_nova"], [], [],
            [new("production:pottery", 1.10)], O(("mesteres", 3), ("igreja", 2))),
        new("bandeira_yag", "bandeira", "Zeytinyağı değirmenleri", 400, 26, ["bandeira_sabun"], [], [],
            [new("production:olive_oil", 1.06)], O(("mesteres", 2), ("camara", 2))),
        new("bandeira_yun", "bandeira", "Yünlü dokumacılara tezgâh", 500, 26, ["bandeira_sabun"], [], [],
            [new("production:aba", 1.10)], O(("mesteres", 4), ("contratadores", -3)), FromYear: 1675, Stance: O(("london", -4))),
        new("bandeira_meclis", "bandeira", "Halkın yargıcı", 1200, 52, ["bandeira_sabun"], ["bandeira_cini", "bandeira_yag", "bandeira_yun"], [],
            [new("production", 1.06)], O(("mesteres", 6), ("camara", -3)), FromYear: 1620, Capstone: true),
        new("senado_hastane", "senado", "Todos-os-Santos Hastanesi", 300, 13, [], [], [],
            [], O(("igreja", 4), ("ribeira", 2)), Reputation: 2),
        new("senado_bugday", "senado", "Terreiro do Trigo'da tahıl stoku", 700, 26, ["senado_hastane"], [], [],
            [], O(("ribeira", 4), ("camara", 2)), Reputation: 3),
        new("senado_engizisyon", "senado", "Kutsal Ofis'e yol ver", 300, 26, ["senado_hastane"], [], ["senado_af"],
            [], O(("igreja", 6), ("contratadores", -6))),
        new("senado_af", "senado", "Yeni Hristiyanları kolla", 300, 26, ["senado_hastane"], [], ["senado_engizisyon"],
            [new("trade", 1.03)], O(("contratadores", 5), ("igreja", -6))),
        new("senado_boluk", "senado", "Mahalle bölüklerini talim ettir", 500, 26, ["senado_hastane"], [], [],
            [new("corsair_defense", 1.10)], O(("mesteres", 3), ("camara", 2))),
        new("senado_baskent", "senado", "Başkentin hakları", 1200, 52, ["senado_boluk"], ["senado_engizisyon", "senado_af"], [],
            [], O(("camara", 6), ("igreja", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_veba", "donem", "Vebaya karşı kapıları tut", 300, 13, [], [], [],
            [new("trade", .97)], O(("ribeira", 3), ("igreja", 2), ("contratadores", -2)), Reputation: 3, FromYear: 1600, ToYear: 1602),
        new("donem_giris", "donem", "Kralın girişine zafer takları", 600, 13, [], [], [],
            [], O(("camara", 5), ("mesteres", 3), ("ribeira", -2)), Reputation: 4, FromYear: 1619, ToYear: 1619),
        new("donem_tabya", "donem", "Restorasyon için yeni tabyalar", 700, 26, [], [], [],
            [new("corsair_defense", 1.10)], O(("camara", 3), ("mesteres", 3), ("contratadores", -2)), FromYear: 1641, ToYear: 1668),
        new("donem_kumpanya", "donem", "Brezilya Kumpanyası'na yazıl", 600, 26, [], [], [],
            [new("route:brazil", 1.08)], O(("contratadores", 5), ("igreja", -4)), FromYear: 1649, ToYear: 1657),
        new("donem_kumas", "donem", "Yerli kumaş kanununu uygula", 400, 26, [], [], [],
            [new("production:cloth", 1.10), new("route:london", .95)], O(("mesteres", 5), ("contratadores", -4)), FromYear: 1677, ToYear: 1690, Stance: O(("london", -4))),
        new("donem_altin", "donem", "Minas altınına darphane", 800, 26, [], [], [],
            [new("trade", 1.05)], O(("camara", 4), ("contratadores", 3)), FromYear: 1699, ToYear: 1700),
    ];

    private static (string Name, WarEvent[] Events) LisbonWars() => ("Taç ve deniz savaşları",
    [
        new("levy", "Filo ve ordu için şehirden bedel isteniyor.",
            [1623, 1625, 1628, 1630, 1631, 1634, 1637, 1638, 1641, 1642, 1643, 1644, 1646, 1657, 1658, 1659, 1661, 1663, 1665], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Bayraklara ve tüccarlara sal", Reputation: 1, Opinion: [("mesteres", -5, 52), ("contratadores", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Sarayla pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Tejo kayıkçılarını donanmaya yaz", Reputation: 2,
                Opinion: [("ribeira", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
            new("elders", "Halkın yargıcıyla adil bölüştür", Reputation: 1,
                Opinion: [("mesteres", -2, 52), ("ribeira", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("blockade", "Felemenk donanması Portekiz kıyısında geziyor, filoları bekliyor.",
            [1606], 16, "hold",
        [
            new("hold", "Naus'u limanda tut", Opinion: [("contratadores", -4, 52)], Modifier: ("route:india", .92, 52)),
            new("escort", "Kalyonlarla yol aç (300)", Cost: 300, Reputation: 3, Opinion: [("ribeira", 3, 52), ("contratadores", 3, 52)]),
            new("night", "Küçük karavelleri gece çıkar", Reputation: 1, Opinion: [("ribeira", 2, 52)], Modifier: ("route:brazil", 1.03, 26), Requires: ["levent", "gozupek"]),
        ]),
        new("bahia", "Felemenkler Bahia'yı aldı. Şekerin gelmesi durdu, Lizbon'da filo donatılıyor.",
            [1624], 34, "join",
        [
            new("join", "Şehir adına bir kalyon donat (400)", Cost: 400, Reputation: 4, Opinion: [("contratadores", 4, 52), ("ribeira", 3, 52)]),
            new("prayers", "Dua ve alay düzenle", Reputation: -1, Opinion: [("igreja", 3, 52), ("contratadores", -4, 52)], Modifier: ("route:brazil", .92, 52)),
            new("lend", "Filoya faizle borç ver (+200)", Cost: -200, Reputation: -1, Opinion: [("contratadores", 2, 52), ("igreja", -2, 52)], Requires: ["tuccar_ailesi", "tuccar_dostu"]),
        ]),
        new("acclaim", "Kırk soylu Ribeira Sarayı'nı bastı. Bragança dükü IV. João adıyla kral ilan ediliyor.",
            [1640], 48, "acclaim",
        [
            new("acclaim", "Senado bayrağıyla yeni kralı ilan et", Reputation: 4, Opinion: [("mesteres", 5, 52), ("camara", 3, 52), ("igreja", 2, 52)]),
            new("vicereine", "Vekil Margarita'nın yanında dur", Reputation: -5, Opinion: [("camara", -3, 52), ("mesteres", -6, 52), ("contratadores", 2, 52)]),
            new("fetva", "Kapıları aç, meydanda düzeni ruhbanla koru", Reputation: 2, Opinion: [("igreja", 4, 52), ("mesteres", 2, 52)], Requires: ["dindar", "medrese", "halk_adami"]),
        ]),
        new("blake", "Prens Rupert limana sığındı. Amiral Blake nehir ağzında Brezilya filosunu bekliyor.",
            [1650], 14, "shelter",
        [
            new("shelter", "Rupert'i koru", Reputation: 1, Opinion: [("ribeira", 2, 52), ("contratadores", -5, 52)], Modifier: ("route:brazil", .85, 52), Influence: ("london", -10)),
            new("expel", "Rupert'in gitmesini iste", Reputation: -1, Opinion: [("contratadores", 4, 52), ("camara", -3, 52)], Influence: ("london", 4)),
            new("treaty", "Londra'yla antlaşma görüşmesi aç", Reputation: 2, Opinion: [("contratadores", 4, 52)], Modifier: ("route:london", 1.05, 52), Requires: ["diplomat"]),
        ]),
    ]);

    private static Rival LisbonRival() => new("amsterdam", "Amsterdam", ["india", "brazil", "sub_saharan"], new()
    {
        ["tejo_rihtim"] = -3, ["tejo_brezilya"] = -4, ["tejo_hindistan"] = -4, ["tejo_kapi"] = -6, ["rakip_eskort"] = -10, ["senado_af"] = -4,
        ["senado_engizisyon"] = 4, ["bandeira_sabun"] = 2, ["bandeira_yun"] = 2,
    });

    private static EventChains.Chain[] LisbonChains() =>
    [
        // He was a Calabrian who knew no Portuguese. Venice let him go in December 1600; Spain hanged him in 1603.
        new("sebastiao", "Gizli kral", 1601, 1601, NextWeeks: 26, OutcomeWeeks: 40, Stages:
        [
            new("letters", "Venedik'te bir adam Kral Sebastião olduğunu söylüyor: Fas'ta ölmemiş, yirmi yıl tövbe etmiş. Mektupları Lizbon'da elden ele geziyor.",
                [new("burn", "Mektupları Rossio'da yak", Reputation: 3, Moods: [("mesteres", -4, 52), ("camara", 2, 52)]),
                 new("envoy", "Yüzünü bilen birini yolla (300)", Cost: 300, Moods: [("igreja", 3, 52), ("mesteres", 2, 52)]),
                 new("listen", "Bırak okusunlar", Reputation: -4, Moods: [("mesteres", 5, 104), ("ribeira", 3, 52), ("contratadores", -2, 52)])], "burn"),
            new("friar", "Adam İspanya'nın eline geçti. Onun için yazan rahip Alfama'da saklanıyor, saray onu istiyor.",
                [new("give", "Rahibi ver", Reputation: 2, Moods: [("igreja", -5, 52), ("mesteres", -3, 52)]),
                 new("boat", "Gece bir karavele bindir (400)", Cost: 400, Moods: [("igreja", 4, 52), ("ribeira", 2, 52)]),
                 new("cloister", "Manastır kapısında dur", Reputation: -2, Moods: [("igreja", 3, 52), ("camara", -2, 52)])], "give"),
        ], Results:
        [
            R("Tacir onu tanımadı, şehir de sustu. Saray bunu unutmadı.", [("letters", "envoy"), ("friar", "give")], reputation: 4, moods: [("camara", 3, 104)]),
            R("Sisli sabahlarda insanlar hâlâ rıhtıma iniyor. Kral dönmedi ama beklemek vergiden ucuz.", [("letters", "listen")], reputation: -2, moods: [("mesteres", 4, 104), ("camara", -3, 104)]),
            R("Kürekte bir adam öldü, bir efsane kaldı.", [], reputation: 1),
        ]),
        new("af", "Genel af", 1604, 1605, NextWeeks: 26, OutcomeWeeks: 26, Stages:
        [
            new("plea", "Yeni Hristiyanlar, Engizisyon'un tutuklularına genel af için krala büyük bir para öneriyor.",
                [new("support", "Dilekçeyi destekle", Moods: [("contratadores", 6, 52), ("igreja", -5, 52)]),
                 new("oppose", "Engizisyon'un yanında dur", Moods: [("igreja", 5, 52), ("contratadores", -5, 52)])], "oppose"),
            new("gates", "Af okundu. Estaus Sarayı'nın zindanları açılıyor, Rossio'da kalabalık toplanıyor.",
                [new("guard", "Çıkanları bölüklerle koru", Reputation: 2, Moods: [("contratadores", 3, 52), ("mesteres", -2, 52)]),
                 new("leave", "Kalabalığa karışma", Reputation: -2, Moods: [("contratadores", -4, 52), ("igreja", 1, 52)])], "leave"),
        ], Results:
        [
            R("Aileler evlerine döndü, sermaye Lizbon'da kaldı.", [("plea", "support"), ("gates", "guard")], reputation: 3, route: ("brazil", 1.06, 52)),
            R("Birçok tüccar hanesi parasını alıp Amsterdam'a ve Hamburg'a göçtü.", [("plea", "oppose"), ("gates", "leave")], reputation: -2, route: ("amsterdam", .95, 104)),
            R("Af uygulandı ama güven geri gelmedi.", []),
        ]),
        new("kumpanya", "Brezilya Kumpanyası", 1649, 1650, NextWeeks: 39, OutcomeWeeks: 52, Stages:
        [
            new("charter", "Peder António Vieira, sermayesine el konulmayacak Yeni Hristiyanlarla bir Brezilya Kumpanyası öneriyor.",
                [new("support", "Kumpanyayı destekle", Moods: [("contratadores", 6, 52), ("igreja", -6, 52)]),
                 new("oppose", "Şarap, un, yağ ve morina tekeline karşı çık", Moods: [("mesteres", 4, 52), ("igreja", 3, 52), ("contratadores", -4, 52)])], "support"),
            new("convoy", "İlk konvoyun eskortu zayıf. Şeker filosu beklesin mi?",
                [new("wait", "Kalyonlar hazır olana kadar beklet", Moods: [("contratadores", -2, 52), ("ribeira", 2, 52)]),
                 new("sail", "Hemen yola çıkar", Moods: [("contratadores", 2, 52), ("ribeira", -3, 52)])], "sail"),
        ], Results:
        [
            R("Konvoylar düzene girdi; şeker yeniden vaktinde geliyor.", [("charter", "support"), ("convoy", "wait")], reputation: 3, route: ("brazil", 1.10, 104)),
            R("Filo eksik döndü ama Kumpanya ayakta kaldı.", [("charter", "support")], route: ("brazil", 1.03, 52)),
            R("Kumpanya yarım sermayeyle kuruldu; tek başına giden karaveller korsanlara yem oluyor.", [], reputation: -1, route: ("brazil", .93, 52)),
        ]),
    ];
}
