namespace Victoria.UI;

/// English wording for the interface. The simulation's data files stay Turkish;
/// anything without an entry here falls back to the data text.
public static class Lexicon
{
    public static readonly Dictionary<string, string> Estates = new()
    {
        ["yeniceri"] = "Janissaries", ["ulema"] = "Ulema", ["tuccarlar"] = "Merchants",
        ["loncalar"] = "Guilds", ["koyluler"] = "Peasants", ["frenk_konsolosluklari"] = "Frankish consuls",
        ["patrizi"] = "Patricians", ["mercanti"] = "Merchants", ["arsenale"] = "Arsenal workers", ["popolani"] = "Popolani", ["chiesa"] = "Church",
        ["regentler"] = "Regents", ["predikanten"] = "Preachers", ["oranjistler"] = "Orangists",
        ["aldermenler"] = "Aldermen", ["ruhban"] = "Bishop and clergy", ["ciraklar"] = "Apprentices",
        ["camara"] = "City Council", ["contratadores"] = "Contract merchants", ["mesteres"] = "House of Twenty-Four", ["igreja"] = "Church and Holy Office", ["ribeira"] = "Shipwrights and seamen",
        ["veinticuatros"] = "The Twenty-Four", ["cargadores"] = "Merchants of the Indies", ["gremios"] = "Silk weavers and guilds", ["iglesia"] = "Cathedral and Holy Office", ["collaciones"] = "Parishes of Feria and Triana",
        ["parlement"] = "The Parlement", ["merciers"] = "The Six Corps of merchants", ["metiers"] = "Crafts and printers", ["sorbonne"] = "Sorbonne and churches", ["quartiers"] = "The sixteen quarters",
        ["mansabdar"] = "Mansabdars of the fort", ["mahajan"] = "Mahajans and bankers", ["karhane"] = "Workshops and master craftsmen", ["sadr"] = "The sadr and the schools", ["zemindar"] = "Zamindars and villages",
        ["hadim"] = "Eunuchs of the palace", ["hanlin"] = "Scholars and officials", ["huiguan"] = "Merchants of Shanxi and Huizhou", ["puhang"] = "Shops and craftsmen", ["garnizon"] = "Garrison of the capital",
        ["daimyo"] = "Stewards of the lords", ["jiin"] = "Temples and monks", ["senba"] = "Merchants of Senba", ["shokunin"] = "Craftsmen's streets", ["hatamoto"] = "Samurai of the castle",
        ["casados"] = "Settlers and the Câmara", ["quelins"] = "Tamil and Chinese merchants", ["padroado"] = "Bishop and the orders", ["jaus"] = "Javanese craftsmen and sailors", ["soldados"] = "Captain and garrison",
        ["vecinos"] = "Citizens and the Cabildo", ["frailes"] = "Archbishop and the orders", ["sangley"] = "Chinese of the Parián", ["tercio"] = "Garrison and seamen", ["principales"] = "Tagalog chiefs",
        ["consulado"] = "Merchants of the Consulado", ["mitra"] = "Archbishop and convents", ["regidores"] = "The Cabildo and old families", ["parcialidades"] = "San Juan and Tlatelolco", ["agremiados"] = "Guilds and weaving houses",
        ["arma"] = "Arma of the kasbah", ["tujjar"] = "Ghadames and Tuat merchants", ["sankore"] = "Qadi and Sankore scholars", ["songhay"] = "Songhay farmers and boatmen", ["hayyat"] = "Tailors and masons",
        ["saray"] = "Court", ["kizilbas"] = "Qizilbash", ["sii_ulema"] = "Shia clergy", ["esnaf"] = "Bazaar guilds", ["kervan"] = "Caravan merchants",
        ["liman"] = "Port officials", ["tuccar"] = "Merchants", ["sarraf"] = "Bankers", ["fabrikalar"] = "European factories", ["dokumaci"] = "Weavers",
    };

