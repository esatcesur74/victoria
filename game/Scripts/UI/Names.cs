namespace Victoria.UI;

/// English for the names the simulation's data files give in Turkish: goods, buildings, trades, estates, owners and places.
/// A name without an entry here is shown as it stands.
public static class Names
{
    private static readonly Dictionary<string, string> Words = new()
    {
        ["Buğday"] = "Wheat", ["Arpa"] = "Barley", ["Un"] = "Flour", ["Ekmek"] = "Bread", ["Balık"] = "Fish", ["Zeytinyağı"] = "Olive oil", ["Darı"] = "Millet",
        ["Zeytin"] = "Olives", ["Üzüm"] = "Grapes", ["İncir"] = "Figs", ["Pamuk"] = "Cotton", ["Yün"] = "Wool", ["Susam"] = "Sesame", ["Tütün"] = "Tobacco",
        ["Afyon"] = "Opium", ["Palamut"] = "Valonia", ["Kökboya"] = "Madder", ["Kenevir"] = "Hemp", ["Bal"] = "Honey", ["Koyun"] = "Sheep", ["Ham deri"] = "Raw hides",
        ["Süt"] = "Milk", ["Balmumu"] = "Beeswax", ["Donyağı"] = "Tallow", ["Kereste"] = "Timber", ["Taş"] = "Stone", ["Kil"] = "Clay", ["Tuz"] = "Salt",
        ["Odun kömürü"] = "Charcoal", ["Bulgur"] = "Bulgur", ["Kuru üzüm"] = "Raisins", ["Kuru incir"] = "Dried figs", ["Şarap"] = "Wine", ["Pekmez"] = "Molasses",
        ["Peynir"] = "Cheese", ["Pamuk ipliği"] = "Cotton yarn", ["Bez"] = "Cloth", ["Yün ipliği"] = "Wool yarn", ["Aba"] = "Aba cloth", ["İpekli kumaş"] = "Silk cloth",
        ["Boya"] = "Dye", ["Halat"] = "Rope", ["Yelken bezi"] = "Sailcloth", ["Tabaklanmış deri"] = "Leather", ["Pabuç"] = "Footwear", ["Sabun"] = "Soap",
        ["Mum"] = "Candles", ["Tuğla-kiremit"] = "Bricks and tiles", ["Çömlek"] = "Pottery", ["Alet"] = "Tools", ["Bakır kap"] = "Copperware", ["Gemi"] = "Ships",
        ["Barut"] = "Gunpowder", ["Ham ipek"] = "Raw silk", ["Pirinç"] = "Rice", ["Kahve"] = "Coffee", ["Şeker"] = "Sugar", ["Biber ve baharat"] = "Pepper and spices",
        ["İngiliz çuhası"] = "English broadcloth", ["Venedik camı"] = "Venetian glass", ["Kâğıt"] = "Paper", ["Demir"] = "Iron", ["Uşak halısı"] = "Uşak carpets",
        ["Taşımacılık"] = "Transport", ["Kahvehane"] = "Coffeehouse", ["Hamam"] = "Hamam", ["Hint pamuklu kumaşı"] = "Indian cotton cloth", ["Çivit"] = "Indigo",
        ["Porselen"] = "Porcelain", ["Altın"] = "Gold", ["Fildişi"] = "Ivory", ["Buğday tarlaları"] = "Wheat fields", ["Arpa tarlaları"] = "Barley fields",
        ["Zeytinlik ve yağhane"] = "Olive grove and press", ["Su değirmeni"] = "Water mill", ["Fırın"] = "Bakery", ["Balıkçı kayıkları"] = "Fishing boats",
        ["Liman"] = "Harbour", ["Pamuk iplikhanesi"] = "Cotton spinner", ["Dokumacı"] = "Weaver", ["Yün iplikhanesi"] = "Wool spinner", ["Abacı"] = "Aba weaver",
        ["İpek dokumacısı"] = "Silk weaver", ["Boyahane"] = "Dye works", ["Urgancı"] = "Rope walk", ["Yelkenci"] = "Sailmaker", ["Tabakhane"] = "Tannery",
        ["Pabuççu"] = "Cobbler", ["Sabunhane"] = "Soap works", ["Mumcu"] = "Candle maker", ["Tuğla ocağı"] = "Brick kiln", ["Çömlekçi"] = "Potter",
        ["Demirci"] = "Blacksmith", ["Bakırcı"] = "Coppersmith", ["Bağ"] = "Vineyard", ["İncir bahçesi"] = "Fig orchard", ["Pamuk tarlası"] = "Cotton field",
        ["Ağıl"] = "Sheepfold", ["Arılık"] = "Apiary", ["Keresteci"] = "Timber yard", ["Taş ocağı"] = "Quarry", ["Tuzla"] = "Salt pans", ["Kömürcü"] = "Charcoal burner",
        ["Bulgur değirmeni"] = "Bulgur mill", ["Üzüm kurutmacısı"] = "Raisin yard", ["İncir kurutmacısı"] = "Fig drying yard", ["Şırahane"] = "Winery",
        ["Pekmez ocağı"] = "Molasses press", ["Peynirci"] = "Cheese maker", ["Tersane"] = "Shipyard", ["Baruthane"] = "Powder mill",
        ["Halı dokumacısı"] = "Carpet weaver", ["Kervansaray"] = "Caravanserai", ["Darı tarlası"] = "Millet field", ["Susam tarlası"] = "Sesame field",
        ["Tütün tarlası"] = "Tobacco field", ["Haşhaş tarlası"] = "Poppy field", ["Palamutluk"] = "Valonia oaks", ["Kökboya tarlası"] = "Madder field",
        ["Kenevir tarlası"] = "Hemp field", ["Devlet ambarı"] = "State store", ["Su yolu"] = "Aqueduct", ["Bedesten"] = "Bedesten", ["Stad hazinesi"] = "City treasury",
        ["İzmir tüccarları"] = "Merchants of Izmir", ["Rum tüccarlar"] = "Greek merchants", ["Diakonie"] = "Diaconie", ["Venedikli tüccarlar"] = "Venetian merchants",
        ["Londra"] = "London", ["Şehir sandığı (Chamber)"] = "Chamber of London", ["Londra tüccarları"] = "Merchants of London", ["Merchant Adventurers"] = "Merchant Adventurers",
        ["Levant Kumpanyası"] = "Levant Company", ["Valon ve Fransız tüccarlar"] = "Walloon and French merchants", ["Hastaneler ve kiliseler"] = "Hospitals and parishes", ["Gümrük kiracısı"] = "Farmer of the customs",
        ["Middelburg ve Amsterdam"] = "Middelburg and Amsterdam", ["Bordeaux ve La Rochelle"] = "Bordeaux and La Rochelle", ["Livorno ve Venedik"] = "Livorno and Venice", ["Doğu Hindistan Kumpanyası"] = "East India Company",
        ["Berberi kıyısı ve Fas"] = "Barbary and Morocco", ["Gine kıyısı"] = "The Guinea coast",
        ["Agra mahajanları"] = "Mahajans of Agra", ["Khatri tüccarlar"] = "Khatri merchants", ["Avrupalı tüccarlar"] = "European merchants", ["Ermeni ve İranlı tüccarlar"] = "Armenian and Persian merchants",
        ["Sadr'ın vakıfları"] = "Endowments of the sadr", ["İltizam sahibi"] = "Holder of the revenue farm",
        ["Yamuna kayıkları ve Doab arabaları"] = "Boats of the Yamuna and carts of the Doab", ["Ajmer ve Sambhar kervanı"] = "Caravans of Ajmer and Sambhar", ["Surat yolu"] = "The road to Surat", ["Burhanpur ve Dekken yolu"] = "Burhanpur and the Deccan",
        ["Lahor, Kandehar ve İran"] = "Lahore, Kandahar and Persia", ["Kâbil ve Buhara"] = "Kabul and Bukhara",
        ["Pekin"] = "Beijing", ["Shuntian yamen hazinesi"] = "Treasury of the Shuntian yamen", ["Pekin tüccarları"] = "Merchants of Beijing", ["Huizhou tüccarları"] = "Merchants of Huizhou", ["Shanxi bankerleri"] = "Bankers of Shanxi",
        ["Kanton ve Fujian tüccarları"] = "Merchants of Canton and Fujian", ["Tapınaklar ve hayır evleri"] = "Temples and halls of charity", ["Vergi hadımları"] = "The tax eunuchs",
        ["Büyük Kanal ve Jiangnan"] = "The Grand Canal and Jiangnan", ["Linqing ve Shandong"] = "Linqing and Shandong", ["Shanxi demir ve tuz yolu"] = "The iron and salt of Shanxi", ["Zhangjiakou at pazarı"] = "The horse fair of Zhangjiakou",
        ["Shanhai geçidi, Liaodong ve Kore"] = "The Shanhai Pass, Liaodong and Korea", ["Kanton ve Macau"] = "Canton and Macau",
        ["Osaka şehir hazinesi"] = "Treasury of the town magistrate", ["Senba tüccarları"] = "Merchants of Senba", ["Kyoto tüccarları"] = "Merchants of Kyoto", ["Sakai tüccarları"] = "Merchants of Sakai", ["Hakata ve Nagasaki tüccarları"] = "Merchants of Hakata and Nagasaki",
        ["Tapınaklar ve mabetler"] = "Temples and shrines", ["Irmak gümrüğü kiracısı"] = "Farmer of the river tolls",
        ["İç Deniz (Setouchi)"] = "The Inland Sea", ["Yodo ırmağı ve Kyoto"] = "The Yodo and Kyoto", ["Kuzey kıyısı, Tsuruga ve Biwa Gölü"] = "The north coast by Tsuruga and Lake Biwa", ["Nagasaki ve Hakata"] = "Nagasaki and Hakata",
        ["Satsuma ve Ryukyu adaları"] = "Satsuma and the Ryukyus", ["Siyam'a mühürlü gemiler"] = "Red-seal ships to Siam", ["Edo'ya higaki gemileri"] = "Freighters to Edo",
        ["Kraliyet kasası (Real Hacienda)"] = "Royal treasury", ["Manila vecinoları"] = "Citizens of Manila", ["Meksikalı tüccarlar"] = "Merchants of Mexico", ["Fujianlı cunk kaptanları"] = "Junk captains of Fujian", ["Parián tüccarları"] = "Shopkeepers of the Parián",
        ["Misericordia ve tarikatlar"] = "The Misericordia and the orders", ["Parián alcaydesi"] = "Warden of the Parián", ["Acapulco kalyonu"] = "The Acapulco galleon", ["Fujian cunkları"] = "The junks of Fujian", ["Nagasaki gemileri"] = "The ships of Nagasaki",
        ["Pampanga, Ilocos ve Bisayalar"] = "Pampanga, Ilocos and the Visayas", ["Borneo ve Sulu"] = "Borneo and Sulu", ["Ternate ve Tidore"] = "Ternate and Tidore",
        ["Malakka"] = "Malacca", ["Kale kasası (feitoria)"] = "Treasury of the feitoria", ["Malakka casadoları"] = "Settlers of Malacca", ["Kaptanın ortakları"] = "Partners of the captain", ["Keling tüccarlar"] = "Tamil merchants", ["Çinli tüccarlar"] = "Chinese merchants",
        ["Misericórdia ve tarikatlar"] = "Misericórdia and the orders",
        ["Cava'nın kuzey limanları"] = "The north coast of Java", ["Johor, Siak ve Perak ırmakları"] = "The rivers of Johor, Siak and Perak", ["Koromandel kıyısı"] = "The Tamil coast", ["Moluk, Banda ve Timor"] = "The Moluccas, Banda and Timor",
        ["Makao gemisi"] = "The ship of Macau", ["Siyam ve Patani"] = "Siam and Patani", ["Goa ve Gucerat"] = "Goa and Gujarat",
        ["Hôtel de Ville sandığı"] = "Chest of the Hôtel de Ville", ["Paris tüccarları"] = "Merchants of Paris", ["Flaman ve Alman tüccarlar"] = "Flemish and German merchants", ["Altı Lonca"] = "The Six Corps",
        ["İtalyan bankerler"] = "Italian bankers", ["Hôtel-Dieu ve manastırlar"] = "The Hôtel-Dieu and the abbeys", ["Beş büyük çiftlik kiracısı"] = "Farmer of the five great farms",
        ["Seine, Marne ve Yonne tekneleri"] = "Boats of the Seine, Marne and Yonne", ["Anvers ve Amsterdam"] = "Antwerp and Amsterdam", ["Lyon, Milano ve Venedik"] = "Lyon, Milan and Venice", ["Rouen üzerinden İspanya"] = "Spain by way of Rouen",
        ["Marsilya ve Levant"] = "Marseille and the Levant", ["Québec ve Saint-Laurent"] = "Québec and the St Lawrence",
        ["Sevilla"] = "Seville", ["Cabildo sandığı"] = "Treasury of the Cabildo", ["Sevilla tüccarları"] = "Merchants of Seville", ["Flaman ve Fransız tüccarlar"] = "Flemish and French merchants",
        ["Consulado de cargadores"] = "Consulado of the Indies merchants", ["Cenevizli bankerler"] = "Genoese bankers", ["Katedral ve hastaneler"] = "Cathedral and hospitals", ["Almojarifazgo kiracısı"] = "Farmer of the almojarifazgo",
        ["Yeni İspanya filosu (Veracruz)"] = "Fleet of New Spain (Veracruz)", ["Tierra Firme kalyonları (Portobelo)"] = "Galleons of Tierra Firme (Portobelo)", ["Anvers ve Hamburg"] = "Antwerp and Hamburg", ["Rouen ve Saint-Malo"] = "Rouen and Saint-Malo",
        ["Cenova ve Livorno"] = "Genoa and Livorno", ["Larache ve Fas"] = "Larache and Fez", ["Manila kalyonu"] = "The Manila galleon",
        ["Paşa'nın hazinesi"] = "The Pasha's treasury", ["Timbuktu tüccarları"] = "Merchants of Timbuktu", ["Fas'ın kervan ortakları"] = "Caravan partners from Morocco", ["Gadamesli tüccarlar"] = "Merchants of Ghadames", ["Djenné'nin Wangara tüccarları"] = "Wangara merchants of Djenné",
        ["Camiler ve vakıflar"] = "Mosques and waqfs", ["Kabara gümrükçüsü"] = "Customs farmer of Kabara", ["Djenné ve Nijer kayıkları"] = "Djenné and the Niger boats", ["Taudenni tuz kervanı"] = "The salt caravan of Taoudenni",
        ["Tuat, Tafilalt ve Marakeş"] = "Tuat, Tafilalt and Marrakesh", ["Gadames, Trablus ve Kahire"] = "Ghadames, Tripoli and Cairo", ["Mali'nin altın yolu"] = "The gold road of Mali", ["Agades, Katsina ve Kano"] = "Agades, Katsina and Kano",
        ["Meksiko"] = "Mexico City", ["Şehir sandığı (propios)"] = "City treasury (propios)", ["Meksiko tüccarları"] = "Merchants of Mexico City", ["Sevilla filosunun acenteleri"] = "Agents of the Seville fleet", ["Gümüş tüccarları"] = "Silver merchants",
        ["Manila kalyonunun ortakları"] = "Partners in the Manila galleon", ["Manastırlar ve hastaneler"] = "Convents and hospitals", ["Alcabala kiracısı"] = "Farmer of the alcabala",
        ["Chalco ve Xochimilco kanoları"] = "Canoes of Chalco and Xochimilco", ["Puebla ve Oaxaca"] = "Puebla and Oaxaca", ["Zacatecas gümüş yolu"] = "The silver road to Zacatecas", ["Soconusco ve Guatemala"] = "Soconusco and Guatemala",
        ["Veracruz ve Sevilla filosu"] = "Veracruz and the fleet of Seville", ["Acapulco ve Manila kalyonu"] = "Acapulco and the Manila galleon", ["Callao ve Guayaquil gemisi"] = "The ship of Callao and Guayaquil",
        ["Lizbon"] = "Lisbon", ["Senado kasası"] = "Treasury of the Council", ["Lizbon tüccarları"] = "Merchants of Lisbon", ["Alman ve Flaman tüccarlar"] = "German and Flemish merchants",
        ["Hindistan ve Brezilya sözleşmecileri"] = "Contractors of India and Brazil", ["Cenevizli ve Floransalı bankerler"] = "Genoese and Florentine bankers", ["Misericórdia ve hastaneler"] = "Misericórdia and hospitals", ["Alfândega kiracısı"] = "Farmer of the Alfândega",
        ["Bahia ve Pernambuco"] = "Bahia and Pernambuco", ["Hamburg ve Felemenk"] = "Hamburg and the Low Countries", ["Londra ve Bristol"] = "London and Bristol", ["Bretanya ve Rouen"] = "Brittany and Rouen", ["Cenova, Livorno ve Venedik"] = "Genoa, Livorno and Venice",
        ["Carreira da Índia"] = "Carreira da Índia", ["Makao"] = "Macau", ["Ceuta, Tanca ve Fas"] = "Ceuta, Tangier and Fez", ["Gine, São Tomé ve Angola"] = "Guinea, São Tomé and Angola",
        ["Pachter"] = "Tax farmer (pachter)", ["Ermeni kervan tüccarları"] = "Armenian caravan merchants", ["İstanbul"] = "Istanbul", ["Venedik"] = "Venice",
        ["Marsilya"] = "Marseille", ["Londra · Levant Şirketi"] = "London · Levant Company", ["İskenderiye"] = "Alexandria", ["İran kervanı"] = "Persian caravan",
        ["Hindistan"] = "India", ["Çin"] = "China", ["Cezayir · Tunus · Trablusgarp"] = "Algiers · Tunis · Tripoli", ["Sahra ötesi Afrika"] = "Trans-Saharan Africa",
        ["Şehir hazinesi"] = "City treasury", ["Şehir vakfı"] = "City vakıf", ["Gümrük mültezimi"] = "Customs tax farmer", ["İsfahan"] = "Isfahan", ["İzmir"] = "Izmir",
        ["Selanik"] = "Salonica", ["Kahire"] = "Cairo", ["Kahire tüccarları"] = "Merchants of Cairo", ["Mağripli tüccarlar"] = "Maghribi merchants",
        ["Nil boyu"] = "The Nile", ["Cidde, Yemen ve Hindistan"] = "Jeddah, Yemen and India", ["Sennar ve Darfur kervanı"] = "Caravans of Sennar and Darfur", ["Hassa hazinesi"] = "Royal treasury", ["Vakıflar"] = "Vakıfs", ["Mültezim"] = "Tax farmer",
        ["Tebriz ve İzmir kervanı"] = "Tabriz and Izmir caravan", ["Mütesellim hazinesi"] = "Governor's treasury", ["Signoria hazinesi"] = "Treasury of the Signoria",
        ["Dazio kiracısı"] = "Dazio farmer", ["Naipler (vroedschap)"] = "Regents", ["VOC ve WIC tüccarları"] = "VOC and WIC merchants", ["Loncalar (gilden)"] = "Guilds",
        ["Kalvinist vaizler"] = "Calvinist preachers", ["Orange yanlıları"] = "Orangists", ["Saray ve gulamlar"] = "Court and ghulams",
        ["Kızılbaş emirleri"] = "Qizilbash emirs", ["Şii ulema"] = "Shia clergy", ["Culfa ve kervan tüccarları"] = "Julfa and caravan merchants",
        ["Mütesellim ve liman görevlileri"] = "Governor and port officials", ["Banya ve Bohra tüccarları"] = "Banya and Bohra merchants", ["Sarraflar"] = "Bankers",
        ["Avrupa fabrikaları"] = "European factories", ["Dokumacılar"] = "Weavers", ["Patrisyenler ve Senato"] = "Patricians and Senate",
        ["Cittadini tüccarları"] = "Cittadini merchants", ["Arsenal işçileri"] = "Arsenal workers", ["Kilise"] = "Church", ["Yeniçeri ocağı"] = "Janissaries",
        ["Loncalar"] = "Guilds", ["Tüccarlar"] = "Merchants", ["Frenk konsoloslukları"] = "Frankish consuls", ["Köylüler"] = "Peasants", ["Müslüman"] = "Muslim",
        ["Rum"] = "Greek", ["Ermeni"] = "Armenian", ["Yahudi"] = "Jewish", ["Frenk"] = "Frankish", ["Çiftçi"] = "Farmers", ["Irgat"] = "Labourers",
        ["Çoban"] = "Shepherds", ["Balıkçı"] = "Fishermen", ["Hamal"] = "Porters", ["Gemici"] = "Sailors", ["Kalfa ve çırak"] = "Journeymen and apprentices",
        ["Esnaf ustası"] = "Guild masters", ["Tüccar"] = "Merchants", ["Frenk tüccar"] = "Frankish merchants", ["Sarraf"] = "Bankers", ["Asker"] = "Soldiers",
        ["Frenk konsolosluğu"] = "Frankish consulate", ["Savaş yıllarında iaşe"] = "Provisioning in wartime", ["Kervan ve çarşı"] = "Caravans and bazaar",
        ["Kıtlıksız veba yılı"] = "A plague year without famine", ["Büyüyen liman"] = "Growing harbour", ["Ticaret kapısı"] = "Gate of trade",
        ["Cizye"] = "Poll tax", ["Ahidname gümrüğü"] = "Treaty customs", ["Çiftbozan resmi"] = "Fine on abandoned farms", ["Yabancı gümüş ve darphane"] = "Foreign silver and the mint",
        ["İltizam"] = "Tax farming", ["İstanbul iaşesi"] = "Provisioning Istanbul", ["Lonca izni"] = "Guild permits", ["Yasak mallar"] = "Forbidden goods",
        ["Narh ve ihtisap"] = "Price caps and market police", ["Para vakfı faizi"] = "Cash vakıf interest", ["Şarap ticareti"] = "Wine trade",
        ["Vakıf malı"] = "Vakıf property", ["İskele"] = "Port quarter", ["İç Mahalle"] = "Inner quarter", ["Gümrük"] = "Customs", ["Lonca resmi"] = "Guild dues",
        ["Öşür"] = "Tithe", ["Zahire kapanı"] = "Grain hall",
    };

