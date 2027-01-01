using Sim.Core;

namespace Sim.Economy;

// How the goods hang together. Three kinds of thread tie them:
//  - the recipe: a workshop stops without its material (data/production_methods.json);
//  - the helper: a trade works without it, but works better with it (salt for the fishermen,
//    tools for the fields, dye for the weavers);
//  - the city's own use: ships, rope and caravans carry the trade lines, paper keeps the accounts,
//    powder keeps the corsairs off.
// No city can make all of it. The number of trades it has room for follows from its people and its
// name, their hands from its people, their opening from money; the rest has to be bought abroad.
// Every number is a game-balance assumption.
public sealed record Helper(string DefId, string Good, double PerLevel, double Gain);
// Payer: "merchants" or "city". Target: a modifier, or "reputation" for points a year.
public sealed record CityUse(string Good, double PerThousand, string Payer, string Target, double Gain, string Text);
public sealed record WorkGroup(string Id, string Title, string[] Works);

public sealed partial class CityWorks
{
    // Levels are sized so that one work visibly moves the opening market.
    private static readonly Dictionary<string, WorkPlan> Plans = new WorkPlan[]
    {
        new("water_mill", 3, 6_000, 16), new("bakery", 4, 3_000, 10), new("wheat_farm", 8, 9_000, 12),
        new("barley_farm", 5, 7_000, 12), new("olive_grove_press", 3, 9_000, 26), new("fishing_boat", 5, 2_500, 8),
        new("cotton_farm", 3, 3_500, 12), new("cotton_spinner", 2, 4_000, 12), new("weaver", 2, 5_000, 14),
        new("soapworks", 2, 5_500, 16), new("lumberyard", 2, 2_500, 8), new("quarry", 2, 3_000, 10),
        // The land
        new("vineyard", 3, 4_000, 20), new("fig_orchard", 3, 4_000, 20), new("shepherd", 4, 4_500, 10), new("apiary", 2, 1_800, 8),
        new("valonia_grove", 2, 2_500, 16), new("madder_farm", 2, 2_500, 14), new("hemp_farm", 2, 2_500, 12), new("tobacco_farm", 2, 3_500, 12),
        // The table
        new("raisin_dryer", 2, 3_000, 8), new("fig_dryer", 2, 3_000, 8), new("winery", 3, 4_000, 12), new("molasses_press", 2, 2_500, 8),
        new("cheesemaker", 3, 3_000, 10), new("saltworks", 3, 2_500, 10),
        // Materials
        new("charcoal_burner", 6, 3_000, 8), new("smith", 2, 5_000, 14), new("brickworks", 2, 3_000, 10), new("ropewalk", 1, 2_500, 10),
        new("tannery", 2, 4_000, 14), new("dyeworks", 2, 4_500, 14),
        // The workshops
        new("wool_spinner", 1, 3_000, 10), new("aba_weaver", 1, 4_500, 12), new("silk_workshop", 1, 7_000, 18), new("carpet_weaver", 1, 5_000, 16),
        new("cobbler", 2, 3_500, 10), new("chandler", 2, 2_500, 8), new("potter", 2, 2_500, 8), new("coppersmith", 1, 4_000, 12), new("sailmaker", 1, 3_500, 12),
        // The town
        new("shipyard", 1, 9_000, 26), new("powderworks", 1, 4_000, 14), new("caravanserai", 2, 5_000, 18), new("bathhouse", 2, 5_000, 18), new("coffeehouse", 2, 3_000, 8),
    }.ToDictionary(p => p.DefId);

    public static readonly WorkGroup[] Groups =
    [
        new("table", "The table", ["water_mill", "bakery", "fishing_boat", "olive_grove_press", "saltworks", "cheesemaker", "winery", "molasses_press", "raisin_dryer", "fig_dryer"]),
        new("land", "The land", ["wheat_farm", "barley_farm", "cotton_farm", "shepherd", "vineyard", "fig_orchard", "hemp_farm", "madder_farm", "valonia_grove", "tobacco_farm", "apiary"]),
        new("materials", "Materials", ["lumberyard", "quarry", "charcoal_burner", "smith", "brickworks", "ropewalk", "tannery", "dyeworks"]),
        new("workshops", "The workshops", ["cotton_spinner", "weaver", "wool_spinner", "aba_weaver", "silk_workshop", "carpet_weaver", "soapworks", "chandler", "cobbler", "potter", "coppersmith", "sailmaker"]),
        new("town", "The town", ["shipyard", "caravanserai", "powderworks", "bathhouse", "coffeehouse"]),
    ];

