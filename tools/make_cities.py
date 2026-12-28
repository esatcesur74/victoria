"""INT-17/26: build the start-city data from İzmir's catalogue.

Run from the repository root: python3 tools/make_cities.py
Every number here is a scenario-scale game assumption, not a census or price record.
The foreign estates mirror src/Sim/Politics/CityProfiles.cs (CityIdentityTests checks it).
"""
import copy, json, os

ROOT = "data/cities"
base = json.load(open(f"{ROOT}/izmir_1600/city.json", encoding="utf-8"))
slots = json.load(open(f"{ROOT}/izmir_1600/slots.json", encoding="utf-8"))

def E(id, name, power, likes, dislikes, bonus):
    return {"id": id, "name": name, "institutional_power": power, "likes": likes, "dislikes": dislikes,
            "power_sources": [], "bonus_if_satisfied": bonus, "cost": {}, "revolt_threshold": 20}

ESTATES = {
    "venice_1600": [
        E("patrizi", "Patrisyenler ve Senato", 2000, ["low_bread_price"], ["guild_competition"], {"order": .15}),
        E("mercanti", "Cittadini tüccarları", 1200, ["free_exports"], ["coin_debasement"], {}),
        E("arsenale", "Arsenal işçileri", 900, ["wages_paid_on_time"], ["coin_debasement"], {"corsair_defense": .3}),
        E("popolani", "Popolani", 600, ["low_bread_price"], ["high_tithe"], {"order": .05}),
        E("chiesa", "Kilise", 700, ["low_bread_price"], ["free_exports"], {"order": .05})],
    "amsterdam_1600": [
        E("regentler", "Naipler (vroedschap)", 2000, ["free_exports"], ["high_tithe"], {"order": .15}),
        E("tuccarlar", "VOC ve WIC tüccarları", 1500, ["free_exports"], ["coin_debasement"], {}),
        E("loncalar", "Loncalar (gilden)", 800, ["guild_protection"], ["guild_competition"], {}),
        E("predikanten", "Kalvinist vaizler", 700, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("oranjistler", "Orange yanlıları", 900, ["wages_paid_on_time"], ["high_tithe"], {"corsair_defense": .2})],
    "london_1600": [
        E("aldermenler", "Lord Mayor ve aldermenler", 2000, ["free_exports"], ["high_tithe"], {"order": .15}),
        E("tuccarlar", "Ticaret kumpanyaları", 1500, ["free_exports"], ["coin_debasement"], {}),
        E("loncalar", "Livery kumpanyaları", 1000, ["guild_protection"], ["guild_competition"], {}),
        E("ruhban", "Piskopos ve ruhban", 700, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("ciraklar", "Çıraklar ve mahalle milisi", 700, ["low_bread_price"], ["high_tithe"], {"corsair_defense": .2})],
    "lisbon_1600": [
        E("camara", "Senado da Câmara ve saray görevlileri", 2000, ["low_bread_price"], ["high_tithe"], {"order": .15}),
        E("contratadores", "Sözleşmeli tüccarlar", 1400, ["free_exports"], ["coin_debasement"], {}),
        E("mesteres", "Yirmi Dörtler Meclisi", 900, ["guild_protection"], ["guild_competition"], {}),
        E("igreja", "Başpiskopos ve Engizisyon", 1200, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("ribeira", "Ribeira tersanesi ve denizciler", 800, ["wages_paid_on_time"], ["coin_debasement"], {"corsair_defense": .25})],
    "seville_1600": [
        E("veinticuatros", "Yirmi Dörtler ve Asistente", 1800, ["low_bread_price"], ["high_tithe"], {"order": .15}),
        E("cargadores", "Hint tüccarları ve Consulado", 1700, ["free_exports"], ["coin_debasement"], {}),
        E("gremios", "İpekçiler ve öteki loncalar", 900, ["guild_protection"], ["guild_competition"], {}),
        E("iglesia", "Katedral meclisi ve Engizisyon", 1300, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("collaciones", "Feria ve Triana mahalleleri", 700, ["low_bread_price"], ["coin_debasement"], {"corsair_defense": .2})],
    "paris_1600": [
        E("parlement", "Parlement ve cübbeli memurlar", 1900, ["low_bread_price"], ["high_tithe"], {"order": .15}),
        E("merciers", "Altı Lonca'nın tüccarları", 1500, ["free_exports"], ["coin_debasement"], {}),
        E("metiers", "Zanaat loncaları ve matbaacılar", 1000, ["guild_protection"], ["guild_competition"], {}),
        E("sorbonne", "Sorbonne ve kiliseler", 1200, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("quartiers", "On altı mahalle ve milisleri", 900, ["low_bread_price"], ["coin_debasement"], {"order": .05})],
    "isfahan_1600": [
        E("saray", "Saray ve gulamlar", 2200, ["wages_paid_on_time"], ["high_tithe"], {"order": .15}),
        E("kizilbas", "Kızılbaş emirleri", 1400, ["wages_paid_on_time"], ["coin_debasement"], {"order": .1}),
        E("sii_ulema", "Şii ulema", 1200, ["low_bread_price"], ["free_exports"], {"order": .05}),
        E("esnaf", "Esnaf", 700, ["guild_protection"], ["high_tithe"], {}),
        E("kervan", "Culfa ve kervan tüccarları", 1000, ["free_exports"], ["coin_debasement"], {})],
    "agra_1600": [
        E("mansabdar", "Mansabdarlar ve kale", 1900, ["wages_paid_on_time"], ["high_tithe"], {"order": .13}),
        E("mahajan", "Mahajanlar ve sarraflar", 1400, ["free_exports"], ["coin_debasement"], {}),
        E("karhane", "Karhaneler ve ustalar", 1000, ["guild_protection"], ["guild_competition"], {}),
        E("sadr", "Sadr ve medreseler", 900, ["low_bread_price"], ["free_exports"], {"order": .04}),
        E("zemindar", "Zemindarlar ve köyler", 800, ["free_exports"], ["high_tithe"], {"order": .05})],
    "beijing_1600": [
        E("hadim", "Saray hadımları", 1900, ["wages_paid_on_time"], ["coin_debasement"], {"order": .10}),
        E("hanlin", "Hanlin bilginleri ve memurlar", 1600, ["low_bread_price"], ["free_exports"], {"order": .10}),
        E("huiguan", "Shanxi ve Huizhou tüccarları", 1300, ["free_exports"], ["high_tithe"], {}),
        E("puhang", "Dükkânlar ve ustalar", 1000, ["guild_protection"], ["guild_competition"], {}),
        E("garnizon", "Başkent garnizonu", 900, ["low_bread_price"], ["high_tithe"], {"corsair_defense": .2})],
    "osaka_1600": [
        E("daimyo", "Daimyo konakları", 1800, ["wages_paid_on_time"], ["coin_debasement"], {"order": .10}),
        E("jiin", "Tapınaklar ve keşişler", 1300, ["low_bread_price"], ["free_exports"], {"order": .06}),
        E("senba", "Senba tüccarları", 1500, ["free_exports"], ["high_tithe"], {}),
        E("shokunin", "Ustalar ve zanaat sokakları", 1000, ["guild_protection"], ["guild_competition"], {}),
        E("hatamoto", "Kale samurayları", 1000, ["low_bread_price"], ["high_tithe"], {"corsair_defense": .2})],
    "malacca_1600": [
        E("casados", "Casadolar ve Câmara", 1700, ["low_bread_price"], ["high_tithe"], {"order": .10}),
        E("quelins", "Keling ve Çinli tüccarlar", 1500, ["free_exports"], ["coin_debasement"], {}),
        E("padroado", "Piskopos ve tarikatlar", 1200, ["low_bread_price"], ["free_exports"], {"order": .06}),
        E("jaus", "Cavalı ustalar ve gemiciler", 900, ["guild_protection"], ["guild_competition"], {}),
        E("soldados", "Kale kaptanı ve askerler", 1200, ["wages_paid_on_time"], ["coin_debasement"], {"corsair_defense": .25})],
    "manila_1600": [
        E("vecinos", "Vecinolar ve Cabildo", 1700, ["free_exports"], ["coin_debasement"], {}),
        E("frailes", "Başpiskopos ve tarikatlar", 1500, ["low_bread_price"], ["free_exports"], {"order": .08}),
        E("sangley", "Parián'ın Çinlileri", 1300, ["guild_protection"], ["guild_competition"], {}),
        E("tercio", "Garnizon ve gemiciler", 1200, ["wages_paid_on_time"], ["coin_debasement"], {"corsair_defense": .25}),
        E("principales", "Tagalog beyleri (principalía)", 900, ["low_bread_price"], ["high_tithe"], {"order": .05})],
    "mexico_1600": [
        E("consulado", "Consulado tüccarları", 1700, ["free_exports"], ["coin_debasement"], {"trade": .08}),
        E("mitra", "Başpiskopos ve manastırlar", 1600, ["low_bread_price"], ["free_exports"], {"order": .08}),
        E("regidores", "Cabildo ve encomendero aileleri", 1500, ["wages_paid_on_time"], ["high_tithe"], {"order": .08}),
        E("parcialidades", "San Juan ve Tlatelolco cumhuriyetleri", 1100, ["low_bread_price"], ["high_tithe"], {"order": .05}),
        E("agremiados", "Loncalar ve dokuma evleri", 900, ["guild_protection"], ["guild_competition"], {"production": .06})],
    "timbuktu_1600": [
        E("arma", "Arma askerleri ve Paşa'nın divanı", 1700, ["wages_paid_on_time"], ["coin_debasement"], {"corsair_defense": .25}),
        E("tujjar", "Gadamesli ve Tuatlı tüccarlar", 1500, ["free_exports"], ["coin_debasement"], {"trade": .08}),
        E("sankore", "Kadı ve Sankore âlimleri", 1400, ["low_bread_price"], ["high_tithe"], {"order": .08}),
        E("songhay", "Songhay köyleri ve Sorko kayıkçıları", 1000, ["low_bread_price"], ["high_tithe"], {"order": .05}),
        E("hayyat", "Terzi evleri ve duvarcılar", 900, ["guild_protection"], ["guild_competition"], {"production": .06})],
    "surat_1600": [
        E("liman", "Mütesellim ve liman görevlileri", 1800, ["wages_paid_on_time"], ["high_tithe"], {"order": .12}),
        E("tuccar", "Banya ve Bohra tüccarları", 1400, ["free_exports"], ["coin_debasement"], {}),
        E("sarraf", "Sarraflar", 900, ["free_exports"], ["coin_debasement"], {}),
        E("fabrikalar", "Avrupa fabrikaları", 700, ["free_exports"], ["high_tithe"], {}),
        E("dokumaci", "Dokumacılar", 600, ["low_bread_price"], ["guild_competition"], {})],
}

# id: name, jurisdiction, market, guild, treasury, pop scale, coastal, millet map, extra building, events, owner names
SPECS = {
    "istanbul_1600": ("İstanbul", "ottoman", "istanbul", "loncalar", 400000, 2.0, True, {}, ("bedesten", "urban", "vakif", 2),
                      ["celali_migration", "plague", "corsairs", "debasement", "murad_ban", "crete_war", "bad_harvest"], {}),
    "bursa_1600": ("Bursa", "ottoman", "", "loncalar", 180000, .8, False, {"rum": "ermeni"}, ("silk_workshop", "urban", "merchant", 6),
                   ["celali_migration", "plague", "debasement", "murad_ban", "bad_harvest"], {}),
    "selanik_1600": ("Selanik", "ottoman", "", "loncalar", 200000, 1.0, True, {"rum": "yahudi"}, ("aba_weaver", "urban", "merchant", 6),
                     ["celali_migration", "plague", "corsairs", "debasement", "murad_ban", "crete_war", "bad_harvest"], {}),
    # Second city of the empire, a river port. The Copts keep the id "rum": the rules treat them alike and the
    # screens call them Copts. Celali bands and the corsairs' raids on the coast never reached it.
    "kahire_1600": ("Kahire", "ottoman", "alexandria", "loncalar", 280000, 1.8, True, {}, ("weaver", "urban", "merchant", 8),
                    ["plague", "debasement", "murad_ban", "crete_war", "bad_harvest"],
                    {"merchant": "Kahire tüccarları", "rum_merchant": "Mağripli tüccarlar", "vakif": "Vakıflar"}),
    "venice_1600": ("Venedik", "venetian", "venice", "arsenale", 300000, 1.4, True, {"muslim": "frenk", "rum": "frenk"}, ("shipyard", "urban", "state", 4),
                    ["plague", "corsairs", "bad_harvest"], {"state": "Signoria hazinesi", "vakif": "Scuole Grandi", "tax_farmer": "Dazio kiracısı"}),
    "amsterdam_1600": ("Amsterdam", "dutch", "amsterdam", "loncalar", 300000, 1.3, True, {"muslim": "frenk", "rum": "frenk"}, ("weaver", "urban", "merchant", 6),
                       ["plague", "corsairs", "bad_harvest"], {"state": "Stad hazinesi", "vakif": "Diakonie", "tax_farmer": "Pachter"}),
    "london_1600": ("Londra", "english", "london", "loncalar", 320000, 1.9, True, {"muslim": "frenk", "rum": "frenk", "ermeni": "frenk"}, ("shepherd", "rural", "merchant", 10),
                    ["plague", "corsairs", "bad_harvest"], {"state": "Şehir sandığı (Chamber)", "merchant": "Londra tüccarları", "frenk": "Merchant Adventurers", "rum_merchant": "Levant Kumpanyası", "armenian": "Valon ve Fransız tüccarlar",
                                                            "vakif": "Hastaneler ve kiliseler", "tax_farmer": "Gümrük kiracısı"}),
    "lisbon_1600": ("Lizbon", "portuguese", "lisbon", "mesteres", 300000, 1.4, True, {"muslim": "frenk", "rum": "frenk", "ermeni": "frenk"}, ("soapworks", "urban", "merchant", 6),
                    ["plague", "corsairs", "bad_harvest"], {"state": "Senado kasası", "merchant": "Lizbon tüccarları", "frenk": "Alman ve Flaman tüccarlar", "rum_merchant": "Hindistan ve Brezilya sözleşmecileri", "armenian": "Cenevizli ve Floransalı bankerler",
                                                            "vakif": "Misericórdia ve hastaneler", "tax_farmer": "Alfândega kiracısı"}),
    "seville_1600": ("Sevilla", "castilian", "seville", "gremios", 310000, 1.5, True, {"muslim": "frenk", "rum": "frenk", "ermeni": "frenk"}, ("silk_workshop", "urban", "merchant", 6),
                     ["plague", "corsairs", "bad_harvest"], {"state": "Cabildo sandığı", "merchant": "Sevilla tüccarları", "frenk": "Flaman ve Fransız tüccarlar", "rum_merchant": "Consulado de cargadores", "armenian": "Cenevizli bankerler",
                                                             "vakif": "Katedral ve hastaneler", "tax_farmer": "Almojarifazgo kiracısı"}),
    # A river port far from the sea: the barges and the landing places stay, the corsairs do not come.
    "paris_1600": ("Paris", "french", "marseille", "metiers", 320000, 2.0, True, {"muslim": "frenk", "rum": "frenk", "ermeni": "frenk"}, ("carpet_weaver", "urban", "merchant", 4),
                   ["plague", "bad_harvest"], {"state": "Hôtel de Ville sandığı", "merchant": "Paris tüccarları", "frenk": "Flaman ve Alman tüccarlar", "rum_merchant": "Altı Lonca", "armenian": "İtalyan bankerler",
                                               "vakif": "Hôtel-Dieu ve manastırlar", "tax_farmer": "Beş büyük çiftlik kiracısı"}),
    "isfahan_1600": ("İsfahan", "safavid", "persia", "esnaf", 280000, 1.5, False, {"rum": "ermeni"}, ("carpet_weaver", "urban", "merchant", 6),
                     ["plague", "bad_harvest"], {"state": "Hassa hazinesi", "vakif": "Vakıflar", "tax_farmer": "Mültezim"}),
    # A river city a month's march from the sea: the boats and the landing places stay, the corsairs do not come.
    "agra_1600": ("Agra", "mughal", "india", "karhane", 340000, 2.1, True, {"rum": "ermeni"}, ("carpet_weaver", "urban", "state", 4),
                  ["plague", "bad_harvest"], {"state": "Şehir hazinesi", "merchant": "Agra mahajanları", "rum_merchant": "Khatri tüccarlar", "frenk": "Avrupalı tüccarlar", "armenian": "Ermeni ve İranlı tüccarlar",
                                              "vakif": "Sadr'ın vakıfları", "tax_farmer": "İltizam sahibi"}),
    # The end of the Grand Canal. "frenk" stands for the Chinese here and "muslim" for the Hui of Ox Street (Religion.cs).
    "beijing_1600": ("Pekin", "chinese", "china", "puhang", 360000, 2.3, True, {"muslim": "frenk", "ermeni": "frenk", "yahudi": "frenk", "rum": "muslim"}, ("silk_workshop", "urban", "state", 4),
                     ["plague", "bad_harvest"], {"state": "Shuntian yamen hazinesi", "merchant": "Pekin tüccarları", "frenk": "Huizhou tüccarları", "rum_merchant": "Shanxi bankerleri", "armenian": "Kanton ve Fujian tüccarları",
                                                 "vakif": "Tapınaklar ve hayır evleri", "tax_farmer": "Vergi hadımları"}),
    # The castle town at the mouth of the Yodo. "frenk" stands for the Japanese here (Religion.cs). The pirates of the
    # Inland Sea were put down in 1588, so there are no corsairs.
    "osaka_1600": ("Osaka", "japanese", "japan", "shokunin", 340000, 1.8, True, {"muslim": "frenk", "ermeni": "frenk", "yahudi": "frenk", "rum": "frenk"}, ("weaver", "urban", "merchant", 6),
                   ["plague", "bad_harvest"], {"state": "Osaka şehir hazinesi", "merchant": "Senba tüccarları", "frenk": "Kyoto tüccarları", "rum_merchant": "Sakai tüccarları", "armenian": "Hakata ve Nagasaki tüccarları",
                                               "vakif": "Tapınaklar ve mabetler", "tax_farmer": "Irmak gümrüğü kiracısı"}),
    # A fortress of the Estado da Índia with a far larger Asian town at its gates. "frenk" stands for the Christians, the
    # settlers and the baptised, and "muslim" for everybody else: Malays, Javanese and, for want of an id, the Tamil Hindus.
    # Some 7,400 Christians were counted about 1600 (Thomaz); no count of the whole town is known, so the share is an assumption.
    "malacca_1600": ("Malakka", "portuguese", "malacca", "jaus", 270000, .9, True, {"rum": "frenk", "ermeni": "muslim", "yahudi": "frenk"}, ("shipyard", "urban", "state", 3),
                     ["plague", "corsairs", "bad_harvest"], {"state": "Kale kasası (feitoria)", "merchant": "Malakka casadoları", "frenk": "Kaptanın ortakları", "rum_merchant": "Keling tüccarlar", "armenian": "Çinli tüccarlar",
                                                             "vakif": "Misericórdia ve tarikatlar", "tax_farmer": "Gümrük kiracısı"}),
    # Morga (1609): some six hundred houses inside the wall and more outside, thirty to forty junks from China a year, three in the
    # hundred on what they land. "frenk" stands for the baptised, Tagalogs and Spaniards, and "muslim" for the Chinese who are not:
    # over 20,000 people about 1600, more than all others in the town. Nobody counted the whole town, so size and shares are assumptions.
    "manila_1600": ("Manila", "castilian", "manila", "sangley", 290000, 1.2, True, {"muslim": "frenk", "rum": "muslim", "ermeni": "muslim", "yahudi": "frenk"}, ("shipyard", "urban", "state", 4),
                    ["plague", "corsairs", "bad_harvest"], {"state": "Kraliyet kasası (Real Hacienda)", "merchant": "Manila vecinoları", "frenk": "Meksikalı tüccarlar", "rum_merchant": "Parián tüccarları", "armenian": "Fujianlı cunk kaptanları",
                                                            "vakif": "Misericordia ve tarikatlar", "tax_farmer": "Parián alcaydesi"}),
    # Nine years under the sultan of Morocco. Nobody counted the town: Mauny puts it at some 25,000 people in the sixteenth century,
    # Saad at up to 50,000; after the sack, the hunger and the deportations of 1594 the lower number is assumed. "muslim" stands for
    # everybody here, and "frenk" for nobody. No corsairs: the raiders of the desert are the Tuareg of the event texts.
    "timbuktu_1600": ("Timbuktu", "moroccan", "timbuktu", "hayyat", 270000, .85, True, {"rum": "muslim", "ermeni": "muslim", "yahudi": "muslim", "frenk": "muslim"}, ("weaver", "urban", "merchant", 6),
                      ["plague", "bad_harvest"], {"state": "Paşa'nın hazinesi", "merchant": "Timbuktu tüccarları", "frenk": "Fas'ın kervan ortakları", "rum_merchant": "Gadamesli tüccarlar", "armenian": "Djenné'nin Wangara tüccarları",
                                                  "vakif": "Camiler ve vakıflar", "tax_farmer": "Kabara gümrükçüsü"}),
    # Vázquez de Espinosa gave the city of the 1610s 15,000 Spaniards, 80,000 Indians and 50,000 Blacks and mulattos; Boyer finds that too
    # high, and de la Maza some 50,000 people in all. A size like that of Seville is assumed. Everybody is baptised, so "frenk" stands for
    # all of them. The canoes make the city a port; the sea is two weeks away, so there are no corsairs.
    "mexico_1600": ("Meksiko", "castilian", "mexico", "agremiados", 310000, 1.5, True, {"muslim": "frenk", "rum": "frenk", "ermeni": "frenk", "yahudi": "frenk"}, ("silk_workshop", "urban", "merchant", 6),
                    ["plague", "bad_harvest"], {"state": "Şehir sandığı (propios)", "merchant": "Meksiko tüccarları", "frenk": "Sevilla filosunun acenteleri", "rum_merchant": "Gümüş tüccarları", "armenian": "Manila kalyonunun ortakları",
                                                "vakif": "Manastırlar ve hastaneler", "tax_farmer": "Alcabala kiracısı"}),
    "surat_1600": ("Surat", "mughal", "india", "dokumaci", 260000, 1.4, True, {"rum": "ermeni"}, ("weaver", "urban", "merchant", 8),
                   ["plague", "corsairs", "bad_harvest"], {"state": "Mütesellim hazinesi", "vakif": "Vakıflar", "tax_farmer": "Mültezim"}),
}

def caravan(id, name, owner, millet, capacity, delay, prices, exports, imports, via=(), markup=0.0):
    return {"id": id, "name": name, "owner_id": owner, "millet": millet, "sea": False, "indirect": bool(via),
            "capacity": capacity, "freight": 0.08, "corsair_risk": 0.02, "prices": prices, "export_goods": exports,
            "import_goods": imports, "delay_weeks": delay, "intermediaries": list(via), "markup": markup, "opens_year": 1600}

def isfahan_routes(inherited):
    """INT-29: Isfahan trades by caravan without a sea port. İzmir's Indian and Chinese routes ran
    through Alexandria and Cairo; from Isfahan they go overland (Kandahar, Bukhara), Africa is dropped,
    and the westward silk road to Tabriz and İzmir is added. Prices are scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    india = keep["india"]
    india.update(intermediaries=["kandahar"], markup=0.05, delay_weeks=10, corsair_risk=0.02,
                 prices={"broadcloth": 50, "coffee": 27.5, "carpet": 63, "hint_cloth": 21, "indigo": 16, "spices": 22},
                 export_goods=["broadcloth", "carpet"])
    china = keep["china"]
    china.update(intermediaries=["bukhara"], markup=0.1, delay_weeks=20, corsair_risk=0.02)
    west = caravan("izmir", "Tebriz ve İzmir kervanı", "armenian", "ermeni", 30, 6,
                   {"carpet": 66, "silk_cloth": 58, "broadcloth": 30, "glass": 26, "paper": 11},
                   ["carpet", "silk_cloth"], ["broadcloth", "glass", "paper"])
    return [india, china, west]

def kahire_routes(inherited):
    """Cairo lives by passing goods on: rice and sugar come down the Nile, coffee, cloth and spices come up the
    Red Sea, gold and ivory with the caravans of Sennar and Darfur, and all of it goes north through Alexandria
    and Damietta. Egypt has no forests, so timber is bought. Prices are scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    keep["istanbul"].update(capacity=80, corsair_risk=0.05,
        prices={"wheat": 8, "barley": 5, "olive_oil": 16, "rice": 12.5, "sugar": 30, "coffee": 27, "spices": 35, "hint_cloth": 33,
                "timber": 8, "iron": 13, "copperware": 20, "gunpowder": 24},
        export_goods=["wheat", "barley", "olive_oil", "rice", "sugar", "coffee", "spices", "hint_cloth"],
        import_goods=["timber", "iron", "copperware", "gunpowder"])
    keep["venice"].update(capacity=40,
        prices={"spices": 37, "sugar": 31, "indigo": 28, "cotton": 14, "raw_hides": 12, "glass": 28, "paper": 12, "silk_cloth": 32},
        export_goods=["spices", "sugar", "indigo", "cotton", "raw_hides"], import_goods=["glass", "paper", "silk_cloth"])
    keep["marseille"].update(capacity=25,
        prices={"spices": 36, "indigo": 27, "raw_hides": 12, "cotton_yarn": 16.25, "broadcloth": 32, "paper": 12, "dye": 16},
        export_goods=["spices", "indigo", "raw_hides", "cotton_yarn"], import_goods=["broadcloth", "paper", "dye"])
    keep["india"].update(name="Cidde, Yemen ve Hindistan", capacity=30, corsair_risk=0.03, delay_weeks=10, intermediaries=["jeddah"], markup=0.05,
        prices={"broadcloth": 50, "copperware": 32, "glass": 43, "coffee": 16, "hint_cloth": 20, "indigo": 15.5, "spices": 21},
        export_goods=["broadcloth", "copperware", "glass"], import_goods=["coffee", "hint_cloth", "indigo", "spices"])
    keep["china"].update(intermediaries=["jeddah", "india"], markup=0.2)
    keep["sub_saharan"].update(name="Sennar ve Darfur kervanı", capacity=15, delay_weeks=12, intermediaries=["asyut"], markup=0.05,
        prices={"cloth": 375, "copperware": 31.25, "glass": 43.75, "gold": 80, "ivory": 42})
    keep["north_africa"].update(
        prices={"hint_cloth": 34, "coffee": 27, "spices": 35, "cloth": 375, "raw_hides": 7.2, "olive_oil": 12},
        export_goods=["hint_cloth", "coffee", "spices", "cloth"], import_goods=["raw_hides", "olive_oil"])
    nile = caravan("nile", "Nil boyu", "merchant", "muslim", 80, 1,
                   {"soap": 22, "tools": 24, "footwear": 24, "rice": 6.5, "sugar": 17, "wheat": 5.2, "cotton": 8},
                   ["soap", "tools", "footwear"], ["rice", "sugar", "wheat", "cotton"])
    return [nile, *(keep[i] for i in ("istanbul", "venice", "marseille", "india", "china", "north_africa", "sub_saharan"))]

def london_routes(inherited):
    """London sells cloth. Most of it goes the short way to the Low Countries, the rest with the chartered companies:
    Levant to Istanbul, East India from 1601, Guinea from 1618. The Mediterranean sends oil, currants and silk back.
    No oil is pressed on the Thames, so it comes by ship. Prices are scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    keep["amsterdam"].update(name="Middelburg ve Amsterdam", capacity=80, opens_year=1600, corsair_risk=0.03,
        prices={"broadcloth": 48, "leather": 19, "tools": 24, "wheat": 7, "timber": 8, "hemp": 6.5, "dye": 15, "paper": 11, "iron": 13, "spices": 27, "olive_oil": 14},
        export_goods=["broadcloth", "leather", "tools"], import_goods=["wheat", "timber", "hemp", "dye", "paper", "iron", "olive_oil"])
    keep["marseille"].update(name="Bordeaux ve La Rochelle", capacity=50,
        prices={"broadcloth": 47, "leather": 19, "fish": 14, "wine": 10, "salt": 2.8, "paper": 11.5, "olive_oil": 13.5},
        export_goods=["broadcloth", "leather", "fish"], import_goods=["wine", "salt", "paper", "olive_oil"])
    keep["venice"].update(name="Livorno ve Venedik", capacity=60, delay_weeks=5, corsair_risk=0.08,
        prices={"broadcloth": 50, "fish": 15, "leather": 19.5, "olive_oil": 11, "raisins": 13, "silk_cloth": 32, "glass": 27},
        export_goods=["broadcloth", "fish", "leather"], import_goods=["olive_oil", "raisins", "silk_cloth", "glass"])
    keep["istanbul"].update(name="Levant Kumpanyası", capacity=40, delay_weeks=8, corsair_risk=0.08,
        prices={"broadcloth": 54, "tools": 26, "raw_silk": 23, "cotton": 7.5, "cotton_yarn": 12, "raisins": 13, "carpet": 34},
        export_goods=["broadcloth", "tools"], import_goods=["raw_silk", "cotton", "cotton_yarn", "raisins", "carpet"])
    keep["india"].update(name="Doğu Hindistan Kumpanyası", sea=True, indirect=False, intermediaries=[], markup=0, opens_year=1601, capacity=15, delay_weeks=40,
        corsair_risk=0.1, prices={"broadcloth": 46, "iron": 19, "spices": 15, "indigo": 13, "hint_cloth": 17},
        export_goods=["broadcloth", "iron"], import_goods=["spices", "indigo", "hint_cloth"])
    keep["north_africa"].update(name="Berberi kıyısı ve Fas",
        prices={"broadcloth": 47, "tools": 25, "sugar": 18, "raw_hides": 7.2},
        export_goods=["broadcloth", "tools"], import_goods=["sugar", "raw_hides"])
    keep["sub_saharan"].update(name="Gine kıyısı", sea=True, indirect=False, intermediaries=[], markup=0, opens_year=1618, delay_weeks=16, corsair_risk=0.08,
        prices={"cloth": 375, "copperware": 31.25, "glass": 43.75, "gold": 80, "ivory": 42})
    routes = [keep[i] for i in ("amsterdam", "marseille", "venice", "istanbul", "india", "north_africa", "sub_saharan")]
    for key in ("closed_from", "closed_through"):   # the war over Crete closed Venice to the Ottomans, not to London
        keep["venice"].pop(key, None)
    return routes

def lisbon_routes(inherited):
    """Lisbon lives by two fleets: the carracks of India bring pepper once a year, the caravels of Brazil bring sugar all
    summer. Both go on to the north for grain, timber and cloth. England opens with the peace of 1604. Prices are
    scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    keep["amsterdam"].update(name="Hamburg ve Felemenk", capacity=60, opens_year=1600, delay_weeks=3, corsair_risk=0.04,
        prices={"salt": 5.2, "olive_oil": 19, "sugar": 31, "spices": 37, "soap": 21, "wheat": 7, "timber": 8.5, "hemp": 6.8, "sailcloth": 17, "iron": 13.5, "copperware": 21, "broadcloth": 34},
        export_goods=["salt", "olive_oil", "sugar", "spices", "soap"], import_goods=["wheat", "timber", "hemp", "sailcloth", "iron", "copperware", "broadcloth"])
    keep["london"].update(name="Londra ve Bristol", capacity=40, opens_year=1604, delay_weeks=2,
        prices={"salt": 5, "olive_oil": 18.5, "wine": 17.5, "sugar": 30.5, "broadcloth": 32, "fish": 10, "iron": 14, "tools": 17.5},
        export_goods=["salt", "olive_oil", "wine", "sugar"], import_goods=["broadcloth", "fish", "iron", "tools"])
    keep["marseille"].update(name="Bretanya ve Rouen", capacity=40, delay_weeks=2,
        prices={"salt": 5, "olive_oil": 18.5, "spices": 36, "sugar": 30.5, "wheat": 7.2, "paper": 12, "sailcloth": 17.5},
        export_goods=["salt", "olive_oil", "spices", "sugar"], import_goods=["wheat", "paper", "sailcloth"])
    keep["venice"].update(name="Cenova, Livorno ve Venedik", capacity=30, delay_weeks=4, corsair_risk=0.08,
        prices={"sugar": 31, "spices": 36, "raw_hides": 11.5, "indigo": 27, "silk_cloth": 32, "glass": 28, "paper": 12},
        export_goods=["sugar", "spices", "raw_hides", "indigo"], import_goods=["silk_cloth", "glass", "paper"])
    keep["india"].update(name="Carreira da Índia", sea=True, indirect=False, intermediaries=[], markup=0, capacity=25, delay_weeks=40, corsair_risk=0.12,
        prices={"copperware": 31, "wine": 18, "olive_oil": 19, "spices": 14, "indigo": 13, "hint_cloth": 17},
        export_goods=["copperware", "wine", "olive_oil"], import_goods=["spices", "indigo", "hint_cloth"])
    keep["china"].update(name="Makao", sea=True, intermediaries=["india"], markup=0.1, delay_weeks=60,
        prices={"porcelain": 40, "raw_silk": 20}, import_goods=["porcelain", "raw_silk"])
    keep["north_africa"].update(name="Ceuta, Tanca ve Fas",
        prices={"cloth": 375, "tools": 25, "gunpowder": 37.5, "wheat": 5.4, "raw_hides": 7.2, "beeswax": 11},
        export_goods=["cloth", "tools", "gunpowder"], import_goods=["wheat", "raw_hides", "beeswax"])
    keep["sub_saharan"].update(name="Gine, São Tomé ve Angola", sea=True, indirect=False, intermediaries=[], markup=0, delay_weeks=14, corsair_risk=0.06,
        prices={"cloth": 375, "copperware": 31.25, "wine": 18, "gold": 80, "ivory": 42},
        export_goods=["cloth", "copperware", "wine"], import_goods=["gold", "ivory"])
    brazil = copy.deepcopy(keep["india"])
    brazil.update(id="brazil", name="Bahia ve Pernambuco", owner_id="merchant", capacity=60, delay_weeks=12, corsair_risk=0.06,
        prices={"wine": 18, "olive_oil": 19.5, "flour": 10.5, "cloth": 380, "tools": 26, "sugar": 14, "tobacco": 11, "dye": 12, "raw_hides": 6.8},
        export_goods=["wine", "olive_oil", "flour", "cloth", "tools"], import_goods=["sugar", "tobacco", "dye", "raw_hides"])
    for key in ("closed_from", "closed_through"):   # the war over Crete closed Venice to the Ottomans, not to Lisbon
        keep["venice"].pop(key, None)
    return [brazil, *(keep[i] for i in ("india", "amsterdam", "london", "marseille", "venice", "north_africa", "sub_saharan", "china"))]

def seville_routes(inherited):
    """Seville sells the Indies oil, wine and cloth, much of it bought in Flanders, Genoa and France, and is paid in silver,
    cochineal, indigo, hides and sugar. New Spain and Tierra Firme each have a fleet a year. Silver is money here, not a
    ware, so Tierra Firme sends gold beside it. Manila's silks and porcelain come through Veracruz. England opens with the
    peace of 1604. Prices are scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    keep["amsterdam"].update(name="Anvers ve Hamburg", capacity=50, opens_year=1600, delay_weeks=4, corsair_risk=0.07,
        prices={"olive_oil": 19, "wool": 13, "salt": 5, "indigo": 27, "raw_hides": 11.5, "timber": 8.5, "hemp": 6.8, "sailcloth": 17, "copperware": 21, "broadcloth": 34, "wheat": 7.2},
        export_goods=["olive_oil", "wool", "salt", "indigo", "raw_hides"], import_goods=["timber", "hemp", "sailcloth", "copperware", "broadcloth", "wheat"])
    keep["london"].update(name="Londra ve Bristol", capacity=30, opens_year=1604, delay_weeks=3,
        prices={"olive_oil": 18.5, "wine": 17.5, "raisins": 22, "dye": 24, "broadcloth": 32, "fish": 10, "iron": 14},
        export_goods=["olive_oil", "wine", "raisins", "dye"], import_goods=["broadcloth", "fish", "iron"])
    keep["marseille"].update(name="Rouen ve Saint-Malo", capacity=45, delay_weeks=3,
        prices={"olive_oil": 18.5, "wool": 13, "indigo": 27, "raw_hides": 11.5, "sailcloth": 17, "paper": 12, "wheat": 7.2},
        export_goods=["olive_oil", "wool", "indigo", "raw_hides"], import_goods=["sailcloth", "paper", "wheat"])
    keep["venice"].update(name="Cenova ve Livorno", capacity=40, delay_weeks=3, corsair_risk=0.07,
        prices={"wool": 13, "indigo": 27, "dye": 25, "raw_hides": 11.5, "silk_cloth": 33, "paper": 12, "glass": 28},
        export_goods=["wool", "indigo", "dye", "raw_hides"], import_goods=["silk_cloth", "paper", "glass"])
    keep["north_africa"].update(name="Larache ve Fas", capacity=25,
        prices={"cloth": 375, "tools": 25, "wheat": 5.4, "raw_hides": 7.2, "beeswax": 11},
        export_goods=["cloth", "tools"], import_goods=["wheat", "raw_hides", "beeswax"])
    mexico, main = copy.deepcopy(keep["india"]), copy.deepcopy(keep["india"])
    mexico.update(id="new_spain", name="Yeni İspanya filosu (Veracruz)", owner_id="rum_merchant", sea=True, indirect=False, intermediaries=[], markup=0, capacity=50, delay_weeks=22, corsair_risk=0.05,
        prices={"wine": 19, "olive_oil": 20.5, "cloth": 390, "silk_cloth": 54, "paper": 20, "iron": 22, "dye": 11, "indigo": 13, "raw_hides": 6.4, "sugar": 17},
        export_goods=["wine", "olive_oil", "cloth", "silk_cloth", "paper", "iron"], import_goods=["dye", "indigo", "raw_hides", "sugar"])
    main.update(id="tierra_firme", name="Tierra Firme kalyonları (Portobelo)", owner_id="rum_merchant", sea=True, indirect=False, intermediaries=[], markup=0, capacity=40, delay_weeks=24, corsair_risk=0.08,
        prices={"wine": 19.5, "olive_oil": 21, "cloth": 395, "tools": 27, "soap": 24, "gold": 78, "tobacco": 11, "raw_hides": 6.6},
        export_goods=["wine", "olive_oil", "cloth", "tools", "soap"], import_goods=["gold", "tobacco", "raw_hides"])
    keep["china"].update(name="Manila kalyonu", sea=True, intermediaries=["new_spain"], markup=0.15, delay_weeks=60,
        prices={"porcelain": 41, "raw_silk": 20}, import_goods=["porcelain", "raw_silk"])
    for key in ("closed_from", "closed_through"):   # the war over Crete closed Venice to the Ottomans, not to Seville
        keep["venice"].pop(key, None)
    return [mexico, main, *(keep[i] for i in ("amsterdam", "london", "marseille", "venice", "north_africa", "china"))]

def paris_routes(inherited):
    """Paris eats what the rivers bring: grain from Beauce, Brie and the Soissonnais, wine from Burgundy, wood from the
    Morvan. It pays with finished work: cloth, books, fine leather, tools. Abroad its goods go down to Rouen for the
    Low Countries, England and Spain, over the Alps by Lyon to Milan and Venice, and down the Rhône to the ships of Marseille. The
    furs of Canada come from 1608. The peace of Vervins (1598) had opened Spain and Flanders again. Prices are
    scenario assumptions."""
    keep = {r["id"]: r for r in inherited}
    seine = caravan("seine", "Seine, Marne ve Yonne tekneleri", "merchant", "frenk", 90, 1,
                    {"cloth": 370, "tools": 24, "footwear": 22, "candles": 12.5, "wheat": 5.1, "wine": 10, "timber": 7.6, "charcoal": 3.8, "cheese": 9, "raw_hides": 7},
                    ["cloth", "tools", "footwear", "candles"], ["wheat", "wine", "timber", "charcoal", "cheese", "raw_hides"])
    keep["amsterdam"].update(name="Anvers ve Amsterdam", capacity=45, opens_year=1600, delay_weeks=2, corsair_risk=0.03,
        prices={"wine": 17.5, "leather": 20, "silk_cloth": 49, "cloth": 372, "spices": 27, "broadcloth": 34, "fish": 9.5, "dye": 15, "copperware": 21},
        export_goods=["wine", "leather", "silk_cloth", "cloth"], import_goods=["spices", "broadcloth", "fish", "dye", "copperware"])
    keep["london"].update(name="Londra", capacity=30, delay_weeks=2, corsair_risk=0.04,
        prices={"wine": 17.5, "silk_cloth": 49, "carpet": 56, "broadcloth": 32, "iron": 14, "wool": 8.5},
        export_goods=["wine", "silk_cloth", "carpet"], import_goods=["broadcloth", "iron", "wool"])
    keep["venice"].update(name="Lyon, Milano ve Venedik", sea=False, capacity=30, delay_weeks=5, corsair_risk=0.02,
        prices={"cloth": 375, "leather": 20, "tools": 25, "raw_silk": 24, "silk_cloth": 34, "glass": 28, "rice": 8},
        export_goods=["cloth", "leather", "tools"], import_goods=["raw_silk", "silk_cloth", "glass", "rice"])
    spain = copy.deepcopy(keep["amsterdam"])
    spain.update(id="seville", name="Rouen üzerinden İspanya", capacity=35, delay_weeks=5, corsair_risk=0.07,
        prices={"cloth": 385, "tools": 26, "footwear": 23, "carpet": 57, "wool": 8, "olive_oil": 11.5, "indigo": 16, "soap": 14},
        export_goods=["cloth", "tools", "footwear", "carpet"], import_goods=["wool", "olive_oil", "indigo", "soap"])
    keep["istanbul"].update(name="Marsilya ve Levant", owner_id="frenk", sea=False, capacity=25, delay_weeks=8, corsair_risk=0.04,
        prices={"cloth": 380, "tools": 26, "raw_silk": 23.5, "cotton": 7.8, "carpet": 35, "spices": 26},
        export_goods=["cloth", "tools"], import_goods=["raw_silk", "cotton", "carpet", "spices"])
    canada = copy.deepcopy(keep["amsterdam"])
    canada.update(id="new_france", name="Québec ve Saint-Laurent", owner_id="rum_merchant", capacity=20, opens_year=1608, delay_weeks=14, corsair_risk=0.07,
        prices={"copperware": 32, "tools": 27, "cloth": 385, "raw_hides": 5.8, "fish": 8},
        export_goods=["copperware", "tools", "cloth"], import_goods=["raw_hides", "fish"])
    for key in ("closed_from", "closed_through"):   # the war over Crete closed Venice to the Ottomans, not to Paris
        keep["venice"].pop(key, None)
    return [seine, keep["amsterdam"], keep["london"], keep["venice"], spain, keep["istanbul"], canada]

def agra_routes(inherited):
    """Agra lies where the roads of Hindustan cross. The Yamuna and the ox carts of the Doab bring wheat, rice, sugar and
    cotton, the caravans of Ajmer the salt of Sambhar and the copper and wool of Rajputana. Its own indigo, carpets and
    sugar go six weeks overland to the ships of Surat, which send back broadcloth, spices and porcelain. Burhanpur opens
    the Deccan, Lahore the roads to Kandahar and Persia and over Kabul to Bukhara. Pelsaert (1626) names the goods; the
    prices are scenario assumptions."""
    persia = next(r for r in inherited if r["id"] == "persia")
    def road(id, name, owner, millet, capacity, delay, prices, exports, risk):
        r = copy.deepcopy(persia)
        r.update(id=id, name=name, owner_id=owner, millet=millet, sea=False, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        return r
    return [
        road("yamuna", "Yamuna kayıkları ve Doab arabaları", "merchant", "muslim", 90, 2,
             {"cloth": 370, "tools": 24, "footwear": 22, "copperware": 30, "wheat": 5.0, "rice": 6.5, "sugar": 16, "cotton": 7.6, "raw_silk": 23, "timber": 7.8, "charcoal": 3.8},
             ["cloth", "tools", "footwear", "copperware"], .02),
        road("ajmer", "Ajmer ve Sambhar kervanı", "merchant", "muslim", 45, 3,
             {"wheat": 7.1, "rice": 12.4, "sugar": 30, "hint_cloth": 34, "salt": 2.6, "wool": 7.4, "raw_hides": 6.8, "opium": 14, "tools": 25},
             ["wheat", "rice", "sugar", "hint_cloth", "tools"], .03),
        road("surat", "Surat yolu", "rum_merchant", "muslim", 45, 6,
             {"indigo": 28, "carpet": 58, "sugar": 31, "hint_cloth": 35, "dye": 25, "broadcloth": 31, "spices": 22, "coffee": 16.5, "ivory": 42, "glass": 27, "porcelain": 44, "copperware": 19},
             ["indigo", "carpet", "sugar", "hint_cloth", "dye"], .04),
        road("deccan", "Burhanpur ve Dekken yolu", "rum_merchant", "muslim", 35, 5,
             {"carpet": 57, "wheat": 7.3, "indigo": 27, "leather": 20, "spices": 21.5, "iron": 11.5, "cotton_yarn": 12, "gold": 79},
             ["carpet", "wheat", "indigo", "leather"], .05),
        road("persia", "Lahor, Kandehar ve İran", "armenian", "ermeni", 30, 10,
             {"hint_cloth": 36, "indigo": 29, "sugar": 32, "cloth": 380, "raw_silk": 23, "madder": 8.6, "raisins": 13, "wine": 10.5},
             ["hint_cloth", "indigo", "sugar", "cloth"], .04),
        road("bukhara", "Kâbil ve Buhara", "armenian", "ermeni", 25, 12,
             {"hint_cloth": 36, "spices": 38, "indigo": 29, "copperware": 31, "paper": 10.8, "raw_hides": 6.6, "honey": 10, "beeswax": 10.5},
             ["hint_cloth", "spices", "indigo", "copperware"], .05),
    ]

def beijing_routes(inherited):
    """Beijing grows little of what it eats. Every year the tribute boats bring four million shi of rice up the Grand
    Canal, and between the sacks lie the silk, cotton cloth, porcelain and tea of the south. Linqing and Shandong send
    wheat, cotton and bricks, Shanxi its iron and salt. At Zhangjiakou the Mongols sell hides, wool and
    sheep for cloth and tea, as they may since the peace of 1571. Furs and paper come from Liaodong and Korea until the
    Manchus take Liaodong in 1621; the road opens again with the new dynasty. The foreign wares of Macau come last and
    from furthest away. "coffee" is tea here (Names.cs). Prices are scenario assumptions."""
    pattern = next(r for r in inherited if not r["sea"])
    def road(id, name, owner, capacity, delay, prices, exports, risk, millet="frenk"):
        r = copy.deepcopy(pattern)
        for key in ("closed_from", "closed_through"):
            r.pop(key, None)
        r.update(id=id, name=name, owner_id=owner, millet=millet, sea=False, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        return r
    korea = road("korea", "Shanhai geçidi, Liaodong ve Kore", "merchant", 30, 6,
                 {"silk_cloth": 51, "porcelain": 76, "cloth": 380, "paper": 11, "raw_hides": 6.6, "honey": 10.5, "timber": 7.8, "gold": 79},
                 ["silk_cloth", "porcelain", "cloth"], .05)
    korea["closed_from"], korea["closed_through"] = 1621, 1643
    return [
        road("jiangnan", "Büyük Kanal ve Jiangnan", "frenk", 90, 8,
             {"cotton": 13, "leather": 20.5, "aba": 34, "raw_hides": 11.6, "rice": 6.6, "silk_cloth": 31, "raw_silk": 23, "porcelain": 42, "sugar": 19, "coffee": 16, "paper": 11, "timber": 7.8, "dye": 15},
             ["cotton", "leather", "aba", "raw_hides"], .02),
        road("linqing", "Linqing ve Shandong", "merchant", 60, 3,
             {"tools": 25, "copperware": 31, "footwear": 23, "wheat": 5.0, "millet": 3.2, "cotton": 7.7, "sesame": 7, "bricks": 6.2},
             ["tools", "copperware", "footwear"], .02),
        road("shanxi", "Shanxi demir ve tuz yolu", "rum_merchant", 45, 4,
             {"cloth": 374, "sugar": 31, "paper": 19, "iron": 12.2, "salt": 3, "charcoal": 3.8, "wool": 7.8},
             ["cloth", "sugar", "paper"], .02),
        road("mongols", "Zhangjiakou at pazarı", "rum_merchant", 40, 2,
             {"cloth": 384, "silk_cloth": 52, "tools": 26, "coffee": 28, "wool": 7.3, "raw_hides": 6.5, "sheep": 16.5, "tallow": 7.6},
             ["cloth", "silk_cloth", "tools", "coffee"], .04, "muslim"),
        korea,
        road("macao", "Kanton ve Macau", "armenian", 25, 14,
             {"raw_silk": 39, "copperware": 32, "carpet": 58, "spices": 22.5, "glass": 26.5, "ivory": 42, "broadcloth": 31},
             ["raw_silk", "copperware", "carpet"], .04),
    ]

def osaka_routes(inherited):
    """Everything in western Japan runs down to Osaka. The Inland Sea brings rice, salt, timber and the iron of Chugoku,
    the Yodo ties the town to Kyoto, and the rice of the northern coast comes over Tsuruga and Lake Biwa. At Nagasaki lie
    the Portuguese ship from Macau and the Chinese junks with raw silk, sugar and hides; the Ryukyus send sugar. The
    licensed ships to Siam sailed until the ban of 1635. The first freighters for Edo were hired in 1619; they carry
    cloth, lamp oil and sake east. "olive_oil" is lamp oil and "coffee" tea here (Names.cs). Prices are scenario
    assumptions."""
    pattern = next(r for r in inherited if r["sea"] and "closed_from" not in r)
    def way(id, name, owner, sea, capacity, delay, prices, exports, risk, opens=1600):
        r = copy.deepcopy(pattern)
        r.update(id=id, name=name, owner_id=owner, millet="frenk", sea=sea, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=opens)
        return r
    siam = way("siam", "Siyam'a mühürlü gemiler", "rum_merchant", True, 20, 24,
               {"copperware": 32, "tools": 26, "paper": 20, "raw_hides": 6.2, "dye": 13, "timber": 7.8, "spices": 21, "ivory": 42},
               ["copperware", "tools", "paper"], .1)
    siam["closed_from"], siam["closed_through"] = 1636, 1700
    return [
        way("setouchi", "İç Deniz (Setouchi)", "merchant", True, 90, 2,
            {"cloth": 370, "tools": 24, "footwear": 22, "copperware": 30, "rice": 6.6, "salt": 2.6, "timber": 7.6, "iron": 12, "cotton": 7.7, "charcoal": 3.8, "paper": 11.5},
            ["cloth", "tools", "footwear", "copperware"], .02),
        way("kinai", "Yodo ırmağı ve Kyoto", "frenk", False, 70, 1,
            {"cotton": 12.5, "raw_silk": 38, "leather": 20, "salt": 5, "fish": 15, "silk_cloth": 32, "coffee": 16, "copperware": 19.5, "wheat": 5.1, "sesame": 7},
            ["cotton", "raw_silk", "leather", "salt", "fish"], .01),
        way("hokuriku", "Kuzey kıyısı, Tsuruga ve Biwa Gölü", "merchant", False, 45, 5,
            {"cloth": 380, "salt": 5.2, "sugar": 31, "tools": 25, "rice": 6.5, "fish": 9, "timber": 7.8, "hemp": 6.4},
            ["cloth", "salt", "sugar", "tools"], .02),
        way("kyushu", "Nagasaki ve Hakata", "armenian", True, 45, 4,
            {"copperware": 31, "tools": 25, "wheat": 7.2, "cloth": 378, "raw_silk": 23, "sugar": 18, "raw_hides": 6.8, "spices": 22.5, "broadcloth": 31, "glass": 27},
            ["copperware", "tools", "wheat", "cloth"], .03),
        way("ryukyu", "Satsuma ve Ryukyu adaları", "armenian", True, 25, 6,
            {"tools": 25.5, "cloth": 380, "paper": 19, "sugar": 17, "porcelain": 44, "dye": 14.5},
            ["tools", "cloth", "paper"], .04),
        siam,
        way("edo", "Edo'ya higaki gemileri", "merchant", True, 70, 3,
            {"olive_oil": 19, "cloth": 385, "cotton": 13, "wine": 18, "paper": 19, "soap": 23, "gold": 80, "raw_hides": 7, "fish": 9.5},
            ["olive_oil", "cloth", "cotton", "wine", "paper", "soap"], .04, 1619),
    ]

def malacca_routes(inherited):
    """Almost nothing that Malacca sells was made there. Java feeds the town with rice and salt; the rivers of Johor, Siak
    and Perak send timber, sago and fish. The Tamil coast and, by way of Goa, Gujarat send the cotton cloth that buys cloves,
    nutmeg and pepper in the islands; the ship of Macau brings silk, porcelain and copper, and half of it goes on to Goa.
    After 1605 the cloves came more and more by way of Makassar. Dues were ten in the hundred for the Portuguese and six
    for Hindu and Muslim merchants (Thomaz 1991). "wheat" is sago here (Names.cs). Prices are scenario assumptions."""
    pattern = next(r for r in inherited if r["sea"] and "closed_from" not in r)
    def way(id, name, owner, capacity, delay, prices, exports, risk, millet="frenk"):
        r = copy.deepcopy(pattern)
        r.update(id=id, name=name, owner_id=owner, millet=millet, sea=True, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        return r
    return [
        way("java", "Cava'nın kuzey limanları", "rum_merchant", 90, 4,
            {"hint_cloth": 35, "cloth": 374, "copperware": 31, "tools": 25, "rice": 6.4, "salt": 2.6, "timber": 7.8, "sugar": 18, "spices": 23},
            ["hint_cloth", "cloth", "copperware", "tools"], .05, "muslim"),
        way("johor", "Johor, Siak ve Perak ırmakları", "merchant", 70, 1,
            {"cloth": 372, "hint_cloth": 34, "tools": 24.5, "salt": 5.2, "wheat": 5.0, "timber": 7.4, "fish": 8.8, "charcoal": 3.8, "beeswax": 10.4, "gold": 79},
            ["cloth", "hint_cloth", "tools", "salt"], .05, "muslim"),
        way("coromandel", "Koromandel kıyısı", "rum_merchant", 55, 10,
            {"spices": 37, "copperware": 32, "porcelain": 75, "beeswax": 18, "hint_cloth": 19.5, "cotton": 7.6, "rice": 7.2, "iron": 12.2, "indigo": 15.5},
            ["spices", "copperware", "porcelain", "beeswax"], .05, "muslim"),
        way("moluccas", "Moluk, Banda ve Timor", "frenk", 30, 20,
            {"hint_cloth": 37, "cloth": 385, "rice": 13, "tools": 26.5, "spices": 19.5, "honey": 10, "beeswax": 10.2},
            ["hint_cloth", "cloth", "rice", "tools"], .1),
        way("china", "Makao gemisi", "frenk", 40, 14,
            {"spices": 38, "olive_oil": 19, "cotton": 13, "leather": 20.5, "porcelain": 42, "raw_silk": 22.5, "silk_cloth": 31, "copperware": 18.5, "paper": 11},
            ["spices", "olive_oil", "cotton", "leather"], .07),
        way("siam", "Siyam ve Patani", "armenian", 35, 10,
            {"hint_cloth": 35.5, "copperware": 30, "paper": 19, "rice": 6.6, "raw_hides": 6.3, "dye": 13.5, "timber": 7.8, "ivory": 42},
            ["hint_cloth", "copperware", "paper"], .04, "muslim"),
        way("goa", "Goa ve Gucerat", "merchant", 45, 12,
            {"spices": 38, "porcelain": 76, "raw_silk": 39, "silk_cloth": 51, "sugar": 31, "hint_cloth": 20, "broadcloth": 31, "wine": 10.5, "iron": 12.4, "gunpowder": 23, "glass": 26.5, "opium": 14},
            ["spices", "porcelain", "raw_silk", "silk_cloth", "sugar"], .07),
    ]

def manila_routes(inherited):
    """The galleon takes silk, porcelain, cotton cloth, wax and cloves to Acapulco and brings back silver, and with it wine, oil,
    cloth, leather and cochineal. Fujian sends silk, porcelain, iron, saltpetre, flour and everything else in thirty to forty
    junks (Morga 1609). Japan sent flour, copper and weapons for raw silk, deer hides and dyewood until it broke with Spain in
    1624. The Portuguese came from Macau with goods of India and China; the trade stopped after Portugal broke away in 1640.
    Rice, cotton, abaca, gold and wax come from the islands. "wheat" is millet here (Names.cs), except in the holds of the junks.
    The years 1644 and 1668 for Macau and all prices are scenario assumptions."""
    pattern = next(r for r in inherited if r["sea"] and "closed_from" not in r)
    def way(id, name, owner, capacity, delay, prices, exports, risk, millet="frenk", closed=None):
        r = copy.deepcopy(pattern)
        r.update(id=id, name=name, owner_id=owner, millet=millet, sea=True, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        if closed: r["closed_from"], r["closed_through"] = closed
        return r
    return [
        way("provinces", "Pampanga, Ilocos ve Bisayalar", "merchant", 90, 2,
            {"tools": 24.5, "porcelain": 74, "silk_cloth": 47, "salt": 5.0, "rice": 5.6, "cotton": 7.4, "timber": 7.0, "hemp": 8.2, "fish": 8.8, "honey": 9.6, "beeswax": 10.2, "gold": 78, "raw_hides": 6.4},
            ["tools", "porcelain", "silk_cloth", "salt"], .05),
        way("china", "Fujian cunkları", "armenian", 80, 7,
            {"cotton": 12.6, "dye": 21, "raw_hides": 11.5, "ivory": 60, "raw_silk": 21, "silk_cloth": 29, "porcelain": 39, "iron": 11.6, "copperware": 18.5, "gunpowder": 21, "paper": 10.5, "wheat": 6.6, "sugar": 18},
            ["cotton", "dye", "raw_hides", "ivory"], .05, "muslim"),
        way("acapulco", "Acapulco kalyonu", "frenk", 45, 26,
            {"silk_cloth": 58, "raw_silk": 43, "porcelain": 82, "spices": 40, "beeswax": 19.5, "cloth": 390, "wine": 11, "olive_oil": 11.5, "broadcloth": 31, "leather": 13, "soap": 10, "glass": 27},
            ["silk_cloth", "raw_silk", "porcelain", "spices", "beeswax", "cloth"], .12),
        way("japan", "Nagasaki gemileri", "frenk", 35, 8,
            {"raw_silk": 38, "raw_hides": 12.5, "dye": 23, "beeswax": 18, "honey": 16, "copperware": 17.5, "iron": 12, "tools": 16.5, "wheat": 6.9, "paper": 11},
            ["raw_silk", "raw_hides", "dye", "beeswax", "honey"], .05, closed=(1624, 1700)),
        way("moluccas", "Ternate ve Tidore", "merchant", 30, 9,
            {"rice": 12.4, "cloth": 384, "hint_cloth": 36, "tools": 26, "spices": 19.5, "beeswax": 10.8},
            ["rice", "cloth", "hint_cloth", "tools"], .1),
        way("macao", "Makao gemisi", "frenk", 30, 8,
            {"gold": 104, "spices": 37, "beeswax": 17, "hint_cloth": 21, "raw_silk": 23, "indigo": 16.5, "ivory": 41, "carpet": 118, "opium": 14.5},
            ["gold", "spices", "beeswax"], .06, closed=(1644, 1668)),
        way("borneo", "Borneo ve Sulu", "rum_merchant", 35, 5,
            {"cloth": 376, "porcelain": 73, "tools": 25, "timber": 7.6, "beeswax": 10, "spices": 22, "raw_hides": 6.8, "charcoal": 3.9},
            ["cloth", "porcelain", "tools"], .09, "muslim"),
    ]

def mexico_routes(inherited):
    """Maize, wheat, beams, stone and fish come in by canoe from Chalco and Xochimilco, over a thousand boats a day (Vázquez de Espinosa).
    Puebla sends flour and soap, Oaxaca cochineal and silk, Soconusco cacao, Guatemala indigo. The silver road to Zacatecas takes cloth,
    tools, powder and wine and sends hides, wool, tallow and the copper of Michoacán; silver is money here, not a ware. The fleet of
    Seville brings wine, oil, broadcloth, paper and iron and takes cochineal, hides, indigo and gold. The galleon brings silk, porcelain,
    pepper and Indian cotton to Acapulco. Peru sends cacao, wine and gold for silk; its ships were cut from three to two to one a year and
    stopped in 1631 for five years, and again in 1634: it stays closed here. "barley" is maize, "coffee" is cacao, "dye" is cochineal,
    "hemp" is maguey fibre and "figs" are prickly pears (Names.cs). Prices are scenario assumptions."""
    sails, walks = next(r for r in inherited if r["sea"] and "closed_from" not in r), next(r for r in inherited if not r["sea"])
    def way(id, name, owner, sea, capacity, delay, prices, exports, risk, closed=None):
        r = copy.deepcopy(sails if sea else walks)
        for key in ("closed_from", "closed_through"):
            r.pop(key, None)
        r.update(id=id, name=name, owner_id=owner, millet="frenk", sea=sea, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        if closed: r["closed_from"], r["closed_through"] = closed
        return r
    return [
        way("chalco", "Chalco ve Xochimilco kanoları", "merchant", False, 95, 1,
            {"tools": 24.5, "salt": 5.0, "cloth": 372, "candles": 12.5, "barley": 2.6, "wheat": 4.4, "timber": 6.8, "stone": 5.4, "charcoal": 3.6, "fish": 8.8, "hemp": 5.8, "figs": 4.6, "honey": 9.8},
            ["tools", "salt", "cloth", "candles"], .02),
        way("puebla", "Puebla ve Oaxaca", "merchant", False, 60, 3,
            {"iron": 21, "paper": 19.5, "silk_cloth": 50, "spices": 39, "flour": 5.7, "soap": 12.6, "dye": 11, "raw_silk": 21.5, "wool": 7.2, "raw_hides": 6.8},
            ["iron", "paper", "silk_cloth", "spices"], .03),
        way("zacatecas", "Zacatecas gümüş yolu", "rum_merchant", False, 60, 6,
            {"cloth": 390, "broadcloth": 54, "tools": 27, "gunpowder": 40, "wine": 20, "footwear": 24.5, "raw_hides": 5.6, "wool": 6.6, "tallow": 6.6, "copperware": 17.5, "sheep": 15.5, "gold": 80},
            ["cloth", "broadcloth", "tools", "gunpowder", "wine", "footwear"], .06),
        way("guatemala", "Soconusco ve Guatemala", "merchant", False, 35, 9,
            {"cloth": 384, "paper": 20.5, "broadcloth": 52, "olive_oil": 21, "coffee": 13, "indigo": 13, "cotton": 6.8, "beeswax": 9.8},
            ["cloth", "paper", "broadcloth", "olive_oil"], .04),
        way("veracruz", "Veracruz ve Sevilla filosu", "frenk", True, 50, 22,
            {"dye": 27, "indigo": 28.5, "raw_hides": 12.4, "gold": 128, "sugar": 32, "silk_cloth": 51, "wine": 11, "olive_oil": 11.5, "broadcloth": 31, "paper": 10.5, "iron": 11.5, "glass": 26, "raisins": 13},
            ["dye", "indigo", "raw_hides", "gold", "sugar", "silk_cloth"], .06),
        way("galleon", "Acapulco ve Manila kalyonu", "armenian", True, 40, 30,
            {"dye": 27.5, "soap": 23.5, "leather": 21.5, "wine": 20.5, "broadcloth": 53, "silk_cloth": 27.5, "raw_silk": 20, "porcelain": 38, "spices": 21.5, "hint_cloth": 19.5, "gunpowder": 22},
            ["dye", "soap", "leather", "wine", "broadcloth"], .1),
        way("peru", "Callao ve Guayaquil gemisi", "rum_merchant", True, 30, 14,
            {"silk_cloth": 55, "porcelain": 84, "cloth": 388, "sugar": 33, "hint_cloth": 38, "coffee": 12.5, "wine": 10.8, "gold": 77, "wool": 7},
            ["silk_cloth", "porcelain", "cloth", "sugar", "hint_cloth"], .05, (1631, 1700)),
    ]

def timbuktu_routes(inherited):
    """Nothing that Timbuktu lives on grows or lies there. Salt comes from the mines of Taoudenni, three weeks to the north, four slabs
    to a camel; millet, rice and fish, kola, honey and shea butter come down the river from Djenné and are unloaded at Kabara. The gold
    of Bure and Bambuk comes through Mali. Tuat and Marrakesh send cloth, copper, dates and sugar, Ghadames paper, glass and iron out of
    Tripoli and Cairo, and take gold, ivory, hides and books. Kano and Katsina weave and dye. A slab of salt doubled its price between
    Timbuktu and Djenné. "coffee" is kola and "figs" are dates here (Names.cs). The caravans to the north also carried enslaved people,
    every year; that is no good in these tables, and the event cards speak of it. Prices are scenario assumptions."""
    pattern = next(r for r in inherited if not r["sea"])
    def way(id, name, owner, capacity, delay, prices, exports, risk):
        r = copy.deepcopy(pattern)
        for key in ("closed_from", "closed_through"):
            r.pop(key, None)
        r.update(id=id, name=name, owner_id=owner, millet="muslim", sea=False, indirect=False, intermediaries=[], markup=0.0, capacity=capacity,
                 delay_weeks=delay, corsair_risk=risk, prices=prices, export_goods=exports, import_goods=[g for g in prices if g not in exports], opens_year=1600)
        return r
    return [
        way("jenne", "Djenné ve Nijer kayıkları", "armenian", 90, 3,
            {"salt": 8.4, "broadcloth": 52, "copperware": 32, "tools": 25, "rice": 6.2, "wheat": 4.9, "millet": 2.5, "cotton": 7.4, "fish": 8.6, "honey": 9.4, "timber": 7.4, "olive_oil": 11.2, "coffee": 15.5, "charcoal": 3.8, "hemp": 6.2},
            ["salt", "broadcloth", "copperware", "tools"], .03),
        way("taudeni", "Taudenni tuz kervanı", "merchant", 60, 6,
            {"rice": 13.4, "millet": 6.4, "cloth": 384, "leather": 21, "salt": 2.1},
            ["rice", "millet", "cloth", "leather"], .06),
        way("tuat", "Tuat, Tafilalt ve Marakeş", "frenk", 45, 12,
            {"gold": 131, "ivory": 72, "raw_hides": 12.2, "leather": 22.5, "cloth": 392, "copperware": 18, "sugar": 18.5, "figs": 4.6, "broadcloth": 31, "silk_cloth": 31, "wool": 7.6, "gunpowder": 23},
            ["gold", "ivory", "raw_hides", "leather", "cloth"], .07),
        way("ghadames", "Gadames, Trablus ve Kahire", "rum_merchant", 40, 14,
            {"gold": 128, "ivory": 74, "beeswax": 18.5, "footwear": 24, "indigo": 28, "paper": 10.5, "glass": 26, "iron": 12, "spices": 23, "raw_silk": 23, "hint_cloth": 21, "copperware": 18.8},
            ["gold", "ivory", "beeswax", "footwear", "indigo"], .06),
        way("mali", "Mali'nin altın yolu", "armenian", 25, 8,
            {"salt": 9.4, "cloth": 380, "glass": 44, "copperware": 33, "gold": 76, "ivory": 41, "coffee": 13.5, "beeswax": 10.2, "raw_hides": 6.4},
            ["salt", "cloth", "glass", "copperware"], .08),
        way("hausa", "Agades, Katsina ve Kano", "merchant", 35, 9,
            {"salt": 9.0, "paper": 21, "raw_silk": 38, "broadcloth": 50, "leather": 11, "indigo": 15.5, "cotton_yarn": 11.4, "dye": 14, "tools": 15, "cotton": 7.6},
            ["salt", "paper", "raw_silk", "broadcloth"], .06),
    ]

def build(cid, spec):
    name, jur, market, guild, treasury, scale, coastal, millets, extra, events, owners = spec
    c = copy.deepcopy(base)
    c.update(id=cid, name=name, jurisdiction=jur, treasury=treasury, events=events, regional_sources={})
    if market: c["market"] = market
    if guild != "loncalar": c["guild"] = guild
    for p in c["pops"]:
        p["size"] = max(1, round(p["size"] * scale))
        p["millet"] = millets.get(p["millet"], p["millet"])
    for o in c["owners"]:
        o["name"] = owners.get(o["id"], o["name"])
        o["millet"] = millets.get(o["millet"], o["millet"])
    routes = [r for r in c["routes"] if r["id"] != market and (coastal or not r["sea"])]
    for r in routes:
        r["millet"] = millets.get(r["millet"], r["millet"])
        if cid == "venice_1600" and r["id"] == "istanbul":
            r["closed_from"], r["closed_through"] = 1645, 1669   # Cretan War, from the Venetian side
    if cid == "isfahan_1600":
        routes = isfahan_routes(routes)
    if cid == "kahire_1600":
        routes = kahire_routes(routes)
    if cid == "london_1600":
        routes = london_routes(routes)
    if cid == "lisbon_1600":
        routes = lisbon_routes(routes)
    if cid == "seville_1600":
        routes = seville_routes(routes)
    if cid == "paris_1600":
        routes = paris_routes(routes)
    if cid == "agra_1600":
        routes = agra_routes(routes)
    if cid == "beijing_1600":
        routes = beijing_routes(routes)
    if cid == "osaka_1600":
        routes = osaka_routes(routes)
    if cid == "malacca_1600":
        routes = malacca_routes(routes)
    if cid == "manila_1600":
        routes = manila_routes(routes)
    if cid == "timbuktu_1600":
        routes = timbuktu_routes(routes)
    if cid == "mexico_1600":
        routes = mexico_routes(routes)
    c["routes"] = routes
    ids = {r["id"] for r in routes}
    c["ships"] = [s for s in c["ships"] if s["route_id"] in ids]
    # A sea lane without a hull carries nothing. Lanes that only this city has get one of the merchants' own.
    served = {s["route_id"] for s in c["ships"]}
    for r in routes:
        if r["sea"] and not r["indirect"] and r["id"] not in served:
            c["ships"].append({"id": f"ship_{r['id']}", "owner_id": "merchant", "route_id": r["id"], "capacity": 1})
    c["buildings"] = [b for b in c["buildings"] if coastal or b["def_id"] not in ("fishing_boat", "port")]
    used = {b["slot_id"] for b in c["buildings"]}
    free = next(s["id"] for s in slots if s["type"] == extra[1] and s["id"] not in used)
    c["buildings"].append({"id": f"{extra[0]}_1", "def_id": extra[0], "level": extra[3], "slot_id": free,
                           "owner_id": extra[2], "wage": 24, "cash": 5000})
    if not coastal:
        c["pops"] = [p for p in c["pops"] if p["profession"] != "balikci"]
    return c

for cid, spec in SPECS.items():
    os.makedirs(f"{ROOT}/{cid}", exist_ok=True)
    json.dump(build(cid, spec), open(f"{ROOT}/{cid}/city.json", "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    json.dump(slots, open(f"{ROOT}/{cid}/slots.json", "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    if cid in ESTATES:
        json.dump(ESTATES[cid], open(f"{ROOT}/{cid}/zumre.json", "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    print(cid)
