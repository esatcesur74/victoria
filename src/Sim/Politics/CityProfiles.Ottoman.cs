namespace Sim.Politics;

// Bursa, Salonica, Cairo and Istanbul share the estates, the agenda and the laws of the empire with İzmir, but not its
// rival port or its affairs of state. Anchors: Kalenderoğlu in Bursa, December 1607 (the castle held, the quarter of
// Emir Sultan burned); the illegal levy of the soldiers in Egypt, forbidden by Mehmed Pasha, and their
// rising in 1609; the hanging of Rabbi Judah Covo over the janissary cloth of Salonica (1637). Costs and effects are
// game assumptions.
public static partial class CityProfiles
{
    public const string Bursa = "bursa_1600", Salonica = "selanik_1600", Cairo = "kahire_1600", Istanbul = "istanbul_1600";

    private static Rival BursaRival() => new("tokat", "Tokat", ["persia", "india"], new()
    {
        ["ipek_kozahan"] = -4, ["ipek_iran"] = -8, ["ipek_sehir"] = -6, ["lonca_gedik"] = 4, ["iase_narh"] = 2, ["lonca_zanaat"] = 3,
    });

    private static Rival SalonicaRival() => new("ragusa", "Ragusa", ["venice", "marseille"], new()
    {
        ["cuha_usta"] = -4, ["cuha_tezgah"] = -6, ["iase_ambar"] = -3, ["lonca_gedik"] = 4, ["cuha_teslim"] = 3, ["iase_narh"] = 2,
    });

    private static Rival CairoRival() => new("basra", "Basra", ["india", "venice"], new()
    {
        ["nil_kahve"] = -8, ["nil_kapi"] = -6, ["nil_halic"] = -3, ["lonca_gedik"] = 4, ["iase_narh"] = 2, ["donem_tutun_sik"] = 3,
    });

    private static EventChains.Chain[] BursaChains() =>
    [
        new("kalenderoglu", "Kalenderoğlu kapıda", 1607, 1608, NextWeeks: 13, OutcomeWeeks: 52, Stages:
        [
            new("gate", "Kalenderoğlu'nun atlıları Bursa'ya yürüyor. Mahallelerin çoğu surların dışında.",
                [new("castle", "Halkı hisara al, dış mahalleleri bırak", Moods: [("yeniceri", 3, 52), ("koyluler", -4, 52)]),
                 new("street", "Her sokağı esnafla birlikte tut (400)", Cost: 400, Reputation: 1, Moods: [("loncalar", 4, 52), ("yeniceri", -2, 52)]),
                 new("ransom", "Haraç ver, geçip gitsinler (900)", Cost: 900, Reputation: -3, Moods: [("tuccarlar", 4, 52), ("yeniceri", -5, 52)])], "castle"),
            new("ash", "Atlılar çekildi. Emir Sultan mahallesi kül oldu, ipek dükkânları soyuldu.",
                [new("rebuild", "Mahalleyi hazineden kur (600)", Cost: 600, Moods: [("koyluler", 5, 52), ("loncalar", 2, 52)]),
                 new("share", "Bedeli tüccara ve vakıflara böl", Moods: [("tuccarlar", -4, 52), ("ulema", -3, 52), ("koyluler", 2, 52)]),
                 new("leave", "Herkes kendi evini yapsın", Moods: [("koyluler", -5, 52)])], "leave"),
        ], Results:
        [
            R("Sokağını tutan esnaf şimdi loncasının sancağı altında nöbet tutuyor; İran tüccarları geri döndü.", [("gate", "street"), ("ash", "rebuild")], reputation: 4, moods: [("loncalar", 3, 104)], route: ("persia", 1.06, 104)),
            R("Haraç verildiği duyuldu. Her eşkıya şimdi Bursa'nın yolunu biliyor.", [("gate", "ransom")], reputation: -2, route: ("persia", .92, 104)),
            R("Yanan mahallede hâlâ kimse oturmuyor; kervanlar kışı Tokat'ta geçiriyor.", [("ash", "leave")], reputation: -2, route: ("persia", .94, 78)),
            R("Şehir yarasını sardı, kervanlar yavaş yavaş geri geliyor.", [], reputation: 1),
        ]),
    ];

    // The cavalry of the Porte against the favourites of the palace, January 1603, and the janissaries who broke it.
    // From general knowledge of the period. The march on Vienna is the same as in İzmir.
    private static EventChains.Chain[] IstanbulChains() =>
    [
        new("atmeydani", "At Meydanı'nda sipahiler", 1603, 1604, NextWeeks: 10, OutcomeWeeks: 52, Stages:
        [
            new("square", "Kapıkulu sipahileri At Meydanı'nda toplandı. Celalilere yenilen paşaların ve saraydaki gözdelerin başını istiyorlar.",
                [new("mufti", "Müftüyü araya koy", Moods: [("ulema", 5, 52), ("yeniceri", -2, 52)]),
                 new("purse", "Gecikmiş ulufelerini şehirden öde (1200)", Cost: 1200, Reputation: 1, Moods: [("yeniceri", 4, 52), ("tuccarlar", -2, 52)]),
                 new("shut", "Çarşıyı kapat, bekle", Reputation: -2, Moods: [("tuccarlar", -3, 52), ("loncalar", -3, 52)])], "shut"),
            new("hans", "Yeniçeriler sadrazamın yanında yer aldı. Sipahiler hanlara çekildi, kapıları tuttu.",
                [new("fire", "Topları hanların önüne çektir (700)", Cost: 700, Reputation: 2, Moods: [("yeniceri", 5, 52), ("tuccarlar", -5, 52)]),
                 new("terms", "Hanları boşaltana aman ver", Moods: [("tuccarlar", 4, 52), ("yeniceri", -3, 52)]),
                 new("aside", "İki ocak kendi hesabını görsün", Reputation: -2, Moods: [("koyluler", -3, 52)])], "aside"),
        ], Results:
        [
            R("Ulufeler ödendi, hanlar kan dökülmeden boşaldı. Çarşı bir haftada açıldı.", [("square", "purse"), ("hans", "terms")], reputation: 4, moods: [("tuccarlar", 3, 104)]),
            R("Sipahiler dağıldı. Yeniçeriler artık şehrin tek ağası ve bunu herkes biliyor.", [("hans", "fire")], reputation: 1, moods: [("yeniceri", 3, 104), ("loncalar", -3, 104)]),
            R("Hanların yarısı yağmalandı. Tüccar mallarını Galata'ya taşıdı.", [("hans", "aside")], reputation: -3, moods: [("tuccarlar", -4, 104)]),
            R("Meydan boşaldı, ama kimse atların sesini unutmadı.", [], reputation: 1),
        ]),
        EventChains.All.First(c => c.Id == "holy_league"),
    ];

