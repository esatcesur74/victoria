namespace Sim.Data;

// Contract for campaign data authors. A route may describe a region, not one city.
public sealed record CityIdentity(string City, string Country, string Region, string? Market)
{
    public string Start => City + "_1600";
    public static IReadOnlyList<CityIdentity> Catalog { get; } = Array.AsReadOnly<CityIdentity>([
        new("izmir", "ottoman", "aydin", null),
        new("istanbul", "ottoman", "marmara", "istanbul"),
        new("bursa", "ottoman", "marmara", null),
        new("selanik", "ottoman", "rumelia", null),
        new("kahire", "ottoman", "misir", "alexandria"),
        new("venice", "venetian", "veneto", "venice"),
        new("amsterdam", "dutch", "holland", "amsterdam"),
        new("london", "english", "middlesex", "london"),
        new("lisbon", "portuguese", "estremadura", "lisbon"),
        new("seville", "castilian", "andalusia", "seville"),
        new("paris", "french", "ile_de_france", "marseille"),
        new("isfahan", "safavid", "central_iran", "persia"),
        new("agra", "mughal", "hindustan", "india"),
        new("surat", "mughal", "gujarat", "india"),
        new("beijing", "chinese", "zhili", "china"),
        new("osaka", "japanese", "settsu", "japan"),
        new("malacca", "portuguese", "estado_da_india", "malacca"),
        new("manila", "castilian", "luzon", "manila"),
        new("timbuktu", "moroccan", "nijer", "timbuktu"),
        new("mexico", "castilian", "anahuac", "mexico")
    ]);

    private static readonly HashSet<string> Markets =
    [
        "izmir", "istanbul", "venice", "marseille", "london", "amsterdam", "alexandria",
        "persia", "india", "china", "north_africa", "sub_saharan", "nile", "brazil", "new_spain", "tierra_firme", "seine", "seville", "new_france",
        "yamuna", "ajmer", "surat", "deccan", "bukhara",
        "jiangnan", "linqing", "shanxi", "mongols", "korea", "macao",
        "setouchi", "kinai", "hokuriku", "kyushu", "ryukyu", "siam", "edo",
        "java", "johor", "coromandel", "moluccas", "goa",
        "acapulco", "japan", "borneo", "provinces",
        "jenne", "taudeni", "tuat", "ghadames", "mali", "hausa",
        "chalco", "puebla", "zacatecas", "guatemala", "veracruz", "galleon", "peru"
    ];

    public static CityIdentity Resolve(string id) =>
        Catalog.SingleOrDefault(x => x.City == id || x.Start == id)
        ?? throw new InvalidDataException($"Bilinmeyen şehir: {id}");

    public static void Validate(CityDef city, string region, IEnumerable<string> localCities)
    {
        var start = Resolve(city.Id);
        if (start.Start != city.Id || start.Country != city.Jurisdiction || start.Region != region)
            throw new InvalidDataException("Şehir, yönetim veya bölge uyuşmuyor.");
        var seen = new HashSet<string> { start.City };
        foreach (var id in localCities)
        {
            var target = Resolve(id);
            if (target.City != id || !seen.Add(id)) throw new InvalidDataException("Geçersiz yerel şehir.");
        }
        var routes = new HashSet<string>();
        foreach (var route in city.Routes)
            if (!Markets.Contains(route.Id) ||
                route.Id == start.Market || route.Id == start.City || !routes.Add(route.Id))
                throw new InvalidDataException($"Geçersiz dış pazar: {route.Id}");
    }
}
