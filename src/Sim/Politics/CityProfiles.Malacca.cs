using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Malacca in 1600: a Portuguese fortress on a small hill where the two monsoons meet, and round it a much larger town of
// Tamil, Malay, Javanese and Chinese quarters. Some three hundred married settlers (casados) live inside the walls; they
// own the orchards up the river, and more than two thousand enslaved people work in their houses and gardens. The captain
// answers to the viceroy in Goa. The anchors are historical (the Santa Catarina taken off Johor on 25 February 1603, the
// siege by Matelief from April to August 1606, the armada of Manila in 1616, the fleet of Aceh destroyed in 1629, the
// English ships of 1637, the Dutch siege of 1640-41, the peace of 1661, the fall of Makassar in 1667-69). In history the
// Dutch took the town in January 1641; here it is the governor who decides how that year ends. Costs and effects are game
// assumptions.
public static partial class CityProfiles
{
    public const string Malacca = "malacca_1600";

    private static EstateDef[] MalaccaEstates() =>
    [
        E("casados", "Casadolar ve Câmara", 1700, ["low_bread_price"], ["high_tithe"], ("order", .10)),
        E("quelins", "Keling ve Çinli tüccarlar", 1500, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("padroado", "Piskopos ve tarikatlar", 1200, ["low_bread_price"], ["free_exports"], ("order", .06)),
        E("jaus", "Cavalı ustalar ve gemiciler", 900, ["guild_protection"], ["guild_competition"], ("production", .05)),
        E("soldados", "Kale kaptanı ve askerler", 1200, ["wages_paid_on_time"], ["coin_debasement"], ("corsair_defense", .25)),
    ];

    private static Focus[] MalaccaTree() =>
    [
        new("bogaz_gumruk", "bogaz", "Köprü başında yeni gümrük evi", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("quelins", 3), ("casados", 1), ("jaus", -1))),
        new("bogaz_makao", "bogaz", "Makao gemisine ambar", 500, 26, ["bogaz_gumruk"], [], [],
            [new("route:china", 1.08)], O(("soldados", 3), ("quelins", 2), ("padroado", -1))),
        new("bogaz_kumas", "bogaz", "Koromandel kumaşçılarına han", 500, 26, ["bogaz_gumruk"], [], [],
            [new("route:coromandel", 1.08)], O(("quelins", 5), ("casados", -2))),
        new("bogaz_baharat", "bogaz", "Moluk seferine iki gemi daha", 700, 26, ["bogaz_kumas"], [], [],
            [new("route:moluccas", 1.08)], O(("quelins", 3), ("soldados", 3), ("jaus", -2))),
        new("bogaz_kapi", "bogaz", "İki okyanusun kapısı", 1200, 52, ["bogaz_makao", "bogaz_baharat"], [], [],
            [new("trade", 1.07)], O(("quelins", 6), ("casados", -3), ("padroado", -3)), FromYear: 1620, Capstone: true),
        new("rakip_makassar", "rakip", "Makassar'da bir ev tut", 300, 26, ["bogaz_gumruk"], [], [],
            [new("route:moluccas", 1.05)], O(("quelins", 3), ("soldados", -2))),
        new("dusun_bahce", "dusun", "Irmak boyundaki bahçelere yol", 400, 26, [], [], [],
            [new("production:olive_oil", 1.10)], O(("casados", 4), ("jaus", 1), ("soldados", -1))),
        new("dusun_kereste", "dusun", "Muar ormanlarından tik ve sakız ağacı", 400, 26, ["dusun_bahce"], [], [],
            [new("production:timber", 1.10)], O(("jaus", 3), ("casados", 1), ("quelins", -1))),
        new("dusun_halat", "dusun", "Hindistancevizi lifinden halat", 400, 26, ["dusun_bahce"], [], [],
            [new("production:rope", 1.10)], O(("jaus", 3), ("soldados", 2), ("quelins", -2))),
        new("dusun_demir", "dusun", "Kris ustalarına ocak", 500, 26, ["dusun_kereste"], [], [],
            [new("production:tools", 1.10)], O(("jaus", 5), ("soldados", -3))),
        new("dusun_usta", "dusun", "Her kampongun bir zanaatı", 1200, 52, ["dusun_kereste"], ["dusun_halat", "dusun_demir"], [],
            [new("production", 1.06)], O(("jaus", 6), ("casados", -4)), FromYear: 1620, Capstone: true),
        new("kale_nobet", "kale", "Köprüye ve kapılara gece nöbeti", 300, 13, [], [], [],
            [], O(("soldados", 3), ("casados", 2), ("quelins", -1)), Reputation: 2),
        new("kale_hastane", "kale", "Misericórdia'nın iki hastanesi", 600, 26, ["kale_nobet"], [], [],
            [], O(("padroado", 4), ("soldados", 2)), Reputation: 4),
        new("kale_meclis", "kale", "Câmara söz sahibi olsun", 400, 26, ["kale_nobet"], [], ["kale_kaptan"],
            [new("trade", 1.03)], O(("casados", 7), ("quelins", 2), ("soldados", -6)), Reputation: 2),
        new("kale_kaptan", "kale", "Söz kaptanındır", 400, 26, ["kale_nobet"], [], ["kale_meclis"],
            [new("corsair_defense", 1.05)], O(("soldados", 7), ("padroado", 2), ("casados", -6)), Reputation: 2),
        new("kale_tranqueira", "kale", "Tranqueira'nın çitine taş burç", 600, 26, ["kale_hastane"], [], [],
            [new("corsair_defense", 1.08)], O(("quelins", 5), ("jaus", 2), ("casados", -2)), Reputation: 2),
        new("kale_sehir", "kale", "Bir tepe, dört mahalle, tek şehir", 1200, 52, ["kale_tranqueira"], ["kale_meclis", "kale_kaptan"], [],
            [], O(("quelins", 4), ("jaus", 4), ("padroado", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_muar", "donem", "Muar ırmağının ağzına küçük kale", 500, 26, [], [], [],
            [new("route:johor", 1.05)], O(("casados", 3), ("soldados", 3), ("quelins", -1)), FromYear: 1604, ToYear: 1606),
        new("donem_onarim", "donem", "Yanan dış mahalleleri yeniden kur", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("quelins", 5), ("jaus", 4), ("casados", -2)), Reputation: 3, FromYear: 1606, ToYear: 1609),
        new("donem_piskopos", "donem", "Piskoposun sarayına ve katedrale çatı", 500, 26, [], [], [],
            [], O(("padroado", 6), ("quelins", -3)), Reputation: 2, FromYear: 1610, ToYear: 1615),
        new("donem_ace", "donem", "Açe donanmasına karşı burçları yükselt", 700, 26, [], [], [],
            [new("corsair_defense", 1.08)], O(("soldados", 5), ("casados", 2), ("quelins", -2)), FromYear: 1626, ToYear: 1629),
        new("donem_abluka", "donem", "Ablukayı küçük teknelerle del", 600, 26, [], [], [],
            [new("route:coromandel", 1.06)], O(("jaus", 5), ("quelins", 3), ("soldados", -2)), FromYear: 1633, ToYear: 1640),
        new("donem_baris", "donem", "Felemenk barışının ilk konvoyu", 700, 26, [], [], [],
            [new("route:goa", 1.06)], O(("quelins", 4), ("casados", 3), ("soldados", -3)), Reputation: 2, FromYear: 1662, ToYear: 1666),
        new("donem_goc", "donem", "Makassar'dan kaçan tüccarlara arsa", 600, 26, [], [], [],
            [new("trade", 1.03)], O(("quelins", 5), ("jaus", 2), ("padroado", -2)), Reputation: 3, FromYear: 1667, ToYear: 1671),
    ];

    private static (string Name, WarEvent[] Events) MalaccaWars() => ("Boğazın savaşları",
    [
        new("levy", "Goa'dan emir geldi: şehir donanma için gemi, barut ve gümüş verecek.",
            [1601, 1603, 1606, 1607, 1613, 1616, 1619, 1624, 1627, 1629, 1633, 1636, 1640, 1644, 1650, 1656, 1662, 1668, 1675, 1682, 1688, 1694], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve tüccarlara böl", Reputation: 1, Opinion: [("quelins", -4, 52), ("jaus", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Kral naibiyle pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Jongları donanmaya ver", Reputation: 2,
                Opinion: [("soldados", 2, 52)], Modifier: ("route:java", 0.94, 52), Requires: ["levent"]),
            new("elders", "Mahalle başlarıyla adil bölüştür", Reputation: 1,
                Opinion: [("quelins", -2, 52), ("jaus", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("catarina", "Makao'dan gelen Santa Catarina, Johor ırmağının ağzında Felemenklerin eline düştü. Bin iki yüz balya ham ipek ve porselen gitti. Yedi yüz yolcusu kıyıda, Malakka'dan gemi bekliyor.",
            [1603], 9, "people",
        [
            new("people", "Yolculara gemi ve ekmek yolla (400)", Cost: 400, Reputation: 3, Opinion: [("casados", 4, 52), ("padroado", 2, 52)]),
            new("johor", "Johor'un kıyı köylerini yak", Reputation: -4, Opinion: [("soldados", 5, 52), ("quelins", -4, 52)], Modifier: ("route:johor", .88, 52)),
            new("letter", "Felemenk amiraline mektup yaz, esirleri iste", Reputation: 2, Opinion: [("casados", 3, 52), ("soldados", -3, 52)], Requires: ["diplomat"]),
            new("convoy", "Bundan sonra Makao gemisini savaş gemisiyle karşıla", Opinion: [("quelins", 3, 52), ("casados", 1, 52)], Modifier: ("route:china", .96, 52)),
        ]),
        new("siege", "Matelief'in on bir gemisi demir attı, Johor'un kayıkları ırmağı tuttu. Dış mahalleler yanıyor. Surların içinde silah tutan yüz seksen kişi var, bir bölümü Japon.",
            [1606], 18, "open",
        [
            new("open", "Kapıları aç, kampongların halkını içeri al", Reputation: 3, Opinion: [("quelins", 5, 52), ("jaus", 4, 52), ("casados", -3, 52)], Modifier: ("trade", .92, 26)),
            new("shut", "Kapıları kapat, pirinci askere sakla", Reputation: -3, Opinion: [("soldados", 5, 52), ("quelins", -6, 52)], Modifier: ("trade", .92, 26)),
            new("free", "Silah tutan köleye özgürlük sözü ver", Reputation: 4, Opinion: [("jaus", 3, 52), ("padroado", 2, 52), ("casados", -6, 52)], Modifier: ("trade", .94, 26)),
            new("sortie", "Gece topları bas", Reputation: 2, Opinion: [("soldados", 6, 52)], Requires: ["gozupek", "levent"]),
        ]),
        new("relief", "Goa'nın büyük donanması ufukta göründü ve Felemenkler kuşatmayı kaldırdı. İki gün boyunca denizde savaştılar. Şimdi üç bin aç asker, yarısı yaralı, iskelede yatıyor.",
            [1606], 34, "feed",
        [
            new("feed", "Askeri doyur, hastaneleri aç (500)", Cost: 500, Reputation: 4, Opinion: [("soldados", 5, 52), ("padroado", 3, 52)]),
            new("houses", "Askeri evlere dağıt", Opinion: [("soldados", 3, 52), ("casados", -5, 52), ("quelins", -2, 52)]),
            new("away", "Donanmayı bir an önce Goa'ya yolla", Reputation: -2, Opinion: [("casados", 3, 52), ("soldados", -4, 52)]),
            new("guards", "Kral naibinden iki kadırga kalsın diye iste", Reputation: 1, Opinion: [("soldados", 3, 52), ("quelins", 2, 52)], Modifier: ("corsair_defense", 1.08, 52), Requires: ["diplomat"]),
        ]),
        new("aceh", "Açe sultanının donanması boğazı doldurdu: iki yüzden fazla tekne ve fil büyüklüğünde toplar. Yirmi bin asker Bukit China'ya siper kazıyor. Fransisken manastırı onların elinde.",
            [1629], 27, "river",
        [
            new("river", "Donanmayı ırmak ağzında kapana kıstır", Reputation: 2, Opinion: [("soldados", 5, 52)], Modifier: ("trade", .93, 26)),
            new("johor", "Johor ve Pahang'dan yardım iste", Reputation: 2, Opinion: [("jaus", 4, 52), ("padroado", -3, 52)], Requires: ["diplomat"]),
            new("burn", "Dış mahalleleri yak, siperlik kalmasın", Reputation: -3, Opinion: [("soldados", 4, 52), ("quelins", -7, 52), ("jaus", -4, 52)]),
            new("rice", "Ambarı açıp mahallelere pirinç dağıt (400)", Cost: 400, Reputation: 3, Opinion: [("quelins", 4, 52), ("jaus", 3, 52)]),
        ]),
        new("voc", "Felemenk Kumpanyası'nın on iki gemisi limanı kapattı, Johor'un kırk kayığı onlara katıldı. Santo Domingo burcu dövülüyor. Şehirde açlık var, ardından sıtma ve veba geliyor.",
            [1640], 31, "ration",
        [
            new("ration", "Pirinci say, herkese aynı payı ver", Reputation: 3, Opinion: [("quelins", 4, 52), ("jaus", 3, 52), ("casados", -4, 52)], Modifier: ("trade", .85, 52)),
            new("boats", "Kadınları ve çocukları Makassar'a gönder (500)", Cost: 500, Reputation: 3, Opinion: [("casados", 5, 52), ("soldados", -2, 52)], Modifier: ("trade", .87, 52)),
            new("walls", "Son adama kadar duvarda kal", Opinion: [("soldados", 6, 52), ("jaus", -4, 52)], Modifier: ("trade", .84, 52)),
            new("terms", "Kumpanyayla fidye pazarlığına otur", Reputation: -1, Opinion: [("quelins", 4, 52), ("casados", 3, 52), ("soldados", -7, 52)], Modifier: ("trade", .9, 52), Requires: ["diplomat"]),
        ]),
    ]);

    private static Rival MalaccaRival() => new("aceh", "Açe", ["coromandel", "goa"], new()
    {
        ["bogaz_gumruk"] = -2, ["bogaz_kumas"] = -5, ["bogaz_kapi"] = -6, ["kale_tranqueira"] = -3, ["donem_ace"] = -8,
        ["kale_kaptan"] = 4, ["donem_piskopos"] = 3, ["rakip_makassar"] = -3,
    });

    private static EventChains.Chain[] MalaccaChains() =>
    [
        // Manuel Godinho de Erédia, born in Malacca to an Aragonese-Portuguese father and a princess from Celebes, came back
        // from Goa in 1600 with the title of Discoverer, to look for the island of gold in the south. He never sailed there.
        new("altin", "Altın adası", 1601, 1601, NextWeeks: 9, OutcomeWeeks: 30, Stages:
        [
            new("map", "Manuel de Erédia Malakka'da doğdu; annesi Selebesli bir prenses. Goa'dan 'Kâşif' unvanıyla döndü ve güneyde altından bir ada bulacağını söylüyor. Gemi, erzak ve yetmiş adam istiyor.",
                [new("ship", "Küçük bir gemi ver (400)", Cost: 400, Moods: [("casados", 3, 52), ("soldados", -2, 52)]),
                 new("rivers", "Önce ülkenin ırmaklarının haritasını çizsin", Reputation: 1, Moods: [("jaus", 2, 52), ("casados", 1, 52)]),
                 new("laugh", "Bu bir denizci masalı de, geri çevir", Moods: [("soldados", 2, 52), ("padroado", -1, 52)])], "rivers"),
            new("sails", "Johor'un kayıkları kıyıda dolaşıyor ve kaptan her tekneyi, her adamı istiyor. Erédia'nın adamları iskelede bekliyor.",
                [new("fleet", "Gemisini kıyı filosuna kat, başına onu koy", Reputation: 1, Moods: [("soldados", 4, 52), ("casados", -1, 52)]),
                 new("sail", "Rüzgârı kaçırmasın, yola çıksın", Moods: [("casados", 2, 52), ("soldados", -4, 52)]),
                 new("book", "Bırak yazsın: ülkenin bitkileri, madenleri, insanları", Reputation: 2, Moods: [("padroado", 3, 52)])], "fleet"),
        ], Results:
        [
            R("Gemi fırtınadan yarı batık döndü. Altın yoktu, ama getirdiği haritada kimsenin bilmediği üç koy var.", [("map", "ship"), ("sails", "sail")], reputation: 1, moods: [("jaus", 3, 104)], route: ("java", 1.04, 52)),
            R("Irmakların, bahçelerin ve kalenin haritaları bitti. Denizciler onları elden ele kopyalıyor.", [("map", "rivers")], reputation: 3, moods: [("casados", 3, 104)], route: ("johor", 1.04, 52)),
            R("Kâşif artık Muar'da bir kale yapıyor. Akşamları hâlâ altın adadan söz ediyor.", [], reputation: 1),
        ]),
        // Juan de Silva, governor of Manila, brought ten galleons to the strait to join the fleet of Goa against the Dutch.
        // The fleet of Goa was already lost. He died in Malacca on 19 April 1616, and fevers took so many of the five thousand that the ships came home without people.
        new("kalyon", "Manila'nın kalyonları", 1616, 1616, NextWeeks: 7, OutcomeWeeks: 26, Stages:
        [
            new("guests", "Manila valisi Juan de Silva on kalyonla geldi. Felemenklere karşı Goa'nın donanmasıyla birleşecekti, ama o donanma çoktan yandı. Beş bin aç adam limanda ve iskelede ve kral aynı kral.",
                [new("welcome", "Kapıları aç, pirinç ver (400)", Cost: 400, Reputation: 2, Moods: [("soldados", 4, 52), ("padroado", 2, 52)]),
                 new("sell", "Pirinci onlara gümüşle sat", Moods: [("quelins", 5, 52), ("soldados", -3, 52)]),
                 new("aboard", "Adamlar gemilerde kalsın", Reputation: -1, Moods: [("casados", 4, 52), ("soldados", -2, 52)])], "sell"),
            new("fever", "Vali karaya hasta çıktı ve nisanda öldü. Humma adamlarını da alıyor. Subayları cenazeyi alıp Manila'ya dönmek istiyor. Kaptan ise iki kalyonun kalmasını.",
                [new("keep", "İki kalyonu kalmaya ikna et (300)", Cost: 300, Moods: [("soldados", 5, 52), ("casados", 1, 52)]),
                 new("mass", "Katedralde büyük bir ayin yaptır", Reputation: 2, Moods: [("padroado", 4, 52)]),
                 new("go", "Hepsini uğurla, erzak yükle", Moods: [("quelins", 2, 52), ("soldados", -3, 52)])], "mass"),
        ], Results:
        [
            R("İki kalyon o yıl boğazda devriye gezdi. Felemenk gemileri uzaktan geçti.", [("fever", "keep")], reputation: 2, moods: [("soldados", 4, 104)], route: ("china", 1.05, 52)),
            R("Manila'nın gümüşü dükkânlarda dolaşıyor. Kelingler o kalyonların geri gelmesi için dua ettiklerini söylüyor.", [("guests", "sell")], moods: [("quelins", 4, 104)]),
            R("Kalyonlar doğuya döndü. Geriye katedralde bir taş ve boş bir pirinç ambarı kaldı.", [], reputation: 1),
        ]),
        // Weddell's four English ships lay off Malacca in 1637 on the way to Canton, with a letter of the truce signed in Goa in 1635.
        // Peter Mundy was on board and drew the town. On the way home the merchants of Macau put their own goods into the English holds.
        new("ingiliz", "Dört İngiliz gemisi", 1637, 1637, NextWeeks: 8, OutcomeWeeks: 28, Stages:
        [
            new("anchor", "Kaptan Weddell'in dört gemisi Çin'e gidiyor ve su istiyor. Goa'da imzalanan barışın mektubunu gösteriyorlar. Kalede kimse bir İngilizin bu kadar yakından top saymasından hoşlanmıyor.",
                [new("water", "Su ve meyve ver, bir hafta kalsınlar", Reputation: 1, Moods: [("quelins", 4, 52), ("soldados", -2, 52)]),
                 new("toll", "Gümrüğü öderlerse pazara girsinler", Moods: [("quelins", 3, 52), ("casados", 2, 52), ("padroado", -3, 52)]),
                 new("away", "Uzakta demirlesinler, kimse karaya çıkmasın", Moods: [("padroado", 3, 52), ("soldados", 2, 52), ("quelins", -4, 52)])], "water"),
            new("freight", "Dönüyorlar. Makao'nun tüccarları mallarını Felemenk ablukasından kaçırmak için İngiliz ambarına yüklemiş. Goa bunu yasaklamıştı.",
                [new("blind", "Görmemiş ol, malı indir", Reputation: -2, Moods: [("quelins", 5, 52), ("casados", 3, 52)]),
                 new("fine", "Malı indir ama cezasını al", Reputation: 1, Moods: [("quelins", -2, 52), ("soldados", 2, 52)]),
                 new("report", "Goa'ya yaz", Reputation: 3, Moods: [("quelins", -5, 52), ("casados", -3, 52)])], "fine"),
        ], Results:
        [
            R("Artık her mevsim bir İngiliz gemisi uğruyor. Felemenkler onlara dokunmuyor.", [("anchor", "water"), ("freight", "blind")], moods: [("quelins", 4, 104)], route: ("china", 1.06, 52)),
            R("Goa mektubun için teşekkür etti. Makao'nun tüccarları selamı kesti.", [("freight", "report")], reputation: 2, moods: [("quelins", -4, 104)], route: ("china", .96, 52)),
            R("Gemiler gitti. Bir İngiliz tüccarın defterinde şehrin güzel bir resmi kaldı.", [], reputation: 1),
        ]),
    ];
}
