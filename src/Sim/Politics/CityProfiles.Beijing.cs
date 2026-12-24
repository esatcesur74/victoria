using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Beijing in 1600: seven hundred thousand people inside two rings of wall, the largest city of its time or close to it.
// The Wanli emperor has not come out of the palace for years; he sends eunuchs to collect his taxes and leaves the
// letters of his ministers unanswered. The governor is the prefect of Shuntian and serves both. The anchors are
// historical (Matteo Ricci and his clocks in January 1601, the march of the coal carriers against the eunuch Wang Chao
// in 1603, the "evil book" of November 1603, the end of the mining tax in 1605-06 and 1620, the loss of Liaodong in
// 1621, the explosion of the powder works on 30 May 1626, Hong Taiji before the walls in the winter of 1629, the plague
// of 1643, Li Zicheng and then the Qing in the spring of 1644, the order that sent the Chinese to the outer city in
// 1648, the earthquake of 2 September 1679); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Beijing = "beijing_1600";

    private static EstateDef[] BeijingEstates() =>
    [
        E("hadim", "Saray hadımları", 1900, ["wages_paid_on_time"], ["coin_debasement"], ("order", .10)),
        E("hanlin", "Hanlin bilginleri ve memurlar", 1600, ["low_bread_price"], ["free_exports"], ("order", .10)),
        E("huiguan", "Shanxi ve Huizhou tüccarları", 1300, ["free_exports"], ["high_tithe"], ("trade", .07)),
        E("puhang", "Dükkânlar ve ustalar", 1000, ["guild_protection"], ["guild_competition"], ("production", .05)),
        E("garnizon", "Başkent garnizonu", 900, ["low_bread_price"], ["high_tithe"], ("corsair_defense", .2)),
    ];

    private static Focus[] BeijingTree() =>
    [
        new("kanal_kapak", "kanal", "Tonghui kanalının kapakları", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("huiguan", 3), ("garnizon", 1), ("hadim", -1))),
        new("kanal_pirinc", "kanal", "Pirinç filosuna yeni ambarlar", 500, 26, ["kanal_kapak"], [], [],
            [new("route:jiangnan", 1.08)], O(("garnizon", 4), ("puhang", 1), ("huiguan", -2))),
        new("kanal_lonca", "kanal", "Hemşeri loncalarına arsa", 500, 26, ["kanal_kapak"], [], [],
            [new("route:shanxi", 1.08)], O(("huiguan", 5), ("puhang", -2))),
        new("kanal_at", "kanal", "Zhangjiakou at pazarı", 700, 26, ["kanal_lonca"], [], [],
            [new("route:mongols", 1.08)], O(("garnizon", 3), ("huiguan", 3), ("hanlin", -2))),
        new("kanal_bin", "kanal", "On bir bin tekne", 1200, 52, ["kanal_pirinc", "kanal_at"], [], [],
            [new("trade", 1.07)], O(("huiguan", 6), ("hanlin", -3), ("puhang", -3)), FromYear: 1620, Capstone: true),
        new("rakip_nankin", "rakip", "Nankin ipeğini kapıda karşıla", 300, 26, ["kanal_kapak"], [], [],
            [new("route:macao", 1.05)], O(("huiguan", 3), ("hanlin", -2)), Stance: O(("macao", 3))),
        new("carsi_sir", "carsi", "Sırlı kiremit fırınları", 400, 26, [], [], [],
            [new("production:bricks", 1.10)], O(("puhang", 4), ("hadim", 1), ("huiguan", -1))),
        new("carsi_komur", "carsi", "Batı Tepeleri'nin kömürü", 500, 26, ["carsi_sir"], [], [],
            [new("production:charcoal", 1.10)], O(("puhang", 3), ("garnizon", 1), ("hanlin", -1))),
        new("carsi_mermer", "carsi", "Dashiwo'nun beyaz mermeri", 400, 26, ["carsi_sir"], [], [],
            [new("production:stone", 1.10)], O(("hadim", 3), ("puhang", 2), ("hanlin", -2))),
        new("carsi_mine", "carsi", "Mine ve lake ustaları", 500, 26, ["carsi_komur"], [], [],
            [new("production:copperware", 1.08)], O(("puhang", 4), ("hanlin", -2))),
        new("carsi_yuz", "carsi", "Yüz yirmi zanaat", 1200, 52, ["carsi_mermer"], ["carsi_komur", "carsi_mine"], [],
            [new("production", 1.06)], O(("puhang", 6), ("hadim", -4)), FromYear: 1620, Capstone: true),
        new("yasak_bekci", "yasak", "Sokak kapılarına bekçi", 300, 13, [], [], [],
            [], O(("garnizon", 3), ("huiguan", 2), ("puhang", -1)), Reputation: 2),
        new("yasak_lapa", "yasak", "Kışın lapa kazanları", 600, 26, ["yasak_bekci"], [], [],
            [], O(("hanlin", 4), ("puhang", 2)), Reputation: 4),
        new("yasak_kalem", "yasak", "Bilginlerin dilekçesi okunsun", 400, 26, ["yasak_bekci"], [], ["yasak_ferman"],
            [], O(("hanlin", 7), ("huiguan", 2), ("hadim", -6)), Reputation: 2),
        new("yasak_ferman", "yasak", "Hadımların fermanı geçsin", 400, 26, ["yasak_bekci"], [], ["yasak_kalem"],
            [new("trade", 1.03)], O(("hadim", 7), ("hanlin", -5), ("huiguan", -2))),
        new("yasak_sinav", "yasak", "Sınav avlusunu onar", 600, 26, ["yasak_lapa"], [], [],
            [], O(("hanlin", 5), ("garnizon", -2)), Reputation: 2),
        new("yasak_gok", "yasak", "Göğün altındaki şehir", 1200, 52, ["yasak_sinav"], ["yasak_kalem", "yasak_ferman"], [],
            [], O(("hanlin", 5), ("hadim", 4), ("huiguan", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_veliaht", "donem", "Veliaht belli oldu: şehir şenlensin", 500, 13, [], [], [],
            [], O(("hanlin", 5), ("puhang", 2), ("hadim", -1)), Reputation: 3, FromYear: 1601, ToYear: 1602),
        new("donem_maden", "donem", "Maden vergisi kalktı: kuyuları aç", 500, 26, [], [], [],
            [new("production:charcoal", 1.05)], O(("puhang", 4), ("huiguan", 3), ("hadim", -4)), Reputation: 2, FromYear: 1605, ToYear: 1607),
        new("donem_top", "donem", "Surlara Macau topları", 700, 26, [], [], [],
            [new("corsair_defense", 1.05)], O(("garnizon", 5), ("hanlin", -2)), Reputation: 2, FromYear: 1621, ToYear: 1630),
        new("donem_veba", "donem", "Vebaya karşı ilaç ve kefen", 700, 26, [], [], [],
            [], O(("hanlin", 3), ("puhang", 3)), Reputation: 5, FromYear: 1643, ToYear: 1644),
        new("donem_dis_sehir", "donem", "Dış şehre taşınanlara dükkân", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("huiguan", 4), ("puhang", 5), ("garnizon", -3)), Reputation: 3, FromYear: 1648, ToYear: 1654),
        new("donem_deprem", "donem", "Depremden sonra kerpiç yerine tuğla", 800, 26, [], [], [],
            [new("production:bricks", 1.05)], O(("puhang", 5), ("hanlin", 2)), Reputation: 4, FromYear: 1679, ToYear: 1683),
        new("donem_yongding", "donem", "Yongding ırmağına setler", 600, 26, [], [], [],
            [new("route:shanxi", 1.03)], O(("hanlin", 3), ("puhang", 2)), Reputation: 2, FromYear: 1698, ToYear: 1700),
    ];

    private static (string Name, WarEvent[] Events) BeijingWars() => ("Sınırdaki savaşlar",
    [
        new("levy", "Savaş Bakanlığı sınıra ordu yolluyor. Şehirden gümüş, araba ve tahıl istiyor.",
            [1600, 1604, 1609, 1615, 1618, 1619, 1621, 1626, 1629, 1634, 1636, 1638, 1642, 1649, 1652, 1659, 1664, 1674, 1676, 1680, 1690, 1696], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Dükkânlara ve loncalara sal", Reputation: 1, Opinion: [("puhang", -4, 52), ("huiguan", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Bakanlıkla pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Kanal teknelerini orduya ver", Reputation: 2,
                Opinion: [("garnizon", 2, 52)], Modifier: ("route:jiangnan", 0.94, 52), Requires: ["levent"]),
            new("elders", "Mahalle başlarıyla adil bölüştür", Reputation: 1,
                Opinion: [("puhang", -2, 52), ("huiguan", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("raid", "Mançu atlıları Çin Seddi'ni aştı. Hong Taiji surların önünde. Yuan Chonghuan iki gecede yetişti, askerleri Guangqu kapısının dışında dövüşüyor.",
            [1629], 13, "walls",
        [
            new("walls", "Kapıları kapat, surlara adam koy", Reputation: 1, Opinion: [("garnizon", 3, 52), ("puhang", -2, 52)], Modifier: ("trade", .95, 13)),
            new("refuge", "Köylüleri önce içeri al (400)", Cost: 400, Reputation: 3, Opinion: [("puhang", 4, 52), ("garnizon", -2, 52)]),
            new("bread", "Dışarıdaki askere ekmek ve ok gönder", Reputation: 2, Opinion: [("garnizon", 6, 52), ("hadim", -4, 52)], Requires: ["gozupek", "halk_adami"]),
        ]),
        new("fall", "Li Zicheng yüz binlerle surların önünde. Askere aylardır para verilmedi. Haber geldi: kapılardan biri içeriden açılacak.",
            [1644], 17, "granary",
        [
            new("hold", "Adam bulundukça suru tut", Reputation: -2, Opinion: [("hanlin", 5, 52), ("garnizon", -3, 52)]),
            new("granary", "Ambarları halka aç, çarşıyı koru", Reputation: 1, Opinion: [("puhang", 5, 52), ("hadim", -3, 52)], Modifier: ("trade", .93, 26)),
            new("keys", "Yağma olmayacağına söz alıp anahtarı ver", Reputation: 2, Opinion: [("huiguan", 4, 52), ("hanlin", -5, 52)], Requires: ["diplomat", "gozupek"]),
        ]),
        new("move", "Yeni hanedan iç şehri kendi askerine ayırdı. Bütün Çinliler güneydeki dış şehre taşınacak. Oda başına dört tael verilecek.",
            [1648], 40, "obey",
        [
            new("obey", "Emri uygula, parayı oda oda dağıt", Reputation: 2, Opinion: [("puhang", -5, 52), ("garnizon", 5, 52)]),
            new("time", "Kış geçsin diye süre iste", Reputation: -2, Opinion: [("puhang", 3, 52), ("hanlin", 2, 52), ("garnizon", -3, 52)]),
            new("carts", "Taşınana araba ve ambar ver (500)", Cost: 500, Reputation: 3, Opinion: [("puhang", 3, 52), ("huiguan", 2, 52)]),
            new("lanes", "Dış şehirde yer ayır, sokak sokak birlikte taşı", Reputation: 4, Opinion: [("puhang", 4, 52), ("garnizon", -1, 52)], Requires: ["halk_adami"]),
        ]),
    ]);

    private static Rival BeijingRival() => new("nankin", "Nankin", ["macao", "korea"], new()
    {
        ["kanal_kapak"] = -2, ["kanal_pirinc"] = 3, ["kanal_bin"] = -6, ["rakip_nankin"] = -10, ["carsi_mine"] = -3,
        ["yasak_gok"] = -6, ["yasak_sinav"] = -3,
    });

    private static EventChains.Chain[] BeijingChains() =>
    [
        // Matteo Ricci came into Beijing on 24 January 1601. The eunuch Ma Tang had held him at Tianjin for half a year.
        new("saat", "Kendi çalan saat", 1601, 1601, NextWeeks: 9, OutcomeWeeks: 26, Stages:
        [
            new("gate", "Uzak batıdan bir adam kanaldan geldi. Sandığında kendi kendine çalan bir saat var. Hadım Ma Tang onu aylarca Tianjin'de tuttu, şimdi saray adamı değil saati soruyor.",
                [new("send", "Saatle birlikte saraya yolla", Reputation: 2, Moods: [("hadim", 4, 52), ("hanlin", -3, 52)]),
                 new("rites", "Kural neyse o: Törenler Bakanlığı'na teslim et", Moods: [("hanlin", 4, 52), ("hadim", -3, 52)]),
                 new("look", "Önce ustalar bir baksın (200)", Cost: 200, Moods: [("puhang", 4, 52)])], "send"),
            new("house", "İmparator saatten ayrılamıyor ve onu yalnız bu adam kurabiliyor. Adam Xuanwu kapısının yanında bir ev kiralamak istiyor.",
                [new("rent", "Evi kiralamasına izin ver", Reputation: 1, Moods: [("hanlin", -1, 52), ("huiguan", 2, 52)]),
                 new("hostel", "Elçiler hanında kalsın", Moods: [("hanlin", 2, 52)]),
                 new("south", "Güneye geri yolla", Reputation: -3, Moods: [("hanlin", 3, 52), ("hadim", -4, 52)])], "rent"),
        ], Results:
        [
            R("Li Madou artık şehrin insanı. Haritasını görmek için bilginler kapısında sıra bekliyor.", [("house", "rent")], reputation: 2, moods: [("hanlin", 3, 104)]),
            R("Saat durdu ve kimse çalıştıramıyor. Saray bunu sana soruyor.", [("house", "south")], reputation: -2, moods: [("hadim", -3, 104)]),
            R("Saat her saat başı çalıyor. Şehir konuyu unuttu.", [], reputation: 1),
        ]),
        // In the first weeks of 1603 the miners and coal carriers of Mentougou marched into the city against the tax eunuch Wang Chao.
        new("komur", "Kömürcülerin yürüyüşü", 1603, 1603, NextWeeks: 6, OutcomeWeeks: 26, Stages:
        [
            new("march", "Yüzleri kömür karası adamlar sarayın önündeki caddeyi doldurdu. Batı Tepeleri'nin madencileri ve taşıyıcıları bunlar. Vergi hadımı Wang Chao'nun ekmeklerini aldığını söylüyorlar.",
                [new("hear", "Dilekçelerini saraya sen götür", Reputation: -1, Moods: [("hanlin", 5, 52), ("puhang", 4, 52), ("hadim", -6, 52)]),
                 new("clear", "Garnizon caddeyi boşaltsın", Reputation: 1, Moods: [("hadim", 4, 52), ("puhang", -6, 52), ("garnizon", -2, 52)]),
                 new("feed", "Karınlarını doyur, söz ver, geri yolla (300)", Cost: 300, Reputation: 2, Moods: [("puhang", 3, 52), ("hadim", -1, 52)])], "feed"),
            new("cold", "Kuyular kapandı ve şehirde kömür kalmadı. Kar yağıyor, bir sepetin fiyatı iki katına çıktı.",
                [new("recall", "Wang Chao'nun geri çağrılmasını iste", Reputation: -2, Moods: [("hanlin", 4, 52), ("puhang", 4, 52), ("hadim", -5, 52)]),
                 new("price", "Kömüre narh koy", Moods: [("puhang", 2, 52), ("huiguan", -4, 52)]),
                 new("stock", "Devlet ambarından ucuza sat (400)", Cost: 400, Reputation: 3, Moods: [("puhang", 4, 52)])], "stock"),
        ], Results:
        [
            R("Wang Chao geri çağrıldı. Kömür yüklü develer yine Fucheng kapısından giriyor ve sürücüler sana selam veriyor.", [("march", "hear"), ("cold", "recall")], moods: [("puhang", 5, 104), ("hadim", -3, 104)]),
            R("Cadde temizlendi ama o kış donanların sayısını herkes biliyor.", [("march", "clear"), ("cold", "price")], reputation: -3, moods: [("puhang", -4, 104)]),
            R("Kuyular yeniden açıldı. Kömür yolu eskisi gibi işliyor.", [], route: ("shanxi", 1.03, 52)),
        ]),
        // The Wanggongchang powder works blew up on the morning of 30 May 1626 and took the south-west of the inner city with it.
        new("barut", "Kara bulut", 1626, 1626, NextWeeks: 5, OutcomeWeeks: 30, Stages:
        [
            new("ash", "Sabah gökyüzü açıktı. Sonra yer sarsıldı, güneybatıda mantar biçiminde kara bir bulut yükseldi ve Wanggongchang barut ocağının çevresindeki sokaklar yok oldu.",
                [new("dig", "Garnizonla enkazı kaz (400)", Cost: 400, Reputation: 4, Moods: [("puhang", 4, 52), ("garnizon", -1, 52)]),
                 new("fires", "Önce yangını durdur, evleri koru", Reputation: 1, Moods: [("huiguan", 3, 52), ("puhang", -2, 52)]),
                 new("shut", "Kapıları kapat, kimse girip çıkmasın", Reputation: -2, Moods: [("garnizon", 2, 52), ("huiguan", -4, 52)])], "fires"),
            new("omen", "Bilginler bunun Göğün uyarısı olduğunu yazıyor ve hadım Wei Zhongxian'ı işaret ediyor. Hadımlar ise bu yazıların toplanmasını istiyor.",
                [new("letters", "Dilekçeler saraya ulaşsın", Reputation: -1, Moods: [("hanlin", 6, 52), ("hadim", -6, 52)]),
                 new("silence", "Yazıları topla", Reputation: 1, Moods: [("hadim", 5, 52), ("hanlin", -7, 52)]),
                 new("silver", "Tartışmaya girme, evsizlere gümüş dağıt (500)", Cost: 500, Reputation: 2, Moods: [("puhang", 5, 52)])], "silver"),
        ], Results:
        [
            R("Wei Zhongxian ertesi yıl düştü. Bilginler o günlerde kimin sustuğunu, kimin susmadığını yazdı.", [("omen", "letters")], reputation: 3, moods: [("hanlin", 4, 104)]),
            R("Hadımın adamları seni kendilerinden sayıyor. Bu, bir yıl sonra işine yaramayacak.", [("omen", "silence")], reputation: -3, moods: [("hanlin", -4, 104)]),
            R("Sokaklar yeniden kuruldu. Barut artık surun dışında yapılıyor.", [], reputation: 1, moods: [("puhang", 2, 104)]),
        ]),
    ];
}
