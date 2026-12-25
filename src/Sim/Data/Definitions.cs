using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Sim.Data;

public sealed class GoodDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public double BasePrice { get; set; }
    public bool Storable { get; set; } = true;
    public double SpoilRateWeekly { get; set; }
    public string? SubstitutionGroup { get; set; }
    public double SubstitutionWeight { get; set; } = 1;
    public bool Preferred { get; set; }
    public int AvailableFrom { get; set; } = 1600;
}

public sealed class BuildingDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Sector { get; set; } = "";
    public Dictionary<string, double> BuildCost { get; set; } = [];
    public int BuildWeeks { get; set; } = 12;
    public string[] SlotTypes { get; set; } = ["urban"];
    public Dictionary<string, int> Workforce { get; set; } = [];
    public string[] ProductionMethods { get; set; } = [];
    public string[] OwnerTypes { get; set; } = ["merchant", "vakif", "state"];
    public bool PublicWorks { get; set; }
    public double StorageCapacity { get; set; }
    public double HarvestMultiplier { get; set; } = 1;
    public int[] HarvestWeeks { get; set; } = [];
    public int AvailableFrom { get; set; } = 1600;
}

public sealed class MethodDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public Dictionary<string, double> Inputs { get; set; } = [];
    public Dictionary<string, double> Outputs { get; set; } = [];
    public double WorkforceMult { get; set; } = 1;
    public Dictionary<string, string> Requires { get; set; } = [];
}

public sealed class ProfessionDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string LegalStatus { get; set; } = "reaya";
    public double BaseWage { get; set; } = 24;
    public bool TaxExempt { get; set; }
    public Dictionary<string, double> ZumreWeights { get; set; } = [];
}

public sealed class MilletDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool PaysCizye { get; set; }
    public double? CustomsRateOverride { get; set; }
    public Dictionary<string, double> TradeNetworkBonus { get; set; } = [];
    public Dictionary<string, double> InvestmentWeights { get; set; } = [];
}

public sealed class NeedDef
{
    public string Id { get; set; } = "";
    public string Tier { get; set; } = "basic";
    public string Group { get; set; } = "";
    public double[][] PerCapitaWeeklyByWealth { get; set; } = [];
    public double Quantity(int wealth)
    {
        var points = PerCapitaWeeklyByWealth;
        if (points.Length == 0) return 0;
        if (wealth <= points[0][0]) return points[0][1];
        for (var i = 1; i < points.Length; i++)
            if (wealth <= points[i][0])
                return points[i-1][1] + (points[i][1]-points[i-1][1]) *
                    (wealth-points[i-1][0]) / (points[i][0]-points[i-1][0]);
        return points[^1][1];
    }
}

public sealed class EstateDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string[] PowerSources { get; set; } = [];
    public double InstitutionalPower { get; set; }
    public string[] Likes { get; set; } = [];
    public string[] Dislikes { get; set; } = [];
    public Dictionary<string, double> BonusIfSatisfied { get; set; } = [];
    public JsonElement Cost { get; set; }
    public double RevoltThreshold { get; set; } = 20;
}

public sealed record RegionalSource(string Name, int Residents, long Treasury, string Material, string Product,
    double Supply, double WorkshopCapacity, double NeedPerResident, double InputPerUnit = 1,
    string SupplyRoute = "", double ImportedShare = 0, double OpeningStock = 0, double WinterPremium = 0);

public sealed class CityDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int StartYear { get; set; } = 1600;
    public int EndYear { get; set; } = 1700;
    public long Treasury { get; set; } = 50000;
    public long AnnualRemittance { get; set; } = 500;
    public string Background { get; set; } = "";
    public string Jurisdiction { get; set; } = "ottoman";
    // INT-02/26: the route id that stands for this city's own market (e.g. "venice" for a
    // Venetian start). Empty for İzmir, whose market is not a route. A city never trades with itself.
    public string Market { get; set; } = "";
    // INT-17/26: the estate that plays the guilds' part (training, workshop permits).
    public string Guild { get; set; } = "loncalar";
    public Dictionary<string, RegionalSource> RegionalSources { get; set; } = [];
    public double AnnualInflation { get; set; } = .015;
    public List<Core.Pop> Pops { get; set; } = [];
    public List<Core.Building> Buildings { get; set; } = [];
    public List<Core.Owner> Owners { get; set; } = [];
    public List<Core.Warehouse> Warehouses { get; set; } = [];
    public List<Core.TradeRoute> Routes { get; set; } = [];
    public List<Core.Ship> Ships { get; set; } = [];
    public string[] Events { get; set; } = [];
}

public sealed class SlotDef
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "urban";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
}