    public static readonly Helper[] Helpers =
    [
        new("wheat_farm", "tools", .1, .1), new("barley_farm", "tools", .1, .1), new("cotton_farm", "tools", .1, .1), new("vineyard", "tools", .1, .1),
        new("olive_grove_press", "pottery", .5, .08), new("fishing_boat", "salt", .2, .06), new("fishing_boat", "rope", .1, .06), new("fishing_boat", "sailcloth", .05, .08),
        new("shepherd", "barley", 3, .08), new("shepherd", "salt", .2, .05), new("water_mill", "stone", .5, .05), new("water_mill", "tools", .1, .05),
        new("bakery", "salt", .3, .04), new("bakery", "charcoal", .5, .05), new("cheesemaker", "salt", .5, .1), new("winery", "pottery", .5, .1),
        new("molasses_press", "copperware", .05, .1), new("raisin_dryer", "timber", .3, .08), new("fig_dryer", "timber", .3, .08), new("saltworks", "timber", 1, .1),
        new("lumberyard", "tools", .1, .1), new("lumberyard", "rope", .1, .05), new("quarry", "tools", .1, .1), new("quarry", "gunpowder", .05, .1),
        new("tannery", "salt", .5, .1), new("dyeworks", "copperware", .05, .08), new("cotton_spinner", "tools", .1, .06), new("wool_spinner", "tools", .1, .06),
        new("weaver", "dye", .3, .15), new("aba_weaver", "dye", .3, .1), new("carpet_weaver", "indigo", .3, .2), new("silk_workshop", "indigo", .2, .1),
        new("soapworks", "charcoal", 1, .1), new("chandler", "cotton_yarn", .2, .08), new("cobbler", "tools", .05, .06), new("coppersmith", "charcoal", 1, .1),
        new("potter", "tools", .05, .05), new("caravanserai", "barley", 5, .1), new("caravanserai", "leather", .3, .1),
        new("bathhouse", "soap", .5, .1), new("coffeehouse", "sugar", .3, .1), new("coffeehouse", "pottery", .2, .05),
    ];

    public static readonly CityUse[] Uses =
    [
        new("ship", .02, "merchants", "trade", .08, "New hulls for the merchants: every trade line carries more"),
        new("sailcloth", .6, "merchants", "trade", .03, "New sails for the merchants' ships"),
        new("rope", 1, "merchants", "trade", .03, "New rigging for the merchants' ships"),
        new("transport", 8, "merchants", "trade", .05, "Mules and rooms for the caravans"),
        new("gunpowder", .5, "city", "corsair_defense", .25, "Powder for the harbour guns: fewer ships are lost"),
        new("paper", .8, "city", "reputation", 2, "Clean accounts reach Istanbul"),
    ];

    // Food first, then what people and workshops ask for, then what would only help.
    private static readonly string[] Table = ["wheat", "barley", "flour", "bread", "fish", "olive_oil", "millet", "bulgur", "rice", "cheese", "milk", "tallow"];
    public static bool IsFood(string good) => Table.Contains(good);

    // ---- helpers -----------------------------------------------------------------------

    // How well each helper has been supplied, 0 to 1, over about a quarter. Key: building:good, or use:good.
    public Dictionary<string, double> Care { get; set; } = [];
    private const double CarePace = 1.0 / 13, ToolPace = 1.0 / 78;

    public double CareOf(string key) => Care.GetValueOrDefault(key);
    // What the helpers add to the output of this kind of building.
    // Tools are different: they wear out, and without new ones the trade makes less and less.
    // No city digs iron, so every city needs somebody abroad. Rich land adds its own share, except
    // to the trades of the opening, whose yields already count it.
    public const double WornTools = .2;
    // How good the tools of the city still are, over the trades that use them.
    public double ToolsLeft(SimState s) => Helpers.Where(h => h.Good == "tools" && s.Buildings.Any(b => b.DefId == h.DefId)).Select(h => CareOf($"{h.DefId}:tools")).DefaultIfEmpty(1).Average();
    public double HelperBonus(string def) => !Enabled ? 1 : Makes(def) * LawYield(def) * (Rich.Contains(def) && !Opening.Contains(def) ? RichLand : 1) * (1 + Helpers.Where(h => h.DefId == def)
        .Sum(h => h.Good == "tools" ? h.Gain * CareOf($"{def}:tools") - WornTools * (1 - CareOf($"{def}:tools")) : h.Gain * CareOf($"{def}:{h.Good}")));

