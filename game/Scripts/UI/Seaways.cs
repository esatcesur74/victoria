using Godot;

namespace Victoria.UI;

/// The sea lanes and caravan roads of the world as one net of way points, so that every city finds its own way
/// to every market. The lines follow the coasts and roads of the time and are representative, not surveyed.
public static class Seaways
{
    /// Way points: longitude and latitude.
    private static readonly Dictionary<string, (float X, float Y)> Points = new()
    {
        // The Aegean and the Straits
        ["smyrna"] = (26.1f, 38.4f), ["lemnos"] = (25.7f, 39.6f), ["dardanelles"] = (26.2f, 40.05f), ["marmara"] = (27.6f, 40.75f), ["bosphorus"] = (28.9f, 40.95f),
        ["mudanya"] = (28.9f, 40.5f), ["athos"] = (24.1f, 39.7f), ["thermaic"] = (22.9f, 40.3f), ["chios"] = (25.2f, 37.7f), ["rhodes"] = (27.7f, 36.1f),
        // The Mediterranean
        ["cythera"] = (22.9f, 36f), ["zante"] = (20.7f, 37f), ["corfu"] = (19.2f, 39.2f), ["otranto"] = (18.4f, 41f), ["adriatic"] = (15.4f, 43.3f), ["lagoon"] = (13f, 45.1f),
        ["crete"] = (25.6f, 34.3f), ["cyprus"] = (28.8f, 34.2f), ["rosetta"] = (30f, 31.6f), ["malta"] = (15.4f, 35.9f), ["bon"] = (11.3f, 37.6f), ["sardinia"] = (8.4f, 40.8f),
        ["provence"] = (6.2f, 42.6f), ["algiers"] = (3.4f, 37.2f), ["alboran"] = (-2f, 36.2f), ["gibraltar"] = (-5.6f, 35.92f),
        // The Atlantic and the Narrow Seas
        ["vincent"] = (-9.8f, 36.5f), ["lisbon"] = (-10.4f, 39f), ["finisterre"] = (-10.2f, 43.4f), ["ushant"] = (-6f, 48.6f), ["wight"] = (-1.4f, 50.15f), ["dover"] = (1.5f, 51.05f),
        ["thames"] = (1.1f, 51.52f), ["texel"] = (4.4f, 52.9f), ["havre"] = (.05f, 49.52f), ["rouen"] = (1.1f, 49.44f), ["sanlucar"] = (-6.9f, 36.55f), ["safi"] = (-10f, 32.8f), ["canaries"] = (-14.6f, 29.4f), ["blanco"] = (-18.4f, 22f), ["verde"] = (-18.6f, 14f), ["palmas"] = (-8f, 3.8f),
        ["ascension"] = (-19f, 0f), ["bahia"] = (-31f, -7f), ["salvador"] = (-38f, -13.4f), ["trindade"] = (-13f, -20f), ["cape"] = (17f, -36f), ["agulhas"] = (27f, -35.6f), ["natal"] = (36f, -26f), ["comoros"] = (42.4f, -11.5f), ["malindi"] = (48.5f, 0f),
        // The Indies: out with the trade winds, home past Havana and the Azores
        ["trades"] = (-36f, 19.6f), ["dominica"] = (-60.6f, 15.4f), ["jamaica"] = (-77f, 17.2f), ["yucatan"] = (-86f, 21.8f), ["veracruz"] = (-95.7f, 19.5f), ["curacao"] = (-70f, 13f), ["portobelo"] = (-79.4f, 10.2f),
        ["havana"] = (-82.6f, 23.7f), ["bahamas"] = (-79.4f, 28f), ["bermuda"] = (-62f, 34f), ["azores"] = (-29f, 38f), ["banks"] = (-48f, 46.4f), ["gaspe"] = (-62f, 48.4f), ["saguenay"] = (-69.2f, 48.3f),
        ["acapulco"] = (-100.2f, 16.4f), ["huatulco"] = (-95.4f, 14.8f), ["galapagos"] = (-84.6f, 1f), ["callao"] = (-78f, -12f), ["nicoya"] = (-88f, 11.4f), ["revillagigedo"] = (-111f, 14f), ["west"] = (-125.6f, 12.8f),
        // The roads of New Spain
        ["mexico"] = (-99.13f, 19.43f), ["xalapa"] = (-96.9f, 19.53f), ["chilpancingo"] = (-99.5f, 17.55f), ["queretaro"] = (-100.4f, 20.6f), ["zacatecas"] = (-102.57f, 22.77f), ["durango"] = (-104.66f, 24.03f), ["parral"] = (-105.6f, 27f), ["elpaso"] = (-106.4f, 31.7f), ["santafe"] = (-106f, 35.6f),
        ["puebla"] = (-98.2f, 19.05f), ["oaxaca"] = (-96.72f, 17.06f), ["tehuantepec"] = (-95.2f, 16.3f), ["soconusco"] = (-92.6f, 15.1f), ["guatemala"] = (-90.7f, 14.56f), ["guadalajara"] = (-103.35f, 20.67f), ["patzcuaro"] = (-101.6f, 19.5f),
        // The Red Sea and the Indian Ocean
        ["suez"] = (32.5f, 29.8f), ["qusayr"] = (35f, 26f), ["jeddah"] = (38.6f, 21f), ["mandeb"] = (43.2f, 12.65f), ["aden"] = (50f, 12.8f), ["arabia"] = (63f, 18f), ["hormuz"] = (57f, 25.6f), ["gujarat"] = (71.6f, 20.7f),
        ["comorin"] = (77f, 7f), ["galle"] = (80.6f, 5.2f), ["aceh"] = (94.4f, 6f), ["straits"] = (100.3f, 3.2f), ["johor"] = (104.1f, 1.2f), ["champa"] = (110.4f, 13f), ["pearl"] = (113.6f, 21.6f),
        // The caravan roads
        ["afyon"] = (30.5f, 38.7f), ["izmit"] = (30.4f, 40.6f), ["sivas"] = (36.8f, 39.7f), ["erzurum"] = (41.2f, 39.9f), ["tabriz"] = (46.3f, 38.1f), ["qazvin"] = (50f, 36.2f), ["konya"] = (32.5f, 37.9f), ["aleppo"] = (37.1f, 36.2f),
        ["mosul"] = (43f, 36.3f), ["baghdad"] = (44.4f, 33.4f), ["hamadan"] = (48.5f, 34.8f), ["yazd"] = (54.4f, 31.9f), ["farah"] = (62f, 32.4f), ["kandahar"] = (65.7f, 31.6f), ["lahore"] = (74.3f, 31.5f), ["agra"] = (78f, 27.2f), ["ajmer"] = (74.7f, 26.4f), ["burhanpur"] = (76.2f, 21.3f), ["kabul"] = (69.2f, 34.5f), ["balkh"] = (66.9f, 36.7f), ["etawah"] = (79f, 26.8f), ["allahabad"] = (81.85f, 25.45f), ["patna"] = (85.1f, 25.6f), ["golconda"] = (78.4f, 17.4f),
        ["mashhad"] = (59.6f, 36.3f), ["bukhara"] = (64.4f, 39.8f), ["kashgar"] = (76f, 39.5f), ["turfan"] = (89f, 42.8f), ["dunhuang"] = (95f, 40.2f), ["xian"] = (109f, 34.2f), ["hunan"] = (112.6f, 28f), ["beijing"] = (116.4f, 39.9f), ["linqing"] = (115.7f, 36.85f), ["yangzhou"] = (119.4f, 32.4f), ["hangzhou"] = (120.2f, 30.3f), ["meiling"] = (114.6f, 25.4f),
        ["taiyuan"] = (112.5f, 37.9f), ["zhangjiakou"] = (114.9f, 40.8f), ["shanhaiguan"] = (119.75f, 40f), ["shenyang"] = (123.4f, 41.8f), ["uiju"] = (124.5f, 40.2f), ["seoul"] = (127f, 37.55f), ["kyoto"] = (135.77f, 35.01f), ["biwa"] = (136.05f, 35.45f), ["tsuruga"] = (136.07f, 35.65f),
        // The seas round Japan
        ["naniwa"] = (135.3f, 34.6f), ["harima"] = (134.3f, 34.5f), ["bingo"] = (133.2f, 34.2f), ["suo"] = (131.6f, 33.9f), ["kanmon"] = (130.8f, 34f), ["hirado"] = (129.2f, 33.4f), ["kikai"] = (129.4f, 31.4f), ["amami"] = (128.6f, 28.4f), ["formosa"] = (122.6f, 24.4f), ["tsushima"] = (129.2f, 34.9f), ["kii"] = (135.4f, 33.2f), ["enshu"] = (138f, 34.3f), ["izu"] = (139.1f, 34.5f), ["siam"] = (101.2f, 9.5f), ["menam"] = (100.6f, 13.2f),
        // The islands
        ["malacca"] = (102.1f, 2.1f), ["bangka"] = (107.2f, -3f), ["japara"] = (110.6f, -6.2f), ["madura"] = (114.6f, -6.4f), ["makassar"] = (119f, -5.6f), ["buton"] = (123.4f, -6f), ["buru"] = (125.6f, -2.8f), ["ternate"] = (127f, .7f), ["nagapattinam"] = (80.3f, 10.8f),
        // The Philippines: out past Corregidor, or through the San Bernardino strait to the great ocean
        ["manila"] = (120.2f, 14.2f), ["bolinao"] = (119.5f, 17.4f), ["luzon"] = (120.9f, 21f), ["mindoro"] = (121.2f, 13.5f), ["bernardino"] = (124.3f, 12.7f), ["espiritu"] = (126.6f, 14.2f), ["ladrones"] = (145f, 17f), ["ocean"] = (166f, 22f), ["palawan"] = (117.6f, 9.4f), ["brunei"] = (115f, 5.4f), ["panay"] = (121.4f, 10.4f), ["zamboanga"] = (121.8f, 6.7f), ["sangihe"] = (125.2f, 3.4f),
        // The roads of the Sahara and the Niger
        ["timbuktu"] = (-3f, 16.8f), ["araouan"] = (-3.5f, 18.9f), ["taoudenni"] = (-3.98f, 22.68f), ["tuat"] = (-.3f, 27.2f), ["tafilalt"] = (-4.2f, 31.2f), ["marrakesh"] = (-8f, 31.6f), ["tidikelt"] = (2.5f, 27.2f), ["ghadames"] = (9.5f, 30.1f),
        ["debo"] = (-4.1f, 15.3f), ["djenne"] = (-4.55f, 13.9f), ["segou"] = (-6.3f, 13.4f), ["kangaba"] = (-8.4f, 11.9f), ["gao"] = (0f, 16.3f), ["agades"] = (8f, 17f), ["katsina"] = (7.6f, 13f),
        ["cairo"] = (31.25f, 30.05f), ["monastir"] = (21.3f, 41f), ["edirne"] = (26.5f, 41.6f), ["paris"] = (2.35f, 48.86f), ["dijon"] = (4.9f, 47.2f), ["lyon"] = (4.83f, 45.76f), ["avignon"] = (4.8f, 43.95f), ["cenis"] = (6.9f, 45.2f), ["milan"] = (9.2f, 45.46f), ["verona"] = (11f, 45.4f), ["kavala"] = (24.4f, 41f),
    };