    public static readonly Dictionary<string, string> Portraits = new()
    {
        ["yeniceri"] = "yeniceri", ["ulema"] = "ulema", ["tuccarlar"] = "tuccarlar",
        ["loncalar"] = "loncalar", ["koyluler"] = "koylu", ["frenk_konsolosluklari"] = "konsolos",
        ["patrizi"] = "patrizi", ["mercanti"] = "mercanti", ["arsenale"] = "arsenale", ["popolani"] = "popolani", ["chiesa"] = "chiesa",
        ["regentler"] = "regentler", ["predikanten"] = "predikanten", ["oranjistler"] = "oranjistler",
        ["aldermenler"] = "alderman", ["ruhban"] = "anglikan", ["ciraklar"] = "cirak",
        ["camara"] = "camara", ["contratadores"] = "contratadores", ["mesteres"] = "mesteres", ["igreja"] = "igreja", ["ribeira"] = "ribeira",
        ["veinticuatros"] = "veinticuatros", ["cargadores"] = "cargadores", ["gremios"] = "gremios", ["iglesia"] = "iglesia", ["collaciones"] = "collaciones",
        ["parlement"] = "parlement", ["merciers"] = "merciers", ["metiers"] = "metiers", ["sorbonne"] = "sorbonne", ["quartiers"] = "quartiers",
        ["mansabdar"] = "mansabdar", ["mahajan"] = "mahajan", ["karhane"] = "karhane", ["sadr"] = "sadr", ["zemindar"] = "zemindar",
        ["hadim"] = "hadim", ["hanlin"] = "hanlin", ["huiguan"] = "huiguan", ["puhang"] = "puhang", ["garnizon"] = "garnizon",
        ["daimyo"] = "daimyo", ["jiin"] = "jiin", ["senba"] = "senba", ["shokunin"] = "shokunin", ["hatamoto"] = "hatamoto",
        ["casados"] = "casados", ["quelins"] = "quelins", ["padroado"] = "padroado", ["jaus"] = "jaus", ["soldados"] = "soldados", ["vecinos"] = "vecinos", ["frailes"] = "frailes", ["sangley"] = "sangley", ["tercio"] = "tercio", ["principales"] = "principales",
        ["consulado"] = "consulado", ["mitra"] = "mitra", ["regidores"] = "regidores", ["parcialidades"] = "parcialidades", ["agremiados"] = "agremiados",
        ["arma"] = "arma", ["tujjar"] = "tujjar", ["sankore"] = "sankore", ["songhay"] = "songhay", ["hayyat"] = "hayyat",
        ["saray"] = "saray", ["kizilbas"] = "kizilbas", ["sii_ulema"] = "sii_ulema", ["esnaf"] = "esnaf", ["kervan"] = "kervan",
        ["liman"] = "liman", ["tuccar"] = "tuccar", ["sarraf"] = "sarraf", ["fabrikalar"] = "konsolos", ["dokumaci"] = "dokumaci",
    };

    /// The city's estates in display order: Izmir's fixed order first, then the city's own.
    public static string[] EstatesOf(Sim.Core.SimState s) =>
        [.. EstateOrder.Where(s.Estates.ContainsKey), .. s.Estates.Keys.Where(k => !EstateOrder.Contains(k)).Order(StringComparer.Ordinal)];

    /// The merchants and guilds of Amsterdam and London share their names with those of Izmir, but not their faces.
    public static string Portrait(string id) => Portrait(id, Governed);
    public static string Portrait(string id, string city) => (city, id) switch
    {
        ("amsterdam_1600", "tuccarlar") => "voc", ("amsterdam_1600", "loncalar") => "gilden",
        ("london_1600", "tuccarlar") => "kumpanya", ("london_1600", "loncalar") => "livery",
        _ => Portraits.GetValueOrDefault(id, "kethuda"),
    };
    /// The governor's own man, dressed as people of the city dress; never the face of one of its estates.
    public static string Steward => Governed switch
    {
        "venice_1600" => "regentler", "amsterdam_1600" => "konsolos", "london_1600" => "regentler", "lisbon_1600" => "cargadores",
        "seville_1600" => "camara", "paris_1600" => "kumpanya", "isfahan_1600" => "sarraf", "surat_1600" => "saray", "agra_1600" => "liman", "beijing_1600" => "xiaoguan", "osaka_1600" => "yoriki", "malacca_1600" => "ouvidor", "manila_1600" => "escribano", "timbuktu_1600" => "katib", "mexico_1600" => "relator", _ => "mutesellim",
    };
    /// The city on screen; set when a game is adopted.
    public static string Governed = "";
    /// The Christians of Cairo are Copts; the simulation counts them under the id of the Greeks.
    public static bool Coptic => Governed == "kahire_1600";

