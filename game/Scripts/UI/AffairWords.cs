using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Integration;

namespace Victoria.UI;

/// Finishes the wording of the affairs register: identifiers become names, places read in English.
public static partial class AffairWords
{
    [GeneratedRegex(@"\b[a-z][a-z0-9]*(?:_[a-z0-9]+)*\b")]
    private static partial Regex Word();

    private static readonly Dictionary<string, string> Classes = new()
    {
        ["ciftci"] = "farmers", ["irgat"] = "labourers", ["coban"] = "shepherds", ["balikci"] = "fishermen", ["hamal"] = "porters", ["gemici"] = "sailors",
        ["kalfa_cirak"] = "journeymen", ["esnaf_ustasi"] = "master craftsmen", ["tuccar"] = "merchants", ["frenk_tuccar"] = "Frankish merchants",
        ["sarraf"] = "bankers", ["ulema"] = "ulema", ["asker"] = "soldiers", ["multezim"] = "tax farmers",
    };

    private static readonly Dictionary<string, string> Houses = new()
    {
        ["giray"] = "Giray", ["dingguo"] = "the Dukes of Dingguo", ["yangzhou"] = "a salt merchant of Yangzhou", ["yodoya"] = "the Yodoya", ["asano"] = "the Asano of Hiroshima", ["eredia"] = "the Erédias of Malacca", ["goa_fidalgo"] = "a fidalgo house of Goa", ["dasmarinas"] = "the Dasmariñas", ["meksika"] = "a hidalgo house of Mexico", ["velasco"] = "the Velascos, a house of viceroys", ["moctezuma"] = "the heirs of Moctezuma", ["akit"] = "the Aqit, qadis of Timbuktu", ["dra"] = "a sharifian house of the Dra", ["eflak"] = "the Voivode of Wallachia", ["venedik_soylu"] = "Contarini of Venice", ["ragusa"] = "the nobles of Ragusa",
        ["habsburg"] = "Habsburg", ["nassau"] = "Nassau", ["londra"] = "a London merchant prince", ["gurcu"] = "the princes of Georgia",
        ["babur_emir"] = "a Mughal emir", ["racput"] = "the Rajput rajas", ["iskoc"] = "a Scottish earl", ["naip"] = "an Amsterdam regent", ["safevi_emir"] = "a Safavid emir", ["kastilya"] = "a grandee of Castile", ["ceneviz"] = "a Genoese banking house", ["fidalgo"] = "a Portuguese fidalgo", ["lorraine"] = "the ducal house of Lorraine", ["floransa"] = "a Florentine banking house",
    };

    public static readonly (string Group, string Icon, string Short)[] Groups =
    [
        (Affairs.Decisions, "hourglass", "Decisions"), (Affairs.Court, "laurel", "Court"), (Affairs.Estates, "hands", "Estates"),
        (Affairs.Diplomacy, "scroll", "Diplomacy"), (Affairs.Province, "tower", "Province"), (Affairs.Trade, "scales", "Trade"),
        (Affairs.Society, "book", "Society"), (Affairs.Setup, "gears", "New game"),
    ];

    /// The register names the estates of Izmir only; the others take the interface's own names.
    public static void Name(SimState s)
    {
        foreach (var id in s.Defs.Estates.Keys) Affairs.EstateNames[id] = Lexicon.Estate(id, s.Defs);
    }

    public static string Say(SimState s, Affair affair, string text) => Plain(Word().Replace(text, m => Known(s, affair, m.Value) ?? m.Value));

    public static string Plain(string text) => text.Replace("Hire a agent at the porte", "Hire an agent at the Porte").Replace("agent at the porte", "agent at the Porte")
            .Replace("1 school(s)", "1 school").Replace("school(s)", "schools").Replace(" %", "%")
            .Replace("İzmir", "Izmir").Replace("İstanbul", "Istanbul").Replace("Selanik", "Salonica").Replace("İsfahan", "Isfahan");

    [GeneratedRegex(@"^(\p{L}+) (\d[\d.,]*%?)$")]
    private static partial Regex Measure();
    [GeneratedRegex(@"\d{4,}")]
    private static partial Regex Thousands();

    /// "support 55" is set as an entry of the ledger.
    public static string Entry(string line) => Measure().Match(line) is { Success: true } m ? $"{char.ToUpperInvariant(m.Groups[1].Value[0])}{m.Groups[1].Value[1..]}: {m.Groups[2].Value}" : line;

    public static string Price(string price) => Thousands().Replace(price, m => long.Parse(m.Value).ToString("N0"));

    /// What this realm can never do is left out, rather than shown as an order that is always refused.
    public static bool Never(string? blocker) => blocker is "Bu yönetimde böyle bir hak tanınmaz." or "Bu yönetim biçimi seçilemez." or "Bu teklif önerilemez.";

    private static string? Known(SimState s, Affair affair, string id)
    {
        if (affair.Id == "mobility") return Classes.GetValueOrDefault(id);
        if (affair.Id == "dynasty") return Houses.GetValueOrDefault(id);
        if (affair.Group is Affairs.Trade or Affairs.Setup && s.Routes.FirstOrDefault(r => r.Id == id) is { } route) return Names.Of(route.Name).Split(" · ")[0];
        if (affair.Id == "workshops" && s.Buildings.FirstOrDefault(b => b.Id == id) is { } shop) return $"the {Names.Of(s.Defs.Buildings[shop.DefId].Name).ToLowerInvariant()}";
        return null;
    }
}