    private static readonly string[] Sea =
    [
        "smyrna lemnos dardanelles marmara bosphorus", "marmara mudanya bosphorus", "lemnos athos thermaic", "smyrna chios cythera zante corfu otranto adriatic lagoon", "athos chios rhodes cyprus rosetta",
        "lemnos chios", "smyrna rhodes", "rosetta crete cythera malta bon algiers alboran gibraltar", "zante malta", "bon sardinia provence", "algiers provence", "crete zante",
        "gibraltar vincent lisbon finisterre ushant wight dover thames texel", "dover texel", "gibraltar safi", "vincent safi canaries blanco verde palmas", "canaries finisterre", "canaries lisbon", "verde bahia trindade", "bahia salvador",
        "vincent sanlucar gibraltar", "sanlucar canaries trades dominica jamaica yucatan veracruz", "dominica curacao portobelo", "veracruz havana bahamas bermuda azores vincent", "portobelo jamaica", "yucatan havana", "azores finisterre", "nicoya galapagos callao", "acapulco huatulco nicoya", "acapulco revillagigedo west", "rouen havre wight", "havre dover", "ushant banks gaspe saguenay",
        "verde ascension trindade cape agulhas natal comoros malindi arabia gujarat", "suez qusayr jeddah mandeb aden arabia", "arabia hormuz", "gujarat hormuz", "gujarat comorin galle aceh straits malacca johor champa pearl", "aden comorin",
        "naniwa harima bingo suo kanmon hirado kikai amami formosa pearl", "naniwa kii enshu izu", "kanmon tsushima", "johor siam menam",
        "johor bangka japara madura makassar buton buru ternate", "galle nagapattinam aceh", "manila mindoro bernardino espiritu ladrones ocean", "manila bolinao pearl", "bolinao luzon formosa", "luzon amami", "manila palawan brunei johor", "mindoro panay zamboanga sangihe ternate", "manila champa",
    ];
    private static readonly string[] Land =
    [
        "smyrna afyon sivas erzurum tabriz qazvin", "bosphorus izmit sivas", "mudanya izmit afyon konya aleppo mosul baghdad hamadan", "qazvin hamadan", "hamadan yazd farah kandahar lahore agra ajmer gujarat",
        "qazvin mashhad bukhara kashgar turfan dunhuang xian hunan pearl", "thermaic kavala edirne bosphorus", "yazd mashhad", "suez cairo rosetta",
        "paris dijon lyon cenis milan verona", "lyon avignon", "lahore kabul balkh bukhara", "agra burhanpur gujarat", "burhanpur golconda", "agra etawah allahabad patna",
        "beijing linqing yangzhou hangzhou meiling pearl", "beijing taiyuan xian", "beijing zhangjiakou", "beijing shanhaiguan shenyang uiju seoul", "hunan yangzhou", "naniwa kyoto biwa tsuruga",
        "timbuktu araouan taoudenni tuat tafilalt marrakesh", "tuat tidikelt ghadames", "timbuktu debo djenne", "debo segou kangaba", "timbuktu gao agades katsina",
        "veracruz xalapa puebla mexico queretaro zacatecas durango parral elpaso santafe", "mexico chilpancingo acapulco", "puebla oaxaca tehuantepec soconusco guatemala", "mexico patzcuaro guadalajara",
    ];