    // The workshop buys its helpers with its material; the market settles both.
    public void PostHelpers(SimState s, Building b, double scale)
    {
        if (!Enabled || scale <= 0) return;
        PostWay(s, b, scale);
        foreach (var h in Helpers)
        {
            if (h.DefId != b.DefId || s.Policies.BannedGoods.Contains(h.Good)) continue;
            b.Inputs[h.Good] = b.Inputs.GetValueOrDefault(h.Good) + h.PerLevel * scale;
            s.Market[h.Good].Buy += h.PerLevel * scale;
        }
    }

    private static double UseOf(SimState s, CityUse u) => u.PerThousand * s.Population / 1_000;

    private void PostUses(SimState s)
    {
        foreach (var u in Uses) if (!s.Policies.BannedGoods.Contains(u.Good)) s.Market[u.Good].Buy += UseOf(s, u);
    }

    // Foreign houses that grow rich on the trade lines need local brokers, and they send the rest
    // of what they do not use home. So the profit of the harbour also builds the city.
    public const double HouseMoney = 30_000, BrokerShare = .004, HomeShare = .003;
    private static void ShareTrade(SimState s)
    {
        var merchant = s.Owners.First(o => o.Id == "merchant");
        foreach (var house in s.Owners.Where(o => o.Type == "merchant" && o.Id != merchant.Id && s.Routes.Any(r => r.OwnerId == o.Id)))
        {
            var spare = Math.Max(0, house.Cash - HouseMoney);
            if (spare < 1) continue;
            Politics.RevenueBook.Credit(house, -spare * (BrokerShare + HomeShare));
            Politics.RevenueBook.Credit(merchant, spare * BrokerShare);
        }
    }

    private void StepGoods(SimState s)
    {
        ShareTrade(s);
        void Learn(string key, string good, double paid = 1) => Care[key] = CareOf(key) + (s.Market[good].Fulfillment * paid - CareOf(key)) * (good == "tools" ? ToolPace : CarePace);
        foreach (var h in Helpers) if (s.Buildings.Any(b => b.DefId == h.DefId && b.ConstructionWeeks == 0)) Learn($"{h.DefId}:{h.Good}", h.Good);
        foreach (var u in Uses)
        {
            var m = s.Market[u.Good];
            var cost = UseOf(s, u) * m.Fulfillment * m.Price;
            var merchant = s.Owners.First(o => o.Id == "merchant");
            // Merchants without money sail with old ropes.
            var paid = u.Payer == "city" || cost <= 0 ? 1 : Math.Clamp(merchant.Cash / cost, 0, 1);
            Learn($"use:{u.Good}", u.Good, paid);
            if (cost <= 0) continue;
            if (u.Payer == "city") Politics.FiscalObligations.Pay(s, $"use_{u.Good}", cost);
            else Politics.RevenueBook.Credit(merchant, -cost * paid);
        }
        foreach (var target in Uses.GroupBy(u => u.Target))
        {
            var gain = target.Sum(u => u.Gain * CareOf($"use:{u.Good}"));
            if (target.Key == "reputation") { if (gain > .001 && s.Reputation < 90) s.Names.By("luxury", () => s.Reputation += gain / 52); continue; }
            var id = $"web_{target.Key}";
            var held = s.Modifiers.FirstOrDefault(m => m.Id == id);
            if (held is null) s.Modifiers.Add(held = new() { Id = id, Target = target.Key, ExpiresWeek = int.MaxValue });
            held.Multiplier = 1 + gain;
        }
        Arrive(s);
    }

    // ---- what the city has room for ----------------------------------------------------

    public const int PeoplePerTrade = 1_000, TradesAtStart = 1;
    public static readonly int[] NameSteps = [45, 60, 75, 90];
    public List<string> Opening { get; set; } = [];