    /// Where no olives grow the oil is pressed from sesame, mustard, rape or walnuts.
    private static bool Olives => !Sim.Economy.CityWorks.Styles.TryGetValue(Lexicon.Governed, out var style) || style.Lacks?.Contains("olive_grove_press") != true;
    /// Beijing drinks tea where the others drink coffee, and the simulation counts the Chinese under the id of the Franks.
    private static readonly Dictionary<string, string> Beijing = new()
    {
        ["Kahve"] = "Tea", ["Kahvehane"] = "Teahouse", ["Frenk"] = "Chinese", ["Frenk tüccar"] = "Great merchants", ["Müslüman"] = "Hui", ["Uşak halısı"] = "Carpets", ["Hamam"] = "Bathhouse", ["Bedesten"] = "Covered market",
        ["Kervansaray"] = "Cart inn", ["Vakıf malı"] = "Temple property", ["Odun kömürü"] = "Coal", ["Kömürcü"] = "Coal pit", ["Hint pamuklu kumaşı"] = "Cotton of Songjiang",
    };
    /// Osaka drinks tea as well, burns seed oil, brews its wine from rice and boils its flour.
    private static readonly Dictionary<string, string> Osaka = new()
    {
        ["Kahve"] = "Tea", ["Kahvehane"] = "Teahouse", ["Ekmek"] = "Noodles", ["Fırın"] = "Noodle kitchen", ["Zeytinyağı"] = "Lamp oil", ["Şarap"] = "Sake", ["Bulgur"] = "Barley groats", ["Pabuç"] = "Sandals", ["Çuha"] = "Broadcloth",
        ["Frenk"] = "Japanese", ["Frenk tüccar"] = "Great merchants", ["Uşak halısı"] = "Carpets", ["Hamam"] = "Bathhouse", ["Bedesten"] = "Covered market", ["Kervansaray"] = "Packhorse inn", ["Vakıf malı"] = "Temple property", ["Hint pamuklu kumaşı"] = "Indian cotton",
    };
    /// Malacca eats sago from the swamps, presses coconuts, chews betel and drinks the sap of the nipah palm. The simulation counts
    /// everybody who is not baptised under one id.
    private static readonly Dictionary<string, string> Malacca = new()
    {
        ["Buğday"] = "Sago", ["Buğday tarlaları"] = "Sago groves", ["Arpa"] = "Job's tears", ["Arpa tarlaları"] = "Fields of Job's tears", ["Un"] = "Sago flour", ["Ekmek"] = "Sago bread", ["Fırın"] = "Sago bakery", ["Zeytinyağı"] = "Coconut oil", ["Zeytin"] = "Coconuts",
        ["Zeytinlik ve yağhane"] = "Coconut grove and press", ["Kenevir"] = "Coir", ["Kenevir tarlası"] = "Coir pits", ["Kahve"] = "Betel", ["Kahvehane"] = "Betel house", ["Şarap"] = "Nipah wine", ["Üzüm"] = "Nipah sap", ["Bulgur"] = "Pounded grain",
        ["Müslüman"] = "Malay, Javanese and Tamil", ["Frenk"] = "Christian", ["Frenk tüccar"] = "Great merchants", ["Uşak halısı"] = "Mats and carpets", ["Hamam"] = "Bathing place", ["Bedesten"] = "Covered market", ["Kervansaray"] = "Merchants' lodge", ["Vakıf malı"] = "Church property",
    };
    /// Manila grows dry rice and millet beside the rice of the provinces, presses coconuts, chews buyo and twists its ropes from abaca.
    /// Wine and olive oil come from Mexico and keep their names or share one with the oil of the coconut.
    private static readonly Dictionary<string, string> Manila = new()
    {
        ["Buğday"] = "Grain", ["Buğday tarlaları"] = "Grain fields", ["Arpa"] = "Millet", ["Arpa tarlaları"] = "Millet fields", ["Zeytinyağı"] = "Oil", ["Zeytin"] = "Coconuts", ["Zeytinlik ve yağhane"] = "Coconut grove and press",
        ["Kenevir"] = "Abaca", ["Kenevir tarlası"] = "Abaca plantation", ["Kahve"] = "Betel", ["Kahvehane"] = "Betel house", ["Bulgur"] = "Pounded grain", ["Bulgur değirmeni"] = "Grain mortar",
        ["Müslüman"] = "Chinese", ["Frenk"] = "Christian", ["Frenk tüccar"] = "Great merchants", ["Uşak halısı"] = "Mats and carpets", ["Hamam"] = "Bathing place", ["Bedesten"] = "Covered market", ["Kervansaray"] = "Merchants' lodge", ["Vakıf malı"] = "Church property",
    };
    /// Timbuktu chews kola where others drink coffee, cooks with shea butter and eats dates from the oases. The river is half a day away,
    /// so its millstones are turned by hand.
    private static readonly Dictionary<string, string> Timbuktu = new()
    {
        ["Arpa"] = "Sorghum", ["Arpa tarlaları"] = "Sorghum fields", ["Zeytinyağı"] = "Shea butter", ["Zeytin"] = "Shea nuts", ["Zeytinlik ve yağhane"] = "Shea grove and press", ["İncir"] = "Dates", ["Kuru incir"] = "Dried dates",
        ["Kahve"] = "Kola nuts", ["Kahvehane"] = "Kola stall", ["Kenevir"] = "Kenaf", ["Kenevir tarlası"] = "Kenaf field", ["Bulgur"] = "Couscous", ["Bulgur değirmeni"] = "Couscous kitchen", ["Su değirmeni"] = "Grain querns",
        ["Şarap"] = "Millet beer", ["Uşak halısı"] = "Wool blankets", ["Hamam"] = "Washing court", ["Bedesten"] = "Covered market", ["Kervansaray"] = "Caravan yard", ["Vakıf malı"] = "Waqf property", ["Pabuç"] = "Slippers",
    };
    /// Mexico eats maize as tortillas, drinks chocolate, dyes with cochineal, tans with the pods of the cascalote and twists its ropes from
    /// the maguey, whose sap it also drinks.
    private static readonly Dictionary<string, string> Mexico = new()
    {
        ["Arpa"] = "Maize", ["Arpa tarlaları"] = "Chinampas", ["Bulgur"] = "Tortillas", ["Bulgur değirmeni"] = "Tortilla kitchen", ["Darı"] = "Amaranth", ["Kahve"] = "Cacao", ["Kahvehane"] = "Chocolate house",
        ["İncir"] = "Prickly pears", ["Kuru incir"] = "Dried prickly pears", ["Palamut"] = "Cascalote", ["Kökboya"] = "Raw cochineal", ["Boya"] = "Cochineal", ["Pekmez"] = "Maguey syrup", ["Kenevir"] = "Maguey fibre", ["Kenevir tarlası"] = "Maguey field",
        ["Uşak halısı"] = "Wool blankets", ["Hamam"] = "Steam bath", ["Bedesten"] = "Covered market", ["Kervansaray"] = "Mule yard", ["Vakıf malı"] = "Church property", ["Frenk"] = "Christian", ["Frenk tüccar"] = "Great merchants",
        ["Çiftçi"] = "Farmers of the chinampas", ["Hamal"] = "Tamemes and porters", ["Balıkçı"] = "Lake fishermen", ["Gemici"] = "Canoe men",
    };
    private static Dictionary<string, string>? Local => Lexicon.Governed switch { "beijing_1600" => Beijing, "osaka_1600" => Osaka, "malacca_1600" => Malacca, "manila_1600" => Manila, "timbuktu_1600" => Timbuktu, "mexico_1600" => Mexico, _ => null };
    public static string Of(string name) => Local is { } own && own.TryGetValue(name, out var said) ? said : name == "Rum" && Lexicon.Coptic ? "Coptic" : name == "Zeytinlik ve yağhane" && !Olives ? "Oil press" : name.StartsWith("İmar alanı ") ? "Building plot " + name[11..] : Words.GetValueOrDefault(name, name);
}