public sealed class Definitions
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };
    public Dictionary<string, GoodDef> Goods { get; private set; } = [];
    public Dictionary<string, BuildingDef> Buildings { get; private set; } = [];
    public Dictionary<string, MethodDef> Methods { get; private set; } = [];
    public Dictionary<string, ProfessionDef> Professions { get; private set; } = [];
    public Dictionary<string, MilletDef> Millets { get; private set; } = [];
    public Dictionary<string, EstateDef> Estates { get; private set; } = [];
    public List<NeedDef> Needs { get; private set; } = [];
    public Dictionary<string, Events.EventDef> Events { get; private set; } = [];
    public CityDef City { get; private set; } = new();
    public List<SlotDef> Slots { get; private set; } = [];
    public Dictionary<string, Politics.RuleDef> Rules { get; private set; } = [];
    public Dictionary<string, Politics.GoalDef> Goals { get; private set; } = [];
    public string Fingerprint { get; private set; } = "";

    public static Definitions Load(string root, string city = "izmir_1600")
    {
        if (!Regex.IsMatch(city, "^[a-z0-9_]+$")) throw new InvalidDataException("Invalid city ID.");
        var d = new Definitions
        {
            Goods = Index(Read<List<GoodDef>>(root, "goods.json"), x => x.Id),
            Buildings = Index(Read<List<BuildingDef>>(root, "buildings.json"), x => x.Id),
            Methods = Index(Read<List<MethodDef>>(root, "production_methods.json"), x => x.Id),
            Professions = Index(Read<List<ProfessionDef>>(root, "professions.json"), x => x.Id),
            Millets = Index(Read<List<MilletDef>>(root, "millets.json"), x => x.Id),
            // INT-02: a start may bring its own estates; otherwise the shared Ottoman list.
            Estates = Index(Read<List<EstateDef>>(root, File.Exists(Path.Combine(root, "cities", city, "zumre.json")) ? $"cities/{city}/zumre.json" : "zumre.json"), x => x.Id),
            Needs = Read<List<NeedDef>>(root, "needs.json"),
            City = Read<CityDef>(root, $"cities/{city}/city.json"),
            Slots = Read<List<SlotDef>>(root, $"cities/{city}/slots.json")
        };
        var events = new List<Events.EventDef>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "events"), "*.json").Order(StringComparer.Ordinal))
            events.Add(Read<Events.EventDef>(root, Path.GetRelativePath(root, file)));
        // INT-09: a city loads only its own events, so İzmir's earthquake never strikes Venice.
        d.Events = Index(events.Where(e => d.City.Events.Contains(e.Id)), e => e.Id);
        d.Rules = Index((Directory.Exists(Path.Combine(root,"rules",d.City.Jurisdiction)) ? Directory.GetFiles(Path.Combine(root,"rules",d.City.Jurisdiction),"*.json") : []).Order(StringComparer.Ordinal).Select(f=>Read<Politics.RuleDef>(root,Path.GetRelativePath(root,f))),r=>r.Id);
        d.Goals = Index(Directory.GetFiles(Path.Combine(root,"goals"),"*.json").Order(StringComparer.Ordinal).Select(f=>Read<Politics.GoalDef>(root,Path.GetRelativePath(root,f))),g=>g.Id);
        d.Validate();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // INT-06: other cities' folders are not part of this game's content, so adding a start
        // never invalidates saves of another city.
        var own = Path.Combine("cities", city) + Path.DirectorySeparatorChar;
        foreach (var file in Directory.GetFiles(root, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                     .Where(f => Path.GetRelativePath(root, f) is var rel && (!rel.StartsWith("cities" + Path.DirectorySeparatorChar) || rel.StartsWith(own))))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file).Replace('\\', '/')));
            hash.AppendData(File.ReadAllBytes(file));
        }
        d.Fingerprint = Convert.ToHexString(hash.GetHashAndReset());
        return d;
    }

    private static T Read<T>(string root, string path)
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(root, path)), Json)
                ?? throw new InvalidDataException($"Empty definition: {path}"); }
        catch (Exception e) when (e is JsonException or IOException)
        { throw new InvalidDataException($"Cannot load {path}: {e.Message}", e); }
    }

    private static Dictionary<string, T> Index<T>(IEnumerable<T> items, Func<T, string> key)
    {
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var id = key(item);
            if (!Regex.IsMatch(id, "^[a-z][a-z0-9_]*$") || !result.TryAdd(id, item))
                throw new InvalidDataException($"Invalid or duplicate ID: {id}");
        }
        return result;
    }

    // Legal systems a city file may name; each has its own rules folder (or none).
    public static readonly string[] Jurisdictions = ["ottoman", "venetian", "dutch", "english", "portuguese", "castilian", "french", "safavid", "mughal", "chinese", "japanese", "moroccan"];

    public void Validate()
    {
        void Require(bool valid, string error) { if (!valid) throw new InvalidDataException(error); }
        foreach (var (id, profile) in City.RegionalSources)
        {
            Require(!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(profile.Name)
                && profile.Residents > 0 && profile.Treasury >= 0 && profile.Material != profile.Product
                && Goods.ContainsKey(profile.Material) && Goods.ContainsKey(profile.Product)
                && profile.Supply >= 0 && profile.WorkshopCapacity > 0 && profile.InputPerUnit > 0
                && profile.NeedPerResident > 0 && profile.OpeningStock >= 0 && profile.WinterPremium is >= 0 and <= 1,
                $"Invalid regional source: {id}");
            Require(profile.ImportedShare is >= 0 and <= 1 && (profile.ImportedShare == 0
                ? profile.SupplyRoute == ""
                : City.Routes.Any(r => r.Id == profile.SupplyRoute && r.ImportGoods.Contains(profile.Material))),
                $"Invalid import origin: {id}");
        }
        foreach (var g in Goods.Values)
            Require(double.IsFinite(g.BasePrice) && g.BasePrice > 0 && g.SpoilRateWeekly is >= 0 and <= 1 && g.SubstitutionWeight > 0, $"Invalid good: {g.Id}");
        foreach (var m in Methods.Values)
        {
            foreach (var (id, amount) in m.Inputs.Concat(m.Outputs))
                Require(Goods.ContainsKey(id) && double.IsFinite(amount) && amount >= 0, $"Method {m.Id}: invalid good {id}");
            Require(m.WorkforceMult > 0, $"Invalid workforce multiplier: {m.Id}");
        }
        foreach (var b in Buildings.Values)
        {
            Require(b.ProductionMethods.All(Methods.ContainsKey), $"Building {b.Id}: unknown method");
            Require(b.Workforce.All(w => Professions.ContainsKey(w.Key) && w.Value >= 0), $"Building {b.Id}: invalid workforce");
            Require(b.BuildCost.All(c => Goods.ContainsKey(c.Key) && c.Value >= 0), $"Building {b.Id}: invalid construction goods");
            Require(b.BuildWeeks > 0 && b.StorageCapacity >= 0, $"Building {b.Id}: invalid construction/storage");
        }
        var ownerIds = City.Owners.Select(o => o.Id).ToHashSet();
        var slots = Index(Slots, x => x.Id);
        Require(ownerIds.Count == City.Owners.Count, "Duplicate owners");
        foreach (var p in City.Pops)
            Require(Professions.ContainsKey(p.Profession) && Millets.ContainsKey(p.Millet) && p.Size >= 0 && p.Wealth is >= 1 and <= 99, $"Invalid population: {p.Id}");
        foreach (var b in City.Buildings)
            Require(Buildings.ContainsKey(b.DefId) && ownerIds.Contains(b.OwnerId) && slots.ContainsKey(b.SlotId) && b.Level > 0, $"Invalid initial building: {b.Id}");
        Require(City.Buildings.Select(b => b.SlotId).Distinct().Count() == City.Buildings.Count, "Duplicate occupied slots");
        foreach (var n in Needs)
        {
            Require(Goods.Values.Any(g => g.SubstitutionGroup == n.Group), $"Need {n.Id}: unknown group {n.Group}");
            double last = -1;
            foreach (var point in n.PerCapitaWeeklyByWealth)
            { Require(point.Length == 2 && point[0] > last && point[1] >= 0, $"Invalid need table: {n.Id}"); last = point[0]; }
        }
        Require(City.Market.Length == 0 || City.Routes.All(r => r.Id != City.Market), $"City {City.Id} has a route to its own market: {City.Market}");
        // INT-05: dates, countries and the references a city file makes to the shared catalogue.
        Require(City.StartYear < City.EndYear, $"City {City.Id}: start year {City.StartYear} must be before end year {City.EndYear}");
        Require(Jurisdictions.Contains(City.Jurisdiction), $"City {City.Id}: unknown jurisdiction {City.Jurisdiction}");
        Require(Estates.Count == 0 || Estates.ContainsKey(City.Guild), $"City {City.Id}: guild estate {City.Guild} is not among its estates");
        Require(City.Routes.Select(r => r.Id).Distinct().Count() == City.Routes.Count, $"City {City.Id}: duplicate route id");
        foreach (var route in City.Routes)
        {
            Require(route.ExportGoods.Concat(route.ImportGoods).All(Goods.ContainsKey),
                $"Route {route.Id}: unknown good {route.ExportGoods.Concat(route.ImportGoods).FirstOrDefault(g => !Goods.ContainsKey(g))}");
            Require(route.OpensYear <= City.EndYear && (route.ClosedFrom is null) == (route.ClosedThrough is null)
                && (route.ClosedFrom is null || route.ClosedFrom <= route.ClosedThrough), $"Route {route.Id}: invalid years");
        }
        foreach (var ship in City.Ships)
            Require(ownerIds.Contains(ship.OwnerId) && City.Routes.Any(r => r.Id == ship.RouteId), $"Ship {ship.Id}: unknown owner or route {ship.RouteId}");
        foreach (var route in City.Routes)
            Require(ownerIds.Contains(route.OwnerId) && Millets.ContainsKey(route.Millet) && route.Prices.All(p => Goods.ContainsKey(p.Key) && p.Value > 0) && route.Capacity >= 0, $"Invalid route: {route.Id}");
        foreach (var w in City.Warehouses)
            Require(ownerIds.Contains(w.OwnerId) && w.Stock.All(p => Goods.ContainsKey(p.Key) && Goods[p.Key].Storable && p.Value >= 0) && w.Stock.Values.Sum() <= w.Capacity, $"Invalid warehouse: {w.Id}");
        Require(City.Events.All(Events.ContainsKey), "Unknown city event");
        foreach (var e in Events.Values) ValidateEvent(e);
        foreach(var r in Rules.Values)
        {
            Require(r.Jurisdiction==City.Jurisdiction && r.Goods.All(Goods.ContainsKey) && r.AppliesToMillets.All(Millets.ContainsKey),$"Invalid rule: {r.Id}");
            Require(new[]{"lax","normal","strict"}.All(r.Enforcement.ContainsKey),$"Rule enforcement missing: {r.Id}");
            Require(r.Enforcement.Values.All(e=>e.Zumre.Keys.All(Estates.ContainsKey)&&e.SmugglingShare is >=0 and <=1&&e.InspectionRiskWeekly is >=0 and <=1),$"Invalid rule effects: {r.Id}");
        }
        foreach(var g in Goals.Values) Require(g.Buildings.All(Buildings.ContainsKey),$"Invalid goal: {g.Id}");
    }

    private void ValidateEvent(Events.EventDef e)
    {
        void Require(bool valid, string detail)
        { if (!valid) throw new InvalidDataException($"Event {e.Id}: {detail}"); }
        Require(double.IsFinite(e.SkipChance) && e.SkipChance is >= 0 and <= 1, "skip_chance must be 0–1");
        Require(e.Variants.Count == 0 || e.Variants.Count is >= 2 and <= 3, "variants must contain 2–3 entries");
        Require(e.Variants.All(v => !string.IsNullOrWhiteSpace(v.Text) && double.IsFinite(v.Severity) && v.Severity > 0), "invalid variant text/severity");
        Require(double.IsFinite(e.MtthMonths) && e.MtthMonths > 0, "invalid mtth_months");
        Require(e.DateWindow.Length == 0 || (e.DateWindow.Length == 2 && e.DateWindow.All(d => Regex.IsMatch(d, @"^\d{4}-(0[1-9]|1[0-2])$")) && string.CompareOrdinal(e.DateWindow[0], e.DateWindow[1]) <= 0), "invalid date_window");
        Require(e.Options.Count > 0, "options required");
        foreach (var c in e.Conditions)
        {
            string Str(string key) => c.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()! : "";
            var type = Str("type");
            var numeric = type is "price_above" or "price_below" or "zumre_above" or "zumre_below" or "treasury_above" or "treasury_below" or "stock_below" or "pop_wealth_below" or "population_above" or "population_below" or "granary_fill_above" or "granary_fill_below" or "frankish_trade_share_above" or "frankish_trade_share_below";
            Require(numeric || type is "date_in_window" or "season_is" or "flag_set", $"unknown condition {type}");
            if (numeric)
            {
                Require(c.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number), $"{type} needs a finite value");
                if (type.StartsWith("granary_fill_", StringComparison.Ordinal) || type.StartsWith("frankish_trade_share_", StringComparison.Ordinal))
                    Require(c.GetProperty("value").GetDouble() is >= 0 and <= 1, $"{type} ratio must be 0–1");
            }
            if (type is "price_above" or "price_below" or "stock_below") Require(Goods.ContainsKey(Str("good")), "unknown condition good");
            if (type is "zumre_above" or "zumre_below") Require(Estates.ContainsKey(Str("zumre")), "unknown condition zumre");
            if (type == "pop_wealth_below" && Str("profession").Length > 0) Require(Professions.ContainsKey(Str("profession")), "unknown condition profession");
            if (type == "season_is") Require(Str("season") is "winter" or "spring" or "summer" or "autumn", "invalid season");
            if (type == "flag_set") Require(Str("flag").Length > 0, "missing flag");
        }
    }
}