    // Kinds of trade the city has taken up since the opening, ordered ones included.
    public IEnumerable<string> Trades(SimState s) => s.Buildings.Select(b => b.DefId).Where(d => Plans.ContainsKey(d) && !Opening.Contains(d)).Distinct();
    public int TradeRoom(SimState s) => TradesAtStart + s.Population / PeoplePerTrade + NameSteps.Count(n => s.Reputation >= n) + LawRoom + GreatRoom + Integration.Statecraft.Room(s);
    public bool NewTrade(SimState s, string def) => !Opening.Contains(def) && s.Buildings.All(b => b.DefId != def);
    // Trades beyond the room, after people or a good name were lost, spread the same hands and buyers thinner.
    public double Crowding(SimState s) => !Enabled ? 1 : 1 - Math.Min(.3, .05 * Math.Max(0, Trades(s).Count() - TradeRoom(s)));

    public string? CloseBlocker(SimState s, string def) => !Enabled || s.GameOver ? "Construction is not open in this game."
        : !Trades(s).Contains(def) ? "This trade cannot be closed."
        : Active.Any(p => p.DefId == def) ? "The crews are still building it." : null;

    // The buildings are given up for good. Their owners keep the cash; the workers look for other work.
    public void CloseTrade(SimState s, string def)
    {
        if (CloseBlocker(s, def) is { } reason) throw new InvalidOperationException(reason);
        foreach (var b in s.Buildings.Where(b => b.DefId == def).ToArray())
        {
            var owner = s.Owners.First(o => o.Id == b.OwnerId);
            if (b.Cash > 0) { if (owner.Type == "state") s.AddTreasury(b.Cash); else owner.Cash = checked(owner.Cash + b.Cash); }
            Shifts.Remove(b.Id);
            s.Buildings.Remove(b);
        }
        s.Notify(Say($"The city has given up a trade: {Name(def)}."));
    }

    // ---- hands -------------------------------------------------------------------------

    public const double ArrivalShare = .0015, FirstHands = .5;
    // How gladly families move here: a city with a good name and full shelves draws them.
    public double Welcome(SimState s)
    {
        var fed = s.Population == 0 ? 1 : s.Pops.Sum(p => p.BasicFulfillment * p.Size) / s.Population;
        if (s.Week == Began) fed = 1;
        return Math.Clamp((s.Reputation - 15) / 40, .2, 1) * Math.Clamp(fed / .55, .3, 1) * (1 - .5 * Unrest(s));
    }