    /// Start cities in the order the governor screen offers them: name and the line under the emblem.
    public static readonly (string Id, string Name, string Region)[] Cities =
    [
        ("izmir_1600", "Izmir", "Sanjak of Aydın"), ("istanbul_1600", "Istanbul", "Seat of the Sultan"),
        ("bursa_1600", "Bursa", "Sanjak of Hüdavendigâr"), ("selanik_1600", "Salonica", "Sanjak of Selanik"),
        ("kahire_1600", "Cairo", "Province of Egypt"),
        ("venice_1600", "Venice", "Most Serene Republic"), ("amsterdam_1600", "Amsterdam", "Province of Holland"),
        ("london_1600", "London", "Kingdom of England"), ("lisbon_1600", "Lisbon", "Kingdom of Portugal"), ("seville_1600", "Seville", "Crown of Castile"), ("paris_1600", "Paris", "Kingdom of France"),
        ("isfahan_1600", "Isfahan", "Safavid capital"), ("agra_1600", "Agra", "Seat of the Great Mughal"), ("surat_1600", "Surat", "Mughal port of Gujarat"),
        ("beijing_1600", "Beijing", "Seat of the Son of Heaven"),
        ("osaka_1600", "Osaka", "Castle town of the Toyotomi"),
        ("malacca_1600", "Malacca", "Fortress of the Estado da Índia"),
        ("manila_1600", "Manila", "Capital of the Philippines"),
        ("timbuktu_1600", "Timbuktu", "Pashalik on the Niger"),
        ("mexico_1600", "Mexico City", "Capital of New Spain"),
    ];

    public static (string Name, string Region) City(string id) =>
        Cities.FirstOrDefault(c => c.Id == id) is { Id: not null } c ? (c.Name, c.Region) : (id, "");

    /// The governor catalogue of the simulation in English: backgrounds, traits, flaws and faiths.
    public static readonly Dictionary<string, (string Name, string Effect)> Governor = new()
    {
        ["enderun"] = ("Palace-trained (Enderun)", "Reputation +10, Janissaries +3"),
        ["tuccar_ailesi"] = ("Merchant family", "Merchants +5, trade ×1.03, Ulema −2"),
        ["medrese"] = ("Medrese-trained judge", "Ulema +6, Peasants +2"),
        ["sipahi"] = ("Provincial sipahi", "Harvest ×1.03, Peasants +3, Merchants −2"),
        ["levent"] = ("Naval officer", "Corsair defence ×1.15, consuls +2"),
        ["comert"] = ("Generous", "All estates +2"),
        ["dindar"] = ("Pious", "Ulema +5, consuls −2"),
        ["halk_adami"] = ("Man of the people", "Peasants +4, Guilds +2"),
        ["gozupek"] = ("Bold", "Corsair defence ×1.2, Janissaries +3"),
        ["tuccar_dostu"] = ("Friend of merchants", "Trade ×1.04, Guilds −2"),
        ["diplomat"] = ("Diplomat", "Standing with every partner +5"),
        ["hesapli"] = ("Thrifty", "Political spending ×0.85"),
        ["isbilir"] = ("Capable", "Agenda focuses 15% shorter"),
        ["huysuz"] = ("Irascible", "All estates −2"),
        ["savurgan"] = ("Spendthrift", "Political spending ×1.15"),
        ["kuskucu"] = ("Suspicious", "Standing with every partner −5"),
        ["rusvetci"] = ("Corrupt", "Merchants +3, reputation −2 a year"),
        ["sunni"] = ("Sunni Islam", "Faith of the state: Ulema +2"),
        ["muhtedi_rum"] = ("Convert (Greek-born)", "Ulema −2, Venice route ×1.03"),
        ["muhtedi_ermeni"] = ("Convert (Armenian-born)", "Ulema −2, Persia and China routes ×1.03"),
        ["muhtedi_yahudi"] = ("Convert (Jewish-born)", "Ulema −2, Merchants +3"),
        ["katolik"] = ("Catholic", "Faith of the state: Church +2"),
        ["reformist"] = ("Reformed", "Faith of the Republic: Preachers +2"),
        ["anglikan"] = ("Church of England", "Faith of the realm: Clergy +2"),
        ["sii"] = ("Twelver Shia", "Faith of the state: Shia clergy +2"),
        ["uc_ogreti"] = ("The three teachings", "Rites of the state: Scholars +2"),
        ["buda_kami"] = ("The Buddha and the kami", "Faith of the land: Temples +2"),
        ["alevi"] = ("Secret Kızılbaş", "Janissaries +4; may be exposed"),
    };

