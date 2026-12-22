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
        ["giray"] = "Giray", ["eflak"] = "the Voivode of Wallachia", ["venedik_soylu"] = "Contarini of Venice", ["ragusa"] = "the nobles of Ragusa",
        ["habsburg"] = "Habsburg", ["nassau"] = "Nassau", ["londra"] = "a London merchant prince", ["gurcu"] = "the princes of Georgia",
        ["babur_emir"] = "a Mughal emir", ["racput"] = "the Rajput rajas", ["safevi_emir"] = "a Safavid emir",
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

    public static string Say(SimState s, Affair affair, string text)
    {
        text = Word().Replace(text, m => Known(s, affair, m.Value) ?? m.Value);
        return text.Replace("Hire a agent at the porte", "Hire an agent at the Porte").Replace("agent at the porte", "agent at the Porte")
            .Replace("1 school(s)", "1 school").Replace("school(s)", "schools").Replace(" %", "%")
            .Replace("İzmir", "Izmir").Replace("İstanbul", "Istanbul").Replace("Selanik", "Salonica").Replace("İsfahan", "Isfahan");
    }

    private static string? Known(SimState s, Affair affair, string id)
    {
        if (affair.Id == "mobility") return Classes.GetValueOrDefault(id);
        if (affair.Id == "dynasty") return Houses.GetValueOrDefault(id);
        if (affair.Group is Affairs.Trade or Affairs.Setup && s.Routes.FirstOrDefault(r => r.Id == id) is { } route) return Names.Of(route.Name).Split(" · ")[0];
        if (affair.Id == "workshops" && s.Buildings.FirstOrDefault(b => b.Id == id) is { } shop) return $"the {Names.Of(s.Defs.Buildings[shop.DefId].Name).ToLowerInvariant()}";
        return null;
    }
}
