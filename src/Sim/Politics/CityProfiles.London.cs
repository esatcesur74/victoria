using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// London in 1600: a chartered city that governs itself through the Lord Mayor, the aldermen and the
// livery companies while the Crown sits upriver at Westminster. The anchors are historical (Blackwall
// yard 1607, New River 1613, Cockayne's project 1614-17, ship money 1634, Navigation Act 1651, the Great
// Fire 1666, the forfeited charter 1683, the Bank 1694); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string London = "london_1600";

    private static EstateDef[] LondonEstates() =>
    [
        E("aldermenler", "Lord Mayor ve aldermenler", 2000, ["free_exports"], ["high_tithe"], ("order", .15)),
        E("tuccarlar", "Ticaret kumpanyaları", 1500, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("loncalar", "Livery kumpanyaları", 1000, ["guild_protection"], ["guild_competition"], ("production", .03)),
        E("ruhban", "Piskopos ve ruhban", 700, ["low_bread_price"], ["free_exports"], ("order", .05)),
        E("ciraklar", "Çıraklar ve mahalle milisi", 700, ["low_bread_price"], ["high_tithe"], ("corsair_defense", .2)),
    ];

    private static Focus[] LondonTree() =>
    [
        new("thames_rihtim", "thames", "Resmî rıhtımları genişlet", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("tuccarlar", 3), ("ciraklar", -2))),
        new("thames_levant", "thames", "Levant Kumpanyası'nı kolla", 400, 26, ["thames_rihtim"], [], ["livery_boya"],
            [new("route:istanbul", 1.08)], O(("tuccarlar", 4), ("loncalar", -2)), Stance: O(("istanbul", 6))),
        new("thames_dogu", "thames", "Doğu Hindistan seferlerine sermaye", 600, 26, ["thames_rihtim"], [], [],
            [new("route:india", 1.08)], O(("tuccarlar", 5), ("aldermenler", 2), ("ruhban", -2)), FromYear: 1601),
        new("thames_blackwall", "thames", "Blackwall tersanesi", 700, 26, ["thames_dogu"], [], [],
            [new("route:india", 1.05), new("corsair_defense", 1.05)], O(("tuccarlar", 3), ("loncalar", 2)), FromYear: 1607),
        new("thames_antrepo", "thames", "Dünyanın antreposu", 1200, 52, ["thames_levant", "thames_blackwall"], [], [],
            [new("trade", 1.07)], O(("tuccarlar", 6), ("loncalar", -4), ("ruhban", -3)), FromYear: 1620, Capstone: true),
        new("rakip_ringa", "rakip", "Felemenk ringasına karşı balıkçı filosu", 300, 26, ["thames_rihtim"], [], [],
            [new("production:fish", 1.05)], O(("tuccarlar", 2), ("ciraklar", 2)), Stance: O(("amsterdam", -6))),
        new("livery_blackwell", "livery", "Blackwell Hall kumaş pazarı", 400, 26, [], [], [],
            [new("production:broadcloth", 1.08)], O(("loncalar", 4), ("tuccarlar", -2))),
        new("livery_berat", "livery", "Kumpanya beratlarını yenile", 300, 26, ["livery_blackwell"], [], [],
            [new("production:footwear", 1.05), new("production:candles", 1.05)], O(("loncalar", 5), ("tuccarlar", -3))),
        new("livery_boya", "livery", "Kumaşı Londra'da boya", 400, 26, ["livery_blackwell"], [], ["thames_levant"],
            [new("production:dye", 1.10)], O(("loncalar", 4), ("tuccarlar", -4)), Stance: O(("amsterdam", -4))),
        new("livery_matbaa", "livery", "Stationers' Hall ve matbaalar", 400, 26, ["livery_berat"], [], [],
            [new("production:paper", 1.10)], O(("loncalar", 2), ("ruhban", -2))),
        new("livery_ipek", "livery", "Huguenot dokumacılara tezgâh", 500, 26, ["livery_berat"], [], [],
            [new("production:silk_cloth", 1.10)], O(("tuccarlar", 3), ("ciraklar", -4)), FromYear: 1681),
        new("livery_zanaat", "livery", "On iki büyük kumpanya", 1200, 52, ["livery_berat"], ["livery_boya", "livery_matbaa", "livery_ipek"], [],
            [new("production", 1.06)], O(("loncalar", 6), ("tuccarlar", -3)), FromYear: 1620, Capstone: true),
        new("guildhall_hastane", "guildhall", "Christ's Hospital ve düşkünler evi", 300, 13, [], [], [],
            [], O(("ruhban", 4), ("ciraklar", 2)), Reputation: 2),
        new("guildhall_su", "guildhall", "New River ile temiz su", 700, 26, ["guildhall_hastane"], [], [],
            [], O(("ciraklar", 4), ("aldermenler", 2)), Reputation: 3, FromYear: 1609),
        new("guildhall_kilise", "guildhall", "Kilise düzenini koru", 300, 26, ["guildhall_hastane"], [], ["guildhall_hosgoru"],
            [], O(("ruhban", 6), ("tuccarlar", -3))),
        new("guildhall_hosgoru", "guildhall", "Yabancı kiliselerini kolla", 300, 26, ["guildhall_hastane"], [], ["guildhall_kilise"],
            [new("trade", 1.03)], O(("tuccarlar", 4), ("ruhban", -5))),
        new("guildhall_milis", "guildhall", "Mahalle milisini talim ettir", 500, 26, ["guildhall_hastane"], [], [],
            [new("corsair_defense", 1.10)], O(("ciraklar", 4), ("aldermenler", 2))),
        new("guildhall_ozgurluk", "guildhall", "Şehrin eski özgürlükleri", 1200, 52, ["guildhall_milis"], ["guildhall_kilise", "guildhall_hosgoru"], [],
            [], O(("aldermenler", 6), ("ruhban", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_barut", "donem", "Barut komplosundan sonra mahzenleri ara", 200, 13, [], [], [],
            [], O(("ruhban", 4), ("aldermenler", 2)), Reputation: 2, FromYear: 1605, ToYear: 1606),
        new("donem_gemi_parasi", "donem", "Gemi parasına itiraz et", 300, 26, [], [], [],
            [], O(("tuccarlar", 4), ("aldermenler", 2), ("ruhban", -3)), Reputation: -2, FromYear: 1634, ToYear: 1640),
        new("donem_surlar", "donem", "Şehrin çevresine tabya kaz", 700, 26, [], [], [],
            [new("corsair_defense", 1.10)], O(("ciraklar", 4), ("tuccarlar", -2)), FromYear: 1642, ToYear: 1643),
        new("donem_seyrusefer", "donem", "Seyrüsefer Kanunu'nu uygula", 500, 26, [], [], [],
            [new("route:india", 1.05), new("route:amsterdam", .92)], O(("tuccarlar", 4), ("loncalar", 2)), FromYear: 1651, ToYear: 1660, Stance: O(("amsterdam", -12))),
        new("donem_tugla", "donem", "Yangından sonra tuğla ve taşla kur", 900, 26, [], [], [],
            [new("production:bricks", 1.15)], O(("aldermenler", 4), ("loncalar", 3), ("ciraklar", -2)), Reputation: 4, FromYear: 1667, ToYear: 1672),
        new("donem_banka", "donem", "İngiltere Bankası'na yazıl", 800, 26, [], [], [],
            [new("trade", 1.05)], O(("tuccarlar", 5), ("loncalar", -2)), FromYear: 1694, ToYear: 1697),
    ];

    private static (string Name, WarEvent[] Events) LondonWars() => ("Krallığın savaşları",
    [
        new("levy", "Donanma ve ordu için şehirden bedel isteniyor.",
            [1625, 1626, 1627, 1642, 1643, 1644, 1652, 1653, 1665, 1666, 1672, 1673, 1689, 1690, 1692, 1694, 1696], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve kumpanyalara sal", Reputation: 1, Opinion: [("loncalar", -5, 52), ("tuccarlar", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Westminster'la pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Thames kayıkçılarını donanmaya yaz", Reputation: 2,
                Opinion: [("ciraklar", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
            new("elders", "Mahalle ileri gelenleriyle adil bölüştür", Reputation: 1,
                Opinion: [("loncalar", -2, 52), ("ciraklar", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("dunkirk", "Dunkirk korsanları nehir ağzında kömür ve tahıl gemilerini kesiyor.",
            [1626, 1628], 20, "wait",
        [
            new("convoy", "Gemileri korumayla getir (200)", Cost: 200, Reputation: 1, Opinion: [("tuccarlar", 3, 52)]),
            new("wait", "Tehlike geçene kadar beklet", Opinion: [("ciraklar", -3, 52)], Modifier: ("trade", .97, 26)),
            new("letters", "Tüccara misilleme beratı ver (+200)", Cost: -200, Opinion: [("tuccarlar", 2, 52), ("ruhban", -1, 52)],
                Modifier: ("route:marseille", .95, 52), Requires: ["tuccar_ailesi", "tuccar_dostu"]),
        ]),
        new("sides", "Kral şehri terk etti. Parlamento da Kral da Londra'nın milisini istiyor.",
            [1642], 20, "parliament",
        [
            new("parliament", "Milisi Parlamento'ya ver", Reputation: 1, Opinion: [("ciraklar", 5, 52), ("tuccarlar", 2, 52), ("ruhban", -5, 52)]),
            new("king", "Kral'a bağlı kal", Reputation: -2, Opinion: [("ruhban", 5, 52), ("ciraklar", -6, 52)]),
            new("fetva", "Vaizlerle barış çağrısı yap, surları şehir için tut", Reputation: 2, Opinion: [("ruhban", 1, 52), ("ciraklar", 1, 52)], Requires: ["dindar", "medrese"]),
        ]),
        new("medway", "Felemenk donanması Medway'e girdi; kömür gelmiyor, şehir korku içinde.",
            [1667], 26, "chain",
        [
            new("chain", "Nehre gemi batırıp yolu kapat", Reputation: 1, Opinion: [("tuccarlar", -4, 26)], Modifier: ("trade", .95, 26)),
            new("guns", "Woolwich'e top ve gönüllü gönder (300)", Cost: 300, Reputation: 4, Opinion: [("ciraklar", 3, 26)]),
            new("treaty", "Breda'daki barış görüşmelerini hızlandır", Reputation: 1, Opinion: [("tuccarlar", 3, 52)], Modifier: ("route:amsterdam", 1.04, 52), Requires: ["diplomat"]),
        ]),
        new("orange", "Kral James kaçtı, Orange Prensi şehre yaklaşıyor.",
            [1688], 30, "welcome",
        [
            new("welcome", "Aldermenlerle Prensi karşıla", Reputation: 3, Opinion: [("tuccarlar", 4, 52), ("aldermenler", 3, 52), ("ruhban", -2, 52)], Influence: ("amsterdam", 8)),
            new("shut", "Kapıları kapat, bekle", Reputation: -3, Opinion: [("ruhban", 2, 52), ("ciraklar", -4, 52)]),
            new("terms", "Şehrin beratı için söz al", Reputation: 2, Opinion: [("aldermenler", 5, 52), ("loncalar", 3, 52)], Requires: ["diplomat"]),
        ]),
    ]);

    private static Rival LondonRival() => new("amsterdam", "Amsterdam", ["india", "istanbul", "venice"], new()
    {
        ["thames_rihtim"] = -3, ["thames_dogu"] = -4, ["thames_blackwall"] = -3, ["thames_antrepo"] = -6, ["rakip_ringa"] = -10, ["donem_seyrusefer"] = -6,
        ["livery_boya"] = 4, ["livery_berat"] = 3, ["guildhall_kilise"] = 2,
    });

    private static EventChains.Chain[] LondonChains() =>
    [
        // 8 February 1601: two hundred men, one sermon, and a city that stayed indoors.
        new("essex", "Essex Kontu şehirde", 1601, 1601, NextWeeks: 8, OutcomeWeeks: 40, Stages:
        [
            new("ride", "Essex Kontu iki yüz kılıçla şehre girdi, Kraliçe'nin satıldığını bağırıyor. Halk pencerelerden bakıyor.",
                [new("gates", "Kapıları kapat, sokaklara zincir ger (300)", Cost: 300, Reputation: 3, Moods: [("aldermenler", 3, 52), ("ciraklar", -3, 52)]),
                 new("doors", "Herkes evinde kalsın", Moods: [("tuccarlar", 2, 52), ("ruhban", -1, 52)]),
                 new("dinner", "Kontu sofrana al, derdini dinle", Reputation: -6, Moods: [("ciraklar", 6, 104), ("ruhban", -4, 52)])], "doors"),
            new("names", "Kontun başı Kule'de düştü. Saray, şehirde ona kimin söz verdiğini soruyor.",
                [new("give", "Adları ver", Reputation: 2, Moods: [("ciraklar", -5, 52), ("tuccarlar", -2, 52)]),
                 new("fine", "Suçu para cezasıyla kapat (500)", Cost: 500, Moods: [("ciraklar", 3, 52), ("tuccarlar", 2, 52)]),
                 new("none", "Kimseyi görmedim de", Reputation: -3, Moods: [("ciraklar", 5, 52), ("aldermenler", 1, 52), ("ruhban", -2, 52)])], "give"),
        ], Results:
        [
            R("Kraliçe şehrin sadakatini mecliste övdü. Beratlar sorgusuz yenilendi.", [("ride", "gates")], reputation: 4, moods: [("aldermenler", 3, 104)]),
            R("Kontun şarkıları hâlâ meyhanelerde söyleniyor. Saray da bunu duyuyor.", [("ride", "dinner")], reputation: -3, moods: [("ciraklar", 4, 104), ("ruhban", -3, 104)]),
            R("Şehir unuttu, sokaklar yine arabalarla dolu.", [], reputation: 1),
        ]),
        new("cockayne", "Cockayne tasarısı", 1614, 1616, NextWeeks: 78, OutcomeWeeks: 26, Stages:
        [
            new("dye", "Alderman Cockayne, kumaşın boyasız ihracını yasaklatıp Londra'da boyatmak istiyor.",
                [new("support", "Tasarıyı destekle", Moods: [("loncalar", 5, 52), ("tuccarlar", -6, 52)]),
                 new("oppose", "Merchant Adventurers'ın yanında dur", Moods: [("tuccarlar", 4, 52), ("loncalar", -3, 52)])], "support"),
            new("ban", "Felemenkler İngiliz kumaşına kapıyı kapattı; ambarlar doluyor.",
                [new("restore", "Eski kumpanyayı geri çağır", Reputation: 1, Moods: [("tuccarlar", 3, 52), ("loncalar", -2, 52)]),
                 new("hold", "Direnmeye devam et", Moods: [("loncalar", 3, 52), ("ciraklar", -4, 52)])], "restore"),
        ], Results:
        [
            R("Kumaş yeniden Middelburg'a akıyor; şehir az zararla kurtuldu.", [("dye", "oppose"), ("ban", "restore")], reputation: 3, route: ("amsterdam", 1.05, 52)),
            R("Tasarı çöktü. Dokumacılar işsiz kaldı, kumaş ticareti yıllarca toparlanamadı.", [("ban", "hold")], reputation: -3, route: ("amsterdam", .9, 104)),
            R("Tasarı bırakıldı, kumaş yavaş yavaş yine satılıyor.", [], route: ("amsterdam", .97, 52)),
        ]),
        new("yangin", "Büyük Yangın", 1666, 1668, NextWeeks: 26, OutcomeWeeks: 52, Stages:
        [
            new("houses", "Pudding Lane'de çıkan yangın rüzgârla büyüyor. Ateşin önündeki evler yıkılsın mı?",
                [new("pull", "Evleri hemen yıktır", Reputation: 2, Moods: [("aldermenler", -3, 52), ("ciraklar", 3, 52)]),
                 new("wait", "Ev sahiplerinin iznini bekle", Moods: [("aldermenler", 2, 52), ("ciraklar", -5, 52)])], "wait"),
            new("plan", "Christopher Wren geniş caddeli yeni bir şehir planı sundu.",
                [new("wren", "Yeni planı uygula (500)", Cost: 500, Moods: [("aldermenler", -4, 52), ("loncalar", 3, 52)]),
                 new("lanes", "Eski sokakları tuğla evlerle kur", Moods: [("aldermenler", 3, 52), ("loncalar", 2, 52)])], "lanes"),
        ], Results:
        [
            R("Ateş erken kesildi; şehir tuğla ve taşla kısa sürede ayağa kalktı.", [("houses", "pull"), ("plan", "lanes")], reputation: 4, moods: [("aldermenler", 3, 52), ("ciraklar", 2, 52)]),
            R("Yeni caddeler açıldı ama arsa davaları yıllarca sürdü.", [("plan", "wren")], reputation: 2, moods: [("aldermenler", -3, 52)]),
            R("Surların içi neredeyse bütünüyle yandı; şehir eski sokakları üzerinde yeniden kuruldu.", [], reputation: -1),
        ]),
    ];
}
