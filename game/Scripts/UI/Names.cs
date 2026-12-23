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

    public static string Of(string name) => name == "Rum" && Lexicon.Coptic ? "Coptic" : name.StartsWith("İmar alanı ") ? "Building plot " + name[11..] : Words.GetValueOrDefault(name, name);
}