    // The isthmus is short, but goods change ship there and pay for it: ships bound for the ocean sooner round the Cape.
    private const float Isthmus = 115;

    private static readonly Dictionary<string, List<(string To, float Length, bool Wet)>> Net = Weave();

    private static float Far((float X, float Y) a, (float X, float Y) b) =>
        new Vector2((a.X - b.X) * Mathf.Cos(Mathf.DegToRad((a.Y + b.Y) / 2)), a.Y - b.Y).Length();

    private static Dictionary<string, List<(string, float, bool)>> Weave()
    {
        var net = Points.Keys.ToDictionary(p => p, _ => new List<(string, float, bool)>());
        void Tie(string line, bool wet)
        {
            var stops = line.Split(' ');
            for (var i = 1; i < stops.Length; i++)
            {
                var length = Far(Points[stops[i - 1]], Points[stops[i]]);
                net[stops[i - 1]].Add((stops[i], length, wet));
                net[stops[i]].Add((stops[i - 1], length, wet));
            }
        }
        foreach (var line in Sea) Tie(line, true);
        foreach (var line in Land) Tie(line, false);
        // For ships the isthmus of Suez is a costly portage.
        net["rosetta"].Add(("suez", Isthmus, true));
        net["suez"].Add(("rosetta", Isthmus, true));
        return net;
    }

