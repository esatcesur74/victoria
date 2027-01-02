using System.Text.Json;
using Sim.Core;
namespace Sim.Events;

public sealed class EventEngine : ISimSystem
{
    public static void PrepareSchedules(SimState s)
    {
        if (s.EventMode != "alternative") return;
        foreach (var e in s.Defs.Events.Values.OrderBy(e => e.Id, StringComparer.Ordinal))
        {
            if (!e.Historical || s.EventSchedules.ContainsKey(e.Id)) continue;
            var n = s.HistoricalShiftYears;
            s.EventSchedules[e.Id] = new()
            {
                YearShift = n == 0 ? 0 : (int)(s.Random.NextDouble() * (2 * n + 1)) - n,
                Skipped = s.Random.NextDouble() < e.SkipChance
            };
        }
    }

    public static string PendingText(SimState s)
    {
        if (s.PendingEvent is null) return "";
        var e = s.Defs.Events[s.PendingEvent];
        return s.PendingEventVariant is int index ? e.Variants[index].Text : e.Text;
    }

    public void Step(SimState s)
    {
        if (!s.Features.Events || (s.Week + 1) % 4 != 0 || s.PendingEvent is not null) return;
        PrepareSchedules(s);
        foreach (var id in s.Defs.City.Events)
        {
            var e = s.Defs.Events[id];
            if (s.EventMode == "alternative" && s.EventSchedules.TryGetValue(id, out var schedule) && schedule.Skipped) continue;
            if (e.Once && s.EventLastWeek.ContainsKey(id)) continue;
            if (s.EventLastWeek.TryGetValue(id, out var last) && s.Week - last < 52) continue;
            if (!InWindow(s, e) || !e.Conditions.All(c => Evaluate(s, e, c))) continue;
            if (!e.Historical && !s.Docket.Free(s)) continue;
            var probability = e.Historical ? 1 : 1 - Math.Exp(-1 / Math.Max(.01, e.MtthMonths));
            if (s.Random.NextDouble() >= probability) continue;
            // With the construction start these two announce themselves first and can be prepared for.
            if (Integration.Dangers.Takes(s, id) is { } danger)
            {
                s.EventLastWeek[id] = s.Week;
                s.Dangers.Announce(s, danger);
                break;
            }
            s.PendingEvent = id;
            s.PendingEventVariant = e.Variants.Count == 0 ? null : (int)(s.Random.NextDouble() * e.Variants.Count);
            s.EventLastWeek[id] = s.Week;
            s.Notify(e.Title);
            break;
        }
    }

