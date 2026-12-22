using Sim.Core;

namespace Sim.Economy;

// The first-year trial for Izmir (user decision 2026-12-22): scarce opening money and a
// construction loop the player runs. A shortage names the building that eases it, the building
// needs workers and inputs, and those open the next shortage. Who pays for a building decides
// who grows strong in the city, and some decisions cannot be taken back.
// Off unless Begin runs, so older saves, other cities and the balance bots are unchanged.
// Every number is a game-balance assumption, not a historical figure.
public sealed class CityProject
{
    public string BuildingId { get; set; } = "";
    public string DefId { get; set; } = "";
    public string Funder { get; set; } = "";
    public int Levels { get; set; }
    public long Cost { get; set; }
    public int Started { get; set; }
    public int Due { get; set; }
    public bool Done { get; set; }
}

public sealed class CityClaim
{
    public string Funder { get; set; } = "";
    public int Opens { get; set; }
    public int Deadline { get; set; }
    // "", "concede" or "refuse"; set once.
    public string Answer { get; set; } = "";
    public int Answered { get; set; }
}

public sealed record WorkPlan(string DefId, int Levels, long Cost, int Weeks);
// DefId is the building to order. When the workshop that makes Good is itself starved of
// material, that is the maker of the material, and Good's own supply waits for it.
public sealed record Shortage(string Good, double Met, string DefId, string Makes, double Before, double After, string NextGood, double NextMet, double NextAfter);
public sealed record WorkTask(string Id, string Title, string How, string Why);
public sealed record QuayPath(string Id, string Title, string Text, (string Route, double Factor)[] Routes, (string Estate, int Opinion)[] Opinion);

public sealed class CityWorks
{
    public const long OpeningTreasury = 40_000, WorkingCapital = 2_000;
    public const int Crews = 2, ClaimDelay = 26, ClaimWeeks = 8, GrudgeWeeks = 156, RefusalWeeks = 104;
    public const int QuayOpens = 8, QuayCloses = 52, NeglectOpinion = -6;
    public const double NeglectReputation = 6, TaskReputation = 2, MerchantSpeed = .75, GuildShare = 1.0 / 3;
    public const double ShortageLine = .95, SevereLine = .75;
    public const int InfluencePerWork = 200, StagesPerBuilding = 3;
    // Every finished work makes the next dearer, and roads, wells and watchmen cost money each week.
    public const double SameKindRise = .35, AnyKindRise = .1, WeeklyUpkeep = 30;
    public const double SettlerWorkerRatio = .8, ShiftCut = .92, ShiftRise = .03, ShortestShift = .3;

    public static readonly string[] Funders = ["city", "merchants", "vakif"];

    // Levels are sized so that one work visibly moves the opening market.
    private static readonly Dictionary<string, WorkPlan> Plans = new WorkPlan[]
    {
        new("water_mill", 3, 6_000, 16), new("bakery", 4, 3_000, 10), new("wheat_farm", 8, 9_000, 12),
        new("barley_farm", 5, 7_000, 12), new("olive_grove_press", 3, 9_000, 26), new("fishing_boat", 5, 2_500, 8),
        new("cotton_farm", 3, 3_500, 12), new("cotton_spinner", 2, 4_000, 12), new("weaver", 2, 5_000, 14),
        new("soapworks", 2, 5_500, 16), new("lumberyard", 2, 2_500, 8), new("quarry", 2, 3_000, 10),
    }.ToDictionary(p => p.DefId);

    public static readonly QuayPath[] Paths =
    [
        new("venice", "Give the quay to Venice", "Venetian ships trade more from this week on. The Dutch will never get a berth here.",
            [("venice", 1.25), ("amsterdam", .7)], [("frenk_konsolosluklari", 6), ("loncalar", -4)]),
        new("amsterdam", "Keep the quay for the Dutch", "Nothing changes until the Dutch arrive in 1612, then they trade far more. Venice is offended at once.",
            [("venice", .85), ("amsterdam", 1.4)], [("tuccarlar", 4), ("frenk_konsolosluklari", -5)]),
        new("local", "Keep the quay for local owners", "Istanbul trade grows and the guilds are content. Both foreign fleets stay small for good.",
            [("istanbul", 1.2), ("venice", .8), ("amsterdam", .8)], [("loncalar", 7), ("frenk_konsolosluklari", -6)]),
    ];

