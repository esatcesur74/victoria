using Sim.Data;
using static Sim.Politics.FocusTree;
using static Sim.Politics.WarYears;

namespace Sim.Politics;

// Timbuktu in 1600: nine years earlier an army of the sultan of Morocco crossed the desert with muskets and took it. A pasha sits in
// the kasbah, his soldiers have married into the town and are called Arma, and the best scholars were led away in chains in 1594.
// Salt still comes from the north and grain up the river, and the two meet at Kabara. The anchors are historical (the caravans of
// tribute to Marrakesh, the death of al-Mansur in August 1603, the return of Ahmad Baba on 26 February 1608 without his 1,600 books,
// his answer to the merchants of Tuat about people sold in the caravans, 1615, Ali al-Tilimsani raised by the soldiers in 1612, the
// sultan's farewell in 1618, the peace with Dendi in 1630, Abd al-Qadir beheaded in 1632, the last Saadian in 1659-60, Moulay al-Rashid
// in 1671). The caravans carried enslaved people north every year; nothing in the game makes that a gain. The chests under the floor
// (1601) are invented after the many libraries that families hid. Costs and effects are game assumptions.
public static partial class CityProfiles
{
    public const string Timbuktu = "timbuktu_1600";

    private static EstateDef[] TimbuktuEstates() =>
    [
        E("arma", "Arma askerleri ve Paşa'nın divanı", 1700, ["wages_paid_on_time"], ["coin_debasement"], ("corsair_defense", .25)),
        E("tujjar", "Gadamesli ve Tuatlı tüccarlar", 1500, ["free_exports"], ["coin_debasement"], ("trade", .08)),
        E("sankore", "Kadı ve Sankore âlimleri", 1400, ["low_bread_price"], ["high_tithe"], ("order", .08)),
        E("songhay", "Songhay köyleri ve Sorko kayıkçıları", 1000, ["low_bread_price"], ["high_tithe"], ("order", .05)),
        E("hayyat", "Terzi evleri ve duvarcılar", 900, ["guild_protection"], ["guild_competition"], ("production", .06)),
    ];

