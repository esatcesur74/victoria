using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Paris in 1600: the largest city of the kingdom and the seat of its king. The governor sits where the prévôt des
// marchands sat, at the Hôtel de Ville on the Grève, with four échevins, sixteen quarters and their militia; the
// Parlement on the island watches king and city alike. The anchors are historical (Miron before the king for the
// holders of the city's annuities 26 April 1605, Pont Neuf finished by 1607, the plague hospital of Saint-Louis
// 1607, Henri IV killed 14 May 1610, the water of Rungis 1613-1623, Corbie taken 15 August 1636, the barricades of
// 26-28 August 1648, the court gone in the night of 5 January 1649, the flood of 1658, the street lamps of La Reynie
// 1667, the walls turned into boulevards 1670, the ovens of the famine winter of 1693, the poll tax in twenty-two
// classes 18 January 1695); costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Paris = "paris_1600";

    private static EstateDef[] ParisEstates() =>
    [
        E("parlement", "Parlement ve cübbeli memurlar", 1900, ["low_bread_price"], ["high_tithe"], ("order", .15)),
        E("merciers", "Altı Lonca'nın tüccarları", 1500, ["free_exports"], ["coin_debasement"], ("trade", .07)),
        E("metiers", "Zanaat loncaları ve matbaacılar", 1000, ["guild_protection"], ["guild_competition"], ("production", .04)),
        E("sorbonne", "Sorbonne ve kiliseler", 1200, ["low_bread_price"], ["free_exports"], ("order", .05)),
        E("quartiers", "On altı mahalle ve milisleri", 900, ["low_bread_price"], ["coin_debasement"], ("order", .05)),
    ];

    private static Focus[] ParisTree() =>
    [
        new("seine_greve", "seine", "Grève iskelesini genişlet", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("merciers", 3), ("quartiers", 2))),
        new("seine_tahil", "seine", "Beauce ve Brie tahılına yol aç", 500, 26, ["seine_greve"], [], [],
            [new("route:seine", 1.08)], O(("quartiers", 4), ("merciers", -2))),
        new("seine_rouen", "seine", "Rouen'la su yolu anlaşması", 600, 26, ["seine_greve"], [], [],
            [new("route:amsterdam", 1.08)], O(("merciers", 4), ("parlement", 2), ("metiers", -2))),
        new("seine_kanal", "seine", "Loire'a giden kanala ortak ol", 700, 26, ["seine_rouen"], [], [],
            [new("route:seine", 1.05), new("trade", 1.02)], O(("quartiers", 4), ("merciers", 3))),
        new("seine_kapi", "seine", "Krallığın pazarı", 1200, 52, ["seine_tahil", "seine_kanal"], [], [],
            [new("trade", 1.07)], O(("merciers", 6), ("metiers", -4), ("sorbonne", -3)), FromYear: 1620, Capstone: true),
        new("rakip_kunduz", "rakip", "Kanada kürkünü Londra'dan önce al", 300, 26, ["seine_rouen"], [], [],
            [new("route:new_france", 1.06)], O(("merciers", 3), ("metiers", 2)), FromYear: 1608, Stance: O(("london", -6))),
        new("atelier_ipek", "atelier", "Tuileries dutlukları ve ipek tezgâhları", 400, 26, [], [], [],
            [new("production:silk_cloth", 1.08)], O(("metiers", 4), ("merciers", -2))),
        new("atelier_deri", "atelier", "Bièvre tabakhaneleri", 300, 26, ["atelier_ipek"], [], [],
            [new("production:leather", 1.08)], O(("metiers", 3), ("quartiers", 2), ("sorbonne", -2))),
        new("atelier_goblen", "atelier", "Flaman dokumacılara duvar halısı atölyesi", 400, 26, ["atelier_ipek"], [], [],
            [new("production:carpet", 1.10)], O(("parlement", 3), ("metiers", 2))),
        new("atelier_matbaa", "atelier", "Saint-Jacques Sokağı'nın matbaaları", 400, 26, ["atelier_deri"], [], [],
            [new("production", 1.02)], O(("metiers", 3), ("sorbonne", 1))),
        new("atelier_meclis", "atelier", "Yüz kırk bir lonca", 1200, 52, ["atelier_deri"], ["atelier_goblen", "atelier_matbaa"], [],
            [new("production", 1.06)], O(("metiers", 6), ("parlement", -3)), FromYear: 1620, Capstone: true),
        new("ville_hastane", "ville", "Hôtel-Dieu'ye yeni salon", 300, 13, [], [], [],
            [], O(("sorbonne", 4), ("quartiers", 2)), Reputation: 2),
        new("ville_tahil", "ville", "Halle'de ekmeğe tavan fiyat", 700, 26, ["ville_hastane"], [], [],
            [], O(("quartiers", 5), ("parlement", 1)), Reputation: 3),
        new("ville_sansur", "ville", "Sorbonne'un kitap yasağını uygula", 300, 26, ["ville_hastane"], [], ["ville_kitap"],
            [], O(("sorbonne", 6), ("merciers", -2), ("metiers", -4))),
        new("ville_kitap", "ville", "Kitapçılara göz yum", 300, 26, ["ville_hastane"], [], ["ville_sansur"],
            [new("trade", 1.03)], O(("metiers", 4), ("sorbonne", -5))),
        new("ville_su", "ville", "Belleville sularını onar", 500, 26, ["ville_hastane"], [], [],
            [new("production", 1.02)], O(("parlement", 3), ("quartiers", 2))),
        new("ville_baskent", "ville", "Krallığın başkenti", 1200, 52, ["ville_su"], ["ville_sansur", "ville_kitap"], [],
            [], O(("parlement", 6), ("sorbonne", -3)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_pont", "donem", "Yeni Köprü'yü bitir", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("quartiers", 4), ("merciers", 2), ("parlement", -2)), Reputation: 2, FromYear: 1600, ToYear: 1607),
        new("donem_veba", "donem", "Surların dışına Saint-Louis Hastanesi", 600, 26, [], [], [],
            [], O(("sorbonne", 4), ("quartiers", 3)), Reputation: 4, FromYear: 1607, ToYear: 1612),
        new("donem_naip", "donem", "Kral öldürüldü: naibe bağlılık", 300, 13, [], [], [],
            [], O(("parlement", 5), ("quartiers", 2)), Reputation: 3, FromYear: 1610, ToYear: 1610),
        new("donem_su", "donem", "Rungis suyunu şehre getir", 800, 26, [], [], [],
            [new("production", 1.03)], O(("quartiers", 5), ("sorbonne", 2), ("merciers", -2)), Reputation: 2, FromYear: 1613, ToYear: 1623),
        new("donem_sel", "donem", "Selden sonra köprüleri onar", 700, 26, [], [], [],
            [new("trade", 1.03)], O(("quartiers", 5), ("metiers", 2), ("parlement", -2)), Reputation: 2, FromYear: 1658, ToYear: 1661),
        new("donem_fener", "donem", "Her sokağa bir fener", 500, 26, [], [], [],
            [], O(("quartiers", 4), ("merciers", 4)), Reputation: 4, FromYear: 1667, ToYear: 1670),
        new("donem_bulvar", "donem", "Eski surlara ağaçlı bulvar", 800, 26, [], [], [],
            [new("trade", 1.05)], O(("parlement", 5), ("quartiers", -3)), Reputation: 2, FromYear: 1670, ToYear: 1700),
    ];

    private static (string Name, WarEvent[] Events) ParisWars() => ("Fransa'nın savaşları",
    [
        new("levy", "Kral, ordusu için şehirden bedel istiyor.",
            [1600, 1610, 1615, 1621, 1625, 1628, 1633, 1637, 1640, 1643, 1646, 1654, 1657, 1667, 1672, 1675, 1684, 1689, 1692], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Mahallelere ve tüccarlara sal", Reputation: 1, Opinion: [("quartiers", -5, 52), ("merciers", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Parlement ile birlikte itiraz et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Kayıkçıları ordunun erzak mavnalarına yaz", Reputation: 2,
                Opinion: [("quartiers", 2, 52)], Modifier: ("route:seine", 0.94, 52), Requires: ["levent"]),
            new("elders", "Mahalle yüzbaşılarıyla adil bölüştür", Reputation: 1,
                Opinion: [("metiers", -2, 52), ("quartiers", -1, 52)], Requires: ["halk_adami"]),
        ]),
        new("corbie", "İspanyollar Somme'u geçti, Corbie düştü. Zenginler arabalarını yüklüyor, loncalar kraldan silah istiyor.",
            [1636], 33, "calm",
        [
            new("calm", "Kapıları tut, kimseyi bırakma", Opinion: [("quartiers", 3, 52), ("merciers", -3, 52)], Modifier: ("trade", .95, 26)),
            new("arm", "Loncalardan bir alay çıkar (400)", Cost: 400, Reputation: 4, Opinion: [("metiers", 4, 52), ("quartiers", 3, 52)], Modifier: ("production", .97, 26)),
            new("horses", "Her arabadan bir at iste", Reputation: 2, Opinion: [("parlement", -3, 52)], Requires: ["levent", "gozupek"]),
        ]),
        new("siege", "Saray gece Saint-Germain'e kaçtı. Condé'nin askerleri ekmek yollarını kesti, Seine buz tuttu.",
            [1649], 3, "hold",
        [
            new("hold", "Parlement'la birlikte dayan", Opinion: [("parlement", 4, 52), ("sorbonne", -2, 52)], Modifier: ("route:seine", .85, 13)),
            new("bread", "Gonesse fırıncılarına gece refakatçi ver (300)", Cost: 300, Reputation: 2, Opinion: [("quartiers", 5, 52)], Modifier: ("route:seine", .93, 13)),
            new("treaty", "Sarayla gizlice görüş", Reputation: 2, Opinion: [("merciers", 3, 52), ("parlement", -4, 52)], Requires: ["diplomat"]),
        ]),
        new("capitation", "Kral herkesten baş vergisi istiyor: prensten gündelikçiye yirmi iki sınıf.",
            [1695], 6, "accept",
        [
            new("accept", "Listeleri mahalle mahalle yaz", Reputation: 2, Opinion: [("parlement", -4, 52), ("quartiers", -3, 52)]),
            new("lump", "Loncalar toptan ödesin", Reputation: 1, Opinion: [("metiers", -3, 52), ("merciers", -2, 52)]),
            new("blind", "Yoksulların adını listeye yazma", Reputation: -3, Opinion: [("quartiers", 5, 52), ("sorbonne", 2, 52)], Requires: ["halk_adami", "tuccar_dostu"]),
        ]),
    ]);

    private static Rival ParisRival() => new("london", "Londra", ["new_france", "amsterdam"], new()
    {
        ["seine_greve"] = -3, ["seine_rouen"] = -5, ["seine_kanal"] = -2, ["seine_kapi"] = -6, ["rakip_kunduz"] = -10, ["ville_kitap"] = 3,
        ["ville_sansur"] = -4, ["atelier_ipek"] = -2,
    });

    private static EventChains.Chain[] ParisChains() =>
    [
        // François Miron spoke before the king for the holders of the annuities on 26 April 1605.
        new("rentes", "Belediye senetleri", 1605, 1605, NextWeeks: 4, OutcomeWeeks: 26, Stages:
        [
            new("review", "Sully, Hôtel de Ville'in yıllık gelir senetlerini tek tek inceliyor. Eskilerin faizi kesilecek. Dullar, memurlar, dükkâncılar kapında bekliyor.",
                [new("speak", "Senet sahipleri adına kralın önünde konuş", Reputation: -2, Moods: [("quartiers", 5, 52), ("parlement", 3, 52)]),
                 new("books", "Defterleri belediyeye kontrol ettir (300)", Cost: 300, Reputation: 1, Moods: [("parlement", 2, 52), ("quartiers", 2, 52)]),
                 new("obey", "Listeyi olduğu gibi uygula", Reputation: 3, Moods: [("quartiers", -5, 52), ("parlement", -2, 52)])], "books"),
            new("crowd", "Mahalleler seni korumak için belediyenin önünde toplandı. Kral bunu başkaldırı sayabilir.",
                [new("home", "Pencereden konuş, evlerine yolla", Reputation: 2, Moods: [("quartiers", 1, 52)]),
                 new("stand", "Milisi kapıda bırak", Reputation: -3, Moods: [("quartiers", 5, 52), ("merciers", -2, 52)]),
                 new("pay", "Kesilen faizi bu yıl şehir ödesin (500)", Cost: 500, Reputation: 1, Moods: [("quartiers", 5, 52), ("parlement", 3, 52)])], "home"),
        ], Results:
        [
            R("Kral yumuşadı: senetlerin çoğuna dokunulmadı. Şehirde adını saygıyla anıyorlar.", [("review", "speak"), ("crowd", "home")], reputation: 3, moods: [("quartiers", 4, 104)]),
            R("Faizler kesildi. Senet sahipleri belediyenin sözüne artık inanmıyor.", [("review", "obey")], reputation: -2, moods: [("quartiers", -4, 104)]),
            R("Borç gözden geçirildi, küçük senetler kurtuldu.", [], reputation: 1),
        ]),
        new("fronde", "Barikatlar", 1648, 1648, NextWeeks: 2, OutcomeWeeks: 26, Stages:
        [
            new("broussel", "Saray, Parlement üyesi yaşlı Broussel'i evinden aldı. Bir saat içinde sokaklara zincir gerildi. Bin iki yüzden fazla barikat var.",
                [new("release", "Saraya git, Broussel'i geri iste", Reputation: -1, Moods: [("parlement", 5, 52), ("quartiers", 5, 52)]),
                 new("militia", "Milisi barikatları kaldırmaya yolla", Reputation: 1, Moods: [("quartiers", -7, 52), ("merciers", 2, 52)]),
                 new("count", "Milis dükkânları korusun, barikata karışmasın", Moods: [("merciers", 4, 52), ("quartiers", -1, 52)])], "count"),
            new("chains", "Broussel serbest. Zincirler hâlâ duvarlarda asılı, mahalleler onları vermek istemiyor.",
                [new("leave", "Zincirler mahallede kalsın", Reputation: -1, Moods: [("quartiers", 4, 52), ("parlement", 1, 52)]),
                 new("collect", "Zincirleri belediyede kilit altına al", Reputation: 2, Moods: [("quartiers", -3, 52), ("merciers", 2, 52)])], "collect"),
        ], Results:
        [
            R("Üç günde bitti, kan az aktı. Mahalleler seni kendinden sayıyor, saray defterine yazdı.", [("broussel", "release"), ("chains", "leave")], reputation: 1, moods: [("quartiers", 4, 104)]),
            R("Barikatlar kalktı, ama ateş açan milisi kimse unutmadı.", [("broussel", "militia"), ("chains", "collect")], reputation: -2, moods: [("quartiers", -4, 104)]),
            R("Sokaklar açıldı. Herkes bunun bittiğine inanmak istiyor.", []),
        ]),
        new("kitlik", "Kıtlık kışı", 1693, 1693, NextWeeks: 6, OutcomeWeeks: 30, Stages:
        [
            new("ovens", "İki hasat üst üste çürüdü. Halle'nin önünde şafaktan önce kuyruk var, köylerden her gün yüzlerce kişi geliyor.",
                [new("royal", "Şehrin avlularına otuz fırın kur (500)", Cost: 500, Reputation: 3, Moods: [("quartiers", 6, 52), ("metiers", -2, 52)]),
                 new("search", "Ambarları arat, gizlenen tahılı sattır", Reputation: 1, Moods: [("quartiers", 4, 52), ("merciers", -5, 52)]),
                 new("gates", "Yabancı yoksullara kapıları kapat", Reputation: -2, Moods: [("parlement", 2, 52), ("sorbonne", -4, 52)])], "search"),
            new("saint", "Halk Azize Geneviève'in sandığını sokaklarda taşımak istiyor. Yağmur için değil, bu kez ekmek için.",
                [new("walk", "Alayın önünde yürü", Reputation: 2, Moods: [("sorbonne", 5, 52), ("quartiers", 3, 52)]),
                 new("alms", "Alay yerine kapı kapı yardım topla", Reputation: 1, Moods: [("quartiers", 3, 52), ("parlement", -3, 52)])], "walk"),
        ], Results:
        [
            R("Fırınlar bahara kadar yandı. Ölenler çok, ama kimse belediyeyi suçlamıyor.", [("ovens", "royal")], reputation: 3),
            R("Kapıların dışında kaç kişinin öldüğünü kimse saymadı.", [("ovens", "gates")], reputation: -3, moods: [("sorbonne", -3, 104)]),
            R("Yeni ekin yetişti, ekmek yavaş yavaş ucuzladı.", []),
        ]),
    ];
}
