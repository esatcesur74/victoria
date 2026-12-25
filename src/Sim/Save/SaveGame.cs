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

    // This content, by city, and the content it replaced.
    private static readonly Dictionary<string, string> BeforeEstateAnswers = new()
    {
        ["E121F26F10A7BB09D328CF9C61AF7B2A91A937195EBAF7F412B6B8048367A9B7"] = "B880E3C08B78F964485B8532E41DB9AF8D4F69FE7C06A5DE7CF463F29483CA03", // amsterdam_1600
        ["D5192707992A5E6F2C41ED412EC2165902B90EDCDBB59132A28D660244C4D815"] = "CFF496D75B63E70E95510429E7341ED6E41E779C2288D5632814959FCD74FCCC", // bursa_1600
        ["478BAF84F6220518C36539D232B3297D0294123D26A02B81FDB835C89EC47CF5"] = "D168B1034945075736E102D5588ABA02E8E8762D09CA4B01D9DF61EF0BFF6D2C", // isfahan_1600
        ["6758CB5497578CC81A6CD5CC122246CBE8ABB89DDF4FA9AA7289AEA5AF3BDAA5"] = "99F4757995C7BA5B792235951D16237FBCEB4A7C2CA4CEBD88AC1FB2A6DA0DCD", // istanbul_1600
        ["C144727147614A2EAC571FDE980FE9222D630C10442FC6E78EA485EEEA51E00A"] = "F79BBA6B4F525406E1E4FC7BE1DB7951B4215EB6A28AB6DD73A991D4BBA50667", // izmir_1600
        ["00D94A7DA6B104F5B1EB1EEFE55195AB92A1D854145EF2C98E9C46F0ABBE75A1"] = "1A817EE41A42D34CAA72128057146E813198747E45F074F3F3B35956457528A3", // selanik_1600
        ["F79C3DE82E08AEEEB9A467F70DC5E4DF10811ECAF1DB837EC3437747CC301541"] = "79196ED9D2E3D32C8621A4CF7B0938B605DFDFA5E84842343BF4002E0139F74C", // surat_1600
        ["F7F6AE448FEA6EA3279EBDAF6200B9ECD94A264CF35D626C8EDF1CF18EB09A54"] = "9C87B180E9E0604A2CD415787AFBBC2996A289C1DC06EE240C7AF1CABB960A7D", // venice_1600
        // These cities were given the ships that their own sea lanes had lacked.
        ["F37532ECA8D7886E7F9269F3E30183291295C1B6F0A1DB80387DBC3CEF58BC9C"] = "9988491C4C44716E9741101BC6F78D4C3A61CB58208A5C88E192D1A2D303E825", // lisbon_1600
        ["788F0D75499ACC094C4F3BB8AF7142C96C4C20E53331AD52586779EDB22FAEB3"] = "F9CE407E536F82577F610B386CF792608FA2F991C214C394342C1163D64EF4AC", // london_1600
        ["D236FD19A642DAC18DD90779FB19BA2D7073C832E6F5C669B83B4FC2BE37C1E8"] = "0D605485C0D15EC533D026352EB8D8575993A112C22D112C9760BFBE9CCA0370", // malacca_1600
        ["61A0784432E66DF8D3A764E6460DB7DBA4DE89A08A146D9D415D0431E2E9660C"] = "7A31E7557006DC2F19A2CAFECD26D5D290E985AB42D023B4B80C3D5FC70E1C14", // manila_1600
        ["4F4092417E3C23D6447E780C70DC85F37A17BAA176317CE9D4B6698C8E3701EB"] = "0CAE61FEA23705A92A0A77EFBBF2CC12D0385DC64952C377713E493893097B2C", // osaka_1600
        ["0E5286A88728EA7AEBA2F8DF3F9F7AEF7204385A9061E92B290CDDD16AA7F6B1"] = "619EADF857FF327FEA86DFC3C268089F3EF80AABFF8FA9F6D623035E5583C7CF", // paris_1600
        ["6D82DE65A8C0C29313BAAA8B66E997E86E655E582EE6764BD9087875ADACCFE9"] = "CBC0C2404E3837C11D83CE185ED26E7E681E15182595D242DEC725A38B2C421B", // seville_1600
    };

    private static void Migrate(SimState state, int version, Definitions defs)
    {
        const string priorCatalogue = "E7720E7AE4A2D67C0623AFA9FF9A8F965B3A2AEAA9F235D7877E133440DA0294";
        const string regionalCatalogue = "F79BBA6B4F525406E1E4FC7BE1DB7951B4215EB6A28AB6DD73A991D4BBA50667";
        // The estates' answers to five events changed no goods, prices or places: a save from just before fits as it is.
        var before = BeforeEstateAnswers.GetValueOrDefault(defs.Fingerprint, defs.Fingerprint);
        var estatesOnly = before != defs.Fingerprint && state.DefinitionFingerprint == before;
        // Moving regional defaults into city data did not change any price basis.
        var regionalOnly = estatesOnly || state.DefinitionFingerprint == priorCatalogue && before == regionalCatalogue;
        var recalibrated = state.DefinitionFingerprint != defs.Fingerprint && !regionalOnly;
        // Only these measured catalogue revisions may migrate into this exact content.
        var knownUpgrade = before == regionalCatalogue &&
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
