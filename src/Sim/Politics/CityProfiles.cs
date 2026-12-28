using Sim.Data;
using static Sim.Politics.FocusTree;

namespace Sim.Politics;

// City depth for the non-Ottoman starts (INT-27..30). Each city gets the same political
// layers as İzmir: its own estates, three agenda branches with one capstone each, period
// focuses tied to its own dated events, and a rival-port focus. The estates are a proposal for
// data/cities/<city>/ (shared data, INT owner); the agenda opens as soon as a game starts with
// that city id. Dates and institutions are historical; every number is a game assumption.
// Notes and sources: docs/politics/SEHIR_DERINLIGI.md.
public static partial class CityProfiles
{
    public const string Venice = "venice_1600", Amsterdam = "amsterdam_1600", Isfahan = "isfahan_1600", Surat = "surat_1600";
    public static readonly string[] Cities = [Venice, Amsterdam, London, Lisbon, Seville, Paris, Isfahan, Agra, Surat, Beijing, Osaka, Malacca, Manila, Timbuktu, Mexico];

    // Most tables speak of a country. Where one ruler has two cities here, the city has the first word.
    public static T? Local<T>(Dictionary<string, T> table, CityDef city) where T : class =>
        table.GetValueOrDefault(city.Id) ?? table.GetValueOrDefault(city.Jurisdiction);
    // The estate that speaks for the faith; a city has one of these at most.
    private static readonly string[] Clergies = ["ulema", "sii_ulema", "chiesa", "predikanten", "ruhban", "igreja", "iglesia", "sorbonne", "sadr", "hanlin", "jiin", "padroado", "frailes", "sankore", "mitra"];
    public static string? Clergy(Core.SimState s) => Clergies.FirstOrDefault(s.Estates.ContainsKey);

    private static Dictionary<string, int> O(params (string Estate, int Amount)[] terms) =>
        terms.ToDictionary(t => t.Estate, t => t.Amount);

    private static EstateDef E(string id, string name, double power, string[] likes, string[] dislikes, params (string Key, double Value)[] bonus) =>
        new() { Id = id, Name = name, InstitutionalPower = power, Likes = likes, Dislikes = dislikes,
                BonusIfSatisfied = bonus.ToDictionary(b => b.Key, b => b.Value) };

    // Ids reuse the ones ForeignCourts and the councils already use, so one city keeps one set.
    public static readonly Dictionary<string, EstateDef[]> Estates = new()
    {
        [Venice] =
        [
            E("patrizi", "Patrisyenler ve Senato", 2000, ["low_bread_price"], ["guild_competition"], ("order", .15)),
            E("mercanti", "Cittadini tüccarları", 1200, ["free_exports"], ["coin_debasement"], ("trade", .05)),
            E("arsenale", "Arsenal işçileri", 900, ["wages_paid_on_time"], ["coin_debasement"], ("corsair_defense", .3)),
            E("popolani", "Popolani", 600, ["low_bread_price"], ["high_tithe"], ("order", .05)),
            E("chiesa", "Kilise", 700, ["low_bread_price"], ["free_exports"], ("order", .05)),
        ],
        [Amsterdam] =
        [
            E("regentler", "Naipler (vroedschap)", 2000, ["free_exports"], ["high_tithe"], ("order", .15)),
            E("tuccarlar", "VOC ve WIC tüccarları", 1500, ["free_exports"], ["coin_debasement"], ("trade", .08)),
            E("loncalar", "Loncalar (gilden)", 800, ["guild_protection"], ["guild_competition"], ("production", .03)),
            E("predikanten", "Kalvinist vaizler", 700, ["low_bread_price"], ["free_exports"], ("order", .05)),
            E("oranjistler", "Orange yanlıları", 900, ["wages_paid_on_time"], ["high_tithe"], ("corsair_defense", .2)),
        ],
        [London] = LondonEstates(),
        [Lisbon] = LisbonEstates(),
        [Seville] = SevilleEstates(),
        [Paris] = ParisEstates(),
        [Agra] = AgraEstates(),
        [Beijing] = BeijingEstates(),
        [Osaka] = OsakaEstates(),
        [Malacca] = MalaccaEstates(),
        [Manila] = ManilaEstates(),
        [Timbuktu] = TimbuktuEstates(),
        [Mexico] = MexicoEstates(),
        [Isfahan] =
        [
            E("saray", "Saray ve gulamlar", 2200, ["wages_paid_on_time"], ["high_tithe"], ("order", .15)),
            E("kizilbas", "Kızılbaş emirleri", 1400, ["wages_paid_on_time"], ["coin_debasement"], ("order", .1)),
            E("sii_ulema", "Şii ulema", 1200, ["low_bread_price"], ["free_exports"], ("order", .05)),
            E("esnaf", "Esnaf", 700, ["guild_protection"], ["high_tithe"], ("production", .03)),
            E("kervan", "Culfa ve kervan tüccarları", 1000, ["free_exports"], ["coin_debasement"], ("trade", .06)),
        ],
        [Surat] =
        [
            E("liman", "Mütesellim ve liman görevlileri", 1800, ["wages_paid_on_time"], ["high_tithe"], ("order", .12)),
            E("tuccar", "Banya ve Bohra tüccarları", 1400, ["free_exports"], ["coin_debasement"], ("trade", .07)),
            E("sarraf", "Sarraflar", 900, ["free_exports"], ["coin_debasement"], ("trade", .03)),
            E("fabrikalar", "Avrupa fabrikaları", 700, ["free_exports"], ["high_tithe"], ("trade", .03)),
            E("dokumaci", "Dokumacılar", 600, ["low_bread_price"], ["guild_competition"], ("production", .04)),
        ],
    };