    /// Careers that go by another name outside the Ottoman lands.
    private static readonly Dictionary<(string City, string Id), string> Careers = new()
    {
        [("venice_1600", "enderun")] = "Son of a patrician house", [("venice_1600", "medrese")] = "Doctor of law from Padua", [("venice_1600", "sipahi")] = "Landowner of the Terraferma",
        [("amsterdam_1600", "enderun")] = "Raised at the stadtholder's court", [("amsterdam_1600", "medrese")] = "Doctor of law from Leiden", [("amsterdam_1600", "sipahi")] = "Landowner of the polders",
        [("london_1600", "enderun")] = "Raised at the Queen's court", [("london_1600", "medrese")] = "Lawyer of the Inns of Court", [("london_1600", "sipahi")] = "Squire of the shires",
        [("lisbon_1600", "enderun")] = "Raised at the viceroy's court", [("lisbon_1600", "medrese")] = "Doctor of law from Coimbra", [("lisbon_1600", "sipahi")] = "Fidalgo of the Alentejo", [("lisbon_1600", "levent")] = "Captain of the India run",
        [("seville_1600", "enderun")] = "Raised at the court in Madrid", [("seville_1600", "medrese")] = "Doctor of law from Salamanca", [("seville_1600", "sipahi")] = "Hidalgo of the Aljarafe", [("seville_1600", "levent")] = "Captain of the silver fleet",
        [("paris_1600", "enderun")] = "Raised at the court in the Louvre", [("paris_1600", "medrese")] = "Lawyer of the Parlement", [("paris_1600", "sipahi")] = "Squire of the Beauce", [("paris_1600", "levent")] = "Captain of a Dieppe ship",
        [("isfahan_1600", "enderun")] = "Raised in the royal household", [("isfahan_1600", "sipahi")] = "Cavalryman of the provinces", [("isfahan_1600", "levent")] = "Officer of the Gulf coast",
        [("agra_1600", "enderun")] = "Raised in the emperor's household", [("agra_1600", "tuccar_ailesi")] = "House of Khatri bankers", [("agra_1600", "medrese")] = "Judge from the schools of Delhi", [("agra_1600", "sipahi")] = "Mansabdar of the Doab", [("agra_1600", "levent")] = "Captain of the river fleet",
        [("beijing_1600", "enderun")] = "Raised in a duke's household", [("beijing_1600", "tuccar_ailesi")] = "Salt merchants of Huizhou", [("beijing_1600", "medrese")] = "Third in the palace examination", [("beijing_1600", "sipahi")] = "Hereditary captain of the guards", [("beijing_1600", "levent")] = "Officer of the rice fleet",
        [("osaka_1600", "enderun")] = "Page of the late Hideyoshi", [("osaka_1600", "tuccar_ailesi")] = "House of Sakai merchants", [("osaka_1600", "medrese")] = "Schooled by the Zen monks of Kyoto", [("osaka_1600", "sipahi")] = "Captain of the castle guard", [("osaka_1600", "levent")] = "Captain of the Inland Sea",
        [("malacca_1600", "enderun")] = "Raised at the viceroy's court in Goa", [("malacca_1600", "tuccar_ailesi")] = "House of married settlers", [("malacca_1600", "medrese")] = "Doctor of law from Coimbra", [("malacca_1600", "sipahi")] = "Veteran of Ceylon", [("malacca_1600", "levent")] = "Captain of the strait galleys",
        [("manila_1600", "enderun")] = "Raised at the viceroy's court in Mexico", [("manila_1600", "tuccar_ailesi")] = "House of galleon merchants", [("manila_1600", "medrese")] = "Doctor of law from Salamanca", [("manila_1600", "sipahi")] = "Veteran of the Moluccas", [("manila_1600", "levent")] = "Officer of the galleons",
        [("timbuktu_1600", "enderun")] = "Raised at the Badi palace in Marrakesh", [("timbuktu_1600", "tuccar_ailesi")] = "House of Ghadames merchants", [("timbuktu_1600", "medrese")] = "Schooled at Sankore", [("timbuktu_1600", "sipahi")] = "Veteran of the desert march", [("timbuktu_1600", "levent")] = "Captain of the Niger boats",
        [("mexico_1600", "enderun")] = "Raised at the court in Madrid", [("mexico_1600", "tuccar_ailesi")] = "House of silver merchants", [("mexico_1600", "medrese")] = "Doctor of law from the university of Mexico", [("mexico_1600", "sipahi")] = "Grandson of a conquistador", [("mexico_1600", "levent")] = "Captain of the Acapulco road",
        [("surat_1600", "enderun")] = "Raised at the imperial court", [("surat_1600", "sipahi")] = "Mansabdar of the provinces",
        [("kahire_1600", "medrese")] = "Judge trained at al-Azhar", [("kahire_1600", "sipahi")] = "From the house of a Mamluk bey", [("kahire_1600", "levent")] = "Captain of the Suez fleet",
        [("bursa_1600", "tuccar_ailesi")] = "Family of silk merchants", [("selanik_1600", "sipahi")] = "Sipahi of Rumelia",
    };
    private static readonly (string Word, string Part)[] Parts =
        [("Janissaries", "yeniceri"), ("Ulema", "ulema"), ("Merchants", "tuccarlar"), ("Guilds", "loncalar"), ("Peasants", "koyluler")];

