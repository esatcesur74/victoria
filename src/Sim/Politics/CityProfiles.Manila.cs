using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Manila in 1600: some six hundred houses of stone and tile inside a new wall, as many of wood outside it, the Chinese market
// of the Parián under the guns of San Gabriel, and across the Pasig the Tagalog towns of Tondo and Binondo. Everything lives on
// one ship a year: silk goes to Acapulco and Mexican silver comes back. The Spaniards are few (some 1,300 settlers in 1603),
// the Chinese are many (over 20,000 about 1600). The anchors are historical (Van Noort in the bay on 14 December 1600, the
// earthquake of 31 December 1600, the mandarins and the fire in spring 1603, the rising of 3 October 1603, Wittert beaten on
// 23 April 1610, the exiles from Nagasaki on 11 December 1614, the rising of Calamba in November 1639, the sea battles of
// 1646, Riccio's letter of 1662). In 1603 and in 1639 most of the Chinese of Manila were killed; nothing in the game makes that a gain.
// Costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Manila = "manila_1600";

    private static EstateDef[] ManilaEstates() =>
    [
        E("vecinos", "Vecinolar ve Cabildo", 1700, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("frailes", "Başpiskopos ve tarikatlar", 1500, ["low_bread_price"], ["free_exports"], ("order", .08)),
        E("sangley", "Parián'ın Çinlileri", 1300, ["guild_protection"], ["guild_competition"], ("production", .06)),
        E("tercio", "Garnizon ve gemiciler", 1200, ["wages_paid_on_time"], ["coin_debasement"], ("corsair_defense", .25)),
        E("principales", "Tagalog beyleri (principalía)", 900, ["low_bread_price"], ["high_tithe"], ("order", .05)),
    ];

    private static Focus[] ManilaTree() =>
    [
        new("nao_boleta", "nao", "Kalyonun ambarını deftere geçir", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("vecinos", 2), ("frailes", 1), ("tercio", -1))),
        new("nao_cavite", "nao", "Cavite tersanesine kereste yolu", 500, 26, ["nao_boleta"], [], [],
            [new("production:ship", 1.08), new("route:acapulco", 1.04)], O(("tercio", 4), ("principales", -3))),
        new("nao_pancada", "nao", "Cunk mallarını toptan al (pancada)", 500, 26, ["nao_boleta"], [], ["nao_serbest"],
            [new("route:china", 1.07)], O(("vecinos", 4), ("sangley", -4))),
        new("nao_serbest", "nao", "Parián'da herkes kendi fiyatına satsın", 500, 26, ["nao_boleta"], [], ["nao_pancada"],
            [new("route:china", 1.07)], O(("sangley", 5), ("vecinos", -3))),
        new("nao_altin", "nao", "Her yıl iki kalyon", 1200, 52, ["nao_cavite"], ["nao_pancada", "nao_serbest"], [],
            [new("trade", 1.07)], O(("vecinos", 6), ("frailes", 2), ("principales", -5)), FromYear: 1620, Capstone: true),
        new("rakip_makao", "rakip", "Makao'nun gemisinden önce davran", 300, 26, ["nao_boleta"], [], [],
            [new("route:china", 1.05)], O(("vecinos", 3), ("frailes", -1))),
        new("zanaat_kopru", "zanaat", "Pasig'e köprü", 500, 26, [], [], [],
            [new("production", 1.03)], O(("sangley", 3), ("principales", 3), ("tercio", -2))),
        new("zanaat_dok", "zanaat", "Tondo'nun pamuk tezgâhları", 400, 26, ["zanaat_kopru"], [], [],
            [new("production:cloth", 1.08)], O(("principales", 4), ("vecinos", -2))),
        new("zanaat_kiremit", "zanaat", "Çinli ustalara tuğla ve kiremit ocağı", 400, 26, ["zanaat_kopru"], [], [],
            [new("production:bricks", 1.10)], O(("sangley", 4), ("vecinos", 1), ("tercio", -2))),
        new("zanaat_halat", "zanaat", "Abakadan gemi halatı", 400, 26, ["zanaat_dok"], [], [],
            [new("production:rope", 1.10)], O(("principales", 3), ("tercio", 2), ("sangley", -1))),
        new("zanaat_usta", "zanaat", "Her zanaatın ustası Parián'da", 1200, 52, ["zanaat_kiremit"], ["zanaat_dok", "zanaat_halat"], [],
            [new("production", 1.06)], O(("sangley", 6), ("vecinos", -4)), FromYear: 1620, Capstone: true),
        new("sur_hendek", "sur", "Surun önüne hendek", 400, 26, [], [], [],
            [new("corsair_defense", 1.05)], O(("tercio", 3), ("vecinos", 1), ("sangley", -2))),
        new("sur_hastane", "sur", "San Juan ve San Lazaro hastaneleri", 500, 26, ["sur_hendek"], [], [],
            [], O(("frailes", 4), ("principales", 3)), Reputation: 4),
        new("sur_audiencia", "sur", "Söz yargıçlarındır", 400, 26, ["sur_hendek"], [], ["sur_piskopos"],
            [new("trade", 1.03)], O(("vecinos", 6), ("frailes", -6)), Reputation: 2),
        new("sur_piskopos", "sur", "Başpiskoposla el ele", 400, 26, ["sur_hendek"], [], ["sur_audiencia"],
            [], O(("frailes", 7), ("principales", 2), ("vecinos", -5)), Reputation: 3),
        new("sur_tabip", "sur", "Kapının iki yanına aynı yargıç", 600, 26, ["sur_hastane"], [], [],
            [], O(("sangley", 6), ("principales", 3), ("vecinos", -3), ("tercio", -2)), Reputation: 3),
        new("sur_sehir", "sur", "Surun içi ve dışı", 1200, 52, ["sur_tabip"], ["sur_audiencia", "sur_piskopos"], [],
            [], O(("sangley", 5), ("principales", 5), ("vecinos", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_yeniden", "donem", "Yanan sokakları taştan kur", 700, 26, [], [], [],
            [new("production:bricks", 1.06)], O(("vecinos", 4), ("sangley", 2)), Reputation: 3, FromYear: 1603, ToYear: 1606),
        new("donem_ternate", "donem", "Ternate seferine pirinç ve kürekçi", 700, 26, [], [], [],
            [new("route:moluccas", 1.08)], O(("tercio", 5), ("frailes", 2), ("principales", -5)), Reputation: 2, FromYear: 1605, ToYear: 1607),
        new("donem_kolej", "donem", "Santo Tomás koleji", 500, 26, [], [], [],
            [], O(("frailes", 6), ("vecinos", 2)), Reputation: 3, FromYear: 1611, ToYear: 1619),
        new("donem_burc", "donem", "Felemenklere karşı denize bakan burçlar", 700, 26, [], [], [],
            [new("corsair_defense", 1.08)], O(("tercio", 5), ("vecinos", 2), ("sangley", -2)), FromYear: 1609, ToYear: 1624),
        new("donem_formosa", "donem", "Formosa'daki San Salvador'a gemi", 600, 26, [], [], [],
            [new("route:china", 1.05)], O(("tercio", 3), ("frailes", 3), ("vecinos", -2)), FromYear: 1626, ToYear: 1637),
        new("donem_moloz", "donem", "Depremden sonra alçak evler", 700, 26, [], [], [],
            [new("production:bricks", 1.06)], O(("vecinos", 3), ("frailes", 3), ("sangley", 2)), Reputation: 3, FromYear: 1645, ToYear: 1650),
        new("donem_katedral", "donem", "Dördüncü katedral", 700, 26, [], [], [],
            [], O(("frailes", 6), ("principales", -2)), Reputation: 3, FromYear: 1654, ToYear: 1662),
    ];

    private static (string Name, WarEvent[] Events) ManilaWars() => ("Adaların savaşları",
    [
        new("levy", "Ternate'deki kaleler ve donanma için emir çıktı: şehir pirinç, kürekçi ve gümüş verecek.",
            [1602, 1605, 1609, 1612, 1615, 1619, 1624, 1628, 1633, 1637, 1641, 1645, 1648, 1653, 1658, 1663, 1669, 1675, 1682, 1688, 1694], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Köylere ve Parián'a böl", Reputation: 1, Opinion: [("principales", -4, 52), ("sangley", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Meksika'ya yaz, yarısını oradan iste (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Kıyı teknelerini donanmaya ver", Reputation: 2,
                Opinion: [("tercio", 2, 52)], Modifier: ("route:provinces", 0.94, 52), Requires: ["levent"]),
            new("elders", "Beyler ve Çinli kaptanla adil bölüştür", Reputation: 1,
                Opinion: [("principales", -2, 52), ("sangley", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("noort", "İki Felemenk gemisi körfezin ağzında demirledi ve gelen cunkları soyuyor. Limanda savaş gemisi yok. Yargıç Antonio de Morga bir yük gemisi olan San Diego'ya kaleden on dört top taşıttı ve denize açılmak istiyor.",
            [1600], 48, "ballast",
        [
            new("sail", "Bugün açılsın, Felemenkler kaçmasın", Reputation: -1, Opinion: [("tercio", 4, 52), ("vecinos", -3, 52)]),
            new("ballast", "Önce gemiyi boşalt, safra koy, topları dene (300)", Cost: 300, Reputation: 3, Opinion: [("tercio", 2, 52)]),
            new("stay", "Kimse açılmasın, cunklara haber sal", Opinion: [("sangley", 4, 52), ("tercio", -4, 52)], Modifier: ("route:china", .94, 26)),
            new("board", "Kürekli teknelerle gece yanaş", Reputation: 2, Opinion: [("tercio", 5, 52), ("principales", 2, 52)], Requires: ["gozupek", "levent"]),
        ]),
        new("parian", "Aylardır herkes aynı şeyi söylüyor: Çinliler ayaklanacak. Çinliler de aynı şeyi duyuyor: İspanyollar hepimizi öldürecek. Bu gece ırmağın ötesinde ateşler yandı ve Parián'da silahlar bileniyor.",
            [1603], 40, "word",
        [
            new("word", "Parián'a tek başına git ve söz ver", Reputation: 4, Opinion: [("sangley", 7, 104), ("tercio", -4, 52), ("vecinos", -4, 52)], Modifier: ("route:china", .95, 26)),
            new("inside", "Kapıları aç, sığınmak isteyen Çinlileri içeri al (400)", Cost: 400, Reputation: 3, Opinion: [("sangley", 5, 104), ("frailes", 2, 52), ("vecinos", -5, 52)], Modifier: ("trade", .95, 26)),
            new("guns", "Kapıları kapat, topları Parián'a çevir", Reputation: -5, Opinion: [("tercio", 4, 52), ("vecinos", 3, 52), ("sangley", -12, 156)], Modifier: ("route:china", .74, 104)),
            new("captain", "Çinli kaptan Juan Bautista de Vera'yı aracı yap", Reputation: 4, Opinion: [("sangley", 6, 104), ("frailes", 1, 52), ("tercio", -3, 52)], Requires: ["diplomat"]),
        ]),
        new("wittert", "Amiral Wittert beş aydır körfezin ağzında bekliyor. Yirmi üç tüccar gemisi aldı ve cunkların ipeğini kendi ambarına taşıyor. Cavite'de kalyonlar hazırlanıyor ama topları eksik.",
            [1610], 14, "foundry",
        [
            new("foundry", "Dökümhaneye bakır ve ustalar ver (500)", Cost: 500, Reputation: 3, Opinion: [("tercio", 5, 52), ("sangley", 2, 52)]),
            new("bells", "Kiliselerin çanlarını iste", Reputation: 1, Opinion: [("tercio", 4, 52), ("frailes", -5, 52)]),
            new("lights", "Kıyıda ateş yak, cunkları başka limana çevir", Opinion: [("sangley", 4, 52), ("vecinos", 1, 52), ("tercio", -2, 52)], Modifier: ("route:china", .94, 26)),
            new("dawn", "Gün ağarırken bas, demir alacak vakti olmasın", Reputation: 3, Opinion: [("tercio", 6, 52), ("vecinos", 2, 52)], Requires: ["gozupek", "levent"]),
        ]),
        new("calamba", "Calamba'nın pirinç tarlalarına zorla yerleştirilen Çinliler ayaklandı. Üç yüzü bu yaz hummadan ölmüştü. Kalabalık, göl kıyısından şehre yürüyor ve Parián'da herkes kapısını sürgülemiş.",
            [1639], 48, "rents",
        [
            new("rents", "Kiraları sil, isteyen Parián'a dönsün", Reputation: 3, Opinion: [("sangley", 7, 104), ("vecinos", -5, 52), ("frailes", -2, 52)], Modifier: ("trade", .95, 26)),
            new("road", "Yolu San Pedro Makati'de kes, şehre dokundurma", Opinion: [("tercio", 4, 52), ("principales", -2, 52), ("sangley", -3, 52)], Modifier: ("trade", .92, 26)),
            new("order", "Şehirdeki bütün Çinlileri cezalandır", Reputation: -6, Opinion: [("tercio", 3, 52), ("sangley", -14, 156)], Modifier: ("route:china", .72, 104)),
            new("envoy", "Bir Dominiken ve bir Çinli tüccarla göle git", Reputation: 4, Opinion: [("sangley", 5, 104), ("frailes", 3, 52), ("tercio", -2, 52)], Requires: ["diplomat", "halk_adami"]),
        ]),
        new("naval", "On sekiz Felemenk gemisi yolda. Bütün donanma iki yaşlı kalyon: Encarnación ve Rosario. Tahtaları çürük, topları kaleden sökülecek. Şehir hâlâ geçen kışki depremin molozunun içinde.",
            [1646], 9, "vow",
        [
            new("vow", "Tayfayla birlikte Tesbih Meryemi'ne adak ada", Reputation: 3, Opinion: [("frailes", 5, 52), ("tercio", 3, 52)]),
            new("timber", "Evlerin kirişlerini kalyonlara ver (500)", Cost: 500, Reputation: 2, Opinion: [("tercio", 5, 52), ("vecinos", -2, 52)]),
            new("river", "Kalyonları ırmağa çek, toplarla bekle", Opinion: [("vecinos", 2, 52), ("tercio", -4, 52)], Modifier: ("route:acapulco", .86, 52)),
            new("strait", "San Bernardino boğazında, dar yerde bekle", Reputation: 3, Opinion: [("tercio", 6, 52), ("vecinos", 2, 52)], Requires: ["levent"]),
        ]),
        // Zheng Chenggong (Koxinga) took the Dutch fort on Formosa and sent the friar Vittorio Riccio with a demand for tribute.
        // He died the same summer, before any fleet sailed.
        new("kosinga", "Kosinga, Formosa'daki Felemenk kalesini aldı. Mandarin giysili bir İtalyan papaz, Vittorio Riccio, mektubunu getirdi: ya haraç ya savaş. Ternate ve Zamboanga'daki asker geri çağrıldı. Parián'da kalabalık toplanıyor ve topçular fitil yaktı.",
            [1662], 21, "register",
        [
            new("priest", "Ateş ettirme, papazı kalabalığa gönder", Reputation: 5, Opinion: [("sangley", 8, 104), ("frailes", 3, 52), ("tercio", -4, 52)], Modifier: ("route:china", .95, 26)),
            new("ships", "Gitmek isteyen Çinlilere gemi ve pirinç ver (500)", Cost: 500, Reputation: 3, Opinion: [("sangley", 6, 104), ("vecinos", -3, 52)], Modifier: ("trade", .95, 52)),
            new("register", "Herkes kaydolsun, kaydolan evinde kalsın", Opinion: [("sangley", -3, 52), ("vecinos", 2, 52)], Modifier: ("trade", .94, 26)),
            new("fire", "Topçular ateş etsin", Reputation: -7, Opinion: [("tercio", 4, 52), ("sangley", -14, 156)], Modifier: ("route:china", .7, 104)),
            new("answer", "Mektuba kendin cevap yaz, papazla geri yolla", Reputation: 4, Opinion: [("sangley", 4, 104), ("tercio", 2, 52)], Requires: ["diplomat"]),
        ]),
    ]);

    private static Rival ManilaRival() => new("felemenk_dogu", "Felemenk Kumpanyası", ["china", "moluccas"], new()
    {
        ["nao_pancada"] = -3, ["nao_serbest"] = -5, ["nao_altin"] = -6, ["donem_burc"] = -8, ["donem_ternate"] = -6, ["donem_formosa"] = -4,
        ["sur_piskopos"] = 3, ["rakip_makao"] = -4, ["zanaat_halat"] = 2,
    });

    private static EventChains.Chain[] ManilaChains() =>
    [
        // The stone cathedral of 1592 fell in the earthquake of 31 December 1600. The next one stood in 1614.
        new("deprem", "Yılın son gecesi", 1601, 1601, NextWeeks: 9, OutcomeWeeks: 30, Stages:
        [
            new("night", "Yılın son gecesi yer sallandı. Taş katedral çöktü, kiremitler sokaklara yağdı. İnsanlar meydanda, ıslak hasırların üstünde sabahı bekliyor ve yer hâlâ ara ara oynuyor.",
                [new("tents", "Meydana çadır ve pirinç gönder (300)", Cost: 300, Reputation: 2, Moods: [("principales", 3, 52), ("vecinos", 2, 52)]),
                 new("walls", "Önce sura ve cephaneliğe bak", Moods: [("tercio", 4, 52), ("frailes", -3, 52)]),
                 new("procession", "Başpiskoposla sokaklarda yürü", Reputation: 1, Moods: [("frailes", 4, 52)])], "tents"),
            new("build", "Moloz kaldırıldı. Başpiskopos katedrali eskisi gibi taştan ve yüksek istiyor. Çinli ustalar başını sallıyor: 'Alt kat taş, üst kat ahşap. Yer sallanınca ağaç eğilir, taş düşer.'",
                [new("stone", "Taştan ve yüksek yap (500)", Cost: 500, Moods: [("frailes", 5, 52), ("sangley", -1, 52)]),
                 new("timber", "Çinli ustaları dinle", Moods: [("sangley", 5, 52), ("frailes", -2, 52)]),
                 new("houses", "Katedral beklesin, önce evler", Reputation: 1, Moods: [("vecinos", 4, 52), ("frailes", -4, 52)])], "timber"),
        ], Results:
        [
            R("Yeni evlerin altı taş, üstü ahşap, pencereleri istiridye kabuğu. Yer yine sallandı ve kimse sokağa kaçmadı.", [("build", "timber")], reputation: 3, moods: [("sangley", 4, 104), ("vecinos", 2, 104)]),
            R("Katedralin duvarları yükseliyor. Çinli ustalar altından geçerken adımlarını sıklaştırıyor.", [("build", "stone")], reputation: 1, moods: [("frailes", 5, 104)]),
            R("Sokaklar yeniden doldu. Katedralin yerinde bir çatı, altında bir sunak var.", [], reputation: 1),
        ]),
        // In spring 1603 three mandarins came to look for a mountain of gold at Cavite. On 30 April a fire took some 260 houses.
        new("altindag", "Altın dağı", 1603, 1603, NextWeeks: 7, OutcomeWeeks: 18, Stages:
        [
            new("mandarins", "Çin'den üç mandarin geldi. Tahtırevanla, davullarla sokaktan geçtiler. Cavite'de altından bir dağ varmış, imparator öğrenmek istiyor. Şehirde kimse buna inanmıyor: 'Bunlar surları saymaya geldi.'",
                [new("show", "Onları Cavite'ye götür, baksınlar", Reputation: 2, Moods: [("sangley", 4, 52), ("tercio", -2, 52)]),
                 new("feast", "Ağırla, hediye ver ve yolcu et (300)", Cost: 300, Moods: [("sangley", 3, 52), ("vecinos", 1, 52)]),
                 new("cane", "Davullarını sustur, kimseye değnek vurdurma", Moods: [("vecinos", 3, 52), ("frailes", 2, 52), ("sangley", -5, 52)])], "show"),
            new("fire", "Nisanın son günü yangın çıktı: iki yüz altmış ev, Dominiken manastırı, hastane ve kralın ambarları. Kapıdaki asker, yardıma koşan Çinlileri içeri almadı. Şimdi herkes yangını onların çıkardığını söylüyor.",
                [new("truth", "Yangının kaza olduğunu çarşıda okut", Reputation: 2, Moods: [("sangley", 6, 104), ("vecinos", -3, 52)]),
                 new("masons", "Çinli ustaları işe al, duvarcı sen öde (400)", Cost: 400, Moods: [("sangley", 5, 104), ("vecinos", 2, 52)]),
                 new("clear", "Sura yakın Çinli evlerini yıktır", Moods: [("tercio", 4, 52), ("vecinos", 2, 52), ("sangley", -7, 104)])], "masons"),
        ], Results:
        [
            R("Çinli kaptan akşam sana bir sepet portakal getirdi. 'Çocuklar yine sokakta oynuyor,' dedi.", [("fire", "truth")], reputation: 3, moods: [("sangley", 4, 104)], route: ("china", 1.04, 52)),
            R("Yanan sokaklar Çinli ustaların elinden kiremitli çıktı. İşi biten, akşam yemeğini aynı sofrada yiyor.", [("fire", "masons")], reputation: 2, moods: [("sangley", 3, 104)]),
            R("Surun önü boş ve düz. Parián'da insanlar eşyalarını toplamadan uyumuyor.", [("fire", "clear")], reputation: -2, moods: [("sangley", -4, 104)], route: ("china", .95, 52)),
            R("Mandarinler gitti, dağ bulunmadı. Şehir yarı yarıya yandı ve herkes birbirine bakıyor.", [], reputation: 0),
        ]),
        // Takayama Ukon and some 300 Christians were put on ships at Nagasaki on 8 November 1614. He died in Manila forty-four days after landing.
        new("surgun", "Nagasaki'den sürgünler", 1614, 1614, NextWeeks: 6, OutcomeWeeks: 26, Stages:
        [
            new("quay", "Nagasaki'den gelen gemilerde üç yüz Japon Hristiyan var. Şogun onları ülkeden attı. En önde ihtiyar bir bey yürüyor: Takayama Ukon, bir zamanlar kale sahibi. Elinde yalnız bir tesbih var.",
                [new("salute", "Surdan top attır, onu kapıda karşıla", Reputation: 3, Moods: [("frailes", 5, 52), ("tercio", 1, 52)]),
                 new("land", "Dilao'da toprak ve kereste ver (400)", Cost: 400, Moods: [("frailes", 3, 52), ("principales", -1, 52)]),
                 new("quiet", "Sessizce indir, Japonya ile ticaret bozulmasın", Moods: [("vecinos", 3, 52), ("frailes", -4, 52)])], "salute"),
            new("fever", "Ukon hummadan yatıyor. Birkaç subay başka bir şey düşünüyor: onu Japonya'ya bir orduyla geri göndermek. O hepsine teşekkür etti ve gülümsedi.",
                [new("leave", "Onu rahat bırak, hekim gönder", Reputation: 2, Moods: [("frailes", 3, 52)]),
                 new("plan", "Subayları dinle, haritaları açtır", Moods: [("tercio", 4, 52), ("vecinos", -3, 52)]),
                 new("pension", "Ailesine maaş bağla (200)", Cost: 200, Moods: [("frailes", 4, 52), ("vecinos", -1, 52)])], "leave"),
        ], Results:
        [
            R("Ukon şubatta öldü. Bütün şehir cenazesindeydi: İspanyollar, Tagaloglar, Japonlar, Çinliler. Dilao'daki Japonlar artık burada kalacak.", [("quay", "salute")], reputation: 4, moods: [("frailes", 4, 104)]),
            R("Dilao'da yeni evler var. Kılıç ustası çapa dövüyor, ama biri isterse kılıç da dövüyor.", [("quay", "land")], reputation: 2, moods: [("tercio", 4, 104), ("frailes", 2, 104)]),
            R("Ukon öldü ve sessizce gömüldü. Nagasaki'nin kaptanları gelmeye devam ediyor.", [], reputation: 1, route: ("japan", 1.04, 52)),
        ]),
    ];
}
