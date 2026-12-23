using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Seville in 1600: the only port of Castile that may trade with the Indies. The city council (cabildo) of
// veinticuatros sits under the king's asistente; the merchants of the Indies have a guild and court of their
// own, the Consulado, in the new Lonja beside the cathedral. The anchors are historical (plague 1599-1601,
// peace with England 1604, the Moriscos driven out in 1610, the flood of 1626, the silver fleet lost at Matanzas
// 1628, the plague of 1649, the bread rising of the Feria 22-26 May 1652, Stayner off Cádiz 1656, Cádiz made the
// head of the fleets 1680); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Seville = "seville_1600";

    private static EstateDef[] SevilleEstates() =>
    [
        E("veinticuatros", "Yirmi Dörtler ve Asistente", 1800, ["low_bread_price"], ["high_tithe"], ("order", .15)),
        E("cargadores", "Hint tüccarları ve Consulado", 1700, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("gremios", "İpekçiler ve öteki loncalar", 900, ["guild_protection"], ["guild_competition"], ("production", .03)),
        E("iglesia", "Katedral meclisi ve Engizisyon", 1300, ["low_bread_price"], ["free_exports"], ("order", .05)),
        E("collaciones", "Feria ve Triana mahalleleri", 700, ["low_bread_price"], ["coin_debasement"], ("corsair_defense", .2)),
    ];

    private static Focus[] SevilleTree() =>
    [
        new("betis_arenal", "betis", "Arenal kıyısını düzelt", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("cargadores", 3), ("collaciones", 2))),
        new("betis_meksika", "betis", "Yeni İspanya filosuna ambar", 500, 26, ["betis_arenal"], [], [],
            [new("route:new_spain", 1.08)], O(("cargadores", 4), ("gremios", -2))),
        new("betis_kalyon", "betis", "Tierra Firme kalyonlarına erzak", 600, 26, ["betis_arenal"], [], [],
            [new("route:tierra_firme", 1.08)], O(("cargadores", 4), ("veinticuatros", 2), ("gremios", -2))),
        new("betis_kilavuz", "betis", "Sanlúcar kumluğuna kılavuzlar", 700, 26, ["betis_kalyon"], [], [],
            [new("route:tierra_firme", 1.05), new("corsair_defense", 1.05)], O(("collaciones", 4), ("cargadores", 3))),
        new("betis_kapi", "betis", "Hint yolunun limanı", 1200, 52, ["betis_meksika", "betis_kilavuz"], [], [],
            [new("trade", 1.07)], O(("cargadores", 6), ("gremios", -4), ("iglesia", -3)), FromYear: 1620, Capstone: true),
        new("rakip_averia", "rakip", "Averya parasıyla eskort", 300, 26, ["betis_arenal"], [], [],
            [new("corsair_defense", 1.05)], O(("cargadores", 3), ("collaciones", 2)), Stance: O(("amsterdam", -6))),
        new("gremio_ipek", "gremio", "İpek tezgâhlarını koru", 400, 26, [], [], [],
            [new("production:silk_cloth", 1.08)], O(("gremios", 4), ("cargadores", -2))),
        new("gremio_sabun", "gremio", "Triana sabunhanesi", 300, 26, ["gremio_ipek"], [], [],
            [new("production:soap", 1.08)], O(("gremios", 3), ("collaciones", 2), ("cargadores", -2))),
        new("gremio_cini", "gremio", "Triana çini ocakları", 400, 26, ["gremio_ipek"], [], [],
            [new("production:pottery", 1.10)], O(("gremios", 3), ("iglesia", 2))),
        new("gremio_yag", "gremio", "Aljarafe zeytinlikleri", 400, 26, ["gremio_sabun"], [], [],
            [new("production:olive_oil", 1.06)], O(("veinticuatros", 3), ("gremios", 1))),
        new("gremio_meclis", "gremio", "Loncaların ortak sandığı", 1200, 52, ["gremio_sabun"], ["gremio_cini", "gremio_yag"], [],
            [new("production", 1.06)], O(("gremios", 6), ("veinticuatros", -3)), FromYear: 1620, Capstone: true),
        new("cabildo_hastane", "cabildo", "Beş Yara Hastanesi", 300, 13, [], [], [],
            [], O(("iglesia", 4), ("collaciones", 2)), Reputation: 2),
        new("cabildo_alhondiga", "cabildo", "Alhóndiga'da buğday stoku", 700, 26, ["cabildo_hastane"], [], [],
            [], O(("collaciones", 5), ("veinticuatros", 1)), Reputation: 3),
        new("cabildo_engizisyon", "cabildo", "San Jorge Kalesi'ne yol ver", 300, 26, ["cabildo_hastane"], [], ["cabildo_banker"],
            [], O(("iglesia", 6), ("cargadores", -5))),
        new("cabildo_banker", "cabildo", "Yabancı tüccarları kolla", 300, 26, ["cabildo_hastane"], [], ["cabildo_engizisyon"],
            [new("trade", 1.03)], O(("cargadores", 4), ("iglesia", -5))),
        new("cabildo_su", "cabildo", "Caños de Carmona'yı onar", 500, 26, ["cabildo_hastane"], [], [],
            [new("production", 1.02)], O(("veinticuatros", 3), ("collaciones", 2))),
        new("cabildo_sadik", "cabildo", "Çok soylu, çok sadık şehir", 1200, 52, ["cabildo_su"], ["cabildo_engizisyon", "cabildo_banker"], [],
            [], O(("veinticuatros", 6), ("iglesia", -3)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_kapi", "donem", "Vebaya karşı kapıları tut", 300, 13, [], [], [],
            [new("trade", .97)], O(("collaciones", 3), ("iglesia", 2), ("cargadores", -2)), Reputation: 3, FromYear: 1600, ToYear: 1601),
        new("donem_kral", "donem", "IV. Felipe'yi karşıla", 600, 13, [], [], [],
            [], O(("veinticuatros", 5), ("gremios", 2), ("collaciones", -2)), Reputation: 4, FromYear: 1624, ToYear: 1624),
        new("donem_sel", "donem", "Selden sonra surları ve bendleri onar", 700, 26, [], [], [],
            [new("production", 1.03)], O(("collaciones", 5), ("gremios", 2), ("veinticuatros", -2)), Reputation: 2, FromYear: 1626, ToYear: 1628),
        new("donem_yetim", "donem", "Vebadan sonra yetimlere ev", 500, 26, [], [], [],
            [], O(("collaciones", 4), ("iglesia", 4)), Reputation: 4, FromYear: 1649, ToYear: 1653),
        new("donem_aziz", "donem", "San Fernando şenliği", 600, 13, [], [], [],
            [], O(("iglesia", 5), ("veinticuatros", 3), ("cargadores", -2)), Reputation: 4, FromYear: 1671, ToYear: 1671),
        new("donem_cadiz", "donem", "Cádiz'de Sevilla'nın payını koru", 800, 26, [], [], [],
            [new("route:new_spain", 1.05), new("route:tierra_firme", 1.05)], O(("cargadores", 5), ("collaciones", -3)), FromYear: 1680, ToYear: 1700),
    ];

    private static (string Name, WarEvent[] Events) SevilleWars() => ("İspanya'nın savaşları",
    [
        new("levy", "Kral, ordu ve filo için şehirden bedel istiyor.",
            [1602, 1605, 1622, 1625, 1629, 1632, 1635, 1637, 1639, 1641, 1643, 1646, 1655, 1658, 1663, 1667, 1674, 1684, 1691], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve tüccarlara sal", Reputation: 1, Opinion: [("collaciones", -5, 52), ("cargadores", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Asistente ile pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Triana gemicilerini kalyonlara yaz", Reputation: 2,
                Opinion: [("collaciones", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
            new("elders", "Jüratlarla adil bölüştür", Reputation: 1,
                Opinion: [("gremios", -2, 52), ("collaciones", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("matanzas", "Piet Hein, Yeni İspanya'nın gümüş filosunu Matanzas koyunda aldı. Consulado'da kimse kimseye borç vermiyor.",
            [1628], 48, "calm",
        [
            new("calm", "Vadesi gelen senetleri uzat", Opinion: [("cargadores", 3, 52), ("gremios", -2, 52)], Modifier: ("route:new_spain", .88, 52)),
            new("lend", "Consulado'ya şehir sandığından borç ver (400)", Cost: 400, Reputation: 3, Opinion: [("cargadores", 5, 52)], Modifier: ("route:new_spain", .95, 52)),
            new("guard", "Sonraki filoya iki kalyon daha donat (300)", Cost: 300, Reputation: 2, Opinion: [("collaciones", 3, 52)], Modifier: ("corsair_defense", 1.06, 104), Requires: ["levent", "gozupek"]),
        ]),
        new("seizure", "Filo geldi, ama kral tüccarların gümüşüne el koyuyor. Karşılığında yıllık faiz senedi veriyor.",
            [1635, 1649], 20, "accept",
        [
            new("accept", "Emri uygula", Reputation: 2, Opinion: [("cargadores", -6, 52)]),
            new("indulto", "Toplu bir bağış öner (300)", Cost: 300, Reputation: 1, Opinion: [("cargadores", 4, 52)]),
            new("blind", "Kayıt dışı gümüşü görme", Reputation: -4, Opinion: [("cargadores", 5, 52), ("veinticuatros", -3, 52)], Requires: ["tuccar_ailesi", "tuccar_dostu"]),
        ]),
        new("stayner", "İngilizler Cádiz önünde Tierra Firme kalyonlarını yaktı. Blake nehrin ağzını tutuyor.",
            [1656], 38, "hold",
        [
            new("hold", "Gemileri Sanlúcar'ın içinde tut", Opinion: [("cargadores", -4, 52)], Modifier: ("route:tierra_firme", .88, 52)),
            new("neutral", "Malları Hamburg bayrağıyla yolla", Reputation: -1, Opinion: [("cargadores", 3, 52), ("veinticuatros", -2, 52)], Modifier: ("route:tierra_firme", .95, 52)),
            new("treaty", "Londra tüccarlarıyla gizlice görüş", Reputation: 1, Opinion: [("cargadores", 3, 52)], Modifier: ("route:london", 1.05, 52), Requires: ["diplomat"]),
        ]),
    ]);

    private static Rival SevilleRival() => new("amsterdam", "Amsterdam", ["new_spain", "tierra_firme"], new()
    {
        ["betis_arenal"] = -3, ["betis_meksika"] = -4, ["betis_kalyon"] = -4, ["betis_kapi"] = -6, ["rakip_averia"] = -10, ["cabildo_banker"] = 3,
        ["cabildo_engizisyon"] = -4, ["gremio_ipek"] = -2,
    });

    private static EventChains.Chain[] SevilleChains() =>
    [
        // The decree of 18 September 1603: copper to the mints, a stamp, and twice the value.
        new("resello", "Bakırın değeri", 1603, 1603, NextWeeks: 26, OutcomeWeeks: 40, Stages:
        [
            new("stamp", "Kral, bakır paranın damgalanıp iki katı değerle geçmesini buyurdu. Herkes parasını otuz gün içinde darphaneye getirecek.",
                [new("carts", "Bakırı arabalarla darphaneye taşıt (300)", Cost: 300, Reputation: 2, Moods: [("gremios", 2, 52), ("veinticuatros", 2, 52)]),
                 new("wait", "Dükkânların eski değerle satmasına göz yum", Reputation: -3, Moods: [("collaciones", 4, 52), ("gremios", 3, 52), ("veinticuatros", -3, 52)]),
                 new("force", "Fermanı harfiyen uygula", Reputation: 3, Moods: [("collaciones", -4, 52), ("cargadores", -3, 52)])], "force"),
            new("silver", "Gümüş ortadan kayboldu. Tüccar ödemeyi bakırla yapıyor, alacağını gümüşle istiyor.",
                [new("rate", "Bakır ile gümüşü aynı değerden saydır", Moods: [("collaciones", 4, 52), ("cargadores", -6, 52)]),
                 new("premium", "Gümüşün farkını çarşı belirlesin", Moods: [("cargadores", 4, 52), ("gremios", -3, 52), ("collaciones", -3, 52)]),
                 new("bread", "Ekmeğin bakır fiyatını şehir ödesin (500)", Cost: 500, Reputation: 1, Moods: [("collaciones", 5, 52), ("iglesia", 2, 52)])], "premium"),
        ], Results:
        [
            R("Bakır iki katına geçti, fiyatlar da. Fırının önünde kimse şaşırmadı.", [("stamp", "force"), ("silver", "premium")], reputation: -2, moods: [("collaciones", -4, 104)]),
            R("Şehir bir yıl boyunca iki ayrı para saydı. Ekmek bulundu, kralın mektubu soğuktu.", [("stamp", "wait")], reputation: -1, moods: [("collaciones", 3, 104)]),
            R("Damga alıştı, gümüş yavaş yavaş döndü.", [], reputation: 2),
        ]),
        new("morisko", "Moriskoların sürgünü", 1610, 1610, NextWeeks: 8, OutcomeWeeks: 26, Stages:
        [
            new("edict", "Ferman okundu: Moriskolar, İslam'dan vaftiz edilenlerin torunları, otuz gün içinde şehri terk edecek. Triana ve San Bernardo'da evler satılıyor.",
                [new("obey", "Fermanı harfiyen uygula", Reputation: 2, Moods: [("iglesia", 3, 52), ("gremios", -3, 52), ("collaciones", -3, 52)]),
                 new("time", "Yaşlılar, çocuklar ve ustalar için süre iste", Reputation: -2, Moods: [("collaciones", 4, 52), ("gremios", 3, 52), ("iglesia", -4, 52)])], "obey"),
            new("ships", "Arenal'de gemiler bekliyor. Yolculardan kendi sürgünlerinin navlunu isteniyor.",
                [new("pay", "Yoksulların navlununu şehir ödesin", Reputation: 1, Moods: [("collaciones", 3, 52), ("veinticuatros", -2, 52)]),
                 new("charge", "Herkes kendi yolunu ödesin", Moods: [("collaciones", -3, 52)])], "charge"),
        ], Results:
        [
            R("Binlerce komşu gitti. Bahçeler ve atölyeler boş kaldı, ama kimileri şehirde saklanabildi.", [("edict", "time"), ("ships", "pay")], reputation: 1),
            R("Triana'nın çömlekçileri, San Bernardo'nun bahçıvanları gitti. Yerlerini dolduran yok.", [("edict", "obey"), ("ships", "charge")], reputation: -2, route: ("north_africa", .92, 104)),
            R("Sürgün tamamlandı. Şehir ustalarının bir bölümünü yitirdi.", [], route: ("north_africa", .96, 52)),
        ]),
        new("feria", "Feria isyanı", 1652, 1652, NextWeeks: 4, OutcomeWeeks: 26, Stages:
        [
            new("bread", "Bakır para değerini yitirdi, ekmek alınmaz oldu. Feria pazarında dokumacılar silahlandı, kapılar tutuldu.",
                [new("granary", "Gizlenen tahılı açtır, ekmeği ucuzlat", Moods: [("collaciones", 6, 52), ("gremios", 3, 52), ("veinticuatros", -4, 52)]),
                 new("nobles", "Soyluları ve süvariyi topla", Moods: [("veinticuatros", 4, 52), ("collaciones", -7, 52)])], "nobles"),
            new("pardon", "Meydan yeniden sakin. Elebaşılar hapiste, mahalle af bekliyor.",
                [new("forgive", "Genel af ilan et", Reputation: 1, Moods: [("collaciones", 5, 52), ("gremios", 2, 52), ("veinticuatros", -2, 52)]),
                 new("hang", "Elebaşıları astır", Moods: [("veinticuatros", 3, 52), ("collaciones", -6, 52)])], "forgive"),
        ], Results:
        [
            R("Ekmek ucuzladı, tezgâhlar yeniden işliyor. Feria seni unutmadı.", [("bread", "granary"), ("pardon", "forgive")], reputation: 3),
            R("Mahalle sustu, ama kapılarda hâlâ nöbet var.", [("bread", "nobles"), ("pardon", "hang")], reputation: -3),
            R("İsyan altı günde bitti. Sonradan okunan afla dükkânlar açıldı.", []),
        ]),
    ];
}