    public static readonly WorkTask[] Tasks =
    [
        new("start", "Ease the first shortage", "Open Build, pick the good with the lowest supply and choose who pays.",
            "Bakers cannot bake more bread than there is flour. Everything else in the city waits on food."),
        new("finish", "Open the new building", "Let the weeks run until the builders finish.",
            "New workers settle with their families. They produce more, and they also eat."),
        new("follow", "Follow the chain", "Look at the shortage list again and start a second, different building.",
            "A larger mill grinds more wheat, so wheat runs short next. Every building moves the shortage somewhere else."),
        new("quay", "Decide who gets the quay", "Answer the quay card before the end of the year.",
            "The berth can be given only once. It shapes the city's trade for the whole century."),
        new("remit", "Pay Istanbul's share", "Keep enough akçe in the treasury for the last week of the year.",
            "A missed payment costs 15 standing with the Porte. Low standing ends your term."),
    ];

    public bool Enabled { get; set; }
    public int Began { get; set; }
    public List<CityProject> Projects { get; set; } = [];
    public List<CityClaim> Claims { get; set; } = [];
    public List<string> TasksDone { get; set; } = [];
    public HashSet<string> ManualGoods { get; set; } = [];
    // Share of its full shift a losing workshop still works; absent means a full shift.
    public Dictionary<string, double> Shifts { get; set; } = [];
    public string Quay { get; set; } = "";
    public bool GuildShares { get; set; }
    public bool BreadCeiling { get; set; }
    public int NeglectUntil { get; set; }

    // ---- start -------------------------------------------------------------------------

    public void Begin(SimState s)
    {
        if (Enabled || s.Week != 0 || s.CityId != "izmir_1600" || !s.Features.Storage || !s.Features.Politics || !s.Features.Trade)
            throw new InvalidOperationException("The construction start is available only for a new Izmir game.");
        Enabled = true; Began = s.Week;
        s.Treasury = OpeningTreasury;
        // The grain in the state granary at the start is the growers' own harvest in custody:
        // it still feeds the city, but its sale no longer fills the treasury.
        foreach (var w in s.Warehouses.Where(w => w.OwnerId == "state"))
            foreach (var (good, quantity) in w.Stock.Where(x => x.Value > 0).ToArray())
            {
                var grower = s.Buildings.FirstOrDefault(b => s.Defs.Buildings[b.DefId].HarvestWeeks.Length > 0 &&
                    b.MethodId.Length > 0 && s.Defs.Methods[b.MethodId].Outputs.ContainsKey(good));
                if (grower is null || w.ProducerLots.Any(l => l.GoodId == good)) continue;
                w.ProducerLots.Add(new() { GoodId = good, BuildingId = grower.Id, OwnerId = grower.OwnerId, Quantity = quantity });
            }
        s.Applications.Clear();
        Politics.GovernanceSystem.Checkpoint(s);
    }

    // ---- building ----------------------------------------------------------------------

    public static WorkPlan? Plan(string def) => Plans.GetValueOrDefault(def);
    public static IEnumerable<string> Catalogue => Plans.Keys;

    public static string OwnerOf(string funder) => funder switch { "city" => "state", "merchants" => "merchant", _ => "vakif" };
    public static string EstateOf(string funder) => funder switch { "city" => "loncalar", "merchants" => "tuccarlar", _ => "ulema" };

    public long CostOf(WorkPlan plan) => (long)Math.Round(plan.Cost *
        (1 + SameKindRise * Projects.Count(p => p.DefId == plan.DefId) + AnyKindRise * Projects.Count) / 100) * 100;
    public int WeeksFor(WorkPlan plan, string funder) => funder == "merchants" ? (int)Math.Ceiling(plan.Weeks * MerchantSpeed) : plan.Weeks;
    public IEnumerable<CityProject> Active => Projects.Where(p => !p.Done);

    // A funder first enlarges its own building, up to three stages, then needs new land.
    private Building? Existing(SimState s, string def, string funder) =>
        s.Buildings.FirstOrDefault(b => b.DefId == def && b.OwnerId == OwnerOf(funder) && b.ConstructionWeeks == 0 &&
            Projects.Count(p => p.BuildingId == b.Id) < StagesPerBuilding);