    /// The way points between two places, as longitude and latitude pairs without the ends.
    public static float[] Way(float fromX, float fromY, float toX, float toY, bool ship)
    {
        // A place may lie on a river or behind a cape, so both ends try the near points and the shortest whole way wins.
        Dictionary<string, float> Near((float X, float Y) at) => Points.Where(p => Net[p.Key].Any(e => e.Wet == ship)).OrderBy(p => Far(p.Value, at)).Take(2)
            .ToDictionary(p => p.Key, p => Far(p.Value, at) * 1.3f);
        var (start, goal) = (Near((fromX, fromY)), Near((toX, toY)));
        var cost = new Dictionary<string, float>(start);
        var before = new Dictionary<string, string>();
        var open = new HashSet<string>(start.Keys);
        while (open.Count > 0)
        {
            var at = open.MinBy(p => cost[p])!;
            open.Remove(at);
            foreach (var (to, length, wet) in Net[at])
            {
                if (wet != ship) continue;
                var sum = cost[at] + length;
                if (cost.TryGetValue(to, out var known) && known <= sum) continue;
                cost[to] = sum;
                before[to] = at;
                open.Add(to);
            }
        }
        var ends = goal.Where(g => cost.ContainsKey(g.Key)).ToList();
        if (ends.Count == 0) return [];
        var way = new List<string>();
        for (var at = ends.MinBy(g => cost[g.Key] + g.Value).Key; at != null; at = before.GetValueOrDefault(at)) way.Insert(0, at);
        return [.. way.SelectMany(p => new[] { Points[p].X, Points[p].Y })];
    }
}