    private static Focus[] TimbuktuTree() =>
    [
        new("tuz_defter", "tuz", "Tuz kalıplarını deftere geçir", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("tujjar", 2), ("arma", 1), ("songhay", -1))),
        new("tuz_kuyu", "tuz", "Taudenni yolundaki kuyuları kaz", 500, 26, ["tuz_defter"], [], [],
            [new("route:taudeni", 1.08)], O(("tujjar", 4), ("arma", -2))),
        new("tuz_muhafiz", "tuz", "Kervanlara Arma süvarisi", 500, 26, ["tuz_defter"], [], ["tuz_yol_hakki"],
            [new("route:tuat", 1.07)], O(("arma", 5), ("tujjar", -3))),
        new("tuz_yol_hakki", "tuz", "Tuareg beylerine yol hakkı öde", 500, 26, ["tuz_defter"], [], ["tuz_muhafiz"],
            [new("route:tuat", 1.07)], O(("tujjar", 4), ("songhay", 1), ("arma", -5))),
        new("tuz_kavsak", "tuz", "Develerle kayıkların buluştuğu yer", 1200, 52, ["tuz_kuyu"], ["tuz_muhafiz", "tuz_yol_hakki"], [],
            [new("trade", 1.07)], O(("tujjar", 6), ("songhay", 3), ("arma", -5)), FromYear: 1620, Capstone: true),
        new("rakip_agades", "rakip", "Agades yolundan önce davran", 300, 26, ["tuz_defter"], [], [],
            [new("route:ghadames", 1.05)], O(("tujjar", 3), ("arma", -1))),
        new("terzi_makas", "terzi", "Yirmi altı terzi evine sipariş", 500, 26, [], [], [],
            [new("production", 1.03)], O(("hayyat", 4), ("sankore", 1), ("tujjar", -2))),
        new("terzi_dokuma", "terzi", "Şerit dokuyan tezgâhlar", 400, 26, ["terzi_makas"], [], [],
            [new("production:cloth", 1.08)], O(("hayyat", 3), ("songhay", 2), ("tujjar", -2))),
        new("terzi_deri", "terzi", "Cilt ve terlik için deri", 400, 26, ["terzi_makas"], [], [],
            [new("production:leather", 1.10)], O(("hayyat", 3), ("sankore", 2), ("arma", -1))),
        new("terzi_kerpic", "terzi", "Her yıl yağmurdan sonra sıva", 400, 26, ["terzi_dokuma"], [], [],
            [new("production:bricks", 1.10)], O(("hayyat", 3), ("sankore", 3), ("arma", -2))),
        new("terzi_usta", "terzi", "Her evin bir ustası, her ustanın elli çırağı", 1200, 52, ["terzi_deri"], ["terzi_dokuma", "terzi_kerpic"], [],
            [new("production", 1.06)], O(("hayyat", 6), ("sankore", 3), ("tujjar", -4)), FromYear: 1620, Capstone: true),
        new("nehir_kanal", "nehir", "Kabara kanalını derinleştir", 400, 26, [], [], [],
            [new("route:jenne", 1.05)], O(("songhay", 2), ("tujjar", 2), ("arma", -1))),
        new("nehir_tarla", "nehir", "Taşkın çekilince ekilen tarlalar", 500, 26, ["nehir_kanal"], [], [],
            [new("production:wheat", 1.08)], O(("songhay", 5), ("arma", -2))),
        new("nehir_kadi", "nehir", "Söz kadınındır", 400, 26, ["nehir_kanal"], [], ["nehir_divan"],
            [], O(("sankore", 7), ("hayyat", 2), ("arma", -6)), Reputation: 3),
        new("nehir_divan", "nehir", "Söz Paşa'nın divanınındır", 400, 26, ["nehir_kanal"], [], ["nehir_kadi"],
            [new("corsair_defense", 1.06)], O(("arma", 7), ("sankore", -6)), Reputation: 1),
        new("nehir_mektep", "nehir", "Yüz elli mektebe yağ ve kâğıt", 600, 26, ["nehir_tarla"], [], [],
            [], O(("sankore", 5), ("songhay", 3), ("arma", -3)), Reputation: 4),
        new("nehir_sehir", "nehir", "Kitapların şehri", 1200, 52, ["nehir_mektep"], ["nehir_kadi", "nehir_divan"], [],
            [], O(("sankore", 7), ("songhay", 4), ("arma", -4)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_kasba", "donem", "Kalenin duvarını onar", 700, 26, [], [], [],
            [new("corsair_defense", 1.08)], O(("arma", 5), ("hayyat", 2), ("sankore", -3)), FromYear: 1601, ToYear: 1606),
        new("donem_ders", "donem", "Ahmed Baba'ya ders evi", 600, 26, [], [], [],
            [], O(("sankore", 7), ("arma", -3)), Reputation: 4, FromYear: 1608, ToYear: 1626),
        new("donem_secim", "donem", "Fes ve Marakeş bölükleri paşayı sırayla seçsin", 500, 26, [], [], [],
            [], O(("arma", 6), ("tujjar", 1), ("sankore", -2)), Reputation: 2, FromYear: 1612, ToYear: 1625),
        new("donem_dendi", "donem", "Dendi ile barışın yolunu aç", 600, 26, [], [], [],
            [new("route:hausa", 1.08)], O(("songhay", 6), ("tujjar", 2), ("arma", -3)), Reputation: 2, FromYear: 1630, ToYear: 1639),
        new("donem_tarih", "donem", "Es-Sa'dî'nin tarihini kopya ettir", 500, 26, [], [], [],
            [], O(("sankore", 5), ("songhay", 2)), Reputation: 4, FromYear: 1655, ToYear: 1662),
        new("donem_ordu", "donem", "Paşaların kendi hazinesi", 700, 26, [], [], [],
            [new("trade", 1.04)], O(("arma", 5), ("tujjar", -3)), FromYear: 1660, ToYear: 1670),
        new("donem_minare", "donem", "Djinguereber'in minaresine yeni kirişler", 700, 26, [], [], [],
            [new("production:bricks", 1.06)], O(("sankore", 4), ("hayyat", 4), ("arma", -1)), Reputation: 3, FromYear: 1672, ToYear: 1690),
    ];