    private static EventChains.Chain[] SalonicaChains() =>
    [
        new("covo", "Haham Kovo'nun yolculuğu", 1636, 1637, NextWeeks: 26, OutcomeWeeks: 52, Stages:
        [
            new("cloth", "Yeniçeri ağaları bu yılki çuhayı ince buldu. Dokumacılar yün pahalandı diyor ve bedelin indirilmesini istiyor.",
                [new("plead", "Haham Kovo'yu dilekçeyle İstanbul'a gönder", Moods: [("loncalar", 4, 52), ("yeniceri", -3, 52)]),
                 new("weave", "Eksik çuhayı hazineden tamamla (700)", Cost: 700, Reputation: 2, Moods: [("yeniceri", 4, 52)]),
                 new("press", "Tezgâhlara gece de çalışmalarını buyur", Moods: [("loncalar", -6, 52), ("yeniceri", 2, 52)])], "plead"),
            new("answer", "İstanbul'dan sert bir haber geldi: çuhanın hesabı heyetten sorulacak.",
                [new("save", "Heyet için bütün ağırlığını koy", Reputation: -3, Moods: [("loncalar", 6, 104), ("tuccarlar", 3, 52), ("yeniceri", -4, 52)]),
                 new("silent", "Hükme karışma", Moods: [("loncalar", -5, 104), ("yeniceri", 2, 52)])], "silent"),
        ], Results:
        [
            R("Heyet sağ döndü. Dokumacılar borçlarını biliyor ve tezgâhlar yeniden işliyor.", [("answer", "save")], reputation: 3, moods: [("loncalar", 4, 104)]),
            R("Dilekçe götüren haham asıldı. Ustalar geceleri İzmir'e ve Manisa'ya taşınıyor.", [("cloth", "plead"), ("answer", "silent")], reputation: -2, moods: [("loncalar", -4, 104), ("tuccarlar", -2, 52)]),
            R("Çuha yetişti, ama kimse bunu bir başarı saymıyor.", []),
        ]),
    ];

    private static EventChains.Chain[] CairoChains() =>
    [
        new("tulba", "Askerin kanunsuz vergisi", 1607, 1609, NextWeeks: 52, OutcomeWeeks: 52, Stages:
        [
            new("levy", "Sipahiler köyleri dolaşıp 'tulba' adıyla kanunsuz vergi topluyor. Köylüler tarlayı bırakıp şehre kaçıyor.",
                [new("ban", "Yasakla, toplayanı astır", Reputation: 2, Moods: [("koyluler", 7, 104), ("ulema", 2, 52), ("yeniceri", -8, 104)]),
                 new("share", "Yarısını hazineye ver, gerisine karışma (+700)", Cost: -700, Reputation: -2, Moods: [("yeniceri", 4, 52), ("koyluler", -7, 104)]),
                 new("wink", "Görmezden gel", Moods: [("yeniceri", 2, 52), ("koyluler", -4, 52)])], "wink"),
            new("oath", "Sipahiler Tanta'da türbe başında yemin etti ve kendi sultanlarını seçip Kahire'ye yürüyor.",
                [new("guns", "Beyleri ve topları karşılarına çıkar (800)", Cost: 800, Reputation: 2, Moods: [("yeniceri", -3, 52), ("koyluler", 3, 52)]),
                 new("sheikhs", "Ezher şeyhlerini araya koy", Moods: [("ulema", 5, 52), ("yeniceri", 1, 52)]),
                 new("yield", "İstediklerini ver", Reputation: -4, Moods: [("yeniceri", 6, 52), ("koyluler", -6, 52)])], "yield"),
        ], Results:
        [
            R("İsyan Hanka'da dağıldı, elebaşları Yemen'e sürüldü. Köylüler tarlaya döndü.", [("levy", "ban"), ("oath", "guns")], reputation: 5, moods: [("koyluler", 4, 104)], route: ("istanbul", 1.05, 104)),
            R("Şeyhlerin sözüyle silahlar indi. Kim haklıydı, kimse sormuyor.", [("oath", "sheikhs")], reputation: 2, moods: [("ulema", 3, 104)]),
            R("Asker artık gücünü biliyor. Köylerde vergiyi yine onlar topluyor.", [("oath", "yield")], reputation: -3, moods: [("koyluler", -4, 104)]),
            R("Yol açıldı, ama köylerin hesabı kapanmadı.", [], reputation: 1),
        ]),
    ];
}