    // Ending titles for the branches below (POL-22 Legacy reads them with İzmir's).
    public static readonly Dictionary<string, (string Title, string Text, string Leaning, string LeaningText)> Endings = new()
    {
        ["laguna"] = ("Levant'ın kraliçesi", "Lagün, Doğu'nun mallarını yine Avrupa'ya dağıttı.", "Rialto'nun adamı", "Rialto onun döneminde canlı kaldı."),
        ["arsenal"] = ("Arsenal'in gücü", "Arsenal her gün bir kadırga indirebilecek hâle geldi.", "Tersanenin dostu", "Arsenal işçileri onu iyi andı."),
        ["terraferma"] = ("Terraferma'nın efendisi", "Patrisyenler denizden karaya döndü, ova ambar oldu.", "Toprak sahibi", "Ana karadaki çiftlikler büyüdü."),
        ["kumpanya"] = ("Dünyanın deposu", "Amsterdam'ın ambarlarında her denizin malı vardı.", "Borsanın adamı", "Borsa onun döneminde büyüdü."),
        ["gracht"] = ("Altın Çağ şehri", "Kanallar, atölyeler ve matbaalar şehri doldurdu.", "Kanalların naibi", "Şehir düzenli ve zengin büyüdü."),
        ["vroedschap"] = ("Naiplerin cumhuriyeti", "Şehir, prensin değil naiplerin sözüyle yönetildi.", "Meclisin adamı", "Vroedschap onu kendinden saydı."),
        ["thames"] = ("Dünyanın antreposu", "Her denizin malı Thames'e girip yeniden yelken açtı.", "Kumpanyaların adamı", "Kumpanyalar onun döneminde uzaklara açıldı."),
        ["livery"] = ("On iki büyük kumpanya", "Kumpanya salonları şehrin ustalığını bütün krallığa tanıttı.", "Ustaların dostu", "Atölyeler onun döneminde çalıştı."),
        ["guildhall"] = ("Şehrin özgürlükleri", "Londra kendi beratıyla, kendi meclisiyle yönetildi.", "Guildhall'un adamı", "Aldermenler onu kendinden saydı."),
        ["tejo"] = ("Okyanusun kapısı", "Hindistan'ın biberi, Brezilya'nın şekeri Tejo'ya girdi.", "Filoların adamı", "Filolar onun döneminde vaktinde yelken açtı."),
        ["betis"] = ("Hint yolunun limanı", "Amerika'nın gümüşü Arenal'de karaya çıktı.", "Filoların emini", "Filolar onun döneminde vaktinde yola çıktı."),
        ["gremio"] = ("Loncaların ortak sandığı", "Tezgâhlar ve ocaklar yan yana durdu.", "Ustaların koruyucusu", "Atölyeler onun döneminde kapanmadı."),
        ["cabildo"] = ("Çok soylu, çok sadık şehir", "Sevilla kralın gözünde de halkın gözünde de yerini korudu.", "Cabildo'nun adamı", "Yirmi Dörtler onu kendinden saydı."),
        ["seine"] = ("Krallığın pazarı", "Dört ırmağın malı Grève'de karaya çıktı.", "İskelelerin adamı", "Tekneler onun döneminde boş dönmedi."),
        ["atelier"] = ("Yüz kırk bir lonca", "Paris işi denince dünya güzel iş anladı.", "Ustaların hamisi", "Atölyeler onun döneminde kapanmadı."),
        ["ville"] = ("Krallığın başkenti", "Şehir, kral varken de yokken de kendi başkanıyla yönetildi.", "Hôtel de Ville'in adamı", "Parlement onu kendinden saydı."),
        ["kanal"] = ("Kanalın sonundaki şehir", "Güneyin pirinci ve ipeği her yaz Pekin'e çıktı.", "Teknelerin adamı", "Pirinç filosu onun döneminde gecikmedi."),
        ["carsi"] = ("Yüz yirmi zanaat", "Pekin'in mine ve lakesi bütün Asya'da arandı.", "Ustaların hamisi", "Ocaklar onun döneminde sönmedi."),
        ["yasak"] = ("Göğün altındaki şehir", "Tören günü bütün kapılar bir anda açıldı.", "Sarayın adamı", "Yasak Şehir onu kendinden saydı."),
        ["yodo"] = ("Ülkenin mutfağı", "Altmış eyaletin pirinci Osaka'nın iskelelerinde fiyat buldu.", "Teknelerin adamı", "Yodo tekneleri onun döneminde boş dönmedi."),
        ["tezgah"] = ("Her sokağın bir zanaatı", "Osaka'nın pamuğu, bakırı ve kiremidi bütün ülkeye gitti.", "Ustaların hamisi", "Ocaklar onun döneminde sönmedi."),
        ["sehir"] = ("Üç mahalle, tek şehir", "Yanan şehir sokak sokak, kendi büyükleriyle yeniden kuruldu.", "Şehrin adamı", "Sokak başları onu kendinden saydı."),
        ["bogaz"] = ("İki okyanusun kapısı", "İki muson Malakka'nın önünde buluştu, mallar burada el değiştirdi.", "Boğazın adamı", "Gemiler onun döneminde demir attı."),
        ["dusun"] = ("Her kampongun bir zanaatı", "Irmak boyunun bahçeleri ve ocakları şehri doyurdu.", "Bahçelerin hamisi", "Ocaklar onun döneminde sönmedi."),
        ["kale"] = ("Bir tepe, dört mahalle, tek şehir", "Surun içi ile dışı aynı kapıyı kullandı.", "Kalenin adamı", "Dört mahalle onu kendinden saydı."),
        ["nao"] = ("Yılda bir gemi", "İpek doğuya, gümüş batıya gitti ve ikisi de Manila'da bekledi.", "Kalyonun adamı", "Kalyon onun döneminde eve döndü."),
        ["zanaat"] = ("Her zanaatın ustası", "Parián'ın ocakları ve Tondo'nun tezgâhları şehri giydirdi.", "Ustaların hamisi", "Ocaklar onun döneminde sönmedi."),
        ["sur"] = ("Surun içi ve dışı", "Kapının iki yanında aynı yargıç oturdu.", "Kapının adamı", "Irmağın iki yakası onu kendinden saydı."),
        ["gumus"] = ("İki okyanusun ortasındaki şehir", "Zacatecas'ın gümüşü bir omuzdan Sevilla'ya, öbür omuzdan Manila'ya gitti.", "Consulado'nun adamı", "Katırlar onun döneminde boş dönmedi."),
        ["obraje"] = ("İki yüz zanaat", "Gümüşçüler, ipekçiler ve boyacılar kendi sokaklarında çalıştı.", "Ustaların hamisi", "Atölyeler onun döneminde kapanmadı."),
        ["gol"] = ("Suyun üstündeki şehir", "Göl geldi, göl gitti ve şehir yerinde durdu.", "Kanalların adamı", "İki cumhuriyet de onu kendinden saydı."),
        ["tuz"] = ("Develerle kayıkların buluştuğu yer", "Kuzeyin tuzu ile güneyin altını Timbuktu'da el değiştirdi.", "Kervanların adamı", "Kervanlar onun döneminde kuyuları dolu buldu."),
        ["terzi"] = ("Yirmi altı terzi evi", "Timbuktu'nun gömlekleri ve ciltleri çölün iki yakasında arandı.", "Ustaların hamisi", "İğneler onun döneminde durmadı."),
        ["nehir"] = ("Kitapların şehri", "Yüz elli mektepte aynı anda okundu ve ambarlar doluydu.", "Âlimlerin dostu", "Sankore onu kendinden saydı."),
        ["yamuna"] = ("Bütün yolların kavşağı", "Kâbil'den Bengal'e her yük Agra'dan geçti.", "Kervanların adamı", "Yollar onun döneminde güvenliydi."),
        ["karhane"] = ("İmparatorun atölyeleri", "Agra halısı ve çividi iki okyanusta arandı.", "Ustaların hamisi", "Tezgâhlar onun döneminde durmadı."),
        ["darbar"] = ("Hindistan'ın tahtı", "Dünyanın elçileri Agra'nın kapısında sıra bekledi.", "Sarayın adamı", "Kale onu kendinden saydı."),
        ["bandeira"] = ("Yirmi Dörtler Meclisi", "Zanaat bayrakları şehrin meclisinde söz sahibi oldu.", "Ustaların dostu", "Atölyeler onun döneminde çalıştı."),
        ["senado"] = ("Başkentin hakları", "Lizbon, kral uzaktayken de başkent gibi yönetildi.", "Senado'nun adamı", "Yargıçlar onu kendinden saydı."),
        ["meydan"] = ("Dünyanın yarısı", "Nakş-ı Cihan çarşısı dünyanın yarısı diye anıldı.", "Çarşının hamisi", "Esnaf onun döneminde rahat etti."),
        ["harir"] = ("İpeğin efendisi", "Gilan ipeği şahın tekelinde dünyaya yayıldı.", "Culfa'nın dostu", "Kervanlar düzenli işledi."),
        ["dergah"] = ("Şah'ın gölgesi", "Saray ve ordu tek elde toplandı.", "Sarayın adamı", "Gulamlar ona sadık kaldı."),
        ["bandar"] = ("Mekke'nin kapısı", "Hacı gemileri ve kalyonlar Surat'ı Babür'ün kapısı yaptı.", "İskelenin hamisi", "Liman onun döneminde işledi."),
        ["dokuma"] = ("Bezin anavatanı", "Surat bezi ve çividi Basra'dan Amsterdam'a gitti.", "Tezgâhların hamisi", "Dokumacılar onu andı."),
        ["sarraf"] = ("Hundinin merkezi", "Surat'ın senetleri Hindistan'ın her pazarında geçti.", "Sarrafların dostu", "Sarraflar onunla çalıştı."),
    };

