using System.Text.Json;
using Sim.Core;
using Sim.Data;
namespace Sim.Save;

public static class SaveGame
{
    private sealed record Envelope(int Version, SimState State);
    /// Commands the game itself keeps in a save; the reports keep them all. Nothing in the game replays them; they only help to trace a fault.
    public const int CommandsKept = 1000;
    public static void Write(SimState state, string path, int commands = int.MaxValue)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var temporary = full + ".tmp";
        File.WriteAllText(temporary, $"{{\"version\":5,\"state\":{state.Json(commands, true)}}}");
        // INT-07: the previous good save stays beside the new one as a backup.
        if (File.Exists(full)) File.Copy(full, full + ".bak", true);
        File.Move(temporary, full, true);
    }

    public static string Backup(string path) => Path.GetFullPath(path) + ".bak";

    // INT-24: the city a save belongs to, read before its definitions are loaded. A save from
    // before city choice carries no id and is Izmir.
    public static string CityOf(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var top in doc.RootElement.EnumerateObject())
            if (top.Name.Equals("state", StringComparison.OrdinalIgnoreCase) && top.Value.ValueKind == JsonValueKind.Object)
                foreach (var p in top.Value.EnumerateObject())
                    if (p.Name is "city_id" or "cityId" or "CityId" && p.Value.ValueKind == JsonValueKind.String) return p.Value.GetString()!;
        return "izmir_1600";
    }

    // INT-07: reads the save; if it is missing, half written or corrupt, falls back to the
    // previous save. Content from another city or catalogue is never silently replaced.
    public static SimState ReadOrBackup(Definitions defs, string path, out bool fromBackup)
    {
        fromBackup = false;
        try { return Read(defs, path); }
        catch (Exception e) when ((e is JsonException or IOException || e is InvalidDataException { Message: "Empty save." or "Invalid simulation state." })
                                  && File.Exists(Backup(path)))
        {
            fromBackup = true;
            return Read(defs, Backup(path));
        }
    }
    public static SimState Read(Definitions defs, string path)
    {
        var save = JsonSerializer.Deserialize<Envelope>(File.ReadAllText(path), Definitions.Json) ?? throw new InvalidDataException("Empty save.");
        if (save.Version is not (1 or 2 or 3 or 4 or 5)) throw new InvalidDataException("Unsupported save version.");
        // Version 1 has no event settings; property defaults migrate it to historical mode.
        if (save.State.EventMode is not ("historical" or "alternative") || save.State.HistoricalShiftYears is < 0 or > 100)
            throw new InvalidDataException("Invalid event settings.");
        Migrate(save.State, save.Version, defs);
        if (save.State.Random.State == 0 || save.State.Pops.Any(p => p.Size < 0)) throw new InvalidDataException("Invalid simulation state.");
        return save.State;
    }

    private static void Migrate(SimState state, int version, Definitions defs)
    {
        const string priorCatalogue = "E7720E7AE4A2D67C0623AFA9FF9A8F965B3A2AEAA9F235D7877E133440DA0294";
        const string regionalCatalogue = "F79BBA6B4F525406E1E4FC7BE1DB7951B4215EB6A28AB6DD73A991D4BBA50667";
        // Moving regional defaults into city data did not change any price basis.
        var regionalOnly = state.DefinitionFingerprint == priorCatalogue && defs.Fingerprint == regionalCatalogue;
        var recalibrated = state.DefinitionFingerprint != defs.Fingerprint && !regionalOnly;
        // Only these measured catalogue revisions may migrate into this exact content.
        var knownUpgrade = defs.Fingerprint == regionalCatalogue &&
            ((version < 5 && state.DefinitionFingerprint == "B021220BA5060C58B2AF4BD757A138C3139EA3A994279582B0138041AD8A5853") ||
             (version <= 5 && state.DefinitionFingerprint is "56F77FC1EE6E06FD26ACBCE4C792FD80A6CDCDA51581DA74BE0940002021820C" or "50CA1DF6B89C109505B7526FF5026F8EC6EC47A3E5DE91E2D02E8F104CB66994" or "F76DE685E16A7BE85369A3084CE8314B905CF1389FB48AE2BE8C76A571F8AAA1"));
        if ((recalibrated && !knownUpgrade) || state.CityId != defs.City.Id) throw new InvalidDataException("Save definitions differ from installed content.");
        state.DefinitionFingerprint = defs.Fingerprint;
        if (recalibrated)
            foreach (var (id, m) in state.Market)
            {
                var basis = defs.Goods[id].BasePrice;
                m.FreePrice = Math.Clamp(m.FreePrice, basis * .25, basis * 1.75);
                m.Price = state.Policies.PriceCaps.ContainsKey(id) ? Math.Min(m.Price, basis * 1.75) : Math.Clamp(m.Price, basis * .25, basis * 1.75);
            }
        state.Defs = defs;
        Economy.CityEconomy.EnsureCities(state);
        if (state.CityId == "izmir_1600")
            foreach (var pop in state.Pops) pop.EnsureResidence();
        // Version 5 initializes fractional demographics and training through property defaults.
        if (version < 5)
            foreach (var p in state.Pops) p.MigrationRemainder = 0;
        // Earlier saves start new fiscal ledgers at zero; completed taxes are not reconstructed.
        if (version < 4 && state.Flags.Contains("inspection_report"))
        {
            state.InspectionFindings = 1;
            state.InspectionProbationUntil = state.Week + 156;
        }
        if (version < 3)
        {
            foreach (var m in state.Modifiers.Where(m => m.Id == "bad_harvest").ToArray())
            {
                state.Modifiers.Remove(m);
                var next = state.Week + (25 - state.WeekOfYear + 52) % 52;
                foreach (var grain in new[] { "wheat", "barley" })
                    state.Modifiers.Add(new() { Id = $"bad_harvest_{grain}", Target = $"harvest:{grain}", Multiplier = m.Multiplier, ExpiresWeek = next + 1 });
            }
        }
        if (state.ReviewCheckpointJson is string json)
        {
            var checkpoint = JsonSerializer.Deserialize<SimState>(json, Definitions.Json)!;
            checkpoint.ReviewCheckpointJson = null;
            checkpoint.CommandLog = [];
            Migrate(checkpoint, version, defs);
            state.ReviewCheckpointJson = JsonSerializer.Serialize(checkpoint, Definitions.Json);
        }
    }
}