    public static bool InWindow(SimState s, EventDef e)
    {
        if (e.DateWindow.Length != 2) return true;
        var month = Math.Min(12, s.WeekOfYear * 12 / 52 + 1);
        var shift = s.EventMode == "alternative" && e.Historical && s.EventSchedules.TryGetValue(e.Id, out var schedule) ? schedule.YearShift : 0;
        var current = $"{s.Year - shift:D4}-{month:D2}";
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
            "zumre_above" => s.Estates[Str("zumre")].Satisfaction > Num("value"),
            "treasury_below" => s.Treasury < Num("value"),
            "treasury_above" => s.Treasury > Num("value"),
            "population_below" => s.Population < Num("value"),
            "population_above" => s.Population > Num("value"),
            "granary_fill_below" => GranaryFill(s) < Num("value"),
            "granary_fill_above" => GranaryFill(s) > Num("value"),
            "frankish_trade_share_below" => FrankishTradeShare(s) < Num("value"),
            "frankish_trade_share_above" => FrankishTradeShare(s) > Num("value"),
            "stock_below" => s.Warehouses.Sum(w => w.Stock.GetValueOrDefault(Str("good"))) < Num("value"),
            "pop_wealth_below" => s.Pops.Any(p => (Str("profession").Length == 0 || p.Profession == Str("profession")) && p.Wealth < Num("value")),
            "season_is" => s.Season == Str("season"),
            "flag_set" => s.Flags.Contains(Str("flag")),
            _ => throw new InvalidDataException($"Unknown event condition: {type}")
        };
    }

    private static double GranaryFill(SimState s)
    {
        var warehouses = s.Warehouses.Where(w => w.BuildingId is null || s.Buildings.Any(b => b.Id == w.BuildingId && b.ConstructionWeeks == 0)).ToArray();
        var capacity = warehouses.Sum(w => w.Capacity);
        return capacity <= 0 ? 0 : warehouses.Sum(w => w.Stock.Values.Sum()) / capacity;
    }

    private static double FrankishTradeShare(SimState s)
    {
        var total = s.Routes.Sum(r => r.SettledVolumes.Values.Sum(Math.Abs));
        return total <= 0 ? 0 : s.Routes.Where(r => r.Millet == "frenk").Sum(r => r.SettledVolumes.Values.Sum(Math.Abs)) / total;
    }

    public static void Resolve(SimState s, int option)
    {
        if (s.PendingEvent is null) throw new InvalidOperationException("No pending event.");
        var e = s.Defs.Events[s.PendingEvent];
        if (option < 0 || option >= e.Options.Count) throw new ArgumentOutOfRangeException(nameof(option));
        var severity = s.PendingEventVariant is int index ? e.Variants[index].Severity : 1;
        foreach (var effect in e.Options[option].Effects) Apply(s, effect, severity);
        if(e.Id=="plague"){s.PlagueRecoveryUntil=s.Week+52;s.PlagueYearSupplied=true;}
        if (e.Id is "plague" or "bad_harvest" or "izmir_earthquake") s.DisasterReliefUntil = s.Week + 52;
        if (e.Id == "bad_harvest") s.Dangers.OpenStores(s);
        if (e.Id == "izmir_earthquake")
        {
            s.RebuildingUntil = s.Week + 260;
            s.RebuildingWeeklyCost = (25 + s.Population * .02) * severity;
        }
        s.Notify($"{e.Title}: {e.Options[option].Label}");
        s.PendingEvent = null;
        s.PendingEventVariant = null;
        // Resolving a crisis leaves the game paused; the player chooses when to resume.
    }

    public static void Apply(SimState s, JsonElement effect, double severity = 1)
    {
        foreach (var p in effect.EnumerateObject())
        {
            var v = p.Value;
            switch (p.Name)
            {
                case "treasury":
                    var amount = v.GetDouble() * severity;
                    if (amount < 0) Politics.FiscalObligations.Pay(s, "event", -amount);
                    else s.AddTreasury(amount);
                    break;
                case "zumre":
                    foreach (var named in v.EnumerateObject())
                    {
                        // Events name Izmir's estates; elsewhere the local estate that plays the part is moved.
                        var estate = s.Estates.ContainsKey(named.Name) ? named.Name : Economy.CityWorks.Styles.GetValueOrDefault(s.CityId)?.Parts.GetValueOrDefault(named.Name);
                        if (estate is not null) s.Estates[estate].EventOpinion += named.Value.GetDouble() * severity;
                    }
                    break;
                case "add_pop":
                    var pop = JsonSerializer.Deserialize<Pop>(v.GetRawText(), Data.Definitions.Json)!;
                    if (!s.Defs.Professions.ContainsKey(pop.Profession) || !s.Defs.Millets.ContainsKey(pop.Millet) || pop.Size < 0) throw new InvalidDataException("Invalid event population.");
                    pop.Id = $"arrival_{s.Week}_{s.Pops.Count}";
                    if (s.CityId == "izmir_1600") pop.EnsureResidence();
                    pop.Size = checked((int)(pop.Size * severity));
                    s.Pops.Add(pop); break;
                case "remove_pop_pct":
                    var fraction = Math.Clamp(v.GetDouble() * severity, 0, 1);
                    foreach (var cohort in s.Pops)
                    {
                        var loss = cohort.Size * fraction;
                        cohort.Deaths += loss;
                        cohort.DemographicRemainder -= loss;
                        var change = (int)Math.Truncate(cohort.DemographicRemainder);
                        cohort.Size = Math.Max(0, cohort.Size + change);
                        cohort.DemographicRemainder -= change;
                    }
                    break;
                case "modifier":
                    var modifier = new Modifier
                    {
                        Id = v.GetProperty("id").GetString()!, Target = v.GetProperty("target").GetString()!,
                        Multiplier = ScaleMultiplier(v.GetProperty("multiplier").GetDouble(), severity), ExpiresWeek = s.Week + v.GetProperty("weeks").GetInt32()
                    };
                    if (modifier.Id == "bad_harvest")
                    {
                        var nextHarvest = s.Week + (25 - s.WeekOfYear + 52) % 52;
                        foreach (var grain in new[] { "wheat", "barley" })
                        {
                            var key = $"bad_harvest_{grain}";
                            s.Modifiers.RemoveAll(m => m.Id == key);
                            s.Modifiers.Add(new() { Id = key, Target = $"harvest:{grain}", Multiplier = modifier.Multiplier, ExpiresWeek = nextHarvest + 1 });
                        }
                    }
                    else
                    {
                        s.Modifiers.RemoveAll(m => m.Id == modifier.Id);
                        s.Modifiers.Add(modifier);
                    }
                    break;
                case "set_flag": s.Flags.Add(v.GetString()!); break;
                case "destroy_buildings_pct":
                    foreach (var b in s.Buildings.ToArray())
                    {
                        var destroyed = b.Level * Math.Clamp(v.GetDouble() * severity, 0, 1);
                        var loss = (int)destroyed + (s.Random.NextDouble() < destroyed % 1 ? 1 : 0);
                        b.Level -= loss;
                        if (b.Level <= 0)
                        {
                            if (b.JointTextile) Sim.Economy.Textiles.ReturnPublicCash(s, b);
                            var owner = s.Owners.First(o => o.Id == b.OwnerId);
                            owner.MoneyRemainder += b.MoneyRemainder;
                            var whole = checked((long)Math.Truncate(owner.MoneyRemainder));
                            owner.Cash = checked(owner.Cash + b.Cash + whole);
                            owner.MoneyRemainder -= whole;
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
                    s.Routes.First(r => r.Id == v.GetProperty("route").GetString()).CapacityMultiplier = ScaleMultiplier(v.GetProperty("multiplier").GetDouble(), severity);
                    break;
                default: throw new InvalidDataException($"Unknown event effect: {p.Name}");
            }
        }
    }

    private static double ScaleMultiplier(double value, double severity) => severity == 1 ? value : Math.Max(0, 1 + (value - 1) * severity);
}