    private static readonly Focus[] VeniceTree =
    [
        new("laguna_fondaco", "laguna", "Fondaco dei Turchi'yi aç", 400, 26, [], [], [],
            [new("route:istanbul", 1.05)], O(("mercanti", 3), ("chiesa", -2)), FromYear: 1621),
        new("laguna_banco", "laguna", "Banco del Giro", 500, 26, [], [], [],
            [new("trade", 1.04)], O(("mercanti", 4), ("popolani", -2)), FromYear: 1619),
        new("laguna_muda", "laguna", "Muda konvoylarını yenile", 600, 26, ["laguna_banco"], [], ["arsenal_galea"],
            [new("route:alexandria", 1.08)], O(("mercanti", 3), ("arsenale", 2), ("patrizi", -2))),
        new("laguna_serbest", "laguna", "Serbest liman", 500, 26, ["laguna_banco"], [], ["terraferma_dazio"],
            [new("trade", 1.05)], O(("mercanti", 5), ("patrizi", -3), ("chiesa", -2)), Stance: O(("amsterdam", 4))),
        new("laguna_kralice", "laguna", "Levant'ın kraliçesi", 1200, 52, ["laguna_muda", "laguna_serbest"], [], [],
            [new("trade", 1.07)], O(("mercanti", 6), ("patrizi", 2), ("arsenale", -3)), FromYear: 1620, Capstone: true),
        new("rakip_livorno", "rakip", "Livorno'dan Rum tüccarları çek", 300, 26, ["laguna_banco"], [], [],
            [new("route:marseille", 1.04)], O(("mercanti", 2), ("chiesa", -2))),
        new("arsenal_ustalar", "arsenal", "Arsenal ustalarına ücret", 300, 13, [], [], [],
            [new("production:ship", 1.05)], O(("arsenale", 5), ("patrizi", -2))),
        new("arsenal_kendir", "arsenal", "Kendir ve yelken tekeli", 400, 26, ["arsenal_ustalar"], [], [],
            [new("production:rope", 1.08), new("production:sailcloth", 1.08)], O(("arsenale", 3), ("mercanti", -2))),
        new("arsenal_galea", "arsenal", "Kadırga filosu", 700, 26, ["arsenal_ustalar"], [], ["laguna_muda"],
            [new("corsair_defense", 1.25)], O(("arsenale", 3), ("patrizi", 3), ("mercanti", -2))),
        new("arsenal_dalmacya", "arsenal", "Dalmaçya'dan kürekçi", 400, 26, ["arsenal_galea"], [], [],
            [new("corsair_defense", 1.10)], O(("arsenale", 2), ("popolani", -2))),
        new("arsenal_guc", "arsenal", "Arsenal'in gücü", 1200, 52, ["arsenal_kendir", "arsenal_dalmacya"], [], [],
            [new("production:ship", 1.10), new("corsair_defense", 1.10)], O(("arsenale", 6), ("mercanti", -4)), FromYear: 1620, Capstone: true),
        new("terraferma_pirinc", "terraferma", "Po ovasında pirinç", 400, 26, [], [], [],
            [new("production:rice", 1.08)], O(("patrizi", 3), ("popolani", 2))),
        new("terraferma_ipek", "terraferma", "Veneto dutlukları", 500, 26, ["terraferma_pirinc"], [], [],
            [new("production:raw_silk", 1.08)], O(("patrizi", 3), ("mercanti", 2))),
        new("terraferma_dazio", "terraferma", "Tahıl gümrüğü", 300, 26, ["terraferma_pirinc"], [], ["laguna_serbest"],
            [new("production:wheat", 1.05)], O(("patrizi", 4), ("popolani", 2), ("mercanti", -4))),
        new("terraferma_villa", "terraferma", "Palladio villaları", 600, 26, ["terraferma_ipek"], [], [],
            [], O(("patrizi", 5), ("chiesa", 2), ("arsenale", -2)), Reputation: 3),
        new("terraferma_efendi", "terraferma", "Terraferma'nın efendisi", 1200, 52, ["terraferma_dazio", "terraferma_villa"], [], [],
            [new("production:wheat", 1.10), new("production:rice", 1.05)], O(("patrizi", 6), ("mercanti", -5)), FromYear: 1620, Capstone: true),
        new("donem_interdetto", "donem", "Papalık yasağına direnin", 300, 13, [], [], [],
            [], O(("patrizi", 5), ("chiesa", -8)), Reputation: 3, FromYear: 1606, ToYear: 1607),
        new("donem_bedmar", "donem", "İspanyol komplosunu kovuştur", 400, 13, [], [], [],
            [], O(("patrizi", 4), ("popolani", 2)), Reputation: 3, FromYear: 1618, ToYear: 1620),
        new("donem_salute", "donem", "Veba adağı: Salute", 800, 26, [], [], [],
            [], O(("chiesa", 6), ("popolani", 4)), Reputation: 5, FromYear: 1630, ToYear: 1632),
        new("donem_kandiye", "donem", "Kandiye'ye yardım", 1000, 26, [], [], [],
            [new("corsair_defense", 1.10)], O(("arsenale", 4), ("patrizi", 3), ("mercanti", -4)), FromYear: 1645, ToYear: 1669, Stance: O(("istanbul", -15))),
        new("donem_mora", "donem", "Mora seferini destekle", 1000, 26, [], [], [],
            [], O(("patrizi", 5), ("arsenale", 3), ("popolani", -3)), Reputation: 4, FromYear: 1684, ToYear: 1699, Stance: O(("istanbul", -10))),
    ];

    private static readonly Focus[] AmsterdamTree =
    [
        new("kumpanya_voc", "kumpanya", "VOC'a katıl", 500, 26, [], [], [],
            [new("route:india", 1.06)], O(("tuccarlar", 5), ("predikanten", -2)), FromYear: 1602),
        new("kumpanya_wissel", "kumpanya", "Wisselbank", 600, 26, [], [], [],
            [new("trade", 1.04)], O(("tuccarlar", 3), ("regentler", 3)), FromYear: 1609),
        new("kumpanya_beurs", "kumpanya", "Beurs binası", 500, 26, ["kumpanya_wissel"], [], [],
            [new("trade", 1.04)], O(("tuccarlar", 4), ("loncalar", -2)), FromYear: 1611),
        new("kumpanya_levant", "kumpanya", "Levant müdürlüğü", 400, 26, ["kumpanya_voc"], [], ["gracht_keur"],
            [new("route:istanbul", 1.08)], O(("tuccarlar", 3), ("loncalar", -2)), FromYear: 1625, Stance: O(("istanbul", 6))),
        new("kumpanya_depo", "kumpanya", "Dünyanın deposu", 1200, 52, ["kumpanya_beurs", "kumpanya_levant"], [], [],
            [new("trade", 1.07)], O(("tuccarlar", 6), ("loncalar", -4), ("predikanten", -3)), FromYear: 1620, Capstone: true),
        new("rakip_londra", "rakip", "Londra'ya karşı tuz ve ringa", 300, 26, ["kumpanya_wissel"], [], [],
            [new("production:fish", 1.05)], O(("tuccarlar", 2), ("oranjistler", 2)), Stance: O(("london", -6))),
        new("gracht_kanal", "gracht", "Kanal kuşağını kaz", 600, 26, [], [], [],
            [], O(("regentler", 4), ("loncalar", 2)), Reputation: 3, FromYear: 1613),
        new("gracht_laken", "gracht", "Leiden lakenine pazar", 400, 26, ["gracht_kanal"], [], [],
            [new("production:broadcloth", 1.08)], O(("loncalar", 4), ("tuccarlar", -2))),
        new("gracht_keur", "gracht", "Lonca mühür kuralları", 300, 26, ["gracht_kanal"], [], ["kumpanya_levant"],
            [new("production:cloth", 1.05)], O(("loncalar", 5), ("tuccarlar", -3))),
        new("gracht_matbaa", "gracht", "Matbaa ve kâğıt", 400, 26, ["gracht_laken"], [], [],
            [new("production:paper", 1.10)], O(("tuccarlar", 2), ("predikanten", -2))),
        new("gracht_altin", "gracht", "Altın Çağ şehri", 1200, 52, ["gracht_keur", "gracht_matbaa"], [], [],
            [new("production", 1.06)], O(("loncalar", 6), ("tuccarlar", -3)), FromYear: 1620, Capstone: true),
        new("vroedschap_armen", "vroedschap", "Yoksullar evi", 300, 13, [], [], [],
            [], O(("predikanten", 4), ("loncalar", 2)), Reputation: 2),
        new("vroedschap_kilise", "vroedschap", "Kalvinist kilise düzeni", 300, 26, ["vroedschap_armen"], [], ["vroedschap_tolerans"],
            [], O(("predikanten", 6), ("tuccarlar", -3))),
        new("vroedschap_tolerans", "vroedschap", "Sefarad ve Lutherci hoşgörüsü", 300, 26, ["vroedschap_armen"], [], ["vroedschap_kilise"],
            [new("trade", 1.03)], O(("tuccarlar", 4), ("predikanten", -5))),
        new("vroedschap_schutterij", "vroedschap", "Schutterij'i düzenle", 500, 26, ["vroedschap_armen"], [], [],
            [new("corsair_defense", 1.10)], O(("oranjistler", 3), ("regentler", 2))),
        new("vroedschap_cumhuriyet", "vroedschap", "Naiplerin cumhuriyeti", 1200, 52, ["vroedschap_schutterij"], ["vroedschap_kilise", "vroedschap_tolerans"], [],
            [], O(("regentler", 6), ("oranjistler", -6)), Reputation: 5, FromYear: 1620, Capstone: true),
        new("donem_dordrecht", "donem", "Dordrecht sinoduna uy", 200, 13, [], [], [],
            [], O(("predikanten", 6), ("regentler", -3)), Reputation: 2, FromYear: 1618, ToYear: 1619),
        new("donem_wic", "donem", "WIC'e sermaye", 600, 26, [], [], [],
            [new("route:sub_saharan", 1.06)], O(("tuccarlar", 3), ("predikanten", -2)), FromYear: 1621, ToYear: 1630),
        new("donem_lale", "donem", "Lale vadelilerini yasakla", 200, 13, [], [], [],
            [], O(("regentler", 3), ("tuccarlar", -3)), Reputation: 3, FromYear: 1636, ToYear: 1637),
        new("donem_ingiliz", "donem", "Konvoy ve donanma vergisi", 900, 26, [], [], [],
            [new("corsair_defense", 1.15)], O(("oranjistler", 3), ("tuccarlar", -2)), FromYear: 1652, ToYear: 1674, Stance: O(("london", -12))),
        new("donem_rampjaar", "donem", "Felaket yılı: suları aç", 800, 13, [], [], [],
            [], O(("oranjistler", 6), ("regentler", -5)), Reputation: 4, FromYear: 1672, ToYear: 1673),
    ];