    private static (string Name, WarEvent[] Events) TimbuktuWars() => ("Kumun ve ırmağın savaşları",
    [
        new("levy", "Irmak boyundaki kaleler ve sefer için emir çıktı: şehir darı, kayık ve altın verecek.",
            [1601, 1605, 1608, 1611, 1616, 1620, 1624, 1628, 1633, 1639, 1643, 1648, 1653, 1658, 1664, 1669, 1675, 1682, 1688, 1694], 10, "spread",
        [
            new("pay", "Hazineden öde", Reputation: 2),
            new("spread", "Köylere ve çarşıya böl", Reputation: 1, Opinion: [("songhay", -4, 52), ("tujjar", -3, 52)]),
            new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
            new("negotiate", "Djenné'ye yaz, yarısını oradan iste (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
            new("crew", "Kabara'nın kayıklarını sefere ver", Reputation: 2,
                Opinion: [("arma", 2, 52)], Modifier: ("route:jenne", 0.94, 52), Requires: ["levent"]),
            new("elders", "Köy büyükleriyle adil bölüştür", Reputation: 1,
                Opinion: [("songhay", -2, 52), ("tujjar", -1, 52)], Requires: ["halk_adami"]),
        ]),
        // The conquered country sent a caravan of gold, ivory and enslaved people to Marrakesh every year; the war with Mali was in April 1599.
        new("kervan", "Marakeş'e yılın kervanı yükleniyor. Emirde altın, fildişi ve tutsaklar yazıyor. Tutsaklar Mali seferinden kalma. Avluda bir ipe bağlı oturuyorlar ve içlerinden biri yüksek sesle Kur'an okuyor.",
            [1600], 40, "qadi",
        [
            new("gold", "Onları bırak, yerine altın gönder (600)", Cost: 600, Reputation: 3, Opinion: [("sankore", 6, 104), ("songhay", 5, 104), ("arma", -3, 52)]),
            new("qadi", "Kadı tek tek dinlesin, hür olan gitsin", Reputation: 1, Opinion: [("sankore", 4, 52), ("songhay", 1, 52), ("arma", -4, 52)], Modifier: ("route:tuat", .95, 26)),
            new("send", "Emir neyse o, kervan yola çıksın", Reputation: -5, Opinion: [("arma", 3, 52), ("sankore", -8, 156), ("songhay", -9, 156)]),
            new("letter", "Sultana kendin yaz: borç altınla ödenir, insanla değil", Reputation: 4, Opinion: [("sankore", 6, 104), ("songhay", 4, 104), ("arma", -2, 52)], Requires: ["medrese", "dindar"]),
        ]),
        new("mansur", "Çölden gelen ulak attan inmeden konuştu: Sultan Ahmed el-Mansur vebadan öldü. Marakeş bir oğluna biat etti, Fes öbürüne. Cuma günü hutbede kimin adı okunacak? Askerler maaşını kimden alacağını soruyor.",
            [1603], 44, "nameless",
        [
            new("zidan", "Zidan'ın adını okut", Opinion: [("arma", 2, 52), ("sankore", -1, 52)], Modifier: ("route:tuat", .93, 52)),
            new("faris", "Marakeş'teki Ebu Faris'in adını okut", Reputation: 1, Opinion: [("tujjar", 2, 52), ("arma", -3, 52)]),
            new("nameless", "'Sultanımız' densin, isim söylenmesin", Opinion: [("sankore", 3, 52), ("arma", -3, 52)]),
            new("wages", "Hutbeden önce maaşları öde (600)", Cost: 600, Reputation: 2, Opinion: [("arma", 6, 104)]),
            new("both", "İki kardeşe de aynı mektubu ve aynı hediyeyi gönder", Reputation: 3, Opinion: [("tujjar", 3, 52), ("arma", 1, 52)], Requires: ["diplomat"]),
        ]),
        new("tilimsani", "Askerler Paşa Mahmud Longo'yu kaleden indirdi ve yerine kendi kumandanlarını, Ali et-Tilimsani'yi oturttu. Sultana sormadılar. Yeni paşa seni çağırıyor: yanında mısın, karşısında mı?",
            [1612], 40, "work",
        [
            new("oath", "Yanındayım de, elini sık", Reputation: -2, Opinion: [("arma", 7, 104), ("sankore", -2, 52)]),
            new("work", "Ben şehrin adamıyım de, işine dön", Reputation: 1, Opinion: [("hayyat", 2, 52), ("tujjar", 2, 52), ("arma", -2, 52)]),
            new("old", "Mahmud Longo'ya evini aç, kimse dokunmasın", Reputation: 3, Opinion: [("sankore", 4, 52), ("arma", -5, 52)]),
            new("terms", "Şartını söyle: çarşıya girilmeyecek, maaş gününde ödenecek", Reputation: 4, Opinion: [("tujjar", 5, 104), ("arma", 2, 52)], Requires: ["diplomat", "gozupek"]),
        ]),
        new("veda", "Zidan'ın elçisi geldi. Sultan bu ülkeyi soruyor: kaç asker kaldı, kaç mıskal altın geliyor? Defteri okuyunca güldü ve kapattı. 'Efendim artık paşa göndermeyecek,' dedi. 'Kendinizi kendiniz yönetin.'",
            [1618], 22, "gift",
        [
            new("gift", "Elçiyi hediyeyle uğurla, hutbede ad kalsın (300)", Cost: 300, Reputation: 2, Opinion: [("sankore", 2, 52), ("tujjar", 2, 52)]),
            new("feast", "Üç gün davul çaldır", Opinion: [("arma", 5, 52), ("sankore", -2, 52)]),
            new("officers", "Hiç değilse subay ve barut iste", Opinion: [("arma", 3, 52), ("songhay", -3, 52)], Modifier: ("corsair_defense", 1.05, 104)),
            new("council", "Kadı, tüccar, asker ve köylü bir masaya otursun", Reputation: 4, Opinion: [("sankore", 4, 104), ("songhay", 4, 104), ("arma", -3, 52)], Requires: ["halk_adami"]),
        ]),
        new("gao", "Paşa Abdülkadir bütün kaleleri kendi eline almak istedi, Gao'daki askerler ayaklandı. Kayıklarla geliyorlar. Kapıda iki ordu var ve ikisi de Arma.",
            [1632], 24, "shut",
        [
            new("shut", "Kapıları iki tarafa da kapat", Reputation: 1, Opinion: [("tujjar", 3, 52), ("arma", -4, 52)], Modifier: ("trade", .95, 26)),
            new("pasha", "Paşanın yanında dur", Reputation: 2, Opinion: [("arma", -6, 104), ("songhay", 2, 52)]),
            new("gao_men", "Gao'lulara kapıyı aç", Reputation: -3, Opinion: [("arma", 5, 52), ("songhay", -3, 52)]),
            new("between", "İki ordunun arasına kadıyla yürü", Reputation: 4, Opinion: [("sankore", 4, 52), ("songhay", 3, 52)], Requires: ["gozupek", "halk_adami"]),
        ]),
        new("hutbe", "Marakeş'te son Sa'dî sultanı öldürüldü. Yetmiş yıldır her cuma onun ailesinin adı okunuyordu. İmam minberin önünde durmuş, sana bakıyor.",
            [1660], 14, "faithful",
        [
            new("pasha", "Paşanın adı okunsun", Opinion: [("arma", 6, 104), ("sankore", -4, 52)]),
            new("faithful", "'Müminlerin emiri' de, bırak herkes kimi isterse onu düşünsün", Reputation: 2, Opinion: [("sankore", 4, 52), ("arma", -2, 52)]),
            new("silence", "Bu cuma isim okunmasın", Opinion: [("sankore", 1, 52), ("tujjar", 1, 52)]),
            new("poor", "Şehrin adı okunsun, ardından ekmek dağıtılsın (400)", Cost: 400, Reputation: 3, Opinion: [("songhay", 5, 104), ("hayyat", 3, 52)]),
            new("prayer", "Minbere kendin çık, yağmur ve barış için dua et", Reputation: 4, Opinion: [("sankore", 4, 104), ("songhay", 3, 52)], Requires: ["dindar", "medrese"]),
        ]),
        new("resid", "Yeni sultan Mevlay Reşid bir düşmanını kovalarken askerlerini çölün kıyısına kadar gönderdi. Kumandanı biat istiyor. Paşa üç aydır görevde, ondan öncekisi iki ay kalmıştı.",
            [1671], 30, "words",
        [
            new("words", "Biat et, vergi sözü verme", Reputation: 1, Opinion: [("arma", -1, 52), ("tujjar", 3, 52)]),
            new("water", "Atlarına su, askerlerine darı ver (400)", Cost: 400, Reputation: 2, Opinion: [("tujjar", 3, 52), ("songhay", -1, 52)], Modifier: ("route:tuat", 1.05, 104)),
            new("wall", "Topları kaleye çıkar", Opinion: [("arma", 5, 52), ("tujjar", -4, 52)], Modifier: ("route:tuat", .9, 52)),
            new("scholar", "Onu bir âlimle karşıla, sabaha kadar konuşsunlar", Reputation: 4, Opinion: [("sankore", 5, 104)], Requires: ["dindar", "medrese"]),
        ]),
    ]);

    private static Rival TimbuktuRival() => new("agades", "Agades", ["ghadames", "hausa"], new()
    {
        ["tuz_muhafiz"] = -4, ["tuz_yol_hakki"] = -5, ["tuz_kavsak"] = -7, ["rakip_agades"] = -10, ["tuz_kuyu"] = -3, ["donem_dendi"] = -4,
        ["nehir_divan"] = 3, ["donem_ordu"] = 3,
    });

    private static EventChains.Chain[] TimbuktuChains() =>
    [
        new("sandiklar", "Zeminin altındaki sandıklar", 1601, 1601, NextWeeks: 7, OutcomeWeeks: 26, Stages:
        [
            new("chest", "Duvarcılar Sankore'nin arkasında yıkık bir evin zeminini açtı ve bir sandık buldu. İçi kitap dolu, her biri deriye sarılı. Evin sahibi yedi yıl önce zincirle Marakeş'e götürülenlerden. Askerler sandığı kaleye taşımak istiyor.",
                [new("family", "Sandığı kız kardeşine ver", Reputation: 2, Moods: [("sankore", 6, 104), ("arma", -3, 52)]),
                 new("copy", "Önce kopya ettir, sonra geri ver (300)", Cost: 300, Reputation: 1, Moods: [("sankore", 5, 52), ("hayyat", 1, 52)]),
                 new("kasbah", "Kaleye taşınsın", Moods: [("arma", 4, 52), ("sankore", -7, 104)])], "family"),
            new("knock", "Haber bir gecede yayıldı. Şimdi hava kararınca kapın çalınıyor. Yaşlı bir adam, iki kız kardeş, bir terzi. Hepsi aynı şeyi soruyor: bizim de bir sandığımız var, çıkaralım mı?",
                [new("seal", "Mühürlü kâğıt ver: kitaba el sürülmeyecek", Reputation: 2, Moods: [("sankore", 5, 104), ("arma", -4, 52)]),
                 new("room", "Sankore'de kilitli bir oda yaptır (500)", Cost: 500, Moods: [("sankore", 6, 104), ("hayyat", 3, 52)]),
                 new("earth", "Toprakta kalsınlar, daha iyi", Moods: [("songhay", 1, 52)])], "earth"),
        ], Results:
        [
            R("Bir kışta dokuz yüz kitap gün ışığına çıktı. Çocuklar yaprakları güneşe seriyor, keçileri kovalıyor.", [("knock", "seal")], reputation: 3, moods: [("sankore", 5, 104)]),
            R("Sankore'deki odanın üç anahtarı var ve üç ayrı evde duruyor. Tuat'tan gelen tüccarlar önce orayı soruyor.", [("knock", "room")], reputation: 3, moods: [("sankore", 4, 104), ("tujjar", 2, 104)]),
            R("Kitaplar toprakta kaldı. Karıncalar ne okursa onu biliyoruz.", [("chest", "kasbah")], reputation: -2, moods: [("sankore", -3, 104)]),
            R("Sandıklar yerinde duruyor. Herkes nerede olduklarını biliyor ve kimse söylemiyor.", [], reputation: 1),
        ]),
        // Freed in Marrakesh on 19 May 1596, he was allowed to leave only after the death of al-Mansur, and came home on 26 February 1608.
        new("ahmed_baba", "Ahmed Baba'nın dönüşü", 1608, 1608, NextWeeks: 6, OutcomeWeeks: 24, Stages:
        [
            new("gate", "On dört yıl sonra Ahmed Baba eve dönüyor. Elli bir yaşında, bir deve ve iki heybeyle. Bütün Sankore mahallesi kumlara dizildi. Askerler kale kapısından bakıyor, çünkü onu götürenler onlardı.",
                [new("ride", "Karşısına çık, heybesini sen taşı", Reputation: 3, Moods: [("sankore", 6, 104), ("arma", -3, 52)]),
                 new("house", "Evini onart, kapısına su koydur (300)", Cost: 300, Moods: [("sankore", 4, 52), ("hayyat", 2, 52)]),
                 new("watch", "Kalabalığı dağıt, eve sessizce girsin", Moods: [("arma", 3, 52), ("sankore", -6, 104)])], "ride"),
            new("books", "Bin altı yüz kitabı vardı, hepsi alındı. 'Akrabalarımın kitaplığı benimkinden büyüktü,' diyor. Şimdi boş bir odada ders veriyor ve öğrenciler ezberden yazıyor.",
                [new("scribes", "Kâtip ve Gadames kâğıdı ver (400)", Cost: 400, Reputation: 2, Moods: [("sankore", 6, 104), ("tujjar", 1, 52)]),
                 new("fetch", "Marakeş'e yaz, kitapları geri iste", Reputation: 1, Moods: [("sankore", 3, 52), ("arma", -2, 52)]),
                 new("guard", "Kapıya bir asker koy, ne anlattığını dinlesin", Moods: [("arma", 3, 52), ("sankore", -6, 104)])], "fetch"),
        ], Results:
        [
            R("Odada artık raflar var, raflarda taze mürekkep kokusu. Ahmed Baba eksik kitapların bir listesini tutuyor ve liste kısalıyor.", [("books", "scribes")], reputation: 4, moods: [("sankore", 5, 104)]),
            R("Kapıdaki asker ikinci ayda ders almaya başladı. Yerine başkası gönderildi.", [("books", "guard")], reputation: -2, moods: [("sankore", -3, 104)]),
            R("Marakeş'ten cevap gelmedi. Ahmed Baba omuz silkti ve ezbere devam etti.", [], reputation: 1, moods: [("sankore", 2, 104)]),
        ]),
        // Mi'raj al-su'ud, 1614-15. He held that nobody from a Muslim country could be a slave and that a doubt speaks for the prisoner.
        // He did not condemn slavery itself; the text says what he said.
        new("tuat_sorusu", "Tuat'tan gelen soru", 1615, 1615, NextWeeks: 6, OutcomeWeeks: 26, Stages:
        [
            new("letter", "Tuat'ın tüccarları Ahmed Baba'ya yazdı: kervanlarda satılan insanların hangisi hür? Cevabı uzun ve sert. Bornu, Kano, Katsina, Mali, Songhay Müslüman ülkelerdir, halkı hürdür. Şüphe varsa ispat tüccara düşer. Köleliğin kendisine karşı çıkmıyor, ama bu kurala uyulsa çoğu kervan boş kalır.",
                [new("read", "Cevabı çarşıda okut", Reputation: 3, Moods: [("sankore", 5, 104), ("songhay", 5, 104), ("tujjar", -5, 52)]),
                 new("register", "Kapıya kâtip koy, herkes adını ve köyünü söylesin (300)", Cost: 300, Reputation: 2, Moods: [("songhay", 4, 104), ("tujjar", -3, 52)]),
                 new("shelve", "Bu bir âlim görüşü de, dosyaya kaldır", Reputation: -3, Moods: [("tujjar", 3, 52), ("sankore", -5, 104)])], "register"),
            new("rope", "Kuzey kapısında bir kervan bekliyor. Kırk kişi aynı ipte. Bir kadın Katsinalı olduğunu söylüyor ve babasının adını, sokağını, camisini sayıyor. Tüccar faturasını gösteriyor. Kervanbaşı güneşe bakıyor.",
                [new("free", "İpi kes, tüccarın parasını sen öde (500)", Cost: 500, Reputation: 5, Moods: [("songhay", 7, 156), ("sankore", 5, 104), ("tujjar", -2, 52)]),
                 new("hear", "Kervan beklesin, kadı kırkını da dinlesin", Reputation: 3, Moods: [("songhay", 4, 104), ("sankore", 4, 104), ("tujjar", -5, 52)]),
                 new("pass", "Fatura faturadır, geçsinler", Reputation: -6, Moods: [("tujjar", 3, 52), ("songhay", -9, 156), ("sankore", -6, 104)])], "hear"),
        ], Results:
        [
            R("Kırk kişiden dokuzu burada kaldı, ötekiler evine yürüdü. Katsinalı kadın iki yıl sonra bir kumaş yolladı. Üstünde babasının sokağının adı işliydi.", [("rope", "free")], reputation: 4, moods: [("songhay", 5, 156)], route: ("hausa", 1.04, 104)),
            R("Kadı on bir gün dinledi. Yirmi altısı hür çıktı. Kervanlar artık başka kapıdan geçiyor ve kimse bunun iyi haber olup olmadığını bilmiyor.", [("rope", "hear")], reputation: 3, moods: [("songhay", 3, 104)], route: ("tuat", .96, 52)),
            R("Kervan gitti. Kadının babasının adını çarşıda herkes ezberledi ve seni görünce susuyorlar.", [("rope", "pass")], reputation: -5, moods: [("songhay", -5, 156), ("sankore", -4, 104)]),
            R("Mektup kopya kopya dolaşıyor. Tuat'ta bile okunuyormuş.", [], reputation: 1),
        ]),
    ];
}