    private Dictionary<string, double> Jobs(SimState s) => s.Buildings.Where(b => b.ConstructionWeeks == 0)
        .SelectMany(b => s.Defs.Buildings[b.DefId].Workforce.Select(w => (w.Key, Count: w.Value * b.Level * HandsOf(b.DefId))))
        .GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Count));

    // Share of the jobs in the city that have somebody to do them.
    public double Hands(SimState s)
    {
        var jobs = Jobs(s);
        var total = jobs.Values.Sum();
        return total <= 0 ? 1 : jobs.Sum(j => Math.Min(j.Value, s.Pops.Where(p => p.Profession == j.Key).Sum(p => (double)p.Workers))) / total;
    }

    private static void Settle(SimState s, string job, int people)
    {
        if (people <= 0) return;
        var id = $"settled_{job}";
        var home = s.Pops.FirstOrDefault(x => x.Id == id);
        if (home is null)
        {
            var millet = s.Pops.Where(x => x.Profession == job).OrderByDescending(x => x.Size).FirstOrDefault()?.Millet ?? "muslim";
            s.Pops.Add(home = new() { Id = id, Profession = job, Millet = millet, WorkerRatio = SettlerWorkerRatio });
            home.EnsureResidence();
        }
        home.Size += people;
    }

    // Empty jobs draw families week by week, as fast as the city's name and food allow. Day
    // labourers who are already here without work are taken on first, a few of them each week.
    public const double HireShare = .04;
    private void DrawHands(SimState s)
    {
        foreach (var idle in s.Pops.Where(p => p.Profession == "irgat" && p.Size > 0).ToArray())
            foreach (var (job, need) in Jobs(s).Where(j => j.Key != "esnaf_ustasi").OrderByDescending(j => j.Value).ThenBy(j => j.Key, StringComparer.Ordinal))
            {
                var gap = need - s.Pops.Where(p => p.Profession == job).Sum(p => (double)p.Workers);
                var hired = (int)Math.Min(Math.Min(idle.Size, Math.Ceiling(idle.Size * HireShare)), Math.Floor(gap / SettlerWorkerRatio));
                if (hired <= 0) continue;
                idle.Size -= hired;
                Settle(s, job, hired);
                break;
            }
        var room = s.Population * ArrivalShare * Welcome(s);
        foreach (var (job, need) in Jobs(s).OrderByDescending(j => j.Value).ThenBy(j => j.Key, StringComparer.Ordinal))
        {
            var missing = need - s.Pops.Where(p => p.Profession == job).Sum(p => (double)p.Workers);
            var people = (int)Math.Min(room, Math.Floor(missing / SettlerWorkerRatio));
            if (people <= 0) continue;
            Settle(s, job, people);
            room -= people;
        }
    }

    // ---- goods bought abroad -----------------------------------------------------------

    // Bought by the city and sold in its market week by week.
    public Dictionary<string, double> Bales { get; set; } = [];
    public const int SellingWeeks = 10;
    private Dictionary<string, double> offered = [];

    public void Land(string good, double quantity) => Bales[good] = Bales.GetValueOrDefault(good) + quantity;

    private void PostBales(SimState s)
    {
        offered = Bales.Where(b => !s.Policies.BannedGoods.Contains(b.Key)).OrderBy(b => b.Key, StringComparer.Ordinal)
            .ToDictionary(b => b.Key, b => b.Value < 1 ? b.Value : Math.Min(b.Value, Math.Max(b.Value / SellingWeeks, Math.Max(0, s.Market[b.Key].PreviousBuy - s.Market[b.Key].Sell))));
        foreach (var (good, quantity) in offered) s.Market[good].Sell += quantity;
    }

    private void Arrive(SimState s)
    {
        foreach (var (good, quantity) in offered)
        {
            var m = s.Market[good];
            s.AddTreasury(quantity * m.RevenuePerOfferedUnit);
            var left = quantity * (1 - m.SoldFraction);
            Bales[good] -= quantity - left;
            // What nobody here wants, the merchants ship on to the next city, for less.
            var merchant = s.Owners.First(o => o.Id == "merchant");
            var price = s.Defs.Goods[good].BasePrice * Trade.ForeignMarkets.Reexport;
            var on = Math.Min(Math.Min(left, Math.Max(1, Bales[good] / SellingWeeks)), Math.Max(0, merchant.Cash - ShippingMoney) / price);
            if (on > 0) { s.AddTreasury(on * price); Politics.RevenueBook.Credit(merchant, -on * price); Bales[good] -= on; }
            if (Bales[good] < .01) Bales.Remove(good);
        }
        offered = [];
    }

    // ---- what a work earns -------------------------------------------------------------

    // Weekly profit of one work at this week's prices, wages left out. A plain estimate.
    public double Earns(SimState s, string def)
    {
        var market = Market(s);
        var d = s.Defs.Buildings[def];
        var method = s.Defs.Methods[d.ProductionMethods[0]];
        var made = method.Outputs.Sum(o => o.Value * s.Multiplier($"production:{o.Key}") * market[o.Key].Price * (market[o.Key].Buy < 1 && !Exported(s, o.Key) ? 0 : 1));
        return (made * HelperBonus(def) - method.Inputs.Sum(i => i.Value * market[i.Key].Price) * Takes(def)) * Plans[def].Levels;
    }

    private static bool Exported(SimState s, string good) => s.Routes.Any(r => r.ExportGoods.Contains(good) && Trade.TradeSystem.IsOpen(s, r));

    // Who makes, needs and is helped by a good: the threads the goods page draws.
    public static IEnumerable<string> MadeBy(SimState s, string good) => Plans.Keys.Where(d => s.Defs.Methods[s.Defs.Buildings[d].ProductionMethods[0]].Outputs.ContainsKey(good));
    public static IEnumerable<string> NeededBy(SimState s, string good) => Plans.Keys.Where(d => s.Defs.Methods[s.Defs.Buildings[d].ProductionMethods[0]].Inputs.ContainsKey(good));
}
