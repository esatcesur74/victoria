using System.Text.Json;
using Sim.Core;
namespace Sim.Events;

public sealed class EventEngine : ISimSystem
{
    public void Step(SimState s)
    {
        if (!s.Features.Events || (s.Week + 1) % 4 != 0 || s.PendingEvent is not null) return;
        foreach (var id in s.Defs.City.Events)
        {
            var e = s.Defs.Events[id];
            if (e.Once && s.EventLastWeek.ContainsKey(id)) continue;
            if (s.EventLastWeek.TryGetValue(id, out var last) && s.Week - last < 52) continue;
            if (!InWindow(s, e) || !e.Conditions.All(c => Evaluate(s, e, c))) continue;
            var probability = e.Historical ? 1 : 1 - Math.Exp(-1 / Math.Max(.01, e.MtthMonths));
            if (s.Random.NextDouble() >= probability) continue;
            s.PendingEvent = id;
            s.EventLastWeek[id] = s.Week;
            s.Paused = true;
            s.Notify(e.Title);
            break;
        }
    }

    public static bool InWindow(SimState s, EventDef e)
    {
        if (e.DateWindow.Length != 2) return true;
        var month = Math.Min(12, s.WeekOfYear * 12 / 52 + 1);
        var current = $"{s.Year:D4}-{month:D2}";
        return string.CompareOrdinal(current, e.DateWindow[0]) >= 0 && string.CompareOrdinal(current, e.DateWindow[1]) <= 0;
    }

    public static bool Evaluate(SimState s, EventDef e, JsonElement c)
    {
        var type = c.GetProperty("type").GetString();
        string Str(string name) => c.TryGetProperty(name, out var p) ? p.GetString() ?? "" : "";
        double Num(string name) => c.TryGetProperty(name, out var p) ? p.GetDouble() : 0;
        return type switch
        {
            "date_in_window" => InWindow(s, e),
            "price_above" => s.Market[Str("good")].Price > Num("value"),
            "price_below" => s.Market[Str("good")].Price < Num("value"),
            "zumre_below" => s.Estates[Str("zumre")].Satisfaction < Num("value"),
            "treasury_below" => s.Treasury < Num("value"),
            "stock_below" => s.Warehouses.Sum(w => w.Stock.GetValueOrDefault(Str("good"))) < Num("value"),
            "pop_wealth_below" => s.Pops.Any(p => (Str("profession").Length == 0 || p.Profession == Str("profession")) && p.Wealth < Num("value")),
            "season_is" => s.Season == Str("season"),
            "flag_set" => s.Flags.Contains(Str("flag")),
            _ => throw new InvalidDataException($"Unknown event condition: {type}")
        };
    }

    public static void Resolve(SimState s, int option)
    {
        if (s.PendingEvent is null) throw new InvalidOperationException("No pending event.");
        var e = s.Defs.Events[s.PendingEvent];
        if (option < 0 || option >= e.Options.Count) throw new ArgumentOutOfRangeException(nameof(option));
        foreach (var effect in e.Options[option].Effects) Apply(s, effect);
        if(e.Id=="plague"){s.PlagueRecoveryUntil=s.Week+52;s.PlagueYearSupplied=true;}
        if(option==0)s.Reputation=Math.Min(100,s.Reputation+1);
        s.Notify($"{e.Title}: {e.Options[option].Label}");
        s.PendingEvent = null;
        // Resolving a crisis leaves the game paused; the player chooses when to resume.
    }

    public static void Apply(SimState s, JsonElement effect)
    {
        foreach (var p in effect.EnumerateObject())
        {
            var v = p.Value;
            switch (p.Name)
            {
                case "treasury": s.AddTreasury(v.GetDouble()); break;
                case "zumre":
                    foreach (var estate in v.EnumerateObject()) s.Estates[estate.Name].EventOpinion += estate.Value.GetDouble();
                    break;
                case "add_pop":
                    var pop = JsonSerializer.Deserialize<Pop>(v.GetRawText(), Data.Definitions.Json)!;
                    if (!s.Defs.Professions.ContainsKey(pop.Profession) || !s.Defs.Millets.ContainsKey(pop.Millet) || pop.Size < 0) throw new InvalidDataException("Invalid event population.");
                    pop.Id = $"arrival_{s.Week}_{s.Pops.Count}";
                    s.Pops.Add(pop); break;
                case "remove_pop_pct":
                    var fraction = Math.Clamp(v.GetDouble(), 0, 1);
                    foreach (var cohort in s.Pops) cohort.Size = (int)(cohort.Size * (1 - fraction));
                    break;
                case "modifier":
                    var modifier = new Modifier
                    {
                        Id = v.GetProperty("id").GetString()!, Target = v.GetProperty("target").GetString()!,
                        Multiplier = v.GetProperty("multiplier").GetDouble(), ExpiresWeek = s.Week + v.GetProperty("weeks").GetInt32()
                    };
                    s.Modifiers.RemoveAll(m => m.Id == modifier.Id);
                    s.Modifiers.Add(modifier); break;
                case "set_flag": s.Flags.Add(v.GetString()!); break;
                case "destroy_buildings_pct":
                    foreach (var b in s.Buildings.ToArray())
                    {
                        var destroyed = b.Level * Math.Clamp(v.GetDouble(), 0, 1);
                        var loss = (int)destroyed + (s.Random.NextDouble() < destroyed % 1 ? 1 : 0);
                        b.Level -= loss;
                        if (b.Level <= 0)
                        {
                            s.Buildings.Remove(b);
                            s.Warehouses.RemoveAll(w => w.BuildingId == b.Id);
                        }
                        else foreach (var w in s.Warehouses.Where(w => w.BuildingId == b.Id))
                        {
                            var scale = (double)b.Level / (b.Level + loss);
                            w.Capacity *= scale;
                            foreach (var id in w.Stock.Keys.ToArray()) w.Stock[id] *= scale;
                            foreach(var lot in w.ProducerLots)lot.Quantity*=scale;
                        }
                    }
                    break;
                case "ban_good": s.Policies.BannedGoods.Add(v.GetString()!); break;
                case "route_capacity":
                    s.Routes.First(r => r.Id == v.GetProperty("route").GetString()).CapacityMultiplier = Math.Max(0, v.GetProperty("multiplier").GetDouble());
                    break;
                default: throw new InvalidDataException($"Unknown event effect: {p.Name}");
            }
        }
    }
}