    private static readonly Focus[] IsfahanTree =
    [
        new("meydan_carsi", "meydan", "Kayseriye çarşısı", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("esnaf", 4), ("sii_ulema", -2))),
        new("meydan_hali", "meydan", "Saray halı atölyeleri", 500, 26, ["meydan_carsi"], [], [],
            [new("production:carpet", 1.10)], O(("esnaf", 3), ("saray", 2))),
        new("meydan_kahve", "meydan", "Meydanın kahvehaneleri", 300, 13, ["meydan_carsi"], [], ["dergah_sadr"],
            [new("production:coffeehouse", 1.08)], O(("esnaf", 3), ("sii_ulema", -4))),
        new("meydan_cini", "meydan", "Çini ve kâşi ustaları", 500, 26, ["meydan_hali"], [], [],
            [new("production:pottery", 1.08)], O(("esnaf", 3), ("kervan", -2))),
        new("meydan_yarisi", "meydan", "Dünyanın yarısı", 1200, 52, ["meydan_kahve", "meydan_cini"], [], [],
            [new("production", 1.06)], O(("esnaf", 6), ("kizilbas", -4)), FromYear: 1620, Capstone: true),
        new("rakip_basra", "rakip", "Basra'dan tüccar çek", 300, 26, ["meydan_carsi"], [], [],
            [new("route:india", 1.04)], O(("kervan", 2), ("saray", -1)), Stance: O(("istanbul", -3))),
        new("harir_culfa", "harir", "Yeni Culfa'yı kolla", 400, 26, [], [], [],
            [new("route:istanbul", 1.05)], O(("kervan", 5), ("sii_ulema", -3)), FromYear: 1605),
        new("harir_tekel", "harir", "Gilan ipek tekeli", 600, 26, ["harir_culfa"], [], ["harir_serbest"],
            [new("production:raw_silk", 1.08)], O(("saray", 4), ("kervan", -3)), FromYear: 1619),
        new("harir_serbest", "harir", "İpeği tüccara bırak", 400, 26, ["harir_culfa"], [], ["harir_tekel"],
            [new("trade", 1.05)], O(("kervan", 5), ("saray", -4))),
        new("harir_kervansaray", "harir", "Kervansaray zinciri", 600, 26, ["harir_culfa"], [], [],
            [new("route:persia", 1.08)], O(("kervan", 3), ("kizilbas", -2))),
        new("harir_efendi", "harir", "İpeğin efendisi", 1200, 52, ["harir_kervansaray"], ["harir_tekel", "harir_serbest"], [],
            [new("production:raw_silk", 1.10), new("trade", 1.03)], O(("kervan", 5), ("esnaf", -3)), FromYear: 1620, Capstone: true),
        new("dergah_gulam", "dergah", "Gulam alaylarını öde", 500, 26, [], [], [],
            [new("corsair_defense", 1.10)], O(("saray", 5), ("kizilbas", -4))),
        new("dergah_sadr", "dergah", "Sadr'a vakıf yetkisi", 300, 26, ["dergah_gulam"], [], ["meydan_kahve"],
            [], O(("sii_ulema", 6), ("esnaf", -2)), Reputation: 3),
        new("dergah_hasse", "dergah", "Eyaletleri hassa yap", 600, 26, ["dergah_gulam"], [], [],
            [new("production:wheat", 1.05)], O(("saray", 4), ("kizilbas", -5))),
        new("dergah_topcu", "dergah", "Tüfekçi ve topçu ocağı", 600, 26, ["dergah_hasse"], [], [],
            [new("corsair_defense", 1.10)], O(("saray", 3), ("kizilbas", -2))),
        new("dergah_golge", "dergah", "Şah'ın gölgesi", 1200, 52, ["dergah_sadr", "dergah_topcu"], [], [],
            [], O(("saray", 6), ("kizilbas", -6)), Reputation: 6, FromYear: 1620, Capstone: true),
        new("donem_hurmuz", "donem", "Hürmüz'ü İngilizlerle al", 800, 26, [], [], [],
            [new("route:india", 1.08)], O(("saray", 3), ("kervan", 3)), FromYear: 1622, ToYear: 1623),
        new("donem_bagdat", "donem", "Bağdat cephesine erzak", 900, 26, [], [], [],
            [], O(("kizilbas", 5), ("kervan", -3)), Reputation: 4, FromYear: 1623, ToYear: 1639, Stance: O(("istanbul", -12))),
        new("donem_kasr", "donem", "Kasr-ı Şirin barışını savun", 300, 13, [], [], [],
            [new("route:istanbul", 1.05)], O(("kervan", 4), ("kizilbas", -3)), FromYear: 1639, ToYear: 1645, Stance: O(("istanbul", 8))),
        new("donem_kandahar", "donem", "Kandahar seferi", 900, 26, [], [], [],
            [], O(("kizilbas", 4), ("saray", 2), ("esnaf", -3)), Reputation: 3, FromYear: 1648, ToYear: 1653),
        new("donem_mollabasi", "donem", "Mollabaşı'na yetki", 300, 13, [], [], [],
            [], O(("sii_ulema", 6), ("kervan", -3)), Reputation: 2, FromYear: 1694, ToYear: 1700),
    ];

    private static readonly Focus[] SuratTree =
    [
        new("bandar_gumruk", "bandar", "Gümrük evini düzenle", 400, 26, [], [], [],
            [new("trade", 1.04)], O(("liman", 4), ("tuccar", -2))),
        new("bandar_hac", "bandar", "Hacı gemilerine konvoy", 600, 26, ["bandar_gumruk"], [], [],
            [new("route:alexandria", 1.06)], O(("liman", 3), ("tuccar", 3)), Reputation: 2),
        new("bandar_fabrika", "bandar", "Avrupa fabrikalarına ferman", 400, 26, ["bandar_gumruk"], [], ["sarraf_hundi_tekel"],
            [new("route:amsterdam", 1.05), new("route:london", 1.05)], O(("fabrikalar", 6), ("tuccar", -3)), FromYear: 1613),
        new("bandar_tapti", "bandar", "Tapti ağzını tara", 500, 26, ["bandar_hac"], [], [],
            [new("trade", 1.03)], O(("liman", 3), ("dokumaci", -1))),
        new("bandar_kapi", "bandar", "Mekke'nin kapısı", 1200, 52, ["bandar_tapti", "bandar_fabrika"], [], [],
            [new("trade", 1.07)], O(("liman", 5), ("tuccar", 3), ("dokumaci", -4)), FromYear: 1620, Capstone: true),
        new("rakip_bombay", "rakip", "Bombay'a giden tüccarı tut", 300, 26, ["bandar_gumruk"], [], [],
            [], O(("tuccar", 3), ("fabrikalar", -3)), FromYear: 1668, Stance: O(("london", -4))),
        new("dokuma_avans", "dokuma", "Dokumacıya avans", 300, 13, [], [], [],
            [new("production:hint_cloth", 1.05)], O(("dokumaci", 5), ("sarraf", -2))),
        new("dokuma_civit", "dokuma", "Sarkhej çividi", 500, 26, ["dokuma_avans"], [], [],
            [new("production:indigo", 1.08)], O(("dokumaci", 2), ("tuccar", 2))),
        new("dokuma_pamuk", "dokuma", "Gücerat pamuğu", 400, 26, ["dokuma_avans"], [], [],
            [new("production:cotton", 1.08)], O(("dokumaci", 3), ("liman", -1))),
        new("dokuma_baskili", "dokuma", "Baskılı bez atölyeleri", 600, 26, ["dokuma_civit", "dokuma_pamuk"], [], [],
            [new("production:hint_cloth", 1.08)], O(("dokumaci", 4), ("fabrikalar", 2), ("sarraf", -2))),
        new("dokuma_anavatan", "dokuma", "Bezin anavatanı", 1200, 52, ["dokuma_baskili"], [], [],
            [new("production:hint_cloth", 1.10), new("production:indigo", 1.05)], O(("dokumaci", 6), ("tuccar", -4)), FromYear: 1620, Capstone: true),
        new("sarraf_hundi", "sarraf", "Hundi senetlerini tanı", 300, 13, [], [], [],
            [new("trade", 1.03)], O(("sarraf", 5), ("liman", -2))),
        new("sarraf_hundi_tekel", "sarraf", "Sarraflara tekel", 400, 26, ["sarraf_hundi"], [], ["bandar_fabrika"],
            [], O(("sarraf", 5), ("fabrikalar", -5), ("tuccar", -2))),
        new("sarraf_sigorta", "sarraf", "Bima: deniz sigortası", 500, 26, ["sarraf_hundi"], [], [],
            [new("route:persia", 1.05)], O(("sarraf", 3), ("tuccar", 3))),
        new("sarraf_vora", "sarraf", "Büyük tüccarla ortaklık", 500, 26, ["sarraf_sigorta"], [], [],
            [new("trade", 1.04)], O(("tuccar", 4), ("dokumaci", -3)), FromYear: 1620),
        new("sarraf_merkez", "sarraf", "Hundinin merkezi", 1200, 52, ["sarraf_vora"], ["sarraf_hundi_tekel", "sarraf_sigorta"], [],
            [new("trade", 1.06)], O(("sarraf", 6), ("liman", -4)), FromYear: 1620, Capstone: true),
        new("donem_swally", "donem", "Swally savaşının galibine ferman", 300, 13, [], [], [],
            [new("route:london", 1.05)], O(("fabrikalar", 4), ("liman", -2)), FromYear: 1612, ToYear: 1615),
        new("donem_kitlik", "donem", "Dekken kıtlığına tahıl", 900, 26, [], [], [],
            [new("production:rice", 1.08)], O(("dokumaci", 5), ("tuccar", -3)), Reputation: 5, FromYear: 1630, ToYear: 1632),
        new("donem_sur", "donem", "Şivaji'ye karşı sur", 1000, 26, [], [], [],
            [new("corsair_defense", 1.20)], O(("tuccar", 4), ("liman", 2), ("sarraf", -2)), Reputation: 4, FromYear: 1664, ToYear: 1671),
        new("donem_child", "donem", "Şirket savaşında taraf seç", 400, 13, [], [], [],
            [], O(("liman", 4), ("fabrikalar", -6)), Reputation: 2, FromYear: 1686, ToYear: 1690, Stance: O(("london", -10))),
        new("donem_gunsway", "donem", "Gunsway soygununu tazmin ettir", 300, 13, [], [], [],
            [], O(("tuccar", 5), ("fabrikalar", -4)), Reputation: 3, FromYear: 1695, ToYear: 1697, Stance: O(("london", -8))),
    ];

    // War years for each start, same shape as İzmir's Cretan War: an escalating "levy" with
    // character options, a trade dilemma, a blockade or raid, and a closing decision.
    // Years are historical; amounts, effects and options are game assumptions.
    public static readonly Dictionary<string, (string Name, WarEvent[] Events)> Wars = new()
    {
        [Venice] = ("Girit ve Mora savaşları",
        [
            new("levy", "Senato kadırga ve kürekçi bedeli istiyor.",
                [1645, 1647, 1649, 1651, 1653, 1655, 1657, 1659, 1661, 1663, 1665, 1667, 1669, 1685, 1687, 1689, 1691, 1693, 1695, 1697], 10, "spread",
            [
                new("pay", "Hazineden öde", Reputation: 2),
                new("spread", "Sestierelere sal", Reputation: 1, Opinion: [("popolani", -5, 52), ("mercanti", -3, 52)]),
                new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
                new("negotiate", "Provveditore ile pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
                new("crew", "Dalmaçyalı tayfayı kürekçi diye gönder", Reputation: 2,
                    Opinion: [("arsenale", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
                new("elders", "Scuole ileri gelenleriyle adil bölüştür", Reputation: 1,
                    Opinion: [("popolani", -2, 52), ("mercanti", -1, 52)], Requires: ["halk_adami"]),
            ]),
            new("neutral", "İngiliz ve Raguzalı gemiler Osmanlı mallarını taşımayı öneriyor.",
                [1650, 1658, 1666], 20, "decline",
            [
                new("accept", "Kabul et", Opinion: [("mercanti", 3, 52), ("chiesa", -2, 52)], Modifier: ("trade", 1.03, 52)),
                new("decline", "Düşmanla dolaylı ticarete izin verme", Reputation: 1),
                new("toll", "İzin ver ama tarafsız mallardan resim al (+200)", Cost: -200,
                    Opinion: [("mercanti", 1, 52), ("chiesa", -1, 52)], Modifier: ("trade", 1.02, 52), Requires: ["tuccar_ailesi", "tuccar_dostu"]),
            ]),
            new("dardanelles", "Donanma Çanakkale'yi kapatacak; lagünden tahıl ve tayfa gerekiyor.",
                [1656, 1657], 26, "send",
            [
                new("send", "Tahılı donanmaya ver", Reputation: 4, Opinion: [("popolani", -4, 26)], Modifier: ("harvest", 0.97, 26)),
                new("refuse", "Şehri önce doyur", Reputation: -4),
                new("fetva", "Patrikten çağrı al, tahılı adil paylaştır", Reputation: 3, Opinion: [("popolani", -1, 26), ("chiesa", 2, 26)],
                    Modifier: ("harvest", 0.98, 26), Requires: ["dindar", "medrese"]),
                new("convoy", "Tahılı korumalı konvoyla gönder (150)", Cost: 150, Reputation: 5, Opinion: [("popolani", -2, 26)],
                    Modifier: ("harvest", 0.98, 26), Requires: ["gozupek", "levent"]),
            ]),
            new("candia", "Kandiye düşmek üzere: Morosini teslim şartlarını soruyor.",
                [1669], 30, "terms",
            [
                new("terms", "Onurlu teslimi onayla", Reputation: 2, Opinion: [("mercanti", 3, 52), ("patrizi", -3, 52)], Influence: ("istanbul", 5)),
                new("resist", "Son kadırgaları gönder (300)", Cost: 300, Reputation: 3, Opinion: [("patrizi", 3, 52), ("arsenale", 2, 52)]),
                new("treaty", "Ticaret maddeleriyle barış iste", Opinion: [("mercanti", 4, 52)], Modifier: ("route:istanbul", 1.05, 52), Requires: ["diplomat"]),
            ]),
        ]),
        [Amsterdam] = ("İngiliz savaşları",
        [
            new("levy", "Amirallik konvoy ve donanma bedeli istiyor.",
                [1652, 1653, 1654, 1665, 1666, 1667, 1672, 1673, 1674], 10, "spread",
            [
                new("pay", "Hazineden öde", Reputation: 2),
                new("spread", "Mahallelere ve loncalara sal", Reputation: 1, Opinion: [("loncalar", -5, 52), ("tuccarlar", -3, 52)]),
                new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
                new("negotiate", "Eyaletlerle pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
                new("crew", "Kaperleri donanmaya kat", Reputation: 2,
                    Opinion: [("oranjistler", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
                new("elders", "Mahalle ileri gelenleriyle adil bölüştür", Reputation: 1,
                    Opinion: [("loncalar", -2, 52), ("tuccarlar", -1, 52)], Requires: ["halk_adami"]),
            ]),
            new("navigation", "İngiltere Seyrüsefer Kanunu'nu çıkardı: Hollanda gemileri İngiliz limanlarından dışlanıyor.",
                [1651, 1660], 20, "comply",
            [
                new("comply", "Kabullen, başka limanlara yönel", Opinion: [("tuccarlar", -3, 52)], Modifier: ("route:london", 0.95, 52)),
                new("retaliate", "İngiliz mallarına karşı resim koy", Reputation: 1, Opinion: [("loncalar", 3, 52), ("tuccarlar", -2, 52)], Influence: ("london", -5)),
                new("terms", "Elçilikle istisna iste", Opinion: [("tuccarlar", 2, 52)], Modifier: ("route:london", 1.02, 52), Requires: ["diplomat"]),
            ]),
            new("rampjaar", "Fransız ordusu sınırda: setleri açıp ovayı su altında bırakmak gerekiyor.",
                [1672], 20, "flood",
            [
                new("flood", "Setleri aç", Reputation: 4, Opinion: [("oranjistler", 3, 26), ("regentler", -2, 26)], Modifier: ("harvest", 0.9, 26)),
                new("refuse", "Ovayı koru", Reputation: -4),
                new("fetva", "Vaizlerle halkı yatıştır, suyu sınırlı aç", Reputation: 3, Opinion: [("predikanten", 3, 26)],
                    Modifier: ("harvest", 0.95, 26), Requires: ["dindar", "medrese"]),
                new("convoy", "Gönüllü bölükler topla (150)", Cost: 150, Reputation: 5, Opinion: [("oranjistler", 2, 26)],
                    Modifier: ("harvest", 0.95, 26), Requires: ["gozupek", "levent"]),
            ]),
            new("dewitt", "De Witt kardeşleri öfkeli kalabalığın elinde; naipler korunma istiyor.",
                [1672], 30, "stand_aside",
            [
                new("protect", "Schutterij'i naipleri korumaya gönder", Reputation: -2, Opinion: [("regentler", 5, 52), ("oranjistler", -6, 52)]),
                new("stand_aside", "Prensin yanında dur", Reputation: 1, Opinion: [("oranjistler", 5, 52), ("regentler", -5, 52)]),
                new("elders", "İki tarafla konuşup kalabalığı dağıt", Reputation: 2, Opinion: [("regentler", 1, 52), ("oranjistler", 1, 52)], Requires: ["halk_adami"]),
            ]),
        ]),
        [London] = LondonWars(),
        [Lisbon] = LisbonWars(),
        [Seville] = SevilleWars(),
        [Paris] = ParisWars(),
        [Agra] = AgraWars(),
        [Beijing] = BeijingWars(),
        [Osaka] = OsakaWars(),
        [Malacca] = MalaccaWars(),
        [Manila] = ManilaWars(),
        [Timbuktu] = TimbuktuWars(),
        [Mexico] = MexicoWars(),
        [Isfahan] = ("Osmanlı-Safevi savaşı",
        [
            new("levy", "Şah sefer için asker ve erzak bedeli istiyor.",
                [1623, 1625, 1627, 1629, 1631, 1633, 1635, 1637, 1639], 10, "spread",
            [
                new("pay", "Hazineden öde", Reputation: 2),
                new("spread", "Mahallelere ve esnafa sal", Reputation: 1, Opinion: [("esnaf", -5, 52), ("kervan", -3, 52)]),
                new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
                new("negotiate", "Vezirle pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
                new("crew", "Aşiret süvarisini gönder", Reputation: 2,
                    Opinion: [("kizilbas", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
                new("elders", "Kethüdalarla adil bölüştür", Reputation: 1,
                    Opinion: [("esnaf", -2, 52), ("kervan", -1, 52)], Requires: ["halk_adami"]),
            ]),
            new("embargo", "Osmanlı sınırı ipek kervanlarına kapandı.",
                [1625, 1633], 20, "wait",
            [
                new("gulf", "İpeği Körfez'e çevir", Opinion: [("kervan", 2, 52), ("saray", -2, 52)], Modifier: ("route:india", 1.05, 52)),
                new("wait", "Kervanları beklet", Reputation: 1, Opinion: [("kervan", -3, 52)]),
                new("toll", "Sınır beylerine rüşvetle geçir (+200)", Cost: -200, Opinion: [("kervan", 2, 52), ("sii_ulema", -1, 52)],
                    Modifier: ("route:istanbul", 1.02, 52), Requires: ["tuccar_ailesi", "tuccar_dostu"]),
            ]),
            new("baghdad", "Osmanlı ordusu Bağdat'ı kuşattı; şehir tahıl göndermeli.",
                [1630, 1638], 26, "send",
            [
                new("send", "Tahıl gönder", Reputation: 4, Opinion: [("esnaf", -4, 26)], Modifier: ("harvest", 0.97, 26)),
                new("refuse", "Şehri önce doyur", Reputation: -4),
                new("fetva", "Müçtehitten fetva al, adil paylaştır", Reputation: 3, Opinion: [("esnaf", -1, 26), ("sii_ulema", 2, 26)],
                    Modifier: ("harvest", 0.98, 26), Requires: ["dindar", "medrese"]),
                new("convoy", "Korumalı kervanla gönder (150)", Cost: 150, Reputation: 5, Opinion: [("esnaf", -2, 26)],
                    Modifier: ("harvest", 0.98, 26), Requires: ["gozupek", "levent"]),
            ]),
            new("zuhab", "Kasr-ı Şirin'de barış: sınır ve kervan maddeleri konuşuluyor.",
                [1639], 30, "accept",
            [
                new("accept", "Barışı olduğu gibi kabul et", Reputation: 2, Opinion: [("kervan", 3, 52), ("kizilbas", -3, 52)], Influence: ("istanbul", 5)),
                new("resist", "Bağdat için direnmeyi öner (300)", Cost: 300, Reputation: 3, Opinion: [("kizilbas", 4, 52)]),
                new("treaty", "Kervan güvencesi iste", Opinion: [("kervan", 4, 52)], Modifier: ("route:istanbul", 1.05, 52), Requires: ["diplomat"]),
            ]),
        ]),
        [Surat] = ("Maratha baskınları ve şirket savaşı",
        [
            new("levy", "Babür valisi sur ve asker bedeli istiyor.",
                [1664, 1665, 1666, 1670, 1671, 1672, 1679, 1686, 1688, 1690], 10, "spread",
            [
                new("pay", "Hazineden öde", Reputation: 2),
                new("spread", "Mahallelere ve tüccara sal", Reputation: 1, Opinion: [("dokumaci", -5, 52), ("tuccar", -3, 52)]),
                new("delay", "Ertele (sonraki bedel artar)", Reputation: -3, Delays: true),
                new("negotiate", "Subahdarla pazarlık et (yarı bedel)", Reputation: 1, Requires: ["diplomat"]),
                new("crew", "Liman tayfasını sura diz", Reputation: 2,
                    Opinion: [("liman", 2, 52)], Modifier: ("corsair_defense", 0.9, 52), Requires: ["levent"]),
                new("elders", "Mahajan ileri gelenleriyle adil bölüştür", Reputation: 1,
                    Opinion: [("dokumaci", -2, 52), ("tuccar", -1, 52)], Requires: ["halk_adami"]),
            ]),
            new("shivaji", "Şivaji'nin süvarileri şehrin kapısında; haraç istiyor.",
                [1664, 1670], 20, "resist",
            [
                new("chauth", "Haracı öde (300)", Cost: 300, Opinion: [("tuccar", 3, 52), ("liman", -3, 52)]),
                new("resist", "Kaleye çekil, şehri savun", Reputation: 2, Opinion: [("tuccar", -4, 52)], Modifier: ("trade", 0.95, 26)),
                new("toll", "Sarrafların senediyle pazarlık et (+200)", Cost: -200, Opinion: [("sarraf", 2, 52), ("liman", -1, 52)],
                    Modifier: ("trade", 0.98, 26), Requires: ["tuccar_ailesi", "tuccar_dostu"]),
            ]),
            new("child", "Şirket gemileri hacı ve tüccar gemilerini kesiyor.",
                [1688, 1689], 26, "seize",
            [
                new("seize", "Fabrikadaki malları el koy", Reputation: 4, Opinion: [("fabrikalar", -6, 26)], Modifier: ("route:london", 0.9, 26)),
                new("yield", "Ablukaya boyun eğ", Reputation: -4),
                new("fetva", "Kadıdan fetva al, hacı gemilerini öne al", Reputation: 3, Opinion: [("liman", 2, 26), ("fabrikalar", -2, 26)],
                    Modifier: ("route:alexandria", 1.02, 26), Requires: ["dindar", "medrese"]),
                new("convoy", "Hacı gemilerine korumalı konvoy (150)", Cost: 150, Reputation: 5, Opinion: [("tuccar", 2, 26)],
                    Modifier: ("route:alexandria", 1.03, 26), Requires: ["gozupek", "levent"]),
            ]),
            new("gunsway", "Gunsway soygunu: Babür sarayı Avrupalıları suçluyor.",
                [1695], 30, "demand",
            [
                new("demand", "Fabrikalardan tazminat iste", Reputation: 2, Opinion: [("tuccar", 4, 52), ("fabrikalar", -5, 52)], Influence: ("london", -5)),
                new("close", "Fabrikaları kapat (300)", Cost: 300, Reputation: 3, Opinion: [("liman", 3, 52), ("fabrikalar", -8, 52)]),
                new("treaty", "Konvoy karşılığı uzlaş", Opinion: [("tuccar", 2, 52), ("fabrikalar", 2, 52)], Modifier: ("route:alexandria", 1.05, 52), Requires: ["diplomat"]),
            ]),
        ]),
    };

    // Rival ports, same mechanics as Chios for İzmir (RivalPort): the agenda's pushes move the
    // rival's pull, which becomes one modifier on the listed routes. Bombay only from 1668.
    public sealed record Rival(string Id, string Name, string[] Routes, Dictionary<string, int> Pushes, int FromYear = 0);

    public static readonly Dictionary<string, Rival> Rivals = new()
    {
        [Venice] = new("livorno", "Livorno", ["istanbul", "alexandria", "marseille"], new()
        {
            ["laguna_fondaco"] = -3, ["laguna_banco"] = -3, ["laguna_serbest"] = -6, ["laguna_kralice"] = -6, ["rakip_livorno"] = -10,
            ["terraferma_dazio"] = 4, ["arsenal_kendir"] = 2, ["terraferma_efendi"] = 3,
        }),
        [Amsterdam] = new("londra", "Londra", ["india", "istanbul", "sub_saharan"], new()
        {
            ["kumpanya_voc"] = -3, ["kumpanya_beurs"] = -3, ["kumpanya_depo"] = -6, ["rakip_londra"] = -10, ["vroedschap_tolerans"] = -3,
            ["gracht_keur"] = 4, ["vroedschap_kilise"] = 2, ["gracht_altin"] = 3,
        }),
        [London] = LondonRival(),
        [Lisbon] = LisbonRival(),
        [Seville] = SevilleRival(),
        [Paris] = ParisRival(),
        [Agra] = AgraRival(),
        [Beijing] = BeijingRival(),
        [Osaka] = OsakaRival(),
        [Malacca] = MalaccaRival(),
        [Manila] = ManilaRival(),
        [Timbuktu] = TimbuktuRival(),
        [Mexico] = MexicoRival(),
        [Bursa] = BursaRival(), [Salonica] = SalonicaRival(), [Cairo] = CairoRival(),
        [Isfahan] = new("basra", "Basra", ["india", "china"], new()
        {
            ["meydan_carsi"] = -3, ["harir_serbest"] = -4, ["harir_kervansaray"] = -3, ["rakip_basra"] = -10, ["donem_hurmuz"] = -6,
            ["harir_tekel"] = 4, ["dergah_sadr"] = 2, ["dergah_hasse"] = 2,
        }),
        [Surat] = new("bombay", "Bombay", ["london", "amsterdam", "persia"], new()
        {
            ["bandar_gumruk"] = -3, ["bandar_fabrika"] = -4, ["bandar_kapi"] = -6, ["rakip_bombay"] = -10, ["sarraf_sigorta"] = -3,
            ["sarraf_hundi_tekel"] = 4, ["donem_child"] = 4, ["donem_gunsway"] = 2,
        }, FromYear: 1668),
    };

    // Two event chains per start, same shape as İzmir's (POL-19): two choices, then a delayed
    // outcome decided by both. Anchors are historical; effects are game assumptions.
    private static EventChains.Result R(string text, (string, string)[] when, double reputation = 0,
        (string, int, int)[]? moods = null, (string, double, int)? route = null, (string, int)? influence = null) =>
        new(when.ToDictionary(w => w.Item1, w => w.Item2), text, reputation, moods, route, influence);

    public static readonly Dictionary<string, EventChains.Chain[]> Chains = new()
    {
        [Bursa] = BursaChains(), [Salonica] = SalonicaChains(), [Cairo] = CairoChains(), [Istanbul] = IstanbulChains(),
        [Venice] =
        [
            new("interdetto", "Papalık yasağı", 1606, 1607, NextWeeks: 26, Stages:
            [
                new("sarpi", "Papa V. Paulus Cumhuriyeti aforoz etti. Senato, Paolo Sarpi'nin savunmasını bekliyor.",
                    [new("support", "Sarpi'yi destekle", Moods: [("patrizi", 4, 52), ("chiesa", -6, 52)]),
                     new("yield", "Papayla uzlaşma ara", Moods: [("chiesa", 4, 52), ("patrizi", -4, 52)])], "yield"),
                new("jesuits", "Yasağa uymayan Cizvitler ne olacak?",
                    [new("expel", "Cizvitleri sürgün et", Reputation: 1, Moods: [("chiesa", -4, 52), ("mercanti", 2, 52)]),
                     new("keep", "Kalmalarına izin ver", Moods: [("chiesa", 2, 52)])], "keep"),
            ], Results:
            [
                R("Fransa'nın arabuluculuğuyla yasak kalktı; Cumhuriyet bağımsızlığını korudu.", [("sarpi", "support"), ("jesuits", "expel")], reputation: 4, moods: [("patrizi", 3, 52)]),
                R("Yasak kalktı ama Senato geri adım attı.", [("sarpi", "yield")], reputation: -2, moods: [("chiesa", 3, 52)]),
                R("Yasak sessizce kalktı.", [], reputation: 1),
            ]),
            new("lega", "Kutsal İttifak ve Mora", 1684, 1687, Stages:
            [
                new("join", "İmparator ve Papa, Cumhuriyeti Kutsal İttifak'a çağırıyor.",
                    [new("join", "İttifaka katıl", Moods: [("patrizi", 4, 52), ("mercanti", -4, 52)], Influence: ("istanbul", -10)),
                     new("neutral", "Tarafsız kal", Moods: [("mercanti", 3, 52), ("patrizi", -3, 52)])], "neutral"),
                new("morosini", "Morosini Mora için kadırga ve para istiyor.",
                    [new("fleet", "Filoyu ver (300)", Cost: 300, Moods: [("arsenale", 4, 52)]),
                     new("refuse", "Hazine yetmez", Moods: [("arsenale", -2, 52)])], "refuse"),
            ], Results:
            [
                R("Mora alındı; İstanbul hattı kapandı ama şan büyük.", [("join", "join"), ("morosini", "fleet")], reputation: 5, route: ("istanbul", .8, 104)),
                R("İttifaka katılan Cumhuriyet sefere güç veremedi.", [("join", "join")], reputation: -3),
                R("Tarafsız Venedik, Levant'ta ticarete devam etti.", [], route: ("istanbul", 1.05, 52)),
            ]),
        ],
        [Amsterdam] =
        [
            new("remonstrant", "Remonstrant tartışması", 1617, 1619, NextWeeks: 26, Stages:
            [
                new("side", "Arminiusçular ile Gomaristler arasındaki kavga sokağa taştı.",
                    [new("remonstrant", "Remonstrantları kolla", Moods: [("regentler", 3, 52), ("predikanten", -6, 52)]),
                     new("gomarist", "Gomaristlerin yanında dur", Moods: [("predikanten", 5, 52), ("oranjistler", 3, 52), ("regentler", -3, 52)])], "gomarist"),
                new("oldenbarnevelt", "Oldenbarnevelt yargılanıyor.",
                    [new("defend", "Lehine dilekçe gönder", Moods: [("regentler", 4, 52), ("oranjistler", -5, 52)]),
                     new("silent", "Sessiz kal", Moods: [("oranjistler", 2, 52)])], "silent"),
            ], Results:
            [
                R("Naipler sindi, ama şehir kendi sözünü korudu.", [("side", "remonstrant"), ("oldenbarnevelt", "defend")], reputation: 2, moods: [("regentler", 3, 52), ("predikanten", -3, 52)]),
                R("Dordrecht'in kararı şehre işledi; vaizlerin sözü güçlendi.", [("side", "gomarist")], moods: [("predikanten", 3, 52), ("tuccarlar", -2, 52)]),
                R("Tartışma yatıştı.", [], reputation: 1),
            ]),
            new("tulpen", "Lale çılgınlığı", 1636, 1637, NextWeeks: 13, OutcomeWeeks: 13, Stages:
            [
                new("contracts", "Lale vadelileri çöktü; alıcılar ödemek istemiyor.",
                    [new("honour", "Sözleşmeler geçerli", Moods: [("tuccarlar", 3, 52), ("loncalar", -4, 52)]),
                     new("void", "Sözleşmeleri askıya al", Moods: [("loncalar", 3, 52), ("tuccarlar", -3, 52)])], "void"),
                new("settle", "Mahkemeler, alacağın yüzde üç buçuğuyla uzlaşmayı öneriyor.",
                    [new("accept", "Yüzde üç buçukla uzlaştır", Reputation: 2),
                     new("courts", "Mahkemeye bırak", Moods: [("regentler", -2, 52)])], "accept"),
            ], Results:
            [
                R("Borsa güvenini korudu.", [("contracts", "honour"), ("settle", "accept")], route: ("india", 1.05, 52)),
                R("Davalar yıllarca sürdü; ticaret durgunlaştı.", [("settle", "courts")], reputation: -2, route: ("india", .97, 52)),
                R("Çılgınlık sessizce unutuldu.", [], reputation: 1),
            ]),
        ],
        [London] = LondonChains(),
        [Lisbon] = LisbonChains(),
        [Seville] = SevilleChains(),
        [Paris] = ParisChains(),
        [Agra] = AgraChains(),
        [Beijing] = BeijingChains(),
        [Osaka] = OsakaChains(),
        [Malacca] = MalaccaChains(),
        [Manila] = ManilaChains(),
        [Timbuktu] = TimbuktuChains(),
        [Mexico] = MexicoChains(),
        [Isfahan] =
        [
            new("culfa", "Culfa Ermenileri", 1604, 1606, NextWeeks: 26, OutcomeWeeks: 52, Stages:
            [
                new("settle", "Şah Abbas, Aras kıyısındaki Culfa Ermenilerini İsfahan'a getirdi.",
                    [new("quarter", "Zayanderud'un güneyine yerleştir (300)", Cost: 300, Moods: [("kervan", 5, 52)]),
                     new("outside", "Şehir dışında bırak", Moods: [("kervan", -3, 52)])], "outside"),
                new("church", "Ermeniler kilise yapmak için izin istiyor.",
                    [new("allow", "İzin ver", Moods: [("kervan", 3, 52), ("sii_ulema", -4, 52)]),
                     new("deny", "İzin verme", Moods: [("sii_ulema", 3, 52), ("kervan", -4, 52)])], "deny"),
            ], Results:
            [
                R("Yeni Culfa'nın tüccarları ipeği Halep'ten Amsterdam'a taşıdı.", [("settle", "quarter"), ("church", "allow")], route: ("istanbul", 1.10, 52), moods: [("kervan", 3, 52)]),
                R("Culfalılar şehre yerleşti ama küskün kaldı.", [("settle", "quarter")], route: ("istanbul", 1.03, 52)),
                R("Ermeni tüccarlar başka şehirlere dağıldı.", [], route: ("istanbul", .95, 52)),
            ]),
            new("cuhulus", "Süleyman'ın cülusu", 1666, 1668, Stages:
            [
                new("harem", "II. Abbas öldü; harem ağaları Safi Mirza'yı tahta çıkarıyor.",
                    [new("harem", "Harem ağalarını kolla", Moods: [("saray", 4, 52), ("kizilbas", -4, 52)]),
                     new("divan", "Divanın sözünü savun", Moods: [("kizilbas", 3, 52), ("saray", -3, 52)])], "harem"),
                new("vizier", "Yeni şah sadrazamı değiştirmek istiyor.",
                    [new("keep", "Sadrazamı koru", Reputation: 1, Moods: [("esnaf", 2, 52)]),
                     new("replace", "Değişime uy", Moods: [("saray", 3, 52)])], "replace"),
            ], Results:
            [
                R("Divan güçlü kaldı; şehir düzenle yönetildi.", [("harem", "divan"), ("vizier", "keep")], reputation: 4),
                R("Saray içine kapandı; şehrin işleri ağırlaştı.", [("harem", "harem")], reputation: -2, moods: [("esnaf", -2, 52)]),
                R("Yeni saltanat yerini buldu.", [], reputation: 1),
            ]),
        ],
        [Surat] =
        [
            new("ferman", "İngiliz fabrikası", 1612, 1615, NextWeeks: 26, OutcomeWeeks: 52, Stages:
            [
                new("swally", "İngiliz gemileri Swally'de Portekiz filosunu yendi.",
                    [new("english", "İngilizlere iskele ver", Moods: [("fabrikalar", 5, 52), ("liman", -2, 52)]),
                     new("portugal", "Portekiz kartazına bağlı kal", Moods: [("liman", 3, 52), ("fabrikalar", -5, 52)])], "portugal"),
                new("roe", "Kral Jakob'un elçisi Thomas Roe saraya gitmek istiyor.",
                    [new("escort", "Elçiyi saraya ulaştır", Moods: [("fabrikalar", 3, 52)], Influence: ("london", 5)),
                     new("delay", "Oyalayıp beklet", Moods: [("tuccar", 2, 52)])], "delay"),
            ], Results:
            [
                R("Babür fermanıyla İngiliz fabrikası Surat'ta kuruldu.", [("swally", "english"), ("roe", "escort")], route: ("london", 1.10, 52)),
                R("İngilizler kaldı ama ferman gecikti.", [("swally", "english")], route: ("london", 1.03, 52)),
                R("Portekiz kartazı sürdü; hacı gemileri güvende ama ticaret dar.", [], route: ("alexandria", 1.03, 52)),
            ]),
            new("sur", "Şivaji'den sonra", 1670, 1672, Stages:
            [
                new("walls", "İkinci yağmadan sonra tüccarlar şehre sur istiyor.",
                    [new("build", "Sur yaptır (500)", Cost: 500, Moods: [("tuccar", 4, 52)]),
                     new("refuse", "Tüccar kendini korusun", Moods: [("tuccar", -4, 52)])], "refuse"),
                new("factories", "Avrupa fabrikaları kendi muhafızlarını istiyor.",
                    [new("allow", "Muhafıza izin ver", Moods: [("fabrikalar", 4, 52), ("liman", -3, 52)]),
                     new("deny", "Babür askeri yeter", Moods: [("liman", 3, 52), ("fabrikalar", -3, 52)])], "deny"),
            ], Results:
            [
                R("Sur tamamlandı; tüccarlar şehirde kaldı.", [("walls", "build")], reputation: 3, route: ("persia", 1.05, 52)),
                R("Tüccarlar fabrikaların gölgesine sığındı.", [("factories", "allow")], moods: [("liman", -2, 52)], route: ("london", 1.04, 52)),
                R("Bazı büyük tüccarlar Bombay'a taşındı.", [], reputation: -2, route: ("persia", .96, 52)),
            ]),
        ],
    };

    // Petitions (POL-27/30/58): who answers for a bread petition and for a jobs petition. The
    // triggers come from the district systems, which still need the city's data (INT).
    public static readonly Dictionary<string, (string Bread, string Jobs)> PetitionEstates = new()
    {
        [Bursa] = ("ulema", "loncalar"), [Salonica] = ("ulema", "loncalar"), [Cairo] = ("ulema", "loncalar"),
        [Venice] = ("popolani", "arsenale"),
        [Amsterdam] = ("predikanten", "loncalar"),
        [London] = ("ciraklar", "loncalar"),
        [Lisbon] = ("ribeira", "mesteres"),
        [Seville] = ("collaciones", "gremios"),
        [Paris] = ("quartiers", "metiers"),
        [Agra] = ("sadr", "karhane"),
        [Beijing] = ("garnizon", "puhang"),
        [Osaka] = ("jiin", "shokunin"),
        [Malacca] = ("casados", "jaus"),
        [Manila] = ("vecinos", "sangley"),
        [Timbuktu] = ("sankore", "hayyat"),
        [Mexico] = ("regidores", "agremiados"),
        [Isfahan] = ("sii_ulema", "esnaf"),
        [Surat] = ("liman", "dokumaci"),
    };

    public static readonly Dictionary<string, Focus[]> Trees = new()
    {
        [Venice] = VeniceTree,
        [Amsterdam] = AmsterdamTree,
        [London] = LondonTree(),
        [Lisbon] = LisbonTree(),
        [Seville] = SevilleTree(),
        [Paris] = ParisTree(),
        [Agra] = AgraTree(),
        [Beijing] = BeijingTree(),
        [Osaka] = OsakaTree(),
        [Malacca] = MalaccaTree(),
        [Manila] = ManilaTree(),
        [Timbuktu] = TimbuktuTree(),
        [Mexico] = MexicoTree(),
        [Isfahan] = IsfahanTree,
        [Surat] = SuratTree,
    };
}
