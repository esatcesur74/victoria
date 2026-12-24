using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Osaka in 1600: the castle town that Hideyoshi laid out from 1583 on the ruins of the Hongan-ji, second only to Kyoto.
// He has been dead for two years. His son Hideyori is seven and lives in the great keep, and the lords who swore to
// protect him are choosing sides. The governor is the town's magistrate. The anchors are historical (William Adams
// questioned in the castle in May 1600, Sekigahara on 21 October 1600, the thread guild of 1604, the expulsion of the
// missionaries in 1614, the two sieges of 1614 and 1615, the townsmen of Fushimi moved here from 1619, the rebuilding
// of the castle from 1620 to 1629, the poor harvests of 1641-42, the flood of 1674, the new mouth of the river cut in
// 1684); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Osaka = "osaka_1600";

    private static EstateDef[] OsakaEstates() =>
    [
        E("daimyo", "Daimyo konakları", 1800, ["wages_paid_on_time"], ["coin_debasement"], ("order", .10)),
        E("jiin", "Tapınaklar ve keşişler", 1300, ["low_bread_price"], ["free_exports"], ("order", .06)),
        E("senba", "Senba tüccarları", 1500, ["free_exports"], ["high_tithe"], ("trade", .08)),
        E("shokunin", "Ustalar ve zanaat sokakları", 1000, ["guild_protection"], ["guild_competition"], ("production", .05)),
        E("hatamoto", "Kale samurayları", 1000, ["low_bread_price"], ["high_tithe"], ("corsair_defense", .2)),
    ];

    private static Focus[] OsakaTree() =>
    [
        new("yodo_tekne", "yodo", "Yodo teknelerine izin levhası", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("senba", 3), ("hatamoto", 1), ("daimyo", -1))),
        new("yodo_ambar", "yodo", "Nakanoshima'ya pirinç ambarları", 500, 26, ["yodo_tekne"], [], [],
            [new("route:setouchi", 1.08)], O(("daimyo", 4), ("senba", 2), ("shokunin", -2))),
        new("yodo_kanal", "yodo", "Senba'ya yeni kanallar", 500, 26, ["yodo_tekne"], [], [],
            [new("route:kinai", 1.08)], O(("senba", 5), ("jiin", -2))),
        new("yodo_kuzey", "yodo", "Kuzey denizinin gemileri", 700, 26, ["yodo_ambar"], [], [],
            [new("route:hokuriku", 1.08)], O(("senba", 4), ("daimyo", 2), ("jiin", -2))),
        new("yodo_mutfak", "yodo", "Ülkenin mutfağı", 1200, 52, ["yodo_kanal", "yodo_kuzey"], [], [],
            [new("trade", 1.07)], O(("senba", 6), ("daimyo", -3), ("shokunin", -3)), FromYear: 1620, Capstone: true),
        new("rakip_sakai", "rakip", "Sakai'nin ipekçilerini Senba'ya çağır", 300, 26, ["yodo_tekne"], [], [],
            [new("route:kyushu", 1.05)], O(("senba", 3), ("jiin", -2)), Stance: O(("kyushu", 3))),
        new("tezgah_pamuk", "tezgah", "Kawachi pamuğuna pazar", 400, 26, [], [], [],
            [new("production:cloth", 1.10)], O(("shokunin", 4), ("senba", 1), ("daimyo", -1))),
        new("tezgah_kiremit", "tezgah", "Güney yamacının kiremit fırınları", 400, 26, ["tezgah_pamuk"], [], [],
            [new("production:bricks", 1.10)], O(("shokunin", 3), ("hatamoto", 1), ("jiin", -1))),
        new("tezgah_demir", "tezgah", "Demirciler sokağı", 500, 26, ["tezgah_pamuk"], [], [],
            [new("production:tools", 1.10)], O(("shokunin", 3), ("hatamoto", 2), ("jiin", -2))),
        new("tezgah_bakir", "tezgah", "Bakır arıtma ocakları", 500, 26, ["tezgah_demir"], [], [],
            [new("production:copperware", 1.08)], O(("shokunin", 4), ("senba", 2), ("jiin", -3))),
        new("tezgah_usta", "tezgah", "Her sokağın bir zanaatı", 1200, 52, ["tezgah_kiremit"], ["tezgah_demir", "tezgah_bakir"], [],
            [new("production", 1.06)], O(("shokunin", 6), ("senba", -4)), FromYear: 1620, Capstone: true),
        new("sehir_kapi", "sehir", "Sokak kapılarına gece bekçisi", 300, 13, [], [], [],
            [], O(("hatamoto", 3), ("senba", 2), ("shokunin", -1)), Reputation: 2),
        new("sehir_lagim", "sehir", "Taş oluklu lağımlar", 600, 26, ["sehir_kapi"], [], [],
            [], O(("shokunin", 3), ("jiin", 3)), Reputation: 4),
        new("sehir_buyukler", "sehir", "Şehrin büyükleri söz sahibi olsun", 400, 26, ["sehir_kapi"], [], ["sehir_kale"],
            [new("trade", 1.03)], O(("senba", 7), ("shokunin", 2), ("hatamoto", -6)), Reputation: 2),
        new("sehir_kale", "sehir", "Söz kalenindir", 400, 26, ["sehir_kapi"], [], ["sehir_buyukler"],
            [], O(("hatamoto", 7), ("daimyo", 3), ("senba", -5)), Reputation: 2),
        new("sehir_tapinak", "sehir", "Shitennoji'nin pagodasını yeniden kur", 600, 26, ["sehir_lagim"], [], [],
            [], O(("jiin", 6), ("senba", -2)), Reputation: 2),
        new("sehir_uc", "sehir", "Üç mahalle, tek şehir", 1200, 52, ["sehir_tapinak"], ["sehir_buyukler", "sehir_kale"], [],
            [], O(("jiin", 4), ("senba", 5), ("hatamoto", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_toyokuni", "donem", "Hideyoshi'nin anısına şenlik", 500, 13, [], [], [],
            [], O(("hatamoto", 5), ("jiin", 2), ("daimyo", -1)), Reputation: 3, FromYear: 1604, ToYear: 1605),
        new("donem_buyuk_buda", "donem", "Büyük Buda için bakır ve kereste", 600, 26, [], [], [],
            [new("production:copperware", 1.05)], O(("shokunin", 4), ("jiin", 4), ("daimyo", -3)), Reputation: 2, FromYear: 1609, ToYear: 1613),
        new("donem_dotonbori", "donem", "Güneyde yeni kanal: Dotonbori", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("senba", 5), ("shokunin", 3), ("jiin", -3)), Reputation: 3, FromYear: 1615, ToYear: 1621),
        new("donem_tas", "donem", "Yeni kaleye Kobe'den taş", 700, 26, [], [], [],
            [new("production:stone", 1.05)], O(("hatamoto", 5), ("shokunin", 2), ("daimyo", -4)), FromYear: 1620, ToYear: 1629),
        new("donem_higaki", "donem", "Edo'ya higaki gemileri", 700, 26, [], [], [],
            [new("route:edo", 1.06)], O(("senba", 6), ("daimyo", 1), ("shokunin", -2)), FromYear: 1624, ToYear: 1634),
        new("donem_kitlik", "donem", "Kötü hasat yıllarında lapa kazanları", 700, 26, [], [], [],
            [], O(("jiin", 4), ("shokunin", 3)), Reputation: 5, FromYear: 1641, ToYear: 1643),
        new("donem_aji", "donem", "Kuzu Adası'nı yar: Aji ırmağı", 900, 26, [], [], [],
            [new("route:setouchi", 1.05)], O(("senba", 5), ("shokunin", 2), ("jiin", -1)), Reputation: 3, FromYear: 1684, ToYear: 1688),
    ];

    private static (string Name, WarEvent[] Events) OsakaWars() => ("Ülkenin savaşları ve büyük işleri",
    [
        new("levy", "Kaleden emir geldi: şehir asker, taş ve pirinç yükü için gümüş ve adam verecek.",
            [1600, 1603, 1606, 1609, 1611, 1614, 1615, 1620, 1624, 1628, 1634, 1637, 1642, 1649, 1655, 1660, 1666, 1671, 1674, 1683, 1688, 1694], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Sokaklara ve tüccarlara böl", Reputation: 1, Opinion: [("shokunin", -4, 52), ("senba", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Kaleyle pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Pirinç gemilerini orduya ver", Reputation: 2,
                Opinion: [("hatamoto", 2, 52)], Modifier: ("route:setouchi", 0.94, 52), Requires: ["levent"]),
            new("elders", "Sokak başlarıyla adil bölüştür", Reputation: 1,
                Opinion: [("shokunin", -2, 52), ("senba", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("sekigahara", "Sekigahara'da savaş bir öğle vaktine kadar sürdü ve batı ordusu dağıldı. Mori Terumoto otuz bin askerle kalede oturuyor. Tokugawa Ieyasu ise şehre yürüyor.",
            [1600], 43, "calm",
        [
            new("calm", "Dükkânları aç, silahlıları sokaktan çek", Reputation: 1, Opinion: [("senba", 4, 52), ("hatamoto", -2, 52)]),
            new("feed", "Kaçan askeri doyur, silahını al (400)", Cost: 400, Reputation: 3, Opinion: [("shokunin", 3, 52), ("jiin", 2, 52)]),
            new("letter", "Terumoto kavgasız çıksın diye araya gir", Reputation: 3, Opinion: [("daimyo", 5, 52), ("hatamoto", -3, 52)], Requires: ["diplomat", "gozupek"]),
        ]),
        new("siege", "Tokugawa'nın iki yüz bin askeri şehrin çevresinde ordugâh kurdu. Kaleye on binlerce ronin girdi. Toplar gece gündüz atıyor.",
            [1614], 47, "boats",
        [
            new("gates", "Şehri kaleyle birlikte savun", Reputation: -1, Opinion: [("hatamoto", 6, 52), ("senba", -4, 52)], Modifier: ("trade", .93, 26)),
            new("boats", "Kadınları ve çocukları teknelerle yukarı yolla", Reputation: 2, Opinion: [("shokunin", 4, 52), ("jiin", 2, 52), ("hatamoto", -3, 52)]),
            new("truce", "Barış masasına aracı yolla", Reputation: 3, Opinion: [("daimyo", 4, 52), ("senba", 3, 52), ("hatamoto", -4, 52)], Requires: ["diplomat"]),
            new("rice", "Ambarları boşaltıp pirinci halka dağıt (500)", Cost: 500, Reputation: 3, Opinion: [("shokunin", 4, 52), ("daimyo", -3, 52)]),
        ]),
        new("fall", "Dış hendekler dolduruldu, kale çıplak kaldı. Bir yaz günü büyük kule yandı. Halk eşyasını sırtlayıp kuzeye, köprülere kaçıyor.",
            [1615], 22, "bridges",
        [
            new("bridges", "Köprüleri açık tut, herkesi geçir", Reputation: 2, Opinion: [("shokunin", 5, 52), ("hatamoto", -3, 52)], Modifier: ("trade", .92, 26)),
            new("fire", "Ateşin önünde sokakları yık", Reputation: -1, Opinion: [("senba", 4, 52), ("shokunin", -3, 52)]),
            new("terms", "Galiplere git, yağmayı durdurt", Reputation: 3, Opinion: [("senba", 4, 52), ("daimyo", 3, 52), ("hatamoto", -5, 52)], Requires: ["diplomat", "gozupek"]),
        ]),
        new("fushimi", "Şogun Osaka'yı kendi şehri yaptı ve Fushimi'yi boşaltıyor. Oranın esnafı sokak sokak buraya taşınacak. Yanan mahalleler yeni arsa sahiplerini bekliyor.",
            [1619], 36, "lots",
        [
            new("lots", "Yanmış arsaları eşit böl, vergisiz ver", Reputation: 2, Opinion: [("shokunin", 5, 52), ("senba", -2, 52)]),
            new("sell", "Arsaları en çok verene sat", Reputation: -2, Opinion: [("senba", 4, 52), ("shokunin", -4, 52)]),
            new("timber", "Taşınana kereste ve kiremit ver (500)", Cost: 500, Reputation: 3, Opinion: [("shokunin", 4, 52), ("hatamoto", 1, 52)]),
            new("streets", "Her sokağı komşularıyla birlikte taşı", Reputation: 4, Opinion: [("shokunin", 4, 52), ("senba", 1, 52)], Requires: ["halk_adami"]),
        ]),
    ]);

    private static Rival OsakaRival() => new("sakai", "Sakai", ["kyushu", "siam"], new()
    {
        ["yodo_tekne"] = -2, ["yodo_ambar"] = -3, ["yodo_mutfak"] = -6, ["rakip_sakai"] = -10, ["tezgah_demir"] = -4,
        ["sehir_tapinak"] = 3, ["sehir_uc"] = -5,
    });

    private static EventChains.Chain[] OsakaChains() =>
    [
        // The Liefde drifted ashore in Bungo in April 1600. Her pilot was questioned in Osaka castle on 12 May and locked up for six weeks.
        new("kilavuz", "Dünyanın öbür ucundan gelen kılavuz", 1600, 1600, NextWeeks: 7, OutcomeWeeks: 26, Stages:
        [
            new("prison", "Bungo kıyısına vuran Hollanda gemisinden yirmi kadar hasta adam sağ çıktı. İngiliz kılavuzu Ieyasu'nun emriyle kaleye getirildi. Portekizliler onun korsan olduğunu ve asılması gerektiğini söylüyor.",
                [new("hear", "Kılavuzu sen de dinle, haritasını çizdir", Reputation: 1, Moods: [("hatamoto", 3, 52), ("jiin", 1, 52)]),
                 new("fathers", "Cizvitlerin sözünü dinle", Moods: [("senba", 3, 52), ("hatamoto", -3, 52)]),
                 new("care", "Zindana yemek ve hekim yolla (200)", Cost: 200, Reputation: 2, Moods: [("shokunin", 2, 52)])], "hear"),
            new("ship", "Gemi Sakai'ye çekildi. Ambarında on dokuz tunç top, beş yüz tüfek ve yünlü kumaş var. Kale topları istiyor, tüccarlar kumaşı.",
                [new("guns", "Topları kaleye teslim et", Moods: [("hatamoto", 5, 52), ("senba", -2, 52)]),
                 new("cloth", "Kumaşı Senba'da açık artırmayla sat", Moods: [("senba", 4, 52), ("hatamoto", -2, 52)]),
                 new("crew", "Parasını gemicilere ver", Reputation: 3, Moods: [("senba", -2, 52)])], "guns"),
        ], Results:
        [
            R("Kılavuz artık Miura Anjin adını taşıyor ve Ieyasu'ya gemi yapıyor. Seni ilk dinleyenlerden biri olarak anıyor.", [("prison", "hear"), ("ship", "crew")], reputation: 3, moods: [("hatamoto", 3, 104)]),
            R("Cizvitler memnun. Kılavuz ise Ieyasu'nun yanında yükseliyor ve kimin onu astırmak istediğini unutmuyor.", [("prison", "fathers")], reputation: -2, moods: [("hatamoto", -3, 104)]),
            R("Gemi doğuya götürüldü. Şehirde yün kumaştan birkaç pelerin kaldı.", [], reputation: 1),
        ]),
        // In 1604 the merchants of Sakai, Kyoto and Nagasaki got the right to buy the Portuguese silk together at one price. Osaka was let in only in 1631.
        new("iplik", "Beyaz iplik", 1604, 1604, NextWeeks: 8, OutcomeWeeks: 26, Stages:
        [
            new("ring", "Bundan böyle Portekiz gemisinin ham ipeğini tek bir ortaklık tek fiyattan alacak. Pay Sakai'nin, Kyoto'nun ve Nagasaki'nin. Osaka'nın adı listede yok ve Senba ayakta.",
                [new("plead", "Pay istemek için Fushimi'ye elçi yolla (300)", Cost: 300, Moods: [("senba", 4, 52)]),
                 new("sakai", "Sakai'nin payından satın al", Moods: [("senba", 2, 52), ("shokunin", 1, 52)]),
                 new("junks", "Çin yelkenlilerinden al, ortaklığı boş ver", Reputation: -2, Moods: [("senba", 5, 52), ("daimyo", -3, 52)])], "sakai"),
            new("looms", "Dokumacıların elinde iplik kalmadı. Fiyat her hafta yükseliyor, ipliği olan saklıyor.",
                [new("open", "Saklayanın ambarını aç, narhla sat", Moods: [("shokunin", 5, 52), ("senba", -5, 52)]),
                 new("cotton", "Tezgâhları Kawachi pamuğuna çevir", Moods: [("shokunin", 2, 52), ("senba", 1, 52)]),
                 new("lend", "Dokumacıya borç ver (400)", Cost: 400, Reputation: 2, Moods: [("shokunin", 4, 52)])], "cotton"),
        ], Results:
        [
            R("Nagasaki'den gelen Çin yelkenlileri artık Osaka'nın adamlarını tanıyor. Ortaklık bunu görmezden geliyor.", [("ring", "junks")], moods: [("senba", 4, 104)], route: ("kyushu", 1.04, 52)),
            R("Ambarlar açıldı ama Senba o haftayı unutmadı.", [("looms", "open")], reputation: -2, moods: [("senba", -4, 104), ("shokunin", 3, 104)]),
            R("Tezgâhlar yeniden çalışıyor. Pamuk, ipeğin yerini sandığından iyi tuttu.", [], reputation: 1, moods: [("shokunin", 2, 104)]),
        ]),
        // Rice notes: bills on the lords' rice passed from hand to hand in front of Yodoya's house. The magistrates forbade their resale in 1654.
        new("senet", "Yodoya'nın önündeki pazar", 1654, 1654, NextWeeks: 6, OutcomeWeeks: 28, Stages:
        [
            new("street", "Yodoya'nın evinin önünde her sabah yüzlerce adam bağırıyor. Pirinç yok, kâğıt var: daimyoların ambar senetleri günde on el değiştiriyor. Pirincin fiyatı yükseldi.",
                [new("ban", "Senetlerin elden ele satılmasını yasakla", Reputation: 2, Moods: [("shokunin", 4, 52), ("senba", -6, 52)]),
                 new("book", "Her senedi deftere yazdır", Reputation: 1, Moods: [("senba", -1, 52), ("daimyo", 2, 52)]),
                 new("leave", "Pazara dokunma", Moods: [("senba", 5, 52), ("shokunin", -4, 52)])], "book"),
            new("empty", "Bir daimyonun ambarından senetlerdeki pirincin yarısı bile çıkmadı. Senet sahipleri kapıda bekliyor.",
                [new("pay", "Pirinci şehir ambarından ver (500)", Cost: 500, Reputation: 3, Moods: [("senba", 4, 52)]),
                 new("lord", "Daimyonun konağını mühürle", Reputation: 1, Moods: [("senba", 4, 52), ("daimyo", -7, 52)]),
                 new("share", "Olan pirinci herkese orantılı böl", Moods: [("senba", 1, 52), ("daimyo", 1, 52)])], "share"),
        ], Results:
        [
            R("Defter tutuluyor, senet para gibi geçiyor. Kyoto'nun bankerleri fiyatı artık Osaka'dan soruyor.", [("street", "book"), ("empty", "share")], reputation: 2, moods: [("senba", 4, 104)], route: ("setouchi", 1.03, 52)),
            R("Yasak kâğıtta kaldı. Pazar bir sokak öteye taşındı ve bağırışlar yine duyuluyor.", [("street", "ban")], moods: [("senba", -3, 104)]),
            R("O yaz herkes bir ambarın kapısından içeri bakmadan kâğıt almamayı öğrendi.", [], reputation: 1),
        ]),
    ];
}