    /// A career, trait or faith as it is called in the city, with the estates that live there.
    public static (string Name, string Effect) GovernorIn(string city, string id)
    {
        if (!Governor.TryGetValue(id, out var g)) return (id, "");
        var (name, effect) = (Careers.GetValueOrDefault((city, id), g.Name), g.Effect);
        if (!Sim.Economy.CityWorks.Styles.TryGetValue(city, out var style) || style.Parts.ContainsKey("frenk_konsolosluklari")) return (name, effect);
        // The consuls of Izmir have no counterpart, and the faith of the state is nobody's favour there.
        effect = id == "sunni" ? city == "beijing_1600" ? "The Hui of Ox Street" : "Faith of the state" : string.Join(", ", effect.Split(", ").Where(e => !e.StartsWith("consuls")));
        foreach (var (word, part) in Parts) effect = effect.Replace(word, $"<{part}>");
        foreach (var (_, part) in Parts) effect = effect.Replace($"<{part}>", Estates.GetValueOrDefault(style.Parts.GetValueOrDefault(part, ""), part));
        return (name, effect);
    }

    public static string GovernorName(string id) => GovernorIn(Governed, id).Name;

    public static readonly string[] EstateOrder = ["yeniceri", "ulema", "tuccarlar", "loncalar", "koyluler", "frenk_konsolosluklari"];

    public static readonly Dictionary<string, (string Name, string Text)> Goals = new()
    {
        ["population_5000"] = ("Growing harbour", "Grow the harbour to 5,000 people"),
        ["trade_10000"] = ("Gate of trade", "Reach a trade volume of 10,000"),
        ["market_hub"] = ("Caravans and bazaar", "Complete a caravanserai and a bedesten"),
        ["consulate"] = ("Frankish consulate", "Host the opening of a consulate"),
        ["crete_provisioning"] = ("Provisioning in wartime", "Meet a year's quota during the Cretan War"),
        ["plague_survival"] = ("A plague year without famine", "Meet 80% of basic needs for a year after the plague"),
    };

    public record EventText(string Title, string Body, string[] Options, string Speaker, string Role);

