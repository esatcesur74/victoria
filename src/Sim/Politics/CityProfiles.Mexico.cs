using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Mexico City in 1600: a chessboard of straight streets on an island in a salt lake, built out of the stones of Tenochtitlan.
// Around the Spanish middle lie the two Indian cities, San Juan Tenochtitlan and Santiago Tlatelolco, each with its own governor
// and council. A thousand canoes and three thousand mules come in every day (Vázquez de Espinosa). Silver goes out to Seville and
// Manila, and the water comes back every few years. The anchors are historical (the flood of 1604, the tunnel of Huehuetoca begun in
// November 1607, the thirty-five people hanged on 2 May 1612, Spilbergen at Acapulco in October 1615, the riot of 15 January 1624, the
// flood of 21 September 1629, Veracruz sacked in May 1683, the maize riot of 8 June 1692). The hangings of 1612 followed a plot that
// even the diarist Chimalpahin doubted; nothing in the game makes them a gain. Costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Mexico = "mexico_1600";

    private static EstateDef[] MexicoEstates() =>
    [
        E("consulado", "Consulado tüccarları", 1700, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("mitra", "Başpiskopos ve manastırlar", 1600, ["low_bread_price"], ["free_exports"], ("order", .08)),
        E("regidores", "Cabildo ve encomendero aileleri", 1500, ["wages_paid_on_time"], ["high_tithe"], ("order", .08)),
        E("parcialidades", "San Juan ve Tlatelolco cumhuriyetleri", 1100, ["low_bread_price"], ["high_tithe"], ("order", .05)),
        E("agremiados", "Loncalar ve dokuma evleri", 900, ["guild_protection"], ["guild_competition"], ("production", .06)),
    ];

    private static Focus[] MexicoTree() =>
    [
        new("gumus_defter", "gumus", "Consulado'ya kendi mahkemesi", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("consulado", 3), ("regidores", -1))),
        new("gumus_yol", "gumus", "Zacatecas yoluna hanlar ve barış erzakı", 500, 26, ["gumus_defter"], [], [],
            [new("route:zacatecas", 1.08)], O(("consulado", 3), ("parcialidades", 1), ("regidores", -2))),
        new("gumus_nao", "gumus", "Manila kalyonuna sınırsız sandık", 500, 26, ["gumus_defter"], [], ["gumus_sevilla"],
            [new("route:galleon", 1.07)], O(("consulado", 5), ("agremiados", -4))),
        new("gumus_sevilla", "gumus", "Önce Sevilla filosu yüklensin", 500, 26, ["gumus_defter"], [], ["gumus_nao"],
            [new("route:veracruz", 1.07)], O(("agremiados", 3), ("mitra", 2), ("consulado", -3))),
        new("gumus_kavsak", "gumus", "İki okyanusun ortasındaki şehir", 1200, 52, ["gumus_yol"], ["gumus_nao", "gumus_sevilla"], [],
            [new("trade", 1.07)], O(("consulado", 6), ("regidores", 2), ("parcialidades", -5)), FromYear: 1620, Capstone: true),
        new("rakip_puebla", "rakip", "Unu ve kumaşı Puebla'dan önce sat", 300, 26, ["gumus_defter"], [], [],
            [new("route:veracruz", 1.05)], O(("agremiados", 3), ("mitra", -1))),
        new("obraje_plateros", "obraje", "Gümüşçüler sokağı", 500, 26, [], [], [],
            [new("production", 1.03)], O(("agremiados", 4), ("consulado", 1), ("parcialidades", -1))),
        new("obraje_ipek", "obraje", "Şehrin ipek tezgâhları", 400, 26, ["obraje_plateros"], [], [],
            [new("production:silk_cloth", 1.08)], O(("agremiados", 4), ("consulado", -2))),
        new("obraje_kapi", "obraje", "Obrajelerin kapısı açık kalsın", 400, 26, ["obraje_plateros"], [], [],
            [new("production:cloth", 1.05)], O(("parcialidades", 5), ("mitra", 2), ("agremiados", -3)), Reputation: 2),
        new("obraje_tezontle", "obraje", "Tezontle ocakları ve yerli taşçılar", 400, 26, ["obraje_ipek"], [], [],
            [new("production:bricks", 1.10)], O(("parcialidades", 3), ("mitra", 2), ("regidores", -1))),
        new("obraje_usta", "obraje", "İki yüz zanaatın çarşısı", 1200, 52, ["obraje_tezontle"], ["obraje_ipek", "obraje_kapi"], [],
            [new("production", 1.06)], O(("agremiados", 6), ("consulado", -4)), FromYear: 1620, Capstone: true),
        new("gol_kopru", "gol", "Kanalları tarat, köprüleri onart", 400, 26, [], [], [],
            [new("trade", 1.02)], O(("parcialidades", 2), ("regidores", 2), ("consulado", -1))),
        new("gol_kemer", "gol", "Santa Fe suyuna taş kemer", 500, 26, ["gol_kopru"], [], [],
            [], O(("mitra", 3), ("agremiados", 3)), Reputation: 4),
        new("gol_set", "gol", "Gölü tut: setler, bentler, kapaklar", 400, 26, ["gol_kopru"], [], ["gol_tunel"],
            [new("route:chalco", 1.06)], O(("parcialidades", 6), ("regidores", -5)), Reputation: 2),
        new("gol_tunel", "gol", "Gölü boşalt: dağın altından tünel", 400, 26, ["gol_kopru"], [], ["gol_set"],
            [new("trade", 1.03)], O(("regidores", 6), ("consulado", 2), ("parcialidades", -6)), Reputation: 2),
        new("gol_ucret", "gol", "Set işçisine gündelik, kürek ve ekmek", 600, 26, ["gol_kemer"], [], [],
            [], O(("parcialidades", 7), ("mitra", 2), ("regidores", -3), ("consulado", -1)), Reputation: 3),
        new("gol_sehir", "gol", "Suyun üstündeki şehir", 1200, 52, ["gol_ucret"], ["gol_set", "gol_tunel"], [],
            [], O(("parcialidades", 5), ("mitra", 4), ("regidores", -3)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_geri", "donem", "Toplanan köylere eski yurtlarını geri ver", 700, 26, [], [], [],
            [new("route:chalco", 1.05)], O(("parcialidades", 7), ("regidores", -4)), Reputation: 3, FromYear: 1603, ToYear: 1608),
        new("donem_guadalupe", "donem", "Guadalupe yolunu yeniden yükselt", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("mitra", 5), ("consulado", 2), ("parcialidades", -3)), Reputation: 2, FromYear: 1604, ToYear: 1609),
        new("donem_acapulco", "donem", "Acapulco'ya bir kale", 700, 26, [], [], [],
            [new("corsair_defense", 1.08)], O(("consulado", 5), ("regidores", 2), ("mitra", -2)), FromYear: 1615, ToYear: 1621),
        new("donem_dolap", "donem", "Selden kalan evlere kireç ve kiriş", 700, 26, [], [], [],
            [new("production:bricks", 1.06)], O(("mitra", 3), ("regidores", 3), ("agremiados", 2)), Reputation: 3, FromYear: 1634, ToYear: 1640),
        new("donem_barlovento", "donem", "Barlovento donanmasına gemi parası", 600, 26, [], [], [],
            [new("route:veracruz", 1.05)], O(("consulado", 3), ("regidores", 2), ("agremiados", -3)), FromYear: 1636, ToYear: 1648),
        new("donem_katedral", "donem", "Katedralin kubbesini kapat", 700, 26, [], [], [],
            [], O(("mitra", 6), ("agremiados", 2), ("parcialidades", -2)), Reputation: 3, FromYear: 1653, ToYear: 1667),
        new("donem_ambar", "donem", "Mısır ambarını kurak yıla göre doldur", 600, 26, [], [], [],
            [], O(("parcialidades", 5), ("agremiados", 3), ("regidores", -4)), Reputation: 3, FromYear: 1690, ToYear: 1696),
    ];

    private static (string Name, WarEvent[] Events) MexicoWars() => ("Gölün ve krallığın dertleri",
    [
        new("levy", "Kral para istiyor: Manila'nın kaleleri, kıyıların bekçileri ve filo için. Şehir gümüş, un ve asker verecek.",
            [1602, 1606, 1610, 1614, 1617, 1621, 1626, 1631, 1636, 1640, 1644, 1649, 1654, 1659, 1664, 1669, 1674, 1680, 1686, 1690, 1695], 12, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve iki yerli cumhuriyete böl", Reputation: 1, Opinion: [("parcialidades", -4, 52), ("agremiados", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Consulado ile pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Kıyıya gönüllü bir bölük yolla", Reputation: 2,
                Opinion: [("regidores", 2, 52)], Modifier: ("route:veracruz", 0.94, 52), Requires: ["levent"]),
            new("elders", "İki cumhuriyetin valileriyle adil bölüştür", Reputation: 1,
                Opinion: [("parcialidades", -1, 52), ("agremiados", -1, 52)], Requires: ["halk_adami"]),
        ]),
        // Torquemada rebuilt the causeway of Guadalupe with 1,500 to 2,000 Indian workers a day, who were not paid at first. A plan to drain
        // the lake was turned down on 15 January 1605.
        new("gua", "Ağustos yağmurları gölü sokaklara taşıdı. San Francisco'nun önünde kanoyla geziliyor, kerpiç evler geceleri çöküyor. Genel vali setleri ve yolları onartmak istiyor. Bir kâhya gölü boşaltmanın hesabını getirdi: 468.487 peso ve on beş bin işçi.",
            [1604], 34, "dikes",
        [
            new("dikes", "Setleri ve taş yolları onar", Reputation: 2, Opinion: [("mitra", 2, 52), ("parcialidades", -4, 52)]),
            new("wages", "Onar, ama her işçiye gündelik öde (500)", Cost: 500, Reputation: 4, Opinion: [("parcialidades", 6, 104), ("mitra", 2, 52), ("regidores", -2, 52)]),
            new("houses", "Önce yerli mahallelerine tahta ve ekmek", Reputation: 1, Opinion: [("parcialidades", 5, 52), ("consulado", -3, 52)], Modifier: ("trade", .95, 26)),
            new("friar", "İşi Torquemada'ya ver, o herkesin dilini bilir", Reputation: 3, Opinion: [("mitra", 4, 52), ("parcialidades", 2, 52)], Requires: ["diplomat", "halk_adami"]),
        ]),
        // The tunnel of Huehuetoca was begun on 28 November 1607; 4,500 Indians were drafted for it, and 3,000 more in 1608.
        new("tunel", "Su üçüncü kez geldi. Matbaacı, saatçi ve kozmograf Enrico Martínez dağın altından bir tünel açacak: Huehuetoca'dan, göllerin suyu denize gitsin diye. Dört bin beş yüz yerli işçi yazıldı. Kuyuların dibinde toprak akıyor ve her hafta ölüler çıkarılıyor.",
            [1607], 48, "draft",
        [
            new("draft", "İşçi yazımı sürsün, yağmurdan önce bitsin", Reputation: 1, Opinion: [("regidores", 4, 52), ("parcialidades", -7, 104)]),
            new("hospital", "Kuyuların başına hastane ve gündelik (600)", Cost: 600, Reputation: 4, Opinion: [("parcialidades", 4, 104), ("mitra", 3, 52), ("regidores", -1, 52)]),
            new("lining", "Yavaşlat: tüneli taşla ör, akmasın", Reputation: 2, Opinion: [("agremiados", 3, 52), ("regidores", -3, 52)], Modifier: ("trade", .96, 52)),
            new("shaft", "Kuyuya kendin in, ustabaşılarla konuş", Reputation: 3, Opinion: [("parcialidades", 5, 52), ("regidores", 1, 52)], Requires: ["gozupek", "halk_adami"]),
        ]),
        new("paskalya", "Kutsal Hafta. Genel vali öldü, şehri yargıçlar yönetiyor. Herkes aynı şeyi fısıldıyor: siyahlar ayaklanacak. Oysa geçen kış bin beş yüz kişi, sahibinin döverek öldürdüğü bir kadının tabutunu taşımıştı, elleri boş. Alaylar yasaklandı, kiliseler kapalı. Yargıçlar cemaatlerin büyüklerini tutukladı.",
            [1612], 16, "proof",
        [
            new("proof", "Yargıçlardan delil iste, dedikodu değil", Reputation: 4, Opinion: [("mitra", 3, 52), ("regidores", -4, 52), ("consulado", -2, 52)]),
            new("owner", "Kadının sahibini yargıla", Reputation: 5, Opinion: [("mitra", 2, 104), ("parcialidades", 3, 52), ("regidores", -7, 104)]),
            new("watch", "Devriye gezdir, tutukluları içeride tut", Opinion: [("regidores", 2, 52), ("agremiados", -2, 52)], Modifier: ("trade", .94, 26)),
            new("gallows", "Meydana darağacı kurulsun", Reputation: -7, Opinion: [("regidores", 4, 52), ("mitra", -4, 52), ("agremiados", -4, 104)], Modifier: ("trade", .92, 52)),
            new("walk", "Alayı serbest bırak, cemaatlerle birlikte yürü", Reputation: 5, Opinion: [("mitra", 5, 104), ("agremiados", 2, 52), ("regidores", -4, 52)], Requires: ["gozupek", "halk_adami"]),
        ]),
        new("spilbergen", "Beş Felemenk gemisi Acapulco koyuna girdi. Amiral Joris van Spilbergen beyaz bayrak çekti: esirleri verecek, karşılığında et, limon ve su istiyor. Kıyıda birkaç top var. Manila kalyonu ise her gün görünebilir.",
            [1615], 42, "trade",
        [
            new("trade", "Değiş tokuş et: esirlere karşı erzak", Reputation: 2, Opinion: [("mitra", 2, 52), ("regidores", -1, 52)]),
            new("fires", "Kıyı boyunca ateş yak, kalyonu uyar (300)", Cost: 300, Reputation: 3, Opinion: [("consulado", 5, 52)]),
            new("levy_road", "Şehirden Acapulco'ya bir bölük yolla", Opinion: [("regidores", 4, 52), ("agremiados", -2, 52)], Modifier: ("route:galleon", .94, 26)),
            new("fort", "Mühendis Adrian Boot'a bir kale çizdir", Reputation: 3, Opinion: [("consulado", 4, 52), ("regidores", 2, 52)], Requires: ["levent", "diplomat"]),
        ]),
        new("tumulto", "Genel vali Gelves mısır istifçilerinin peşinde, başpiskopos Pérez de la Serna ise valinin. Başpiskopos şehri aforoz etti, vali onu katıra bindirip sürgüne yolladı. Bu sabah meydan doldu: 'Yaşasın İsa! Kahrolsun kötü yönetim!' Sarayın kapısı yanıyor.",
            [1624], 3, "bell",
        [
            new("bell", "Manastırların kapısını aç, yaralıları içeri al", Reputation: 3, Opinion: [("mitra", 3, 52), ("agremiados", 2, 52)]),
            new("viceroy", "Valiyi arka kapıdan San Francisco'ya kaçır", Reputation: 2, Opinion: [("parcialidades", 2, 52), ("mitra", -5, 104), ("regidores", -2, 52)]),
            new("bishop", "Başpiskoposu geri çağırt", Reputation: 1, Opinion: [("mitra", 7, 104), ("consulado", 2, 52)], Modifier: ("trade", .95, 26)),
            new("maize", "Ambarı aç, mısırı eski fiyata sat (600)", Cost: 600, Reputation: 4, Opinion: [("parcialidades", 5, 104), ("agremiados", 4, 52), ("consulado", -4, 52)]),
            new("talk", "Sarayın balkonuna çık ve kalabalıkla konuş", Reputation: 4, Opinion: [("agremiados", 4, 52), ("mitra", 1, 52)], Requires: ["gozupek", "diplomat"]),
        ]),
        // A cloudburst on the night of 21 September 1629 put the city under water for years. A town councillor measured from 2.7 to 8.3 feet.
        new("sel", "Aziz Matta gecesi otuz altı saat yağmur yağdı ve şehir artık bir göl. Ayin damlarda yapılıyor, komşu komşuya kanoyla gidiyor, kerpiç mahalleler eridi. Suyun ne zaman çekileceğini kimse bilmiyor. Şimdiden bir söz dolaşıyor: bu şehri karaya taşıyalım.",
            [1629], 39, "planks",
        [
            new("planks", "Evden eve tahta köprü, meydana kano iskelesi", Reputation: 2, Opinion: [("consulado", 3, 52), ("agremiados", 3, 52)], Modifier: ("trade", .9, 104)),
            new("bread", "Damlardaki ailelere kanoyla ekmek (700)", Cost: 700, Reputation: 5, Opinion: [("parcialidades", 6, 104), ("mitra", 4, 52)], Modifier: ("trade", .9, 104)),
            new("move", "Şehri Tacubaya'ya taşımayı görüş", Reputation: -2, Opinion: [("parcialidades", 2, 52), ("mitra", -5, 104), ("regidores", -7, 104)], Modifier: ("trade", .86, 104)),
            new("dykes", "Yerli ustaların eski setini yeniden kur", Reputation: 4, Opinion: [("parcialidades", 6, 104), ("regidores", -2, 52)], Modifier: ("trade", .93, 78), Requires: ["halk_adami"]),
        ]),
        new("lorencillo", "Veracruz'dan atlı geldi: korsanlar iki İspanyol gemisiyle aldatıp gece karaya çıkmış. Başlarında Lorencillo dedikleri Laurens de Graaf ile Van Hoorn var. Bütün şehri kiliseye kapattılar. Özgür siyahları ve melezleri köle diye satmak için gemilere dolduruyorlar.",
            [1683], 21, "ransom",
        [
            new("ransom", "Rehinelerin fidyesine para yolla (600)", Cost: 600, Reputation: 4, Opinion: [("consulado", 2, 52), ("mitra", 4, 52)]),
            new("march", "Loncalardan bir alay topla ve kıyıya in", Reputation: 2, Opinion: [("regidores", 5, 52), ("agremiados", -3, 52)], Modifier: ("production", .95, 26)),
            new("wait", "Yolu tut, şehirden kimse çıkmasın", Reputation: -2, Opinion: [("consulado", -5, 52)], Modifier: ("route:veracruz", .8, 52)),
            new("names", "Kaçırılan her kişinin adını yazdır ve Santo Domingo'da arat", Reputation: 5, Opinion: [("mitra", 4, 104), ("agremiados", 5, 104), ("regidores", -1, 52)], Modifier: ("route:veracruz", .94, 26), Requires: ["diplomat", "halk_adami"]),
        ]),
        new("misir", "Geçen yıl buğday ve mısır suda çürüdü. Bugün ambarın önünde bir kadın ezildi, kalabalık onu omuzlayıp başpiskoposa, sonra saraya taşıdı. Kimse kapıyı açmadı. Şimdi taşlar uçuyor, meydandaki kulübeler tutuştu, belediyenin arşivi de duman içinde.",
            [1692], 23, "archive",
        [
            new("archive", "Sigüenza'nın yanına koş, defterleri pencereden kurtar", Reputation: 3, Opinion: [("mitra", 3, 52), ("regidores", 3, 52)], Modifier: ("trade", .92, 26)),
            new("maize", "Bütün valilerin mısırını satın al ve dağıt (800)", Cost: 800, Reputation: 5, Opinion: [("parcialidades", 7, 104), ("agremiados", 4, 104), ("regidores", -4, 52)]),
            new("volley", "Muhafız ateş etsin", Reputation: -6, Opinion: [("regidores", 3, 52), ("parcialidades", -12, 156), ("agremiados", -5, 104)], Modifier: ("trade", .86, 52)),
            new("banish", "Yerlileri şehrin ortasından çıkar", Reputation: -4, Opinion: [("consulado", 2, 52), ("parcialidades", -9, 156), ("mitra", -2, 52)], Modifier: ("production", .92, 52)),
            new("door", "Kapıyı aç ve kadını kendin taşı", Reputation: 5, Opinion: [("parcialidades", 7, 104), ("mitra", 2, 52), ("regidores", -2, 52)], Requires: ["gozupek", "halk_adami"]),
        ]),
    ]);

    private static Rival MexicoRival() => new("puebla_meleklerin", "Puebla de los Ángeles", ["veracruz", "zacatecas"], new()
    {
        ["rakip_puebla"] = -4, ["gumus_yol"] = -5, ["gumus_kavsak"] = -6, ["obraje_ipek"] = -4, ["donem_guadalupe"] = -5, ["donem_dolap"] = -6,
        ["gumus_nao"] = 3, ["gol_tunel"] = 2, ["donem_barlovento"] = -4,
    });

    private static EventChains.Chain[] MexicoChains() =>
    [
        // Some 550 men left Puebla in January 1609 against the free Black villages behind Orizaba. Their old leader Yanga wrote the
        // terms himself, and in the end the crown gave them a town, San Lorenzo.
        new("yanga", "Yanga'nın mektubu", 1609, 1609, NextWeeks: 9, OutcomeWeeks: 30, Stages:
        [
            new("road", "Veracruz yolunda yine bir katır kervanı soyuldu. Orizaba'nın arkasındaki dağlarda, otuz yıl önce kaçan siyahlar köyler kurmuş. Başlarında yaşlı bir adam var: Yanga. 'Kendi ülkemde kral olacaktım,' dermiş. Puebla'dan beş yüz elli adam yola çıkıyor.",
                [new("envoy", "Askerden önce bir papaz yolla", Reputation: 3, Moods: [("mitra", 3, 52), ("regidores", -2, 52)]),
                 new("powder", "Bölüğe barut ve katır ver (300)", Cost: 300, Moods: [("regidores", 4, 52), ("consulado", 2, 52)]),
                 new("guard", "Yalnız kervanlara muhafız koy", Moods: [("consulado", 3, 52), ("regidores", -1, 52)])], "guard"),
            new("letter", "Köy yandı, ama kimse yakalanmadı. Yanga bir esirle mektup yolladı: on bir şart. Kendi şehirleri, kendi valileri olsun, 1608'den önce kaçan herkes hür sayılsın. Karşılığında yolu onlar koruyacak. Sondaki cümle: 'Bize yapılan zulümden kaçtık.'",
                [new("town", "Şartları kabul et, onlara şehir ver", Reputation: 5, Moods: [("mitra", 4, 104), ("consulado", 2, 52), ("regidores", -5, 104)]),
                 new("half", "Hürriyet evet, toprak hayır", Moods: [("regidores", -1, 52), ("consulado", 1, 52)]),
                 new("again", "İkinci bir bölük yolla (500)", Cost: 500, Reputation: -4, Moods: [("regidores", 4, 52), ("mitra", -4, 52)])], "town"),
        ], Results:
        [
            R("Dağın eteğinde yeni bir şehir var: San Lorenzo de los Negros. Kilisesi, çanı, valisi kendilerinin. Veracruz kervanları artık orada mola veriyor.", [("letter", "town")], reputation: 4, moods: [("mitra", 4, 104), ("consulado", 3, 104)], route: ("veracruz", 1.05, 104)),
            R("Yağmurlar geldi, bölük hummadan kırıldı ve dağlar yine sessiz. Yolda kervanlar soyulmaya devam ediyor.", [("letter", "again")], reputation: -3, moods: [("consulado", -3, 104)], route: ("veracruz", .94, 104)),
            R("Mektup bir çekmecede duruyor. Yolda bazen ateş görülüyor, bazen bir türkü duyuluyor.", [], reputation: 0),
        ]),
        // Vizcaíno and the first twenty Japanese entered on 4 March 1614, the ambassador later that month. Sixty-three were confirmed on
        // 25 April, and Hasekura left for Spain on 29 May. The diarist Chimalpahin wrote it all down in Nahuatl.
        new("japonlar", "Japonya'dan elçi", 1614, 1614, NextWeeks: 6, OutcomeWeeks: 22, Stages:
        [
            new("gate", "Şehre yüz elli Japon giriyor: başları tıraşlı, kısa saçları tepede bağlı, bellerinde kılıç. Önde elçi Hasekura Tsunenaga, efendisinin mektubuyla Papa'ya ve krala gidiyor. Bütün şehir sokakta. Yerli yazıcı Chimalpahin her şeyi defterine Nahuatl dilinde yazıyor.",
                [new("honour", "Onları San Francisco'da ağırla, kılıçları kalsın", Reputation: 3, Moods: [("mitra", 4, 52), ("regidores", -2, 52)]),
                 new("swords", "Kılıçları teslim alınsın, elçininki hariç", Moods: [("regidores", 3, 52), ("mitra", -1, 52)]),
                 new("feast", "Meydanda şenlik ve boğa (300)", Cost: 300, Reputation: 2, Moods: [("agremiados", 3, 52), ("regidores", 2, 52)])], "swords"),
            new("market", "Tüccarları tezgâh açtı: yazı kutuları, demir işler, kumaş. Kendi gemileriyle gelmişler. Manila'yı aradan çıkarıp doğrudan ticaret istiyorlar. Consulado'nun yarısı gülüyor, yarısı hesap yapıyor. Başpiskopos ise bugün yirmi iki kişiyi vaftiz etti.",
                [new("license", "Bir gemi için izin mektubu yaz", Reputation: 1, Moods: [("consulado", 4, 52), ("regidores", -1, 52)]),
                 new("font", "Vaftiz babalarını sen bul, mal konuşulmasın", Moods: [("mitra", 5, 52), ("consulado", -3, 52)]),
                 new("learn", "Demircileri ve kutu ustalarını bir araya getir (200)", Cost: 200, Moods: [("agremiados", 5, 52)])], "font"),
        ], Results:
        [
            R("Elçi mayısın sonunda İspanya'ya doğru yola çıktı. Birkaç Japon burada kaldı. Demircilerin sokağında artık başka türlü dövülen bir bıçak var.", [("market", "learn")], reputation: 3, moods: [("agremiados", 4, 104)]),
            R("Gemi ekimde döndü, ambarında çuha ve tuz. Bir daha gelir mi, kimse bilmiyor.", [("market", "license")], reputation: 1, moods: [("consulado", 3, 104)], route: ("galleon", 1.05, 52)),
            R("Elçi gitti. Chimalpahin defterine şunu yazdı: 'Onları gördük ve onlar da bizi gördü.'", [], reputation: 2, moods: [("mitra", 2, 104)]),
        ]),
        // The bishop of Puebla printed Sor Juana's letter in 1690 and told her, under a woman's name, to leave worldly learning alone. Her
        // Reply is dated 1 March 1691. She gave up her books in 1694 and died in the epidemic of 1695, nursing her sisters.
        new("rahibe", "Rahibenin kitapları", 1691, 1691, NextWeeks: 8, OutcomeWeeks: 40, Stages:
        [
            new("reply", "San Jerónimo manastırında bir rahibe var, şiirleri Madrid'de basılıyor: Sor Juana Inés de la Cruz. Puebla piskoposu ona kadın adıyla bir mektup yazdı: 'Dünya ilmini bırak.' O da cevap verdi. 'Aristoteles yemek pişirseydi,' diyor, 'çok daha fazla yazardı.' Cevap elden ele dolaşıyor.",
                [new("copy", "Mektubu çoğalttır, herkes okusun", Reputation: 3, Moods: [("agremiados", 3, 52), ("mitra", -5, 52)]),
                 new("visit", "Manastırın kafesine git ve ondan bir şiir iste", Reputation: 2, Moods: [("regidores", 2, 52), ("mitra", -1, 52)]),
                 new("silent", "Karışma, bu kilisenin işi", Moods: [("mitra", 3, 52)])], "silent"),
            new("books", "Başpiskopos Aguiar y Seixas kadınların yüzüne bile bakmaz. Şimdi rahibenin kitaplarını istiyor: dört bin cilt, usturlaplar, çalgılar. Satılacak, parası yoksullara verilecekmiş. Rahibe kapıda: 'Yoksullara ben de veririm. Ama onları kim okuyacak?'",
                [new("buy", "Kitapları sen al, manastırda bırak (600)", Cost: 600, Reputation: 4, Moods: [("mitra", -3, 52), ("regidores", 2, 52)]),
                 new("university", "Üniversite alsın, üstüne adı yazılsın", Reputation: 2, Moods: [("agremiados", 1, 52), ("mitra", -1, 52)]),
                 new("sell", "Satılsın, mısır alınsın", Reputation: -1, Moods: [("mitra", 5, 52), ("parcialidades", 3, 52)])], "sell"),
        ], Results:
        [
            R("Rahibe bir sabah sana bir yaprak yolladı: yeni bir şiir, altında adın. Kitaplar hâlâ onun odasında ve gece mumu geç sönüyor.", [("books", "buy")], reputation: 5, moods: [("agremiados", 3, 104), ("regidores", 2, 104)]),
            R("Üniversitenin rafında yeni bir sıra var. Öğrenciler sayfa kenarlarındaki küçük yazıyı arıyor. En iyi notlar onda.", [("books", "university")], reputation: 3, moods: [("agremiados", 2, 104)]),
            R("Odası şimdi boş: bir yatak, bir haç, üç dua kitabı. Salgın gelince kardeşlerine o baktı. Şehir sonradan ne kaybettiğini anladı.", [("books", "sell")], reputation: -2, moods: [("mitra", 2, 104)]),
            R("Rahibe yazmayı bıraktı. Mektubu ise hâlâ elden ele dolaşıyor.", [], reputation: 0),
        ]),
    ];
}
