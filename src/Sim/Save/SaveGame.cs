using System.Text.Json;
using Sim.Core;
using Sim.Data;
namespace Sim.Save;

public static class SaveGame
{
    private sealed record Envelope(int Version, SimState State);
    public static void Write(SimState state, string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var temporary = full + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new Envelope(2, state), Definitions.Json));
        File.Move(temporary, full, true);
    }
    public static SimState Read(Definitions defs, string path)
    {
        var save = JsonSerializer.Deserialize<Envelope>(File.ReadAllText(path), Definitions.Json) ?? throw new InvalidDataException("Empty save.");
        if (save.Version is not (1 or 2)) throw new InvalidDataException("Unsupported save version.");
        // Version 1 has no event settings; property defaults migrate it to historical mode.
        if (save.State.EventMode is not ("historical" or "alternative") || save.State.HistoricalShiftYears is < 0 or > 100)
            throw new InvalidDataException("Invalid event settings.");
        if (save.State.DefinitionFingerprint != defs.Fingerprint || save.State.CityId != defs.City.Id) throw new InvalidDataException("Save definitions differ from installed content.");
        save.State.Defs = defs;
        if (save.State.Random.State == 0 || save.State.Pops.Any(p => p.Size < 0)) throw new InvalidDataException("Invalid simulation state.");
        return save.State;
    }
}