    public static readonly Dictionary<string, EventText> Events = new()
    {
        ["bad_harvest"] = new("A Poor Harvest", "News of drought and locusts comes in from the fields.",
            ["Support the granaries", "Keep collecting the tax"], "Hasan Efendi", "Steward of the Granary"),
        ["celali_migration"] = new("Refugees from the Celali Revolts", "Families fleeing the unrest in Anatolia have reached the gates of Izmir.",
            ["Take them in and open the soup kitchen", "Close the gates"], "Mehmed Efendi", "Trustee of the Vakıf"),
        ["consulate_opening"] = new("A Petition for a Frankish Consulate", "Frankish merchants who trade with the city ask for support to establish their representation.",
            ["Support the trade mission", "Turn the petition down"], "Signor Bembo", "Envoy of the Merchants"),
        ["corsairs"] = new("The Corsair Threat", "Tuscan and Maltese corsairs threaten the sea lanes.",
            ["Pay for escorts", "Send fewer ships"], "Murad Reis", "Harbour Master"),
        ["crete_war"] = new("The Cretan War", "War with Venice shakes the sea trade.",
            ["Prepare for the blockade", "Lean on the Istanbul route"], "Ali Agha", "Commander of the Fortress"),
        ["debasement"] = new("The Fineness of the Akçe", "Worries grow over the silver content of the new akçe.",
            ["Accept the new standard", "Pay to keep the old standard"], "Yusuf Efendi", "Master of the Mint"),
        ["izmir_earthquake"] = new("The Great Izmir Earthquake", "The earthquake of 1688 has wrought great destruction on the harbour and the quarters.",
            ["Mobilise for rebuilding and relief", "Turn to the vakıfs"], "Hüseyin Efendi", "Kadı of Izmir"),
        ["murad_ban"] = new("The Ban on Tobacco and Coffeehouses", "The ban of Murad IV has reached the city.",
            ["Enforce the ban", "Delay its enforcement"], "Kadızade Efendi", "Preacher of the Great Mosque"),
        ["plague"] = new("Plague", "Word of sickness spreads around the harbour.",
            ["Fund relief and quarantine", "Keep trade open"], "Doctor Abraham", "Physician of the Port"),
    };

    public static string Estate(string id, Sim.Data.Definitions defs) =>
        Estates.TryGetValue(id, out var name) ? name : defs.Estates.TryGetValue(id, out var e) ? e.Name : id;

    /// Reads an event option's effect list into short chips: label, value, tone (+1 good, −1 bad, 0 neutral).
    public static List<(string Label, string Value, int Tone)> Effects(Sim.Events.EventOption option, Sim.Data.Definitions defs)
    {
        var chips = new List<(string, string, int)>();
        foreach (var effect in option.Effects)
        {
            if (effect.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
            foreach (var p in effect.EnumerateObject())
            {
                switch (p.Name)
                {
                    case "treasury":
                        var amount = p.Value.GetDouble();
                        chips.Add(("Treasury", $"{(amount > 0 ? "+" : "−")}{Math.Abs(amount):N0}", Math.Sign(amount)));
                        break;
                    case "zumre":
                        foreach (var z in p.Value.EnumerateObject())
                        {
                            var v = z.Value.GetDouble();
                            chips.Add((Estate(z.Name, defs), $"{(v > 0 ? "+" : "−")}{Math.Abs(v):0}", Math.Sign(v)));
                        }
                        break;
                    case "modifier":
                        var target = p.Value.GetProperty("target").GetString() ?? "";
                        var mult = p.Value.GetProperty("multiplier").GetDouble();
                        var weeks = p.Value.GetProperty("weeks").GetInt32();
                        var name = target switch
                        {
                            "harvest" => "Harvest", "trade" => "Trade", "currency" => "Akçe",
                            "corsair_defense" => "Defence", "route:venice" => "Venice route",
                            "route:istanbul" => "Istanbul route", _ => target,
                        };
                        var good = target == "corsair_defense" || target.StartsWith("route:istanbul") ? mult > 1 : mult >= 1;
                        chips.Add((name, $"×{mult:0.##} · {Duration(weeks)}", good ? 1 : -1));
                        break;
                    case "add_pop":
                        chips.Add(("People", $"+{p.Value.GetProperty("size").GetInt32()}", 1));
                        break;
                    case "remove_pop_pct":
                        chips.Add(("People", $"−{p.Value.GetDouble() * 100:0}%", -1));
                        break;
                    case "destroy_buildings_pct":
                        chips.Add(("Buildings", $"−{p.Value.GetDouble() * 100:0}%", -1));
                        break;
                    case "ban_good":
                        chips.Add(("Ban", p.Value.GetString() == "tobacco" ? "Tobacco" : "Coffeehouses", 0));
                        break;
                }
            }
        }
        return chips;
    }

    private static string Duration(int weeks) => weeks >= 104 ? $"{weeks / 52} years" : $"{weeks} weeks";
}
