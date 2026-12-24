using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Agra in 1600: half a million people without a wall round them, and in the bend of the river the red fort of the
// emperor. The governor keeps the city for a ruler who is often far away with his army. The anchors are historical
// (prince Salim before the shut gates of the fort in July 1600, Akbar's death in October 1605, Khusrau's ride out of
// Agra on 6 April 1606, the plague of 1618-19, the pillars at every kos on the road to Lahore 1619, the white tomb
// begun in 1632, the indigo monopoly of Manohar Das 1633, the court's move to Shahjahanabad in the 1640s, the fort
// besieged and its water cut in June 1658, the rising of Gokula 1669 and his death at Agra on 1 January 1670, the poll
// tax of 1679, Akbar's tomb plundered in March 1688); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Agra = "agra_1600";

    private static EstateDef[] AgraEstates() =>
    [
        E("mansabdar", "Mansabdarlar ve kale", 1900, ["wages_paid_on_time"], ["high_tithe"], ("order", .13)),
        E("mahajan", "Mahajanlar ve sarraflar", 1400, ["free_exports"], ["coin_debasement"], ("trade", .07)),
        E("karhane", "Karhaneler ve ustalar", 1000, ["guild_protection"], ["guild_competition"], ("production", .05)),
        E("sadr", "Sadr ve medreseler", 900, ["low_bread_price"], ["free_exports"], ("order", .04)),
        E("zemindar", "Zemindarlar ve köyler", 800, ["free_exports"], ["high_tithe"], ("order", .05)),
    ];

    private static Focus[] AgraTree() =>
    [
        new("yamuna_gecit", "yamuna", "Sikandra geçidine yeni kayıklar", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("mahajan", 4), ("mansabdar", -1))),
        new("yamuna_doab", "yamuna", "Doab tahılını ırmaktan indir", 500, 26, ["yamuna_gecit"], [], [],
            [new("route:yamuna", 1.08)], O(("zemindar", 4), ("mahajan", -2))),
        new("yamuna_sambhar", "yamuna", "Sambhar tuzuna kervan yolu", 500, 26, ["yamuna_gecit"], [], [],
            [new("route:ajmer", 1.08)], O(("mahajan", 3), ("mansabdar", 2), ("zemindar", -2))),
        new("yamuna_surat", "yamuna", "Surat yoluna kervansaraylar", 700, 26, ["yamuna_sambhar"], [], [],
            [new("route:surat", 1.08)], O(("mahajan", 5), ("sadr", 1))),
        new("yamuna_kavsak", "yamuna", "Bütün yolların kavşağı", 1200, 52, ["yamuna_doab", "yamuna_surat"], [], [],
            [new("trade", 1.07)], O(("mahajan", 6), ("karhane", -4), ("zemindar", -3)), FromYear: 1620, Capstone: true),
        new("rakip_lahor", "rakip", "Kâbil kervanlarını Lahor'dan önce karşıla", 300, 26, ["yamuna_gecit"], [], [],
            [new("route:bukhara", 1.05)], O(("mahajan", 3), ("mansabdar", -2)), Stance: O(("persia", 3))),
        new("karhane_hali", "karhane", "Hassa halı tezgâhları", 400, 26, [], [], [],
            [new("production:carpet", 1.10)], O(("karhane", 4), ("mahajan", -1))),
        new("karhane_civit", "karhane", "Bayana çivit havuzları", 500, 26, ["karhane_hali"], [], [],
            [new("production:indigo", 1.08), new("production:dye", 1.05)], O(("zemindar", 3), ("mahajan", 3), ("karhane", -2))),
        new("karhane_tas", "karhane", "Fetihpur taşçıları", 400, 26, ["karhane_hali"], [], [],
            [new("production:stone", 1.10)], O(("karhane", 3), ("mansabdar", 1))),
        new("karhane_zerduz", "karhane", "Sırma ve ipek ustaları", 500, 26, ["karhane_civit"], [], [],
            [new("production:silk_cloth", 1.08)], O(("karhane", 4), ("sadr", -2))),
        new("karhane_hassa", "karhane", "İmparatorun atölyeleri", 1200, 52, ["karhane_tas"], ["karhane_civit", "karhane_zerduz"], [],
            [new("production", 1.06)], O(("karhane", 6), ("mahajan", -4)), FromYear: 1620, Capstone: true),
        new("darbar_kotval", "darbar", "Kotvalin gece bekçileri", 300, 13, [], [], [],
            [], O(("mansabdar", 3), ("mahajan", 2), ("sadr", -1)), Reputation: 2),
        new("darbar_imaret", "darbar", "Yoksula aş, dört kapıda", 600, 26, ["darbar_kotval"], [], [],
            [], O(("sadr", 5), ("zemindar", 2)), Reputation: 4),
        new("darbar_sulh", "darbar", "Herkesle barış: her inanca kapı aç", 400, 26, ["darbar_kotval"], [], ["darbar_seriat"],
            [new("trade", 1.03)], O(("mahajan", 5), ("zemindar", 3), ("sadr", -5))),
        new("darbar_seriat", "darbar", "Sadr'ın sözü geçsin", 400, 26, ["darbar_kotval"], [], ["darbar_sulh"],
            [], O(("sadr", 7), ("mahajan", -3), ("zemindar", -3)), Reputation: 1),
        new("darbar_bahce", "darbar", "Irmak boyuna bahçeler", 600, 26, ["darbar_imaret"], [], [],
            [new("production", 1.02)], O(("mansabdar", 4), ("zemindar", -2)), Reputation: 1),
        new("darbar_taht", "darbar", "Hindistan'ın tahtı", 1200, 52, ["darbar_bahce"], ["darbar_sulh", "darbar_seriat"], [],
            [], O(("mansabdar", 6), ("zemindar", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_salim", "donem", "Şehzade kapıda: kaleyi kapalı tut", 300, 13, [], [], [],
            [], O(("mansabdar", 4), ("mahajan", 2)), Reputation: 3, FromYear: 1600, ToYear: 1601),
        new("donem_culus", "donem", "Cihangir'in cülusunu kutla", 500, 13, [], [], [],
            [], O(("mansabdar", 5), ("sadr", 2), ("karhane", 2)), Reputation: 3, FromYear: 1605, ToYear: 1606),
        new("donem_veba", "donem", "Vebaya karşı mahalleleri boşalt", 600, 26, [], [], [],
            [], O(("sadr", 3), ("zemindar", -2), ("karhane", 2)), Reputation: 4, FromYear: 1618, ToYear: 1620),
        new("donem_minar", "donem", "Lahor yoluna her kosta bir taş kule", 500, 26, [], [], [],
            [new("route:persia", 1.05), new("route:bukhara", 1.05)], O(("mahajan", 4), ("mansabdar", 1)), FromYear: 1619, ToYear: 1623),
        new("donem_turbe", "donem", "Beyaz türbeye taş ve usta bul", 800, 26, [], [], [],
            [new("production:stone", 1.05)], O(("karhane", 6), ("mansabdar", 2), ("zemindar", -4)), Reputation: 3, FromYear: 1632, ToYear: 1643),
        new("donem_goc", "donem", "Saray Delhi'ye taşınıyor: ustaları tut", 700, 26, [], [], [],
            [new("production", 1.03)], O(("karhane", 5), ("mahajan", 3), ("mansabdar", -4)), FromYear: 1639, ToYear: 1650),
        new("donem_cat", "donem", "Mathura yoluna karakollar", 600, 26, [], [], [],
            [new("route:yamuna", 1.03)], O(("mahajan", 4), ("mansabdar", 2), ("zemindar", -5)), Reputation: 1, FromYear: 1669, ToYear: 1672),
        new("donem_sikandra", "donem", "Yağmalanan türbeyi onar", 500, 26, [], [], [],
            [], O(("sadr", 4), ("karhane", 3)), Reputation: 3, FromYear: 1688, ToYear: 1692),
    ];

    private static (string Name, WarEvent[] Events) AgraWars() => ("Babür'ün savaşları",
    [
        new("levy", "Padişahın ordusu sefere çıkıyor. Ordugâh şehirden para, öküz ve erzak istiyor.",
            [1600, 1606, 1613, 1616, 1622, 1626, 1630, 1635, 1639, 1646, 1649, 1652, 1657, 1661, 1665, 1672, 1682, 1686, 1690, 1695], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve mahajanlara sal", Reputation: 1, Opinion: [("karhane", -4, 52), ("mahajan", -4, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Divanla pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Irmak kayıklarını ordunun köprüsüne ver", Reputation: 2,
                Opinion: [("mansabdar", 2, 52)], Modifier: ("route:yamuna", 0.94, 52), Requires: ["levent"]),
            new("elders", "Mahalle başlarıyla adil bölüştür", Reputation: 1,
                Opinion: [("karhane", -2, 52), ("mahajan", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("siege", "Evrengzib Samugarh'ı kazandı ve şehre girdi. Yaşlı padişah kalede kapıları kapattı. Irmak kapısı tutuldu, kalede içecek su kalmadı.",
            [1658], 24, "count",
        [
            new("count", "Çarşıları koru, kimseye karışma", Reputation: 1, Opinion: [("mahajan", 4, 52), ("mansabdar", -2, 52)], Modifier: ("trade", .96, 13)),
            new("water", "Geceleyin kaleye su yolla (300)", Cost: 300, Reputation: -2, Opinion: [("mansabdar", 4, 52), ("sadr", 2, 52)]),
            new("keys", "Şehrin anahtarlarını Evrengzib'e götür", Reputation: 3, Opinion: [("mansabdar", -3, 52), ("mahajan", 2, 52)], Requires: ["diplomat", "gozupek"]),
        ]),
        new("jizya", "Padişah Müslüman olmayanlardan yeniden cizye istiyor. Kalabalık kalenin önünde toplanıyor.",
            [1679], 16, "accept",
        [
            new("accept", "Defterleri aç, cizyeyi topla", Reputation: 2, Opinion: [("sadr", 5, 52), ("mahajan", -6, 52), ("zemindar", -5, 52)]),
            new("lump", "Mahajanlar toptan ödesin", Reputation: 1, Opinion: [("mahajan", -3, 52), ("sadr", 2, 52)]),
            new("blind", "Yoksulların adını deftere yazma", Reputation: -3, Opinion: [("zemindar", 4, 52), ("mahajan", 2, 52), ("sadr", -4, 52)], Requires: ["halk_adami", "tuccar_dostu"]),
        ]),
        new("sikandra", "Racaram'ın Catları gece Sikandra'ya indi. Ekber'in türbesini yağmalıyorlar, muhafızlar yetişemiyor.",
            [1688], 13, "walls",
        [
            new("walls", "Şehri tut, kaleden çıkma", Reputation: -2, Opinion: [("mahajan", 2, 52), ("sadr", -4, 52)]),
            new("ride", "Eldeki süvariyle peşlerine düş (400)", Cost: 400, Reputation: 3, Opinion: [("mansabdar", 3, 52), ("zemindar", -3, 52)], Modifier: ("route:yamuna", .95, 26)),
            new("talk", "Köy başlarını barışa çağır", Opinion: [("zemindar", 5, 52), ("mansabdar", -4, 52)], Requires: ["halk_adami", "diplomat"]),
        ]),
    ]);

    private static Rival AgraRival() => new("lahor", "Lahor", ["persia", "bukhara"], new()
    {
        ["yamuna_gecit"] = -2, ["yamuna_surat"] = -4, ["yamuna_kavsak"] = -6, ["rakip_lahor"] = -10, ["karhane_hali"] = -3,
        ["darbar_taht"] = -5, ["donem_minar"] = 4,
    });

    private static EventChains.Chain[] AgraChains() =>
    [
        // Khusrau rode out of the fort on 6 April 1606, saying that he was going to his grandfather's tomb.
        new("khusrau", "Şehzadenin kaçışı", 1606, 1606, NextWeeks: 5, OutcomeWeeks: 26, Stages:
        [
            new("ride", "Padişahın oğlu Hüsrev akşam kaleden çıktı. Dedesinin türbesine gidiyorum dedi. Yanında üç yüz elli atlı var ve Lahor yoluna saptılar.",
                [new("wake", "Hemen kaleye haber ver", Reputation: 3, Moods: [("mansabdar", 3, 52), ("sadr", -1, 52)]),
                 new("sure", "Sabahı bekle, önce emin ol", Reputation: -2, Moods: [("mahajan", 1, 52)]),
                 new("gates", "Şehrin yollarını kapat, atları topla (300)", Cost: 300, Reputation: 2, Moods: [("mansabdar", 3, 52), ("mahajan", -3, 52)])], "wake"),
            new("lists", "Şehzade yenildi. Kaledekiler ona yardım etmiş olanların listesini istiyor.",
                [new("names", "Bildiğin bütün adları yaz", Reputation: 2, Moods: [("mansabdar", -4, 52), ("sadr", -3, 52)]),
                 new("few", "Yalnız kaçanların adını ver", Moods: [("mansabdar", 2, 52)]),
                 new("silent", "Listeyi boş gönder", Reputation: -4, Moods: [("mansabdar", 5, 52), ("sadr", 3, 52)])], "few"),
        ], Results:
        [
            R("Padişah o geceyi unutmadı. Agra'nın valisine güveniyor.", [("ride", "wake"), ("lists", "names")], reputation: 3, moods: [("mansabdar", -2, 104)]),
            R("Kimse seni suçlayamadı, kimse de sana teşekkür etmedi.", [("lists", "silent")], reputation: -2, moods: [("mansabdar", 3, 104)]),
            R("Yol yeniden açıldı. Şehir işine döndü.", [], reputation: 1),
        ]),
        // In 1633 the sale of Agra indigo was farmed to Manohar Das; the English and the Dutch agreed to buy together or not at all.
        new("civit", "Çivit tekeli", 1633, 1633, NextWeeks: 14, OutcomeWeeks: 40, Stages:
        [
            new("farm", "Divan bütün çividin satışını tek bir adama verdi: Manohar Das. Tüccarlar ondan almak, köylüler ona satmak zorunda.",
                [new("serve", "Tekeli uygula, ambarları mühürle", Reputation: 3, Moods: [("mahajan", -5, 52), ("zemindar", -4, 52)]),
                 new("plead", "Mahajanlarla birlikte divana yaz", Reputation: -2, Moods: [("mahajan", 5, 52), ("zemindar", 2, 52)]),
                 new("share", "Tekele şehir de ortak olsun (400)", Cost: 400, Reputation: 1, Moods: [("mahajan", -3, 52)])], "serve"),
            new("strike", "İngilizler ve Felemenkler birlikte almaya ya da hiç almamaya söz verdi. Bayana'da çivit ambarda çürüyor, köylüler tarlayı sürüp başka şey ekiyor.",
                [new("buy", "Bu yılın çividini şehir alsın (500)", Cost: 500, Reputation: 1, Moods: [("zemindar", 6, 52), ("mahajan", 2, 52)]),
                 new("wait", "Bekle, yabancılar dayanamaz", Moods: [("zemindar", -4, 52), ("mahajan", -2, 52)]),
                 new("night", "Kervanların gece çıkmasına göz yum", Reputation: -3, Moods: [("mahajan", 5, 52), ("zemindar", 3, 52)])], "wait"),
        ], Results:
        [
            R("Tekel iki yıl dolmadan kaldırıldı. Köylüler yeniden çivit ekiyor ve bunu sana borçlu olduklarını söylüyorlar.", [("farm", "plead"), ("strike", "buy")], moods: [("zemindar", 5, 104), ("mahajan", 3, 104)]),
            R("Çivit gemileri Surat'tan yarı boş kalktı. Tarlaların bir kısmı artık başka ekin veriyor.", [("farm", "serve"), ("strike", "wait")], route: ("surat", .94, 52)),
            R("Tekel bozuldu, fiyat düştü, pazar yeniden açıldı.", [], reputation: 1),
        ]),
        // Gokula's rising in the country round Mathura; he was put to death at Agra on the first of January 1670.
        new("cat", "Köylüler ayakta", 1669, 1669, NextWeeks: 12, OutcomeWeeks: 30, Stages:
        [
            new("revenue", "Mathura'nın Cat köyleri vergi vermiyor. Başlarında Gokula var ve yanında yirmi bin kişi olduğu söyleniyor. Agra yolu güvenli değil.",
                [new("army", "Kaleden asker iste, yolu aç", Reputation: 3, Moods: [("zemindar", -6, 52), ("mahajan", 3, 52)]),
                 new("remit", "Bu yılın vergisini bağışla", Reputation: -3, Moods: [("zemindar", 6, 52), ("mansabdar", -4, 52)]),
                 new("escort", "Kervanlara muhafız ver (300)", Cost: 300, Moods: [("mahajan", 4, 52), ("mansabdar", 1, 52)])], "escort"),
            new("captive", "Gokula yenildi ve zincirle Agra'ya getirildi. Meydanda öldürülmesi emredildi.",
                [new("obey", "Emri yerine getir", Reputation: 3, Moods: [("zemindar", -6, 52), ("sadr", 1, 52)]),
                 new("quiet", "Kalabalık olmasın, şafakta bitsin", Reputation: 1, Moods: [("zemindar", -3, 52)]),
                 new("mercy", "Af dile", Reputation: -4, Moods: [("zemindar", 6, 52), ("mansabdar", -3, 52)])], "quiet"),
        ], Results:
        [
            R("Yol açıldı, köyler sustu. Kimse bunun son olduğuna inanmıyor.", [("revenue", "army"), ("captive", "obey")], reputation: 2, moods: [("zemindar", -4, 104)]),
            R("Köyler valinin adını iyi anıyor. Saray bunu bir kenara yazdı.", [("captive", "mercy")], reputation: -1, moods: [("zemindar", 5, 104)]),
            R("Kervanlar yeniden Mathura'dan geçiyor.", [], route: ("yamuna", 1.03, 52)),
        ]),
    ];
}
