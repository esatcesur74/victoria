namespace Victoria.UI;

/// English wording for the interface. The simulation's data files stay Turkish;
/// anything without an entry here falls back to the data text.
public static class Lexicon
{
    public static readonly Dictionary<string, string> Estates = new()
    {
        ["yeniceri"] = "Janissaries", ["ulema"] = "Ulema", ["tuccarlar"] = "Merchants",
        ["loncalar"] = "Guilds", ["koyluler"] = "Peasants", ["frenk_konsolosluklari"] = "Frankish consuls",
    };

    public static readonly Dictionary<string, string> Portraits = new()
    {
        ["yeniceri"] = "yeniceri", ["ulema"] = "ulema", ["tuccarlar"] = "tuccarlar",
        ["loncalar"] = "loncalar", ["koyluler"] = "koylu", ["frenk_konsolosluklari"] = "konsolos",
    };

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