    private static Data.SlotDef? FreeSlot(SimState s, string def) => s.Defs.Slots.FirstOrDefault(sl =>
        s.Defs.Buildings[def].SlotTypes.Contains(sl.Type) && s.Buildings.All(b => b.SlotId != sl.Id) && s.Applications.All(a => a.SlotId != sl.Id));

    public string? Blocker(SimState s, string def, string funder)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (Plan(def) is not { } plan || !Funders.Contains(funder)) return "This building cannot be ordered.";
        if (Active.Count() >= Crews) return $"Both building crews are busy. The next one is free in {Active.Min(p => p.Due) - s.Week} weeks.";
        if (Active.Any(p => p.DefId == def)) return "This building is already under construction.";
        var owner = s.Owners.First(o => o.Id == OwnerOf(funder));
        var cost = CostOf(plan);
        if (funder == "city" ? s.Treasury < cost : owner.Cash < cost)
            return funder == "city" ? FormattableString.Invariant($"The treasury needs {cost:N0} akçe.") : "They do not have the money now.";
        if (Claims.Any(c => c.Funder == funder && c.Answer == "refuse" && s.Week < c.Answered + RefusalWeeks))
            return "They will not pay for the city's works while the quarrel lasts.";
        // A workshop without its material would stand idle: say so before the money is spent.
        var method = s.Defs.Methods[s.Defs.Buildings[def].ProductionMethods[0]];
        var market = Market(s);
        if (method.Inputs.Keys.FirstOrDefault(g => market[g].Sell <= 0 && market[g].PreviousSell <= 0) is { } missing)
            return $"There is no {s.Defs.Goods[missing].Id.Replace('_', ' ')} in the city for it to work with.";
        return Existing(s, def, funder) is null && FreeSlot(s, def) is null ? "There is no free land of the right kind." : null;
    }

    public void Build(SimState s, string def, string funder)
    {
        if (Blocker(s, def, funder) is { } reason) throw new InvalidOperationException(reason);
        var plan = Plan(def)!;
        var owner = s.Owners.First(o => o.Id == OwnerOf(funder));
        var cost = CostOf(plan);
        if (funder == "city") s.AddTreasury(-cost); else owner.Cash -= cost;
        var due = s.Week + WeeksFor(plan, funder);
        var target = Existing(s, def, funder);
        if (target is null)
        {
            var id = $"work_{def}_{s.Week}_{Projects.Count}";
            target = new() { Id = id, DefId = def, OwnerId = owner.Id, SlotId = FreeSlot(s, def)!.Id, Level = 0,
                MethodId = s.Defs.Buildings[def].ProductionMethods[0], ConstructionWeeks = due - s.Week, Cash = 0 };
            s.Buildings.Add(target);
        }
        Projects.Add(new() { BuildingId = target.Id, DefId = def, Funder = funder, Levels = plan.Levels, Cost = cost, Started = s.Week, Due = due });
        s.Notify($"Construction began: {Name(def)}, ready in {due - s.Week} weeks.");
    }

    public static string Name(string def) => def switch
    {
        "olive_grove_press" => "olive grove and press", "fishing_boat" => "fishing boats", "soapworks" => "soap works",
        _ => def.Replace('_', ' ')
    };

    private void Finish(SimState s, CityProject p)
    {
        p.Done = true;
        if (s.Buildings.FirstOrDefault(b => b.Id == p.BuildingId) is not { } b) return;
        b.Level += p.Levels; b.ConstructionWeeks = 0;
        b.Cash = checked(b.Cash + WorkingCapital);
        // The town has no idle hands, so the builder settles families from the countryside.
        foreach (var (job, workers) in s.Defs.Buildings[p.DefId].Workforce)
        {
            // Mostly young hands without a household yet, so fewer mouths come with them.
            var people = (int)Math.Ceiling(workers * p.Levels / SettlerWorkerRatio);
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
        var count = Projects.Count(x => x.Done && x.Funder == p.Funder);
        if (count is 1 or 4) Claims.Add(new() { Funder = p.Funder, Opens = s.Week + ClaimDelay, Deadline = s.Week + ClaimDelay + ClaimWeeks });
        s.Notify($"Construction finished: {Name(p.DefId)}. New families have settled in the city.");
    }

    // ---- consequences ------------------------------------------------------------------

    public CityClaim? PendingClaim(SimState s) => Claims.FirstOrDefault(c => c.Answer == "" && s.Week >= c.Opens);

    public string? ClaimBlocker(SimState s, string funder, string answer) =>
        PendingClaim(s) is not { } c || c.Funder != funder ? "Nobody is waiting for this answer."
        : answer is not ("concede" or "refuse") ? "Unknown answer." : null;

    public void AnswerClaim(SimState s, string funder, string answer)
    {
        if (ClaimBlocker(s, funder, answer) is { } reason) throw new InvalidOperationException(reason);
        Settle(s, PendingClaim(s)!, answer);
    }

    private void Settle(SimState s, CityClaim c, string answer)
    {
        c.Answer = answer; c.Answered = s.Week;
        if (answer == "concede")
            switch (c.Funder)
            {
                case "merchants":
                    // For good: the food works the merchants own never pay the guild levy again.
                    foreach (var b in s.Buildings.Where(b => b.OwnerId == "merchant" && s.Defs.Buildings[b.DefId].Sector == "food")) b.TaxExemptUntil = int.MaxValue;
                    break;
                case "vakif":
                    BreadCeiling = true;
                    s.Policies.PriceCaps["bread"] = s.Defs.Goods["bread"].BasePrice;
                    break;
                default: GuildShares = true; break;
            }
    }

    public string? QuayBlocker(SimState s, string path) =>
        !Enabled || s.GameOver ? "The quay is not on offer." : Quay != "" ? "The quay has already been given. This cannot be undone."
        : s.Week < Began + QuayOpens || s.Week >= Began + QuayCloses ? "The quay is not on offer now."
        : Paths.All(p => p.Id != path) ? "Unknown choice." : null;

    public bool QuayPending(SimState s) => QuayBlocker(s, Paths[0].Id) is null;

    public void ChooseQuay(SimState s, string path)
    {
        if (QuayBlocker(s, path) is { } reason) throw new InvalidOperationException(reason);
        Quay = path;
        var p = Paths.First(x => x.Id == path);
        foreach (var (route, factor) in p.Routes)
            s.Modifiers.Add(new() { Id = $"quay_{route}", Target = $"route:{route}", Multiplier = factor, ExpiresWeek = int.MaxValue });
        s.Notify($"The quay is decided for good: {p.Title}.");
    }

    // True when the irreversible choice shuts this partner out of every later privilege.
    public bool Shuts(string partner) => Enabled && Quay != "" && Quay != partner;

    // The strongest funder draws the others together against it.
    public string Dominant()
    {
        var done = Projects.Where(p => p.Done).GroupBy(p => p.Funder).Select(g => (g.Key, Count: g.Count())).OrderByDescending(g => g.Count).ToArray();
        return done.Length > 0 && done[0].Count >= 3 && done[0].Count * 2 > done.Sum(d => d.Count) ? done[0].Key : "";
    }

    public double Influence(string estate) => !Enabled ? 0 :
        InfluencePerWork * Projects.Count(p => p.Done && p.Funder != "city" && EstateOf(p.Funder) == estate);

    public double Opinion(int week, string estate)
    {
        if (!Enabled) return 0;
        double value = 0;
        foreach (var c in Claims)
        {
            if (c.Answer == "concede")
                value += (c.Funder, estate) switch
                {
                    ("vakif", "koyluler") => 4, ("vakif", "loncalar") => -4,
                    _ => EstateOf(c.Funder) == estate ? 6 : 0
                };
            else if (c.Answer == "refuse" && EstateOf(c.Funder) == estate && week < c.Answered + GrudgeWeeks) value -= 12;
        }
        if (Quay != "" && Quay != "open") value += Paths.First(p => p.Id == Quay).Opinion.Where(o => o.Estate == estate).Sum(o => o.Opinion);
        value += (Dominant(), estate) switch
        {
            ("merchants", "loncalar") or ("vakif", "tuccarlar") => -5,
            ("merchants", "ulema") or ("vakif", "yeniceri") => -3,
            ("city", "tuccarlar") => -4,
            _ => 0
        };
        if (estate == "koyluler" && week < NeglectUntil) value += NeglectOpinion;
        return value;
    }

    // ---- what the player reads ---------------------------------------------------------

    private static double Met(double sell, double buy) => buy <= 0 ? 1 : Math.Clamp(sell / buy, 0, 1);

    private Dictionary<string, MarketGood>? opening;

    // Nothing has been traded before the first week, so the opening screen would have no
    // shortages to show. A copy of the game plays that one week and its market is read instead.
    private Dictionary<string, MarketGood> Market(SimState s)
    {
        if (s.Week != Began || s.Market.Values.Any(m => m.Sell > 0)) return s.Market;
        if (opening is not null) return opening;
        var copy = System.Text.Json.JsonSerializer.Deserialize<SimState>(System.Text.Json.JsonSerializer.Serialize(s, Data.Definitions.Json), Data.Definitions.Json)!;
        copy.Defs = s.Defs; copy.Paused = false; copy.PendingEvent = null;
        new TickRunner().Advance(copy);
        return opening = copy.Market;
    }

    private static WorkPlan? MakerOf(SimState s, string good) => Plans.Values.FirstOrDefault(p =>
        s.Defs.Methods[s.Defs.Buildings[p.DefId].ProductionMethods[0]].Outputs.Keys.First() == good);

    // Goods the city buys but cannot get enough of, worst first, with the building that eases
    // each one and what that building does to its own input. A plain estimate from this week's
    // market, not a look into the future.
    public List<Shortage> Shortages(SimState s)
    {
        var list = new List<Shortage>();
        var market = Market(s);
        foreach (var good in Plans.Values.Select(p => s.Defs.Methods[s.Defs.Buildings[p.DefId].ProductionMethods[0]].Outputs.Keys.First()))
        {
            if (market[good].Buy < 1 || market[good].Fulfillment >= ShortageLine) continue;
            var makes = good;
            var plan = MakerOf(s, good)!;
            // Another mill is no help while the mills already standing wait for wheat.
            for (var i = 0; i < 3 && Input(s, market, plan) is { } short_ && Met(market[short_].Sell, market[short_].Buy) < ShortageLine && MakerOf(s, short_) is { } maker; i++)
                (makes, plan) = (short_, maker);
            var d = s.Defs.Buildings[plan.DefId];
            var method = s.Defs.Methods[d.ProductionMethods[0]];
            var m = market[makes];
            double nextMet = 1, nextAfter = 1;
            var input = Input(s, market, plan);
            if (input is not null)
            {
                var im = market[input];
                nextMet = Met(im.Sell, im.Buy);
                nextAfter = Met(im.Sell, im.Buy + method.Inputs[input] * plan.Levels);
            }
            var tithe = d.HarvestWeeks.Length > 0 ? 1 - s.Compact.Tithe(s) : 1;
            list.Add(new(good, market[good].Fulfillment, plan.DefId, makes, Met(m.Sell, m.Buy),
                Met(m.Sell + method.Outputs[makes] * plan.Levels * nextAfter * tithe, m.Buy), input ?? "", nextMet, nextAfter));
        }
        return [.. list.OrderBy(x => x.Met).ThenBy(x => x.Good, StringComparer.Ordinal)];
    }

    // The scarcest material of a building, or null when it needs none.
    private static string? Input(SimState s, Dictionary<string, MarketGood> market, WorkPlan plan) => s.Defs.Methods[s.Defs.Buildings[plan.DefId].ProductionMethods[0]].Inputs.Keys
        .OrderBy(g => Met(market[g].Sell, market[g].Buy)).ThenBy(g => g, StringComparer.Ordinal).FirstOrDefault();

    public double Shift(string building) => Enabled ? Shifts.GetValueOrDefault(building, 1) : 1;

    public WorkTask? CurrentTask => Enabled ? Tasks.FirstOrDefault(t => !TasksDone.Contains(t.Id)) : null;

    private bool Reached(SimState s, string task) => task switch
    {
        "start" => Projects.Count > 0,
        "finish" => Projects.Any(p => p.Done),
        "follow" => Projects.Select(p => p.DefId).Distinct().Count() > 1,
        "quay" => Quay is not ("" or "open"),
        _ => s.Week >= Began + 52 && s.MissedRemittances == 0
    };

    // ---- the week ----------------------------------------------------------------------

    // Grain leaves the granary evenly until the next harvest, so the player does not have to
    // reset the same order every week. A manual order takes that good back into hand.
    public void PlanGranary(SimState s)
    {
        if (!Enabled) return;
        foreach (var w in s.Warehouses.Where(w => w.OwnerId == "state"))
            foreach (var (good, stock) in w.Stock)
            {
                if (ManualGoods.Contains(good)) continue;
                var harvests = s.Defs.Buildings.Values.Where(d => d.HarvestWeeks.Length > 0 && d.ProductionMethods.Any(m => s.Defs.Methods[m].Outputs.ContainsKey(good)))
                    .SelectMany(d => d.HarvestWeeks).ToArray();
                if (harvests.Length == 0) continue;
                var weeks = harvests.Min(h => (h - s.WeekOfYear + 52) % 52 is var left && left == 0 ? 52 : left);
                w.SellOrders[good] = stock / weeks;
            }
    }

    public void Step(SimState s)
    {
        if (!Enabled || s.GameOver) return;
        foreach (var p in Projects.Where(p => !p.Done && s.Week + 1 >= p.Due).ToArray()) Finish(s, p);

        // Profit of the city's own works goes to the treasury and counts for Istanbul's tenth.
        foreach (var b in s.Buildings.Where(b => b.OwnerId == "state" && b.ConstructionWeeks == 0 && !s.Defs.Buildings[b.DefId].PublicWorks && b.Cash > WorkingCapital))
        {
            var profit = b.Cash - WorkingCapital;
            b.Cash -= profit;
            var guilds = GuildShares ? (long)(profit * GuildShare) : 0;
            // The guild chest spends its share in the masters' own shops.
            var shop = guilds == 0 ? null : s.Buildings.FirstOrDefault(x => x.OwnerId != "state" && s.Defs.Buildings[x.DefId].Workforce.ContainsKey("esnaf_ustasi"));
            if (shop is null) guilds = 0; else shop.Cash = checked(shop.Cash + guilds);
            s.AddTreasury(profit - guilds);
            s.TaxableRevenueYear += profit - guilds;
        }

        // A workshop that runs on debt shortens its shift until it pays its way again.
        foreach (var b in s.Buildings.Where(b => b.ConstructionWeeks == 0 && !s.Defs.Buildings[b.DefId].PublicWorks && s.Defs.Buildings[b.DefId].HarvestWeeks.Length == 0))
        {
            var shift = Shift(b.Id);
            shift = b.Cash < 0 && b.Profit < 0 ? Math.Max(ShortestShift, shift * ShiftCut) : Math.Min(1, shift + (b.Profit > 0 ? ShiftRise : 0));
            if (shift < 1) Shifts[b.Id] = shift; else Shifts.Remove(b.Id);
        }
        Politics.FiscalObligations.Pay(s, "works_upkeep", WeeklyUpkeep * Projects.Count(p => p.Done));

        foreach (var c in Claims.Where(c => c.Answer == "" && s.Week + 1 >= c.Deadline).ToArray())
        {
            // Silence is consent: they take what they asked for.
            Settle(s, c, "concede");
            s.Notify("No answer was given, so the claim was taken as granted.");
        }
        if (Quay == "" && s.Week + 1 >= Began + QuayCloses)
        {
            Quay = "open"; s.Reputation = Math.Max(0, s.Reputation - 3);
            s.Notify("Nobody was given the quay. Captains quarrel over berths and the chance is gone.");
        }
        if (BreadCeiling) s.Policies.PriceCaps["bread"] = s.Defs.Goods["bread"].BasePrice;

        if ((s.Week + 1 - Began) % 52 == 0 && Projects.All(p => p.Started < s.Week - 51) && Shortages(s).Any(x => x.Met < SevereLine))
        {
            s.Reputation = Math.Max(0, s.Reputation - NeglectReputation);
            NeglectUntil = s.Week + 1 + 52;
            s.Notify("A year has passed without a single work while the city went short. The people hold you to account.");
        }
        while (CurrentTask is { } task && Reached(s, task.Id))
        {
            TasksDone.Add(task.Id);
            Politics.FiscalObligations.Recover(s, TaskReputation);
            s.Notify($"Task done: {task.Title}.");
        }
    }
}
